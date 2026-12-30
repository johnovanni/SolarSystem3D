using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Sun;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Desktop.Controllers;
using SolarSystem3D.Desktop.Scene;
using SolarSystem3D.Desktop.Views;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop;

/// <summary>The app's window: wires the parts together, no more.</summary>
public sealed partial class MainWindow : Window
{
    /// <summary>In a window narrower than this only one of the two panels is open at a time, and none at first: the picture needs the room.</summary>
    private const double NarrowBelow = 1000;

    private readonly NameLayer _names;
    private double _pictures;

    /// <summary>For the designer.</summary>
    public MainWindow() : this(new CatalogStore()) { }

    /// <param name="open">Opens another card than the window's, for tests.</param>
    /// <param name="load">Loads the catalogs in another way, for tests.</param>
    /// <param name="sun">Gets the Sun's pictures. Without it, as in tests, the network is not used.</param>
    internal MainWindow(CatalogStore store, Func<GraphicsCard>? open = null, Func<Task>? load = null, SunPictureService? sun = null)
    {
        InitializeComponent();
        DataContext = Vm = new MainViewModel(store) { DrawsShadowsAndHaze = true };
        Content3D = new SceneContent(Vm.Display, sun: new(sun, () => DateTime.UtcNow));
        Controller = new SceneController(Vm, Content3D);
        View = new SceneView(Content3D, open);
        _names = new NameLayer(Content3D);
        Gestures = new Gestures(View, Controller);
        Middle.PointerWheelChanged += (_, e) => { Controller.Wheel(e.Delta.Y); e.Handled = true; }; // over the cube and the buttons too; the picture has seen to its own
        Vm.Missions.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(MissionsViewModel.Current)) OnMission(); };
        Vm.Missions.ClockStoppedForLanding += (_, _) => { if (!IsTypedIn()) View.Focus(); }; // the space bar plays on
        Keys.Listen(this, Vm, Find, Controller.LookFrom);
        foreach (var over in new Control[] { Message, Events }) // after the mouse the picture has the keyboard again
            over.AddHandler(PointerReleasedEvent, (_, _) => Dispatcher.UIThread.Post(() => View.Focus()), RoutingStrategies.Bubble, handledEventsToo: true);
        Middle.SizeChanged += (_, _) => PlaceMessage();
        // A button that goes away when it is pressed ("Close", "Back to Voyager 1", "Leave mission") would take the keyboard with it.
        AddHandler(Button.ClickEvent, (_, _) => Dispatcher.UIThread.Post(() => { if (FocusManager?.GetFocusedElement() is not Visual { IsEffectivelyVisible: true }) View.Focus(); }), RoutingStrategies.Bubble, handledEventsToo: true);
        Clock.Done += () => View.Focus();
        ExploreSide.Done += () => View.Focus();
        FactsSide.Done += () => View.Focus();
        Status.About.Click += (_, _) => AboutWindow.Open(this).Closed += (_, _) => View.Focus();
        ExploreButton.IsCheckedChanged += (_, _) => { if (ExploreButton.IsChecked != _open.Explore) Toggle(ExploreSide, FactsSide); };
        FactsButton.IsCheckedChanged += (_, _) => { if (FactsButton.IsChecked != _open.Facts) Toggle(FactsSide, ExploreSide); };
        foreach (var button in new[] { ExploreButton, FactsButton }) // after the mouse the picture has the keyboard again, and Space plays
            button.AddHandler(PointerReleasedEvent, (_, _) => Dispatcher.UIThread.Post(() => View.Focus()), RoutingStrategies.Bubble, handledEventsToo: true);
        Cube.Chosen += side => { Controller.LookFrom(side.Out); View.Focus(); };
        AutomationProperties.SetName(View, "Picture of the solar system");
        Fit(Width);
        View.BeforePicture += since => { Content3D.DotsPerPixel = RenderScaling; Controller.Frame(since); };
        View.AfterPicture += AfterPicture;
        View.Failed += why =>
        {
            Picture.Children.Clear();
            ShowControls(false);
            var says = new NoGraphicsView(why);
            says.TryAgain += ShowPicture;
            Picture.Children.Add(says);
        };
        ShowPicture();
        Opened += async (_, _) =>
        {
            View.Focus();
            try { await (load ?? Controller.LoadAsync)(); }
            catch (Exception x) { LoadError = "Could not load the catalogs:\n" + x.Message; if (!AsksNothing) MessageWindow.Tell(this, Title!, LoadError); }
            LoadingText.IsVisible = false;
        };
    }

    /// <summary>For a picture of the window: no panel and no buttons over it, and no message that waits for an answer.</summary>
    internal void ShowPlainly()
    {
        _plain = AsksNothing = true;
        ShowControls(false);
    }
    private bool _plain;

    /// <summary>No message opens beside the window: nobody is there to close it.</summary>
    internal bool AsksNothing { get; set; }

    // ------------------------------------------------------------------ the panels on both sides

    private bool? _narrow; // null before the window has a size
    private (bool Explore, bool Facts) _open = (true, true), _whenWide = (true, true);
    private bool _controls = true;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ClientSizeProperty && _narrow is not null) Fit(ClientSize.Width);
    }

    /// <summary>A window that is made narrow closes the panels, and one that is made wide again has those that it had.</summary>
    private void Fit(double width)
    {
        bool narrow = width < NarrowBelow;
        if (narrow == _narrow) return;
        if (narrow) (_whenWide, _open) = (_open, (false, false));
        else _open = _whenWide;
        _narrow = narrow;
        ShowPanels();
    }

    private void Toggle(Control panel, Control other)
    {
        bool open = !panel.IsVisible, both = open && _narrow != true && other.IsVisible || !open && other.IsVisible;
        _open = panel == ExploreSide ? (open, both) : (both, open);
        ShowPanels();
    }

    private void ShowPanels()
    {
        bool hadKeyboard = ExploreSide.IsKeyboardFocusWithin || FactsSide.IsKeyboardFocusWithin;
        (ExploreSide.IsVisible, FactsSide.IsVisible) = (_controls && _open.Explore, _controls && _open.Facts);
        (ExploreButton.IsChecked, FactsButton.IsChecked) = (_open.Explore, _open.Facts);
        if (hadKeyboard && !ExploreSide.IsKeyboardFocusWithin && !FactsSide.IsKeyboardFocusWithin) View?.Focus();
    }

    private void ShowControls(bool shown)
    {
        _controls = shown && !_plain;
        ExploreButton.IsVisible = FactsButton.IsVisible = Cube.IsVisible = _controls;
        PlaceMessage();
        ShowPanels();
    }

    // ------------------------------------------------------------------ a mission

    /// <summary>With less width than this, a message would be so high that it covers the craft.</summary>
    private const double MissionWidth = 560;

    /// <summary>In a picture lower than this a message takes the place of the buttons in the corners until it is closed.</summary>
    private const double LowPicture = 300;

    /// <summary>Where the picture is narrow, the list gives way to it when a mission starts.</summary>
    private void OnMission()
    {
        if (Vm.Missions.IsOn && ExploreSide.IsVisible && Middle.Bounds.Width < MissionWidth) Toggle(ExploreSide, FactsSide);
    }

    /// <summary>The message is between the buttons in the corners, or below them where there is no room for that.</summary>
    private void PlaceMessage()
    {
        double beside = 2 * (Math.Max(ExploreButton.Bounds.Width, FactsButton.Bounds.Width) + 2 * 8);
        Controller.MessageTop = !_controls || Middle.Bounds.Width >= Message.MaxWidth + beside || Middle.Bounds.Height < LowPicture ? 0 : ExploreButton.Bounds.Height + 6;
        Message.Margin = new(8, 8 + Controller.MessageTop, 8, 8);
    }

    /// <summary>A box has the keyboard. It keeps it when the clock stops by itself: the rest of the typing would be read as shortcuts.</summary>
    private bool IsTypedIn() => FocusManager?.GetFocusedElement() is Control focused
        && (focused is TextBox || focused.FindAncestorOfType<ComboBox>(includeSelf: true) is not null || focused.FindAncestorOfType<CalendarDatePicker>(includeSelf: true) is not null);

    /// <summary>The keyboard goes to the search, and its panel opens if need be.</summary>
    private void Find()
    {
        if (!_controls) return;
        if (!ExploreSide.IsVisible) Toggle(ExploreSide, FactsSide);
        UpdateLayout();
        ExploreSide.Find();
    }

    /// <summary>Why the catalogs could not be loaded, or null.</summary>
    internal string? LoadError { get; private set; }
    internal MainViewModel Vm { get; }
    internal SceneContent Content3D { get; }
    internal SceneController Controller { get; }
    internal Gestures Gestures { get; }
    internal SceneView View { get; }
    internal ClockBar Bar => Clock;
    internal StatusBar StatusBar => Status;
    internal ExplorePanel Explore => ExploreSide;
    internal FactsPanel Facts => FactsSide;
    internal ViewCube ViewCube => Cube;
    internal MissionBar MissionBar => Events;
    internal MissionMessage MissionMessage => Message;
    internal NoGraphicsView? NoGraphics => Picture.Children.OfType<NoGraphicsView>().FirstOrDefault();

    /// <summary>Before the window opens: it will fill the screen, and when made smaller fit on it.</summary>
    public void FillScreen()
    {
        if (Screens.Primary is { } screen)
        {
            var work = screen.WorkingArea.ToRect(screen.Scaling);
            var (left, top, width, height) = WindowFit.Fit(work.X, work.Y, work.Width, work.Height, Width, Height);
            WindowStartupLocation = WindowStartupLocation.Manual;
            (MinWidth, MinHeight) = (Math.Min(MinWidth, width), Math.Min(MinHeight, height));
            (Width, Height, Position) = (width, height, PixelPoint.FromPoint(new Point(left, top), screen.Scaling));
        }
        WindowState = WindowState.Maximized;
    }

    private void ShowPicture()
    {
        Picture.Children.Clear();
        Picture.Children.Add(View);
        Picture.Children.Add(_names);
        ShowControls(true);
    }

    private double _namesMs;
    private int _namesCount;

    private void AfterPicture()
    {
        long start = Stopwatch.GetTimestamp();
        Content3D.Covered = [.. _controls ? [Cube.Bounds, ExploreButton.Bounds, FactsButton.Bounds] : Array.Empty<Rect>(), .. Message.IsVisible ? [Message.Bounds] : Array.Empty<Rect>()];
        _names.Refresh();
        Controller.NoteNames(_names.WithoutNames);
        Cube.Follow(Content3D.Camera);
        _namesMs += Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        _namesCount++;
        if (View.PicturesASecond == _pictures) return; // it changes once a second
        _pictures = View.PicturesASecond;
        Vm.FrameRateText = $"{_pictures:F0} pictures a second   ·   scene {Controller.TakeWork():F1} ms, names {_namesMs / _namesCount:F1} ms";
        (_namesMs, _namesCount) = (0, 0);
    }
}
