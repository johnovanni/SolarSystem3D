using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.App.ViewModels;

/// <summary>What the 3D view is centered on during a mission.</summary>
public enum MissionView
{
    /// <summary>Another body that the user chose, or there is no mission.</summary>
    Elsewhere,
    RideAlong,
    WholePath,
}

/// <summary>What the missions ask of the 3D scene. The clock, the mission and its craft are set before each call.</summary>
public interface IMissionScene
{
    /// <summary>The view as it is now, or as it will be when a move still running ends. For <see cref="Leave"/>.</summary>
    object CaptureView();

    /// <summary>Shows the craft if it is new, centers on it and flies to it.</summary>
    /// <param name="waitForCamera">The clock stands still until the camera has arrived.</param>
    void RideAlong(bool waitForCamera);

    void WholePath();

    /// <summary>The clock has reached or passed an event by itself or by hand.</summary>
    void EventReached();

    /// <summary>Takes the craft away and goes back to a view from <see cref="CaptureView"/>.</summary>
    void Leave(object? view);
}

/// <summary>
/// The mission that is on: starting, leaving, its events and messages, its automatic speed, and which view is on. The rules are in Core
/// (<see cref="MissionSession"/>, <see cref="MissionPace"/>, <see cref="MissionMessages"/>). Moving the camera is up to the scene.
/// </summary>
public sealed partial class MissionsViewModel : ObservableObject
{
    private static readonly IReadOnlyList<TimeRate> WithAuto = [TimeRate.Auto, .. TimeRate.All];

    private readonly MainViewModel _main;
    private DateTime _lastUtc;
    private bool _wasAuto;

    internal MissionsViewModel(MainViewModel main)
    {
        _main = main;
        Clock.PropertyChanged += OnClockChanged;
    }

    private SimulationClock Clock => _main.Clock;
    internal MissionSession Session { get; } = new();
    internal IMissionScene? Scene { get; set; }

    // ------------------------------------------------------------------ the mission

    public Mission? Current => Session.Current;
    public bool IsOn => Current is not null;

    /// <summary>The events of the mission, in order. Empty with no mission.</summary>
    public IReadOnlyList<MissionEvent> Events => Current?.Events ?? [];

    /// <summary>The spacecraft, or null with no mission. It is hidden unless <see cref="State"/> is Flying.</summary>
    [ObservableProperty] private Spacecraft? _craft;

    [ObservableProperty] private MissionState _state;

    /// <summary>The place in <see cref="Events"/> of the latest event reached, or -1 before the first and with no mission.</summary>
    [ObservableProperty] private int _eventIndex = -1;

    /// <summary>The message to show, or null for none. It stays until the next event or until it is closed.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CloseMessageCommand))]
    private MissionMessage? _message;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRideAlong), nameof(IsWholePath))]
    private MissionView _view;

    public bool IsRideAlong => View == MissionView.RideAlong;
    public bool IsWholePath => View == MissionView.WholePath;

    /// <summary>
    /// Goes to the launch, rides along and runs the clock at the automatic speed. Starting another mission while one is on keeps what
    /// <see cref="Leave"/> goes back to.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanStart))]
    private void Start(Mission? mission)
    {
        if (mission is null || _main.System is not { } system) return;
        var craft = Spacecraft.For(mission, system);
        Session.Start(mission, () => new BeforeMission(Clock.Utc, Clock.IsRunning, Clock.IsReversed, Clock.Rate.Name, _main.SelectedBody?.Id,
            new BeforeView(_main.SelectedBody, Scene?.CaptureView())));
        Craft = craft;
        Clock.PauseAt = MissionPace.PathEnd;
        OnMissionChanged();

        GoTo(mission.Events[0]);
        IsAuto = true;
        Clock.IsReversed = false;
        Clock.IsRunning = true;
    }

    private bool CanStart(Mission? mission) => _main.IsLoaded;

    /// <summary>What <see cref="BeforeMission.View"/> holds. The body itself tells whether a reload of the catalogs has replaced it.</summary>
    private sealed record BeforeView(CelestialBody? Selected, object? Scene);

    /// <summary>Ends the mission and restores the date, play state, direction, speed, selection and view from before the first one.</summary>
    [RelayCommand(CanExecute = nameof(IsOn))]
    private void Leave()
    {
        if (Session.Leave() is not { } before) return;
        var view = before.View as BeforeView;

        Clock.PauseAt = null;
        Clock.AutoSecondsPerSecond = null;
        Clock.Rate = TimeRate.All.FirstOrDefault(r => r.Name == before.RateName) ?? Clock.Rate;
        Clock.Utc = before.Utc;
        Clock.IsReversed = before.IsReversed;
        Clock.IsRunning = before.IsRunning;

        (View, Message, State, EventIndex) = (MissionView.Elsewhere, null, MissionState.None, -1);
        // A body that is no longer there is not selected, as when the catalogs are reloaded outside a mission.
        _main.SelectedBody = view?.Selected is { } body && _main.System!.Contains(body) ? body : null;
        Scene?.Leave(view?.Scene);
        Craft = null;
        OnMissionChanged();
        _main.RefreshInfo(); // now that the bodies are where they were
    }

    private void OnMissionChanged()
    {
        OnPropertyChanged(nameof(Current));
        OnPropertyChanged(nameof(IsOn));
        OnPropertyChanged(nameof(Events));
        OnPropertyChanged(nameof(SpeedChoices));
        OnPropertyChanged(nameof(SpeedChoice));
        LeaveCommand.NotifyCanExecuteChanged();
        RideAlongCommand.NotifyCanExecuteChanged();
        WholePathCommand.NotifyCanExecuteChanged();
        NotifyEventCommands();
    }

    // ------------------------------------------------------------------ the view

    /// <summary>Centers on the craft, with the planet or moon it is passing behind it. While it is hidden before its path starts, on Earth.</summary>
    [RelayCommand(CanExecute = nameof(IsOn))]
    private void RideAlong() => Ride(waitForCamera: false);

    private void Ride(bool waitForCamera)
    {
        if (!IsOn) return;
        View = MissionView.RideAlong;
        Scene?.RideAlong(waitForCamera);
        _main.SelectedBody = Craft;
        _main.RefreshInfo(); // also when it was selected already: it has moved
    }

    /// <summary>Centers on the Sun and shows all of the path flown so far.</summary>
    [RelayCommand(CanExecute = nameof(IsOn))]
    private void WholePath()
    {
        if (!IsOn) return;
        View = MissionView.WholePath;
        Scene?.WholePath();
    }

    // ------------------------------------------------------------------ events and messages

    /// <summary>Sets the clock to an event of this mission, shows its message and rides along. The clock keeps running, or stays paused.</summary>
    [RelayCommand]
    private void GoToEvent(MissionEvent? e)
    {
        if (e is not null && Events.Contains(e)) GoTo(e);
    }

    [RelayCommand(CanExecute = nameof(HasNextEvent))]
    private void NextEvent() => GoToEvent(Session.Next(Clock.Utc));

    [RelayCommand(CanExecute = nameof(HasPreviousEvent))]
    private void PreviousEvent() => GoToEvent(Session.Previous(Clock.Utc));

    private bool HasNextEvent() => Session.Next(Clock.Utc) is not null;
    private bool HasPreviousEvent() => Session.Previous(Clock.Utc) is not null;
    private (bool, bool) _hadEvents;

    [RelayCommand(CanExecute = nameof(HasMessage))]
    private void CloseMessage() => Message = null;

    private bool HasMessage() => Message is not null;

    private void GoTo(MissionEvent e)
    {
        _lastUtc = e.Utc; // a jump passes nothing on the way
        Clock.Utc = e.Utc;
        FollowClock();
        Message = MissionMessages.For(e);
        Ride(waitForCamera: true);
    }

    private void OnClockChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SimulationClock.Utc)) OnTimeChanged();
        else if (e.PropertyName == nameof(SimulationClock.AutoSecondsPerSecond) && IsAuto != _wasAuto)
        {
            _wasAuto = IsAuto;
            if (!IsAuto) SlowedFor = null;
            OnPropertyChanged(nameof(IsAuto));
            OnPropertyChanged(nameof(SpeedChoice));
        }
        else if (e.PropertyName == nameof(SimulationClock.Rate)) OnPropertyChanged(nameof(SpeedChoice));
    }

    /// <summary>The clock has moved, by running or by hand.</summary>
    private void OnTimeChanged()
    {
        if (Current is null) return;
        var (from, was) = (_lastUtc, State);
        _lastUtc = Clock.Utc;
        FollowClock();

        var reached = MissionMessages.Reached(Current, from, _lastUtc);
        if (State != MissionState.Flying)
        {
            if (State != was) Message = MissionMessages.Hidden(Current, State);
        }
        else if (reached is not null) Message = MissionMessages.For(reached);
        else if (was != MissionState.Flying) Message = null; // it said why the craft was hidden
        if (reached is not null) Scene?.EventReached();
    }

    private void FollowClock()
    {
        State = Session.StateAt(Clock.Utc);
        EventIndex = Session.EventIndexAt(Clock.Utc);
        if (IsAuto) SetPace();
        if (_hadEvents != (HasPreviousEvent(), HasNextEvent())) NotifyEventCommands();
    }

    private void NotifyEventCommands()
    {
        _hadEvents = (HasPreviousEvent(), HasNextEvent());
        NextEventCommand.NotifyCanExecuteChanged();
        PreviousEventCommand.NotifyCanExecuteChanged();
    }

    // ------------------------------------------------------------------ the automatic speed

    /// <summary>Whether the automatic speed is on. Only during a mission.</summary>
    public bool IsAuto
    {
        get => Clock.AutoSecondsPerSecond is not null;
        set
        {
            if (value && Current is not null) SetPace();
            else Clock.AutoSecondsPerSecond = null;
        }
    }

    /// <summary>The event that the automatic speed is slowed for, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AutoText))]
    private MissionEvent? _slowedFor;

    /// <summary>What the automatic speed is doing: "Auto", or "Auto, slowed for Saturn".</summary>
    public string AutoText => SlowedFor is { SlowedFor: { } what } ? $"{TimeRate.Auto.Name}, slowed for {what}" : TimeRate.Auto.Name;

    /// <summary>The choices for the speed box: during a mission, <see cref="TimeRate.Auto"/> comes first.</summary>
    public IReadOnlyList<TimeRate> SpeedChoices => IsOn ? WithAuto : TimeRate.All;

    /// <summary>The speed chosen. Setting null does nothing: a list gives that while its choices change.</summary>
    public TimeRate? SpeedChoice
    {
        get => IsAuto ? TimeRate.Auto : Clock.Rate;
        set
        {
            if (value is null) return;
            if (value == TimeRate.Auto) IsAuto = true;
            else
            {
                IsAuto = false;
                Clock.Rate = value;
            }
        }
    }

    private void SetPace()
    {
        var (rate, slowedFor) = MissionPace.At(Current!, Clock.Utc);
        Clock.AutoSecondsPerSecond = rate;
        SlowedFor = slowedFor;
    }
}
