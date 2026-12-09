using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SolarSystem3D.App.Controllers;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Diagnostics;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.App;

/// <summary>Main window: wires the view model to the 3D scene controller. Contains only view glue.</summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _vm = new();
    private readonly SceneController _controller;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;
        var snapshot = App.Snapshot;
        _controller = new SceneController(Viewport, new LabelOverlay(Overlay), _vm, drawGlobes: snapshot is not { NoGlobes: true },
            sunPictures: App.SunPictures);
        if (snapshot != null)
        {
            WindowState = WindowState.Maximized; // "full screen" for the visual checks and the benchmark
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

    private const double SnapshotHeightFraction = 0.7;
    private const double SnapshotFieldOfViewDeg = 5;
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

            _vm.Clock.IsRunning = false;
            _vm.Clock.Utc = o.Utc;
            _vm.Display.LabelFeatures = o.Names;
            var body = _controller.FindBody(o.Body) ?? throw new ArgumentException($"No body named \"{o.Body}\".");
            if (o.Select) _vm.SelectedBody = body;
            _controller.PlaceSnapshotCamera(body, o.View, SnapshotHeightFraction, SnapshotFieldOfViewDeg);
            _vm.RefreshInfo(); // the info rows were filled before the bodies moved to the new time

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
                    $"Benchmark: {o.Body}, {(o.NoGlobes ? "no globes" : "globes")}{(o.Names ? ", feature names" : "")}, " +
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

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.FocusedElement is TextBox or DatePicker or ComboBox) return;
        switch (e.Key)
        {
            case Key.Space:
                _vm.TogglePlayCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Home:
                _vm.ResetViewCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.F:
                _vm.CenterOnSelectedCommand.Execute(null);
                e.Handled = true;
                break;
        }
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
