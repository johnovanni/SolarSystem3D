using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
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
        Keys.Listen(this, Vm);
        Clock.Done += () => View.Focus();
        Options.Done += () => View.Focus();
        View.BeforePicture += since => { Content3D.DotsPerPixel = RenderScaling; Controller.Frame(since); };
        View.AfterPicture += AfterPicture;
        View.Failed += why =>
        {
            Picture.Children.Clear();
            Help.IsVisible = Options.IsVisible = false;
            var says = new NoGraphicsView(why);
            says.TryAgain += ShowPicture;
            Picture.Children.Add(says);
        };
        ShowPicture();
        Opened += async (_, _) =>
        {
            View.Focus();
            try { await (load ?? Controller.LoadAsync)(); }
            catch (Exception x) { LoadError = "Could not load the catalogs:\n" + x.Message; if (!_plain) MessageWindow.Tell(this, Title!, LoadError); }
            LoadingText.IsVisible = false;
        };
    }

    /// <summary>For a picture of the window: no help text and no panel, and no message that waits for an answer.</summary>
    internal void ShowPlainly() => (_plain, Help.IsVisible, Options.IsVisible) = (true, false, false);
    private bool _plain;

    /// <summary>Why the catalogs could not be loaded, or null.</summary>
    internal string? LoadError { get; private set; }
    internal MainViewModel Vm { get; }
    internal SceneContent Content3D { get; }
    internal SceneController Controller { get; }
    internal Gestures Gestures { get; }
    internal SceneView View { get; }
    internal ClockBar Bar => Clock;
    internal ViewPanel Panel => Options;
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
        Help.IsVisible = Options.IsVisible = !_plain;
    }

    private double _namesMs;
    private int _namesCount;

    private void AfterPicture()
    {
        long start = Stopwatch.GetTimestamp();
        _names.Refresh();
        Controller.NoteNames(_names.WithoutNames);
        Options.TellOfMap(Content3D.MapOfTheMiddle());
        _namesMs += Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        _namesCount++;
        if (View.PicturesASecond == _pictures) return; // it changes once a second
        _pictures = View.PicturesASecond;
        Vm.FrameRateText = $"{_pictures:F0} pictures a second   ·   scene {Controller.TakeWork():F1} ms, names {_namesMs / _namesCount:F1} ms";
        (_namesMs, _namesCount) = (0, 0);
    }
}
