using System.Collections.Concurrent;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using HelixToolkit.Wpf;
using SolarSystem3D.App.Controllers;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Data;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// The app's main window with everything in it, laid out at a size of your choice but never shown: its content sits in a hidden window of its own,
/// where a control can have WPF's keyboard focus while the program in use keeps the keyboard. Frames are made by hand.
/// </summary>
internal sealed class TestWindow : IDisposable
{
    private const int Popup = unchecked((int)0x80000000); // WS_POPUP, and not WS_VISIBLE
    private const int NoActivate = 0x08000000; // WS_EX_NOACTIVATE: WPF never asks Windows for the keyboard for it
    private static readonly BlockingCollection<Action> Work = [];
    private static HwndSource? _mark;
    private static readonly Lazy<Thread> UiThread = new(() =>
    {
        var thread = new Thread(() =>
        {
            Application.ResourceAssembly ??= typeof(App).Assembly;
            _ = WindowWatch.Instance; // from before the first window
            CreateAppThatNeverStarts();
            GiveFocusWithoutTheKeyboard();
            _mark = new HwndSource(new HwndSourceParameters("mark", 1, 1) { WindowStyle = Popup });
            foreach (var work in Work.GetConsumingEnumerable()) work();
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return thread;
    });

    /// <summary>
    /// The app object, for its styles only. Making one also queues its start, which would open the real window, show message boxes and download
    /// pictures of the Sun, as soon as a test lets WPF do its waiting work. So that is taken out of the queue.
    /// </summary>
    private static void CreateAppThatNeverStarts()
    {
        var hooks = Dispatcher.CurrentDispatcher.Hooks;
        var queued = new List<DispatcherOperation>();
        DispatcherHookEventHandler note = (_, e) => queued.Add(e.Operation);
        hooks.OperationPosted += note;
        var app = new App();
        hooks.OperationPosted -= note;
        if (queued.Count == 0 || !queued.All(o => o.Abort())) throw new InvalidOperationException("The app's start was not stopped.");
        app.InitializeComponent();
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown; // else closing a test's window would end the thread's work for all tests after it
    }

    /// <summary>
    /// Before WPF gives a control the focus, it asks Windows for the keyboard, and gets it even for a hidden window: the keys pressed at this computer
    /// then go to the test. So the test window is one that WPF does not ask for. Once the control and the one before it have agreed to the change,
    /// the change is made here instead, with WPF's own method. The usual events follow.
    /// </summary>
    private static void GiveFocusWithoutTheKeyboard()
    {
        var change = typeof(KeyboardDevice).GetMethod("ChangeFocus", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("This version of WPF changes the focus in another way.");
        void Give(KeyboardDevice keyboard, IInputElement element) => change.Invoke(keyboard, [element, Environment.TickCount]);
        InputManager.Current.PostProcessInput += (_, e) =>
        {
            if (e.StagingItem.Input is not KeyboardFocusChangedEventArgs { Handled: false } focus) return;
            var keyboard = focus.KeyboardDevice;
            if (focus.RoutedEvent == Keyboard.PreviewGotKeyboardFocusEvent)
            {
                if (keyboard.FocusedElement != focus.NewFocus) Give(keyboard, focus.NewFocus);
            }
            else if (focus.RoutedEvent == Keyboard.LostKeyboardFocusEvent && focus.NewFocus is null && focus.OldFocus is UIElement old)
            {
                // After a change in the window WPF asks Windows once more whether it still has the keyboard, and clears the focus. The control that had
                // it gets it back, unless it is gone or disabled.
                Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Send, () =>
                {
                    if (keyboard.FocusedElement is null && old is { IsVisible: true, IsEnabled: true, Focusable: true }) Give(keyboard, old);
                });
            }
        };
    }

    /// <summary>
    /// Runs a test on the one thread that has the app's styles. Everything that uses WPF runs there, one after another: WPF allows one app object in
    /// a process, and HelixToolkit keeps objects that belong to the first thread that used them. A test that shows a window, or takes the keyboard, fails.
    /// </summary>
    public static void Run(Action test)
    {
        _ = UiThread.Value;
        ExceptionDispatchInfo? failed = null;
        using var done = new ManualResetEventSlim();
        Work.Add(() =>
        {
            try
            {
                test();
                FinishWaitingWork();
                var shown = WindowWatch.Instance.Shown(_mark!.Handle);
                Assert.True(shown.Count == 0, "A test put a window on the screen or took the keyboard: " + string.Join(", ", shown));
            }
            catch (Exception ex)
            {
                failed = ExceptionDispatchInfo.Capture(ex);
                try { FinishWaitingWork(); } catch { /* the test's own failure is the one to report */ }
            }
            done.Set();
        });
        done.Wait();
        failed?.Throw();
    }

    /// <summary>
    /// Does all that WPF has put off, as an idle app does. No window is ever shown here, so work of low priority, calls for the next picture and news of changed sizes would
    /// wait until the process ends, and keep every window and scene that they are about.
    /// </summary>
    private static void FinishWaitingWork()
    {
        new UIElement().UpdateLayout(); // of the whole thread, not of this element
        Pump(DispatcherPriority.ApplicationIdle);
    }

    private readonly HwndSource _source;
    private TimeSpan _now;

    /// <param name="width">Of the whole window, with its frame. A maximized window has none at the sides.</param>
    public TestWindow(int width = 1536, int height = 816, bool maximized = true)
    {
        // What Windows takes for the frame and the title bar.
        (Width, Height) = maximized ? (width, height - 31) : (width - 16, height - 39);
        Window = new MainWindow(TestApp.BuiltIn);
        Vm = (MainViewModel)Window.DataContext;
        TestApp.MakeFramesByHand(Controller);
        Vm.Clock.Utc = new DateTime(2026, 12, 15, 18, 30, 0, DateTimeKind.Utc);

        Content = (FrameworkElement)Window.Content;
        Window.Content = null;
        Root = new AdornerDecorator
        {
            Child = new ContentControl
            {
                Content = Content, DataContext = Vm, Foreground = Window.Foreground, Background = Window.Background, FontFamily = Window.FontFamily,
                FontSize = Window.FontSize, Focusable = false, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch,
            },
        };
        Window.Shortcuts.Listen(Root); // as the window does
        Root.AddHandler(ToolTipService.ToolTipOpeningEvent, new ToolTipEventHandler((_, e) => e.Handled = true)); // a tooltip is a window on the screen
        _source = new HwndSource(new HwndSourceParameters("hidden test window", Width, Height) { WindowStyle = Popup, ExtendedWindowStyle = NoActivate }) { RootVisual = Root };
        ((UIElement)Window.FindName("LoadingText")).Visibility = Visibility.Collapsed;
        Layout();
    }

    public int Width { get; }
    public int Height { get; }
    public MainWindow Window { get; }
    public MainViewModel Vm { get; }
    public SceneController Controller => Window.Controller;
    public FrameworkElement Content { get; }
    public AdornerDecorator Root { get; }
    public HelixViewport3D Viewport => (HelixViewport3D)Window.FindName("Viewport");

    /// <summary>Loads the built-in catalogs, with few asteroids.</summary>
    public TestWindow Load()
    {
        TestApp.ViewModel(out var loaded);
        loaded.ReplaceSmallBodies(loaded.SmallBodies.Where((b, k) => k < 40 || SolarSystem3D.Core.Missions.MissionSmallBodies.Find(b.Id) is not null).ToList());
        Controller.Attach(loaded, new CatalogLoadReport(0, 0, 0, 0, false, false, false));
        StopAnimations();
        Seconds(0.1);
        return this;
    }

    /// <summary>Ends the camera moves that WPF animates, which stand still here, as no window draws them.</summary>
    public void StopAnimations()
    {
        foreach (var property in new[] { ProjectionCamera.PositionProperty, ProjectionCamera.LookDirectionProperty, ProjectionCamera.UpDirectionProperty })
            Viewport.Camera!.BeginAnimation(property, null);
    }

    public void Layout()
    {
        Pump(DispatcherPriority.DataBind);
        Root.Measure(new Size(Width, Height));
        Root.Arrange(new Rect(0, 0, Width, Height));
        Root.UpdateLayout();
    }

    /// <summary>Does what waits at this priority or above.</summary>
    public static void Pump(DispatcherPriority priority) => Dispatcher.CurrentDispatcher.Invoke(() => { }, priority);

    /// <summary>Moves the time of the frames on.</summary>
    public TimeSpan Now(double seconds) => _now += TimeSpan.FromSeconds(seconds);

    public void Seconds(double seconds)
    {
        for (int k = (int)Math.Round(seconds * 30); k > 0; k--) Controller.Frame(Now(1 / 30.0));
        Layout();
    }

    // ------------------------------------------------------------------ what is on screen

    public T Named<T>(string name) where T : class => (T)Window.FindName(name);

    /// <summary>The visible elements of a type inside another, in the order of the visual tree.</summary>
    public static IEnumerable<T> Visible<T>(DependencyObject inside) where T : UIElement
    {
        for (int k = 0; k < VisualTreeHelper.GetChildrenCount(inside); k++)
        {
            var child = VisualTreeHelper.GetChild(inside, k);
            if (child is UIElement { IsVisible: false }) continue;
            if (child is T found) yield return found;
            foreach (var deeper in Visible<T>(child)) yield return deeper;
        }
    }

    /// <summary>The elements of a type inside another, also in a tab that is not in front.</summary>
    public static IEnumerable<T> Logical<T>(DependencyObject inside) where T : DependencyObject
    {
        foreach (var child in LogicalTreeHelper.GetChildren(inside).OfType<DependencyObject>())
        {
            if (child is T found) yield return found;
            foreach (var deeper in Logical<T>(child)) yield return deeper;
        }
    }

    /// <summary>The text that shows inside an element, piece by piece.</summary>
    public static List<string> Texts(DependencyObject inside) => Visible<TextBlock>(inside).Select(t => t.Text).Where(t => t != "").ToList();

    public T Find<T>() where T : UIElement => Visible<T>(Root).Single();

    /// <summary>A visible button by the name that a screen reader gives.</summary>
    public Button Button(string name) => Visible<Button>(Root).Single(b => NameOf(b) == name);

    public static string NameOf(UIElement element) => UIElementAutomationPeer.CreatePeerForElement(element)?.GetName() ?? "";

    public Rect Bounds(UIElement element) => element.TransformToAncestor(Root).TransformBounds(new Rect(element.RenderSize));

    // ------------------------------------------------------------------ the keyboard

    /// <summary>Presses and releases a key, with the real events. What is held down on the real keyboard cannot be set, so Ctrl goes another way.</summary>
    public void Press(Key key)
    {
        LastInput(Keyboard.PrimaryDevice);
        foreach (var preview in new[] { Keyboard.PreviewKeyDownEvent, Keyboard.PreviewKeyUpEvent })
            InputManager.Current.ProcessInput(new KeyEventArgs(Keyboard.PrimaryDevice, _source, Environment.TickCount, key) { RoutedEvent = preview });
        Pump(DispatcherPriority.Input);
        Layout();
    }

    public void PressCtrl(Key key)
    {
        Window.Shortcuts.Press(key, ModifierKeys.Control, false);
        Pump(DispatcherPriority.Input);
        Layout();
    }

    /// <summary>WPF notes this for real keys and clicks, before it makes events of them.</summary>
    private static void LastInput(InputDevice device) =>
        typeof(InputManager).GetProperty(nameof(InputManager.MostRecentInputDevice))!.SetValue(InputManager.Current, device);

    /// <summary>What a click of the mouse does to a button.</summary>
    public void Click(ButtonBase button)
    {
        LastInput(Mouse.PrimaryDevice);
        button.Focus();
        typeof(ButtonBase).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(button, null);
        Pump(DispatcherPriority.Input);
        Layout();
    }

    /// <summary>How bright the 3D view is around a point, from 0 to 255: the mean of a square, with the point counted from the middle of the view, in pixels to the right and down.</summary>
    public double Brightness(int right, int down, int half)
    {
        Layout();
        var view = Viewport;
        var picture = new System.Windows.Media.Imaging.RenderTargetBitmap((int)view.ActualWidth, (int)view.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        picture.Render(view);
        int side = 2 * half + 1;
        var pixels = new byte[4 * side * side];
        // The view may stand somewhere inside its parent, which Render counts in.
        var offset = VisualTreeHelper.GetOffset(view);
        picture.CopyPixels(new Int32Rect((int)(view.ActualWidth / 2 + offset.X) + right - half, (int)(view.ActualHeight / 2 + offset.Y) + down - half, side, side), pixels, 4 * side, 0);
        double sum = 0;
        for (int k = 0; k < pixels.Length; k += 4) sum += (pixels[k] + pixels[k + 1] + pixels[k + 2]) / 3.0;
        return sum / (side * side);
    }

    public void SavePng(string path)
    {
        Layout();
        var bitmap = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
        var back = new DrawingVisual();
        using (var dc = back.RenderOpen()) dc.DrawRectangle(Window.Background, null, new Rect(0, 0, Width, Height));
        bitmap.Render(back);
        bitmap.Render(Root);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var file = File.Create(path);
        png.Save(file);
    }

    public void Dispose()
    {
        _source.Dispose();
        Window.Close(); // the app keeps every window that was made, shown or not, until it is closed
        FinishWaitingWork();
        Assert.Null(App.SunPictures); // nor downloads anything
    }
}
