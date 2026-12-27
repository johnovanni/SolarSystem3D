using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.App.ViewModels;

namespace SolarSystem3D.Desktop.Steps;

/// <summary>
/// Writes what happens in a window into a <see cref="StepFile"/>: what is selected and centered on, switches, the clock, the mouse in short, the graphics card, screens, errors, and now and then
/// the memory. Not what is typed. If the app ever closes by itself again, its last lines say what it did.
/// </summary>
internal sealed class StepLog
{
    /// <summary>What comes many times a second, as a drag does, is written once in this time, and its last value in the end.</summary>
    private static readonly TimeSpan Between = TimeSpan.FromSeconds(1), State = TimeSpan.FromSeconds(30);

    private readonly StepFile _file;
    private readonly MainWindow _window;
    private readonly Dictionary<string, (long Written, int Times, string? Waiting)> _often = [];
    private readonly DispatcherTimer _timer;
    private long _stateAt = Stopwatch.GetTimestamp();
    private string _size = "", _screen = "";

    public StepLog(StepFile file, MainWindow window)
    {
        (_file, _window) = (file, window);
        var vm = window.Vm;
        Write($"Solar System 3D {Assembly.GetExecutingAssembly().GetName().Version?.ToString(3)}, {RuntimeInformation.OSDescription} {RuntimeInformation.OSArchitecture}, {RuntimeInformation.FrameworkDescription}, " +
              $"{Environment.ProcessorCount} threads, {GC.GetGCMemoryInfo().TotalAvailableMemoryBytes >> 20:N0} MB of memory, process {Environment.ProcessId}");
        vm.PropertyChanged += OnViewModel;
        vm.Display.PropertyChanged += (_, e) => Often("switch " + e.PropertyName, $"{e.PropertyName} = {Value(vm.Display, e.PropertyName)}");
        vm.Clock.PropertyChanged += OnClock;
        vm.Missions.PropertyChanged += OnMission;
        window.Controller.Did += (what, much) => { if (much) Often(what, what); else Write(what); };
        window.View.AfterPicture += OnPicture;
        window.View.Stage.WasLost += why => Write("graphics card lost" + (why is null ? "" : ": " + why));
        window.View.Failed += why => Write("no more pictures: " + why);
        window.Opened += (_, _) => Write("window open: " + Screens());
        window.PropertyChanged += (_, e) => { if (e.Property == Window.WindowStateProperty) Write($"window {window.WindowState}"); };
        window.PositionChanged += (_, _) => OnScreen();
        window.ScalingChanged += (_, _) => Write($"scale {window.RenderScaling}");
        window.Activated += (_, _) => Write("window in front");
        window.Deactivated += (_, _) => Write("window not in front");
        window.Closed += (_, _) => { _timer!.Stop(); WriteWaiting(all: true); Write("window closed"); };
        _timer = new(Between, DispatcherPriority.Background, (_, _) => OnTimer());
        _timer.Start();
    }

    public void Write(string text) => _file.Write(text);

    /// <summary>For what comes many times a second.</summary>
    internal void Often(string what, string text)
    {
        var (written, times, _) = _often.GetValueOrDefault(what);
        if (written != 0 && Stopwatch.GetElapsedTime(written) < Between) { _often[what] = (written, times + 1, text); return; }
        Write(times > 0 ? $"{text} ({times + 1} times)" : text);
        _often[what] = (Stopwatch.GetTimestamp(), 0, null);
    }

    private void WriteWaiting(bool all)
    {
        foreach (var (what, (written, times, waiting)) in _often.ToArray())
            if (waiting is not null && (all || Stopwatch.GetElapsedTime(written) >= Between))
            {
                Write(times > 1 ? $"{waiting} ({times} times)" : waiting);
                _often[what] = (Stopwatch.GetTimestamp(), 0, null);
            }
    }

    private void OnTimer()
    {
        WriteWaiting(all: false);
        if (Stopwatch.GetElapsedTime(_stateAt) < State) return;
        _stateAt = Stopwatch.GetTimestamp();
        _ = WriteState();
    }

    /// <summary>How things stand.</summary>
    internal Task WriteState()
    {
        double a = _pictures / Math.Max(0.001, Stopwatch.GetElapsedTime(_picturesFrom).TotalSeconds); // counted here: the view's own number stays when it draws no more
        (_pictures, _picturesFrom) = (0, Stopwatch.GetTimestamp());
        string state = string.Create(CultureInfo.InvariantCulture,
            $"state: {_window.Vm.Clock.Utc:yyyy-MM-dd HH:mm} UTC, centered on {_window.Vm.FocusName}, {_window.Content3D.Camera.DistanceKm:#,0} km away, {a:0.#} pictures a second");
        return Task.Run(() => Write(state + Memory())); // to ask the system takes some milliseconds
    }

    private static string Memory()
    {
        try
        {
            using var process = Process.GetCurrentProcess();
            long own = process.PrivateMemorySize64 >> 20; // a Mac does not say
            return string.Create(CultureInfo.InvariantCulture,
                $", memory {process.WorkingSet64 >> 20} MB ({(own > 0 ? $"{own} own, " : "")}{GC.GetTotalMemory(false) >> 20} of .NET), {process.Threads.Count} threads");
        }
        catch (Exception x) when (x is InvalidOperationException or NotSupportedException or Win32Exception) { return ""; }
    }

    private void OnViewModel(object? sender, PropertyChangedEventArgs e)
    {
        var vm = _window.Vm;
        switch (e.PropertyName)
        {
            case nameof(vm.SelectedBody): Write(vm.SelectedBody is { } body ? $"selected {body.Name} ({body.Kind}, {body.Id})" : "nothing selected"); break;
            case nameof(vm.FocusName): Write($"centered on {vm.FocusName}"); break;
            case nameof(vm.CatalogStatus): Often("catalogs", "catalogs: " + vm.CatalogStatus); break;
            case nameof(vm.UseLocalTime): Write($"local time = {vm.UseLocalTime}"); break;
        }
    }

    private void OnMission(object? sender, PropertyChangedEventArgs e)
    {
        var missions = _window.Vm.Missions;
        switch (e.PropertyName)
        {
            case nameof(missions.Current): Write(missions.Current is { } mission ? $"mission {mission.Name} started" : "mission left"); break;
            case nameof(missions.View) when missions.IsOn: Write($"mission view {missions.View}, {missions.Session.Following?.Name}"); break;
            case nameof(missions.EventIndex) when missions.IsOn && missions.EventIndex >= 0: Write($"mission event {missions.Events[missions.EventIndex].Name}"); break;
        }
    }

    private void OnClock(object? sender, PropertyChangedEventArgs e)
    {
        var clock = _window.Vm.Clock;
        if (e.PropertyName == nameof(clock.Utc))
        {
            if (!clock.IsMovingOn) Often("date", $"date set to {clock.Utc:yyyy-MM-dd HH:mm:ss} UTC");
        }
        else if (e.PropertyName is nameof(clock.IsRunning) or nameof(clock.Rate) or nameof(clock.IsReversed))
            Often("clock " + e.PropertyName, $"clock {(clock.IsRunning ? "runs" : "stands")}{(clock.IsReversed ? " backward" : "")}, {clock.Rate.Name}");
    }

    private void OnPicture()
    {
        _pictures++;
        var view = _window.View;
        if (_window.Content3D.Layers.Cards is var cards && cards != _cards) Write($"graphics card opened ({_cards = cards}): {view.CardName}, pictures {(view.CopiesPictures ? "copied" : "direct")}");
        string size = string.Create(CultureInfo.InvariantCulture, $"{view.Bounds.Width:0} x {view.Bounds.Height:0} at {_window.RenderScaling:0.##}");
        if (size != _size) Often("size", "picture " + (_size = size));
    }
    private int _cards, _pictures;
    private long _picturesFrom = Stopwatch.GetTimestamp();

    private void OnScreen()
    {
        if (_window.Screens.ScreenFromWindow(_window) is not { } screen) return;
        string now = $"{screen.Bounds.Width} x {screen.Bounds.Height} at {screen.Scaling:0.##}";
        if (now != _screen) Write("on the screen of " + (_screen = now));
    }

    private string Screens() => string.Join("; ", _window.Screens.All.Select(s => $"{s.Bounds.Width} x {s.Bounds.Height} at {s.Scaling:0.##}{(s.IsPrimary ? " (first)" : "")}"));

    private static object? Value(object of, string? name) => name is null ? null : of.GetType().GetProperty(name)?.GetValue(of) is { } v ? Convert.ToString(v, CultureInfo.InvariantCulture) : null;
}
