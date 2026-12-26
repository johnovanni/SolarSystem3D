using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SolarSystem3D.App.Controllers;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Diagnostics;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.App;

/// <summary>Main window: wires the view model to the 3D scene controller. Contains only view glue.</summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly SceneController _controller;

    internal SceneController Controller => _controller;
    internal KeyboardShortcuts Shortcuts { get; }

    public MainWindow() : this(new CatalogStore(App.Snapshot?.CatalogFolder), App.Snapshot) { }

    /// <param name="snapshot">Set to draw one picture, out of sight, and exit.</param>
    internal MainWindow(CatalogStore store, SnapshotOptions? snapshot = null)
    {
        _vm = new MainViewModel(store);
        InitializeComponent();
        DataContext = _vm;
        _controller = new SceneController(Viewport, new LabelOverlay(Overlay), _vm, drawGlobes: snapshot is not { NoGlobes: true },
            sunPictures: App.SunPictures);
        Shortcuts = new KeyboardShortcuts(this, Viewport, _vm);
        if (snapshot != null)
        {
            StayOutOfSight(snapshot);
            Loaded += async (_, _) => await RunSnapshotAsync(snapshot);
            return;
        }
        SourceInitialized += (_, _) => OpenToFitScreen();
        Loaded += async (_, _) =>
        {
            try
            {
                await _controller.LoadAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not load the catalogs:\n" + ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            LoadingText.Visibility = Visibility.Collapsed;
        };
    }

    // ------------------------------------------------------------------ window placement

    /// <summary>
    /// Opens maximized on the monitor WPF picked, with an un-maximized size that fits inside that monitor's work area
    /// (the XAML size, 1500 x 920, is taller than a 1536 x 816 laptop work area at 125 % scaling).
    /// </summary>
    private void OpenToFitScreen()
    {
        if (WorkAreaOfWindowMonitor() is { } work)
        {
            var (left, top, width, height) = WindowFit.Fit(work.Left, work.Top, work.Width, work.Height, Width, Height);
            WindowStartupLocation = WindowStartupLocation.Manual;
            MinWidth = Math.Min(MinWidth, width);
            MinHeight = Math.Min(MinHeight, height);
            (Left, Top, Width, Height) = (left, top, width, height);
        }
        WindowState = WindowState.Maximized;
    }

    /// <summary>The work area (screen minus taskbar) of the monitor holding this window, in WPF units, or null.</summary>
    private Rect? WorkAreaOfWindowMonitor()
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        var info = new MonitorInfo { Size = System.Runtime.InteropServices.Marshal.SizeOf<MonitorInfo>() };
        if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info)) return null;
        var fromDevice = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
        var a = fromDevice.Transform(new Point(info.Work.Left, info.Work.Top));
        var b = fromDevice.Transform(new Point(info.Work.Right, info.Work.Bottom));
        return new Rect(a, b);
    }

    private const uint MonitorDefaultToNearest = 2;

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public NativeRect Monitor, Work; public uint Flags; }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    // ------------------------------------------------------------------ --snapshot diagnostic

    /// <summary>
    /// Puts the window where no screen is. It never takes the keyboard, and is not in the taskbar or in the list of Alt+Tab, so a snapshot does not
    /// disturb whoever is working on this computer. WPF draws it as ever.
    /// </summary>
    private void StayOutOfSight(SnapshotOptions o)
    {
        WindowStartupLocation = WindowStartupLocation.Manual;
        ShowActivated = false;
        ShowInTaskbar = false;
        WindowStyle = WindowStyle.ToolWindow;
        (Width, Height) = o.Size ?? (SystemParameters.MaximizedPrimaryScreenWidth, SystemParameters.MaximizedPrimaryScreenHeight);
        (Left, Top) = WindowFit.OffScreen(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        SourceInitialized += (_, _) =>
        {
            // WPF otherwise brings the window to the foreground as soon as a control in it gets the focus.
            var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            SetWindowLong(handle, ExtendedStyle, GetWindowLong(handle, ExtendedStyle) | NoActivate);
        };
    }

    private const int ExtendedStyle = -20, NoActivate = 0x08000000; // GWL_EXSTYLE, WS_EX_NOACTIVATE

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr window, int index);

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr window, int index, int value);

    private const double SnapshotHeightFraction = 0.7;
    private const double SnapshotFieldOfViewDeg = 5, WideFieldOfViewDeg = 45;
    private static readonly TimeSpan SnapshotMapTimeout = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Loads, sets the clock and pauses, frames the body, waits for its map, renders two frames, saves the PNG and
    /// exits (code 0). Any error goes to the report file and exits with code 1; no message box is ever shown.
    /// </summary>
    private async Task RunSnapshotAsync(SnapshotOptions o)
    {
        try
        {
            if (File.Exists(o.ReportPath)) File.Delete(o.ReportPath); // no stale result from an earlier run
            await _controller.LoadAsync();
            LoadingText.Visibility = Visibility.Collapsed;

            if (o.Size is { } size && (Math.Abs(ActualWidth - size.Width) > 1 || Math.Abs(ActualHeight - size.Height) > 1))
                throw new InvalidOperationException($"Windows made the window {ActualWidth:0}x{ActualHeight:0} instead of {size.Width}x{size.Height}.");

            _vm.Clock.IsRunning = false;
            _vm.Display.LabelFeatures = o.Names;
            if (o.BodySize is { } bodySize) _vm.Display.BodyScale = bodySize;
            var body = _controller.FindBody(o.Body) ?? throw new ArgumentException($"No body named \"{o.Body}\".");
            if (o.MissionId is { } id) await ShowMissionAsync(MissionCatalog.All.Single(m => m.Id == id), o.Utc, o.WholePath, o.CraftId);
            else _vm.Clock.Utc = o.Utc;
            if (o.Select) _vm.SelectedBody = body;
            if (o.MissionId is null) _controller.PlaceSnapshotCamera(body, o.View, SnapshotHeightFraction, o.FieldOfView ?? (o.DistanceKm is null ? SnapshotFieldOfViewDeg : WideFieldOfViewDeg), o.DistanceKm);

            // A finished map can make a larger one due (preview first, then full width), so repeat until nothing starts.
            // The Sun's picture is asked for once the clock has been still for a second, then downloaded and built.
            var deadline = DateTime.UtcNow + SnapshotMapTimeout;
            while (true)
            {
                _controller.RefreshNow();
                var idle = Task.WhenAll(_controller.WhenGlobesIdle(), _controller.WhenSunIdle());
                if (idle.IsCompleted) break;
                var left = deadline - DateTime.UtcNow;
                if (left <= TimeSpan.Zero || await Task.WhenAny(idle, Task.Delay(left)) != idle)
                    throw new TimeoutException($"The globe maps and the Sun picture did not load within {SnapshotMapTimeout.TotalSeconds:0} s.");
            }
            await NextFrameAsync();
            await NextFrameAsync();
            UpdateLayout();
            if (!GlobeCore.Wpf.Diagnostics.SnapshotRenderer.SavePng(this, o.OutputPath))
                throw new InvalidOperationException("The window had nothing to render.");

            if (o.Bench)
            {
                const int steps = 200;
                const double stepDays = 0.01;
                double[] ms = _controller.Benchmark(steps, stepDays);
                double[] sorted = ms.Order().ToArray();
                int slowest = Array.IndexOf(ms, sorted[^1]);
                File.WriteAllText(o.ReportPath, string.Create(CultureInfo.InvariantCulture,
                    $"Benchmark: {o.MissionId ?? o.Body}{(o.MissionId is null ? "" : o.WholePath ? ", whole path" : ", ride along")}, {(o.NoGlobes ? "no globes" : "globes")}{(o.Names ? ", feature names" : "")}, " +
                    $"view {Viewport.ActualWidth:0}x{Viewport.ActualHeight:0} px, {steps} steps of {stepDays} day from {o.Utc:yyyy-MM-ddTHH:mm:ssZ}\n" +
                    $"UpdateWorld + UpdateView: mean {ms.Average():F3} ms, max {sorted[^1]:F3} ms (step {slowest + 1}), " +
                    $"median {sorted[steps / 2]:F3} ms, 95th percentile {sorted[(int)(steps * 0.95)]:F3} ms\n" +
                    $"Steps over 16 ms: {ms.Count(t => t > 16)}\n"));
            }
            Application.Current.Shutdown(0);
        }
        catch (Exception ex)
        {
            App.FailSnapshot(o.ReportPath, ex.ToString());
        }
    }

    /// <summary>
    /// Turns a mission on as its button does, stops the clock at a date, follows a craft of it as its button does (or the main one), and waits until the
    /// mission's camera stands still.
    /// </summary>
    private async Task ShowMissionAsync(Mission mission, DateTime utc, bool wholePath, string? craftId)
    {
        Tabs.SelectedIndex = 1;
        _vm.Missions.StartCommand.Execute(mission);
        _vm.Clock.IsRunning = false;
        _vm.Clock.Utc = utc;
        if (craftId is not null && mission.CraftFor(craftId) is var craft && _vm.Missions.Session.Following != craft)
        {
            if (!_vm.Missions.FollowCraftCommand.CanExecute(craft))
                throw new InvalidOperationException($"{craft.Name} cannot be followed on {utc:yyyy-MM-ddTHH:mm:ssZ}: {_vm.Missions.CraftNote}");
            _vm.Missions.FollowCraftCommand.Execute(craft);
        }
        (wholePath ? _vm.Missions.WholePathCommand : _vm.Missions.RideAlongCommand).Execute(null);
        await _controller.Missions.OrbitsFound; // the picture is to have the whole line

        if (Viewport.Camera is not { } camera) return;
        var deadline = DateTime.UtcNow + SnapshotMapTimeout;
        for (int still = 0; still < 10;)
        {
            var before = (camera.Position, camera.LookDirection, camera.UpDirection);
            await NextFrameAsync();
            // On some dates the last digits of the view go on changing from frame to frame: less than a billionth of its size counts as standing still.
            double size = 1e-9 * camera.LookDirection.Length;
            bool moved = (camera.Position - before.Position).Length > size || (camera.LookDirection - before.LookDirection).Length > size || (camera.UpDirection - before.UpDirection).Length > 1e-9;
            still = _controller.Missions.IsFlying || moved ? 0 : still + 1;
            if (DateTime.UtcNow > deadline) throw new TimeoutException("The camera did not come to rest.");
        }
    }

    /// <summary>Completes after WPF has rendered the next frame.</summary>
    private static Task NextFrameAsync()
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        EventHandler? handler = null;
        handler = (_, _) =>
        {
            CompositionTarget.Rendering -= handler;
            done.SetResult();
        };
        CompositionTarget.Rendering += handler;
        return done.Task;
    }

    private void OnTimeBoxKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            TimeBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            Viewport.Focus();
        }
    }

    /// <summary>Pause the clock while the user edits the date or time so the text does not change under them.</summary>
    private void OnEditTimeFocus(object sender, KeyboardFocusChangedEventArgs e) => _vm.Clock.IsRunning = false;

    private void OnSearchDoubleClick(object sender, MouseButtonEventArgs e) => _vm.CenterOnSelectedCommand.Execute(null);
}
