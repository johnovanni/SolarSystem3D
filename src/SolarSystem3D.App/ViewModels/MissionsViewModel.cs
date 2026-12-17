using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SolarSystem3D.App.Rendering;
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

    /// <summary>Centers on a moon or planet and flies close to it, looking at it from the craft's side, or if that is mostly dark, from farther round toward the Sun.</summary>
    /// <returns>Whether it is seen from farther round.</returns>
    bool CloseUp(CelestialBody body);

    /// <summary>The clock has reached or passed an event by running.</summary>
    void EventReached();

    /// <summary>The clock was set to another date: Now, a step button, or a typed date or time. Riding along, the view is aimed again.</summary>
    void DateSet();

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
    private bool _wasAuto, _goingToEvent;
    private MissionEvent? _messageEvent; // what the message is about, unless it says why the craft is hidden
    private MissionEvent? _closedEvent; // the event whose message the user closed, until another message of an event shows
    /// <summary>The clock stopped by itself a Mars day after a landing. The window gives the view the keyboard, so that the space bar plays.</summary>
    internal event EventHandler? ClockStoppedForLanding;

    private bool _stopShown; // the message that the clock has stopped is up
    private DateTime? _stopAt; // where the clock stops by itself, if it is Clock.PauseAt for that reason and not for the end of the mission

    internal MissionsViewModel(MainViewModel main)
    {
        _main = main;
        Clock.PropertyChanged += OnClockChanged;
        main.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(MainViewModel.SelectedBody)) OnPropertyChanged(nameof(CanGoBack)); };
        main.Display.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DisplayOptions.BodyScale)) SizeChanged();
            if (e.PropertyName == nameof(DisplayOptions.ShowMoons)) OnPropertyChanged(nameof(HasCloseUp));
        };
    }

    private SimulationClock Clock => _main.Clock;
    internal MissionSession Session { get; } = new();
    internal IMissionScene? Scene { get; set; }

    // ------------------------------------------------------------------ the list

    private readonly IReadOnlyList<MissionItem> _items = MissionCatalog.All.Select(m => new MissionItem(m)).ToArray();

    /// <summary>What to look for in the names of the missions and their events. Empty shows them all.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Groups), nameof(NothingFound))]
    private string _findText = "";

    /// <summary>The headings in the order they are listed: the nearest destination first. A group that is not named here comes last.</summary>
    private static readonly string[] GroupOrder = ["Mars", "Outer planets"];

    /// <summary>The missions found, under their headings. Inside a heading they are in the catalog's order, which is the order of launch.</summary>
    public IReadOnlyList<MissionGroup> Groups => MissionCatalog.Search(FindText).GroupBy(m => m.Group)
        .OrderBy(g => Array.IndexOf(GroupOrder, g.Key) is var k && k >= 0 ? k : GroupOrder.Length)
        .Select(g => new MissionGroup(g.Key, g.Select(m => _items.Single(i => i.Mission == m)).ToArray())).ToArray();

    /// <summary>Says that nothing was found, or is empty.</summary>
    public string NothingFound => Groups.Count > 0 ? "" : $"No mission found for \"{FindText.Trim()}\".";

    // ------------------------------------------------------------------ the mission

    public Mission? Current => Session.Current;
    public bool IsOn => Current is not null;

    /// <summary>The events of the mission, in order. Empty with no mission.</summary>
    public IReadOnlyList<MissionEvent> Events => Current?.Events ?? [];

    /// <summary>The same events as the timeline shows them.</summary>
    public IReadOnlyList<MissionEventItem> Timeline { get; private set; } = [];

    /// <summary>The spacecraft followed, or null with no mission. It is hidden unless <see cref="State"/> is Flying or Landed.</summary>
    [ObservableProperty] private Spacecraft? _craft;

    /// <summary>Every craft of the mission, in its order (the main one first), made once when it starts. Empty with no mission.</summary>
    private IReadOnlyList<Spacecraft> _allCraft = [];

    /// <summary>The mission's craft that are shown but not followed, such as Huygens while the view rides with Cassini. Empty for a mission with one craft.</summary>
    internal IReadOnlyList<Spacecraft> OtherCraft => _allCraft.Where(c => c != Craft).ToArray();

    /// <summary>The mission's main craft, such as Cassini, whether followed or not; null with no mission.</summary>
    internal Spacecraft? MainCraft => _allCraft.Count > 0 ? _allCraft[0] : null;

    [ObservableProperty] private MissionState _state;

    partial void OnStateChanged(MissionState value) => SizeChanged();

    /// <summary>The place in <see cref="Events"/> of the latest event reached, or -1 before the first and with no mission.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LastEventText), nameof(NextEventText))]
    private int _eventIndex = -1;

    partial void OnEventIndexChanged(int value) => MarkTimeline();

    private void MarkTimeline()
    {
        for (int k = 0; k < Timeline.Count; k++) (Timeline[k].IsReached, Timeline[k].IsCurrent) = (k <= EventIndex, k == EventIndex);
    }

    /// <summary>For a view too narrow to name every event: "Latest event: Saturn, 1980".</summary>
    public string LastEventText => "Latest event: " + (EventIndex >= 0 && EventIndex < Timeline.Count ? Named(Timeline[EventIndex]) : "none yet");
    public string NextEventText => "Next event: " + (EventIndex + 1 < Timeline.Count ? Named(Timeline[EventIndex + 1]) : "none");

    private static string Named(MissionEventItem e) => $"{e.Name}, {e.Year}";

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
    /// <see cref="Leave"/> goes back to. Choosing the one that is on already only rides along.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanStart))]
    private void Start(Mission? mission)
    {
        if (mission is null || _main.System is not { } system) return;
        if (mission == Current)
        {
            Ride(waitForCamera: false);
            return;
        }
        var all = mission.Craft.Select(c => Spacecraft.For(c, system)).ToArray(); // the main one first, followed at the start
        Session.Start(mission, () => new BeforeMission(Clock.Utc, Clock.IsRunning, Clock.IsReversed, Clock.Rate.Name, _main.SelectedBody?.Id,
            new BeforeView(_main.SelectedBody, Scene?.CaptureView())));
        _allCraft = all;
        Craft = all[0];
        Clock.PauseAt = mission.EndUtc;
        OnMissionChanged();

        GoTo(mission.Events[0]);
        IsAuto = true;
        Clock.IsReversed = false;
        SetPause();
        Clock.IsRunning = true;
    }

    private bool CanStart(Mission? mission) => _main.IsLoaded;

    /// <summary>What <see cref="BeforeMission.View"/> holds.</summary>
    private sealed record BeforeView(CelestialBody? Selected, object? Scene);

    /// <summary>Ends the mission and restores the date, play state, direction, speed, selection and view from before the first one.</summary>
    [RelayCommand(CanExecute = nameof(IsOn))]
    private void Leave()
    {
        if (Session.Leave() is not { } before) return;
        var view = before.View as BeforeView;

        // First, so that nothing that the clock does now looks at a mission that has ended, or at a message that belongs to it.
        (Message, _messageEvent, _stopShown) = (null, null, false);
        Clock.PauseAt = null;
        Clock.AutoSecondsPerSecond = null;
        Clock.Rate = TimeRate.All.FirstOrDefault(r => r.Name == before.RateName) ?? Clock.Rate;
        Clock.Utc = before.Utc;
        Clock.IsReversed = before.IsReversed;
        Clock.IsRunning = before.IsRunning;

        (View, Message, State, EventIndex) = (MissionView.Elsewhere, null, MissionState.None, -1);
        _main.SelectedBody = view?.Selected is { } body ? _main.System!.Current(body) : null;
        Scene?.Leave(view?.Scene);
        (Craft, _allCraft) = (null, []);
        (CloseUpBody, CloseUpNote) = (null, "");
        OnMissionChanged();
        _main.RefreshInfo(); // at once, also if the clock runs
    }

    private void OnMissionChanged()
    {
        Timeline = Events.Select((e, k) => new MissionEventItem(e, k == 0, k == Events.Count - 1)).ToArray();
        MarkTimeline();
        foreach (var item in _items) item.IsOn = item.Mission == Current;
        OnPropertyChanged(nameof(Current));
        OnPropertyChanged(nameof(IsOn));
        OnPropertyChanged(nameof(Events));
        OnPropertyChanged(nameof(Timeline));
        OnPropertyChanged(nameof(LastEventText));
        OnPropertyChanged(nameof(NextEventText));
        OnPropertyChanged(nameof(CanGoBack));
        OnPropertyChanged(nameof(BackText));
        OnPropertyChanged(nameof(SpeedChoices));
        SizeChanged();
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
        _main.RefreshInfo(); // at once, also if it was selected already and the clock runs
    }

    /// <summary>Centers on the Sun and shows all of the path flown so far.</summary>
    [RelayCommand(CanExecute = nameof(IsOn))]
    private void WholePath()
    {
        if (!IsOn) return;
        View = MissionView.WholePath;
        Scene?.WholePath();
    }

    /// <summary>A moon nearer than this is worth a close-up, km. Farther off, even Ganymede is narrower than our Moon is from Earth.</summary>
    internal const double CloseUpKm = 600_000;

    /// <summary>The moon being passed, if it is near and the app has a map of it: worth a close-up, for from the craft it can look small. Set with the facts.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CloseUpText), nameof(HasCloseUp))]
    private CelestialBody? _closeUpBody;

    /// <summary>Not with the moons switched off: there would be nothing to see.</summary>
    public bool HasCloseUp => CloseUpBody is not null && _main.Display.ShowMoons;
    public string CloseUpText => CloseUpBody is { } moon ? $"Close-up of {moon.Name}" : "";

    /// <summary>Shows the moon close by, from the side the craft sees. "Back to Voyager 1" or Ride along goes back.</summary>
    [RelayCommand]
    private void CloseUp()
    {
        if (!IsOn || !HasCloseUp || CloseUpBody is not { } moon) return;
        bool turned = Scene?.CloseUp(moon) ?? false;
        View = MissionView.Elsewhere;
        _main.SelectedBody = moon;
        CloseUpNote = turned ? $"{moon.Name} is shown from its sunlit side. The side toward {Current!.Name} is mostly dark" : "";
    }

    /// <summary>Says that a close-up does not show what the craft sees. It goes when another view is asked for, and the scene takes it away when it is no longer true.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotes))]
    private string _closeUpNote = "";

    partial void OnViewChanged(MissionView value) => CloseUpNote = "";

    /// <summary>Whether something else than the craft is selected, so that the panel needs a way back to it.</summary>
    public bool CanGoBack => IsOn && _main.SelectedBody != Craft;

    public string BackText => Current is { } mission ? $"Back to {mission.Name}" : "";

    /// <summary>Selects the craft again. If the view is centered on another body, it rides along too; a mission view stays as the user has it.</summary>
    [RelayCommand]
    private void BackToCraft()
    {
        if (!IsOn) return;
        if (View == MissionView.Elsewhere) Ride(waitForCamera: false);
        else _main.SelectedBody = Craft;
    }

    /// <summary>The planet that the path is drawn around now, or null if it is drawn as seen from the Sun or not at all. Set by the scene.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PathNote), nameof(HasNotes))]
    private string? _pathSeenFrom;

    /// <summary>Whether the path is drawn over the ground of that planet, and turns with it: during a landing and after it. Set by the scene.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PathNote))]
    private bool _pathTurnsWithTheGround;

    /// <summary>What to say about a planet in view of which a clear part has no picture in its map (<see cref="Core.Globes.GlobeSpec.MissingNote"/>). Set by the scene.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotes))]
    private string _mapNote = "";

    /// <summary>
    /// With "Body size" above 1 a planet can be so large that a craft in flight is inside it. The number is as the slider shows it, but with decimals where that would be 1.
    /// What is said depends on the state: a craft on the ground is on the larger planet's ground, and one in orbit is not shown.
    /// </summary>
    public string SizeNote
    {
        get
        {
            double scale = _main.Display.BodyScale;
            string times = scale.ToString(scale < 1.5 ? "0.##" : "0", CultureInfo.InvariantCulture);
            if (!IsOn || times == "1") return "";
            string drawn = $"Planets and moons are drawn {times} times too large";
            // A craft in flight can be inside a planet that is drawn too large. One that has landed is on the ground of the larger planet, and
            // one in orbit is not shown at all.
            return State switch
            {
                MissionState.Landed => $"{drawn}. The marker is on the ground of the larger {LandedOn}",
                MissionState.Flying => $"{drawn}, so the spacecraft can look inside them",
                _ => drawn, // no craft is shown: before its path starts, in orbit, after the end
            };
        }
    }

    /// <summary>The name of the planet the mission lands on, for a mission that does.</summary>
    private string LandedOn => Current?.Landing is { } site ? _main.System?.MajorBodies.FirstOrDefault(b => b.Id == site.BodyId)?.Name ?? "planet" : "planet";

    private void SizeChanged()
    {
        OnPropertyChanged(nameof(SizeNote));
        OnPropertyChanged(nameof(HasNotes));
    }

    public bool HasNotes => PathNote != "" || MapNote != "" || SizeNote != "" || CloseUpNote != "";

    public string PathNote => PathSeenFrom is null ? ""
        : PathTurnsWithTheGround ? $"Path shown over the ground of {PathSeenFrom}, turning with it"
        : $"Path shown as seen from {PathSeenFrom}";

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
    private void CloseMessage()
    {
        if (_messageEvent is not null) _closedEvent = _messageEvent;
        Message = null;
    }

    private bool HasMessage() => Message is not null;

    /// <summary>Any other message than the stop is not the stop. (The stop sets its flag after the message.)</summary>
    partial void OnMessageChanged(MissionMessage? value) => _stopShown = false;

    private void GoTo(MissionEvent e)
    {
        _lastUtc = e.Utc;
        _goingToEvent = true;
        try { Clock.Utc = e.Utc; }
        finally { _goingToEvent = false; }
        Session.FollowFor(e); // the event's own craft: Huygens for its separation, Cassini for Enceladus
        FollowClock();
        Show(e);
        Ride(waitForCamera: true);
    }

    private void OnClockChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SimulationClock.Utc)) OnTimeChanged();
        else if (e.PropertyName == nameof(SimulationClock.IsRunning) && Clock.IsRunning && _stopShown && Current is not null)
        {
            _stopShown = false;
            // Play goes on from the stop, and the message says that the clock has stopped no more. The latest event's message is back, unless it was closed.
            var latest = EventIndex >= 0 ? Events[EventIndex] : null;
            Show(latest == _closedEvent ? null : latest);
        }
        else if (e.PropertyName == nameof(SimulationClock.AutoSecondsPerSecond) && IsAuto != _wasAuto)
        {
            _wasAuto = IsAuto;
            if (!IsAuto) (SlowedFor, AtGroundLimit) = (null, false);
            SetPause();
            OnPropertyChanged(nameof(IsAuto));
            OnPropertyChanged(nameof(SpeedChoice));
            OnPropertyChanged(nameof(SpeedText));
        }
        else if (e.PropertyName == nameof(SimulationClock.Rate))
        {
            OnPropertyChanged(nameof(SpeedChoice));
            OnPropertyChanged(nameof(SpeedText));
        }
    }

    /// <summary>The clock has moved, by running or by hand.</summary>
    private void OnTimeChanged()
    {
        if (Current is null || _goingToEvent) return;
        var (from, was, had) = (_lastUtc, State, EventIndex);
        // The clock stopped by itself where it was told to stop for the landing: not at the end of the mission, and not by the user.
        bool stopped = Clock.IsMovingOn && !Clock.IsRunning && _stopAt is { } stop && Clock.Utc == stop;
        _lastUtc = Clock.Utc;
        var reached = Clock.IsMovingOn ? MissionMessages.Reached(Current, from, _lastUtc) : null;
        if (reached is not null) Session.FollowFor(reached); // the clock reached an event of the other craft: the view goes to it
        FollowClock();

        // Landed counts with Flying: the craft is shown, and no message says why it is hidden.
        if (State is not (MissionState.Flying or MissionState.Landed))
        {
            // An event reached by running while in orbit shows its own message, and is not hidden under the one about the orbit. Not an event that was only
            // passed on the way back into the orbit, such as the entry, nor the launch on the way back past it: there the message says why the craft is gone.
            if (State == MissionState.InOrbit && reached is not null && (reached == Events[EventIndex] || Session.StateAt(reached.Utc) == MissionState.InOrbit)) Show(reached);
            else if (State != was)
            {
                // Running into the orbit from the event that is the latest, as Next event then Play does, keeps that event's message.
                bool keep = Clock.IsMovingOn && State == MissionState.InOrbit && Message is not null && EventIndex >= 0 && _messageEvent == Events[EventIndex];
                if (!keep) (Message, _messageEvent) = (MissionMessages.Hidden(Current, Session.Following!, State), null);
            }
        }
        else if (Clock.IsMovingOn)
        {
            if (reached is not null) Show(reached);
            else if (was is not (MissionState.Flying or MissionState.Landed)) Message = null; // it said why the craft was hidden
        }
        else
        {
            // A date set by hand: the message is about the latest event by then, not about one still to come, and no longer about why the craft was
            // hidden. If no event lies between the two dates, a message that was closed stays closed.
            var latest = EventIndex >= 0 ? Events[EventIndex] : null;
            if (had != EventIndex) Show(latest);
            else if (Message is not null && (_messageEvent != latest || latest is null)) Show(latest == _closedEvent ? null : latest);
        }
        if (stopped)
        {
            (Message, _messageEvent, _stopShown) = (MissionMessages.StoppedAfterLanding(GroundFacts.For(Session.Following!.Landing!.BodyId), Events.Any(e => e.Utc > Clock.Utc)), null, true);
            ClockStoppedForLanding?.Invoke(this, EventArgs.Empty);
        }
        if (reached is not null) Scene?.EventReached();
        if (!Clock.IsMovingOn) Scene?.DateSet();
    }

    /// <summary>Shows the message of an event, or none for null.</summary>
    private void Show(MissionEvent? e)
    {
        _messageEvent = e;
        if (e is not null) _closedEvent = null;
        Message = e is null ? null : MissionMessages.For(e);
    }

    private void FollowClock()
    {
        // A craft that goes back into the one that carries it, as Huygens does running backwards over its separation, has nothing to see: follow the carrier.
        if (Session.StateAt(Clock.Utc) == MissionState.Carried && Session.Following?.CarriedById is { } carrier) Session.Follow(carrier);
        FollowTheSessionsCraft();
        State = Session.StateAt(Clock.Utc);
        EventIndex = Session.EventIndexAt(Clock.Utc);
        if (IsAuto) SetPace();
        SetPause();
        if (_hadEvents != (HasPreviousEvent(), HasNextEvent())) NotifyEventCommands();
    }

    /// <summary>Makes <see cref="Craft"/> the one the session follows. If the one before was selected, this one is selected instead.</summary>
    private void FollowTheSessionsCraft()
    {
        if (Current is null || Session.Following is not { } following) return;
        var craft = _allCraft[Current.Craft.ToList().IndexOf(following)];
        if (craft == Craft) return;
        bool selected = _main.SelectedBody == Craft;
        Craft = craft;
        if (selected) _main.SelectedBody = craft;
    }

    /// <summary>
    /// Where the clock stops when it runs forward: a Mars day after a landing if the automatic speed is on and that is still ahead
    /// (<see cref="MissionPace.StopAfter"/>), and otherwise the end of the mission. Backwards the clock does not look at it.
    /// </summary>
    private void SetPause()
    {
        if (Current is null) return;
        _stopAt = IsAuto ? MissionPace.StopAfter(Current, Session.Following!, Clock.Utc) : null;
        Clock.PauseAt = _stopAt ?? Current.EndUtc;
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
    [NotifyPropertyChangedFor(nameof(AutoText), nameof(SpeedText))]
    private MissionEvent? _slowedFor;

    /// <summary>On the ground the automatic speed is held at <see cref="GroundFacts.GroundRate"/>, and that, and not an event, is what limits it.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AutoText), nameof(SpeedText))]
    private bool _atGroundLimit;

    /// <summary>What the automatic speed is doing: "Auto", "Auto, slowed for Saturn", or "Auto, one hour a second on the ground".</summary>
    public string AutoText => AtGroundLimit ? $"{TimeRate.Auto.Name}, one hour a second on the ground"
        : SlowedFor is { SlowedFor: { } what } ? $"{TimeRate.Auto.Name}, slowed for {what}" : TimeRate.Auto.Name;

    /// <summary>The speed in words, for the bar under the view: "Speed: auto, slowed for Saturn", "Speed: 1 week per second".</summary>
    public string SpeedText => "Speed: " + (IsAuto ? "auto" + AutoText[TimeRate.Auto.Name.Length..] : Clock.Rate.InWords);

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
        var (rate, slowedFor) = MissionPace.At(Current!, Session.Following!, Clock.Utc);
        Clock.AutoSecondsPerSecond = rate;
        SlowedFor = slowedFor;
        AtGroundLimit = State == MissionState.Landed && Session.Following?.Landing is { } site && rate >= GroundFacts.For(site.BodyId).GroundRate;
    }
}
