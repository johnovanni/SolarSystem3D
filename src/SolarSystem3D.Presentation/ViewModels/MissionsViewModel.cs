using System.ComponentModel;
using System.Globalization;
using AstroCore.Astronomy;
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
    private double _toldSeconds; // real seconds that the clock has run with the message of an event
    private MissionCraft? _messageCraft; // the craft whose button was pressed for the message, until the next event; null for the whole mission's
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
    private static readonly string[] GroupOrder = ["The Moon", "Mars", "Outer planets"];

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
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BackText))]
    private Spacecraft? _craft;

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

    /// <summary>The message to show, or null for none. While the clock runs, that of an event stays until there was time to read it and the event is no longer near; then it says what comes next.</summary>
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
        _easeFrom = null;
        // A button for each craft of a mission with two, made once, so that the keyboard focus stays on the one pressed. Why a craft is carried is the same
        // sentence as long as the mission is on.
        CraftChoices = mission.Craft.Count < 2 ? [] : mission.Craft.Select(c => new CraftChoice(c,
            c.CarriedById is null && c.DocksWithId is null ? "" : MissionMessages.Hidden(mission, c, MissionState.Carried).Text)).ToArray();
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
        (Craft, _allCraft, CraftChoices, CraftNote, _easeFrom) = (null, [], [], "", null);
        (CloseUpBody, CloseUpNote, DepthNote, SmallWorldNear) = (null, "", "", null);
        OnMissionChanged();
        _main.RefreshInfo(); // at once, also if the clock runs
    }

    /// <summary>The owner's own setting of the Moons switch, kept while a mission near Earth has switched it on; null otherwise.</summary>
    private bool? _moonsBefore;

    private void OnMissionChanged()
    {
        // A mission to the Moon shows the Moon, also with moons switched off; leaving it, or starting another, puts the switch back.
        if (Current is { StaysNearEarth: true } && _moonsBefore is null)
        {
            _moonsBefore = _main.Display.ShowMoons;
            _main.Display.ShowMoons = true;
        }
        else if (Current is not { StaysNearEarth: true } && _moonsBefore is { } before)
        {
            _main.Display.ShowMoons = before;
            _moonsBefore = null;
        }
        // With two craft each event says whose it is: "Huygens: Landing".
        Timeline = Events.Select((e, k) => new MissionEventItem(e, k == 0, k == Events.Count - 1, CraftChoices.Count > 0 ? Current!.CraftFor(e.CraftId).InTimeline : null)).ToArray();
        MarkTimeline();
        MarkCraftChoices();
        foreach (var item in _items) item.IsOn = item.Mission == Current;
        OnPropertyChanged(nameof(Current));
        OnPropertyChanged(nameof(IsOn));
        OnPropertyChanged(nameof(Events));
        OnPropertyChanged(nameof(Timeline));
        OnPropertyChanged(nameof(CraftChoices));
        OnPropertyChanged(nameof(HasCraftChoices));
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
        ShowTheCraft();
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
        CloseUpNote = turned ? $"{moon.Name} is shown from its sunlit side. The side toward {FollowedName} is mostly dark" : "";
    }

    /// <summary>Says that a close-up does not show what the craft sees. It goes when another view is asked for, and the scene takes it away when it is no longer true.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotes))]
    private string _closeUpNote = "";

    partial void OnViewChanged(MissionView value) => CloseUpNote = "";

    /// <summary>Whether something else than the craft is selected, so that the panel needs a way back to it.</summary>
    public bool CanGoBack => IsOn && _main.SelectedBody != Craft;

    public string BackText => Current is null ? "" : $"Back to {FollowedName}";

    /// <summary>
    /// What the texts call the craft that is followed: the mission's name, which fits both craft of Cassini–Huygens. The mission Galileo has the name of one of
    /// its craft, so there the probe has its own.
    /// </summary>
    private string FollowedName => Session.Following is { } craft && craft != Current!.Main && Current.Main.Name == Current.Name ? craft.Name : Current!.Name;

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

    /// <summary>Whether the path is drawn over the ground of that planet, and turns with it: during a landing and after it, and as the probe sinks into Jupiter. Set by the scene.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PathNote))]
    private bool _pathTurnsWithTheGround;

    /// <summary>What to say about a planet in view of which a clear part has no picture in its map (<see cref="Core.Globes.GlobeSpec.MissingNote"/>). Set by the scene.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotes))]
    private string _mapNote = "";

    /// <summary>With feature names on, why there are none on the planet in view, and which is nearest. Set by the scene, also without a mission.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotes))]
    private string _namesNote = "";

    /// <summary>How the rings of the planet in view are drawn, where they do not look so in truth (<see cref="Core.Rings.RingSystem.Note"/>). Set by the scene, also without a mission.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotes))]
    private string _ringNote = "";

    /// <summary>How well the shape of the world in view is known, where that is little (<see cref="Core.SmallWorlds.ShapeDoubt"/>). Set by the scene, also without a mission.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotes))]
    private string _shapeNote = "";

    /// <summary>That the Moon is in the shadow of the Earth, and drawn brighter there than it is. Set by the scene, also without a mission.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotes))]
    private string _shadowNote = "";

    /// <summary>Why there are no stars though they are asked for. Set by the scene, also without a mission.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotes))]
    private string _starNote = "";

    /// <summary>
    /// Says that the picture is a time lapse, as a small world turns, or the craft goes round it, too quickly to show (<see cref="TimeLapse.Note"/>). Also without a mission, with such a world in
    /// the middle of the view. Set by the scene.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotes))]
    private string _lapseNote = "";

    /// <summary>Says which orbits of a stay the whole path draws, when not all (<see cref="OrbitFrame.Note"/>): "Every 20th of 4,012 orbits is drawn". Set by the scene.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotes))]
    private string _orbitsNote = "";

    /// <summary>Says that the probe followed is below Jupiter's cloud tops: its marker shows although it is just inside the planet. Set by the scene.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotes))]
    private string _depthNote = "";

    /// <summary>
    /// With "Body size" above 1 a planet can be so large that a craft in flight is inside it. The number is as the slider shows it, but with two decimals where that would be 1.
    /// What is said depends on the state: a craft on the ground is on the larger planet's ground, and one in orbit is not shown.
    /// </summary>
    public string SizeNote
    {
        get
        {
            double scale = _main.Display.BodyScale;
            string times = MainViewModel.Times(scale);
            if (times == "1") times = scale.ToString("0.##", CultureInfo.InvariantCulture);
            if (!IsOn || times == "1") return "";
            if (SmallWorldNear is { } near)
                return $"{near} is drawn {times} times too large" + State switch
                {
                    MissionState.Landed => ". The marker is on the ground of the larger one",
                    MissionState.Flying => $", so {Session.Following!.Name} can look inside it",
                    _ => "",
                };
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

    /// <summary>The name of the planet or moon the craft followed lands on, for one that does: Mars, or Titan for Huygens.</summary>
    private string LandedOn => Session.Following?.Landing is { } site ? _main.System is { } system ? MissionFacts.Called(system.Body(site.BodyId)) : "planet" : "planet";

    /// <summary>The small world that the craft followed is at, for a mission that goes to one: Eros for NEAR's year there. Set by the scene.</summary>
    public string? SmallWorldNear
    {
        get => _smallWorldNear;
        set
        {
            if (_smallWorldNear == value) return;
            _smallWorldNear = value;
            SizeChanged();
        }
    }
    private string? _smallWorldNear;

    private void SizeChanged()
    {
        OnPropertyChanged(nameof(SizeNote));
        OnPropertyChanged(nameof(HasNotes));
    }

    public bool HasNotes => PathNote != "" || LapseNote != "" || OrbitsNote != "" || DepthNote != "" || MapNote != "" || NamesNote != "" || RingNote != "" || ShapeNote != "" || ShadowNote != "" || StarNote != "" || SizeNote != "" || CloseUpNote != "";

    public string PathNote => PathSeenFrom is null ? ""
        : PathTurnsWithTheGround && Session.Following?.Landing is { HasGround: false } ? $"Path shown turning with {PathSeenFrom}"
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
    partial void OnMessageChanged(MissionMessage? value) => (_stopShown, _toldSeconds) = (false, 0);

    private void GoTo(MissionEvent e)
    {
        _easeFrom = null; // the event's own speed at once
        _lastUtc = e.Utc;
        _goingToEvent = true;
        try { Clock.Utc = e.Utc; }
        finally { _goingToEvent = false; }
        Session.FollowFor(e); // the event's own craft: Huygens for its separation, Cassini for Enceladus
        ShowTheCraft();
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
        var (from, was, had, wasShown, followed) = (_lastUtc, State, EventIndex, ShownState, Session.Following);
        // The clock stopped by itself where it was told to stop for the landing: not at the end of the mission, and not by the user.
        bool stopped = Clock.IsMovingOn && !Clock.IsRunning && _stopAt is { } stop && Clock.Utc == stop;
        _lastUtc = Clock.Utc;
        double realSeconds = Math.Abs((_lastUtc - from).TotalSeconds) / (Clock.AutoSecondsPerSecond ?? Clock.Rate.SecondsPerSecond); // of a clock that runs
        // The real time that this step took, at the speed it ran at, for the speed that is still on its way after a craft button. A date set by hand
        // has the new speed at once.
        if (!Clock.IsMovingOn) _easeFrom = null;
        else if (_easeFrom is not null && Clock.AutoSecondsPerSecond is > 0) _easeElapsed += realSeconds;
        var reached = Clock.IsMovingOn ? MissionMessages.Reached(Current, from, _lastUtc) : null;
        // The clock reached an event of the other craft, or entered its slow window: the view goes to it, so that its approach is seen.
        if ((reached ?? (Clock.IsMovingOn ? Session.WindowEntered(from, _lastUtc) : null)) is { } other)
        {
            var before = Session.Following;
            Session.FollowFor(other);
            // In the second after a craft button the speed is still on its way to the old target. To a slower one it goes at once, as at any event; to a
            // faster one it sets out again from where it is, so that no frame jumps. Without a button, the speed goes up to the new craft's, if it is
            // faster, in the same way.
            if (Session.Following != before && Clock.AutoSecondsPerSecond is { } now)
            {
                bool faster = MissionPace.At(Current, Session.Following!, Clock.Utc).Rate > now;
                if (_easeFrom is not null || faster) (_easeFrom, _easeElapsed) = (faster ? now : null, 0);
            }
        }
        FollowClock();
        StayCalm(realSeconds, goOn: reached is null && Session.Following == followed);

        // Landed counts with Flying: the craft is shown, and no message says why it is hidden.
        if (State is not (MissionState.Flying or MissionState.Landed))
        {
            // An event reached by running while in orbit shows its own message, and is not hidden under the one about the orbit. Not an event that was only
            // passed on the way back into the orbit, such as the entry, nor the launch on the way back past it: there the message says why the craft is gone.
            if (State == MissionState.InOrbit && reached is not null && (reached == Events[EventIndex] || Session.StateAt(reached.Utc) == MissionState.InOrbit)) Show(reached);
            else if (State != was && !(Clock.IsMovingOn && ShownState == wasShown)) // between two gaps close together the message stays, or stays closed
            {
                // Running into the orbit from the event that is the latest, as Next event then Play does, keeps that event's message.
                // So does a craft that falls silent in the air, as Galileo's probe does: its path ends seconds after its last data, and nobody could read the message.
                var latest = EventIndex >= 0 ? Events[EventIndex] : null;
                if (EndedInTheAir && reached is not null && reached == latest) Show(reached);
                // In reverse an event passed a moment ago keeps its message too, until there was time to read it (SayWhatComes). One that says what comes next gives way.
                bool keep = Clock.IsMovingOn && Message is not null && (EndedInTheAir ? latest is not null && _messageEvent == latest
                    : State == MissionState.InOrbit && _messageEvent is { } told && reached is null && Message == MissionMessages.For(told));
                if (!keep) (Message, _messageEvent) = (MissionMessages.Hidden(Current, Session.Following!, State, Clock.Utc), null);
            }
            // With a later date set by hand, the message says why the craft is not shown.
            else if (EndedInTheAir && !Clock.IsMovingOn && _messageEvent is not null && Message is not null)
                (Message, _messageEvent) = (MissionMessages.Hidden(Current, Session.Following!, State, Clock.Utc), null);
        }
        else if (Clock.IsMovingOn)
        {
            if (reached is not null) Show(reached);
            else if (wasShown is not (MissionState.Flying or MissionState.Landed) && ShownState != wasShown) Message = null; // it said why the craft was hidden
        }
        else
        {
            // A date set by hand: the message is about the latest event by then, or if that is not near, about what comes next. It is no longer about
            // why the craft was hidden. If no event lies between the two dates, a message that was closed stays closed.
            var latest = EventIndex >= 0 ? Events[EventIndex] : null;
            if (had != EventIndex) ShowForDate(latest);
            else if (Message is not null && _messageCraft is not null && _messageCraft == Session.Following) ShowForCraft(_messageCraft);
            else if (Message is not null) ShowForDate(latest == _closedEvent ? null : latest);
        }
        SayWhatComes(realSeconds);
        if (stopped)
        {
            (Message, _messageEvent, _stopShown) = (MissionMessages.StoppedAfterLanding(GroundFacts.For(Session.Following!.Landing!), Events.Any(e => e.Utc > Clock.Utc)), null, true);
            ClockStoppedForLanding?.Invoke(this, EventArgs.Empty);
        }
        if (reached is not null) Scene?.EventReached();
        if (!Clock.IsMovingOn) Scene?.DateSet();
    }

    /// <summary>How long the view stays at least, in real seconds, with the planet for a gap in the path, and with the craft before the next one.</summary>
    private const double CalmSeconds = 6;

    /// <summary>For how many real seconds the view has been with the planet, as the path has a gap; null while it is with the craft.</summary>
    private double? _atPlanetSeconds;

    /// <summary>
    /// What the ride-along view and the message go by: <see cref="State"/>, but between two gaps that the clock runs over quickly, still <see cref="MissionState.InOrbit"/>. Magellan's tapes have four gaps
    /// within a month, which take a few seconds: the view flew to and fro.
    /// </summary>
    internal MissionState ShownState => State == MissionState.Flying && _atPlanetSeconds is not null ? MissionState.InOrbit : State;

    /// <summary>The user wants to see the craft, or another one is followed: no longer the planet.</summary>
    internal void ShowTheCraft() => _atPlanetSeconds = null;

    /// <param name="goOn">Whether nothing has happened that is to be seen at the craft.</param>
    private void StayCalm(double realSeconds, bool goOn)
    {
        if (State == MissionState.InOrbit) _atPlanetSeconds = Clock.IsMovingOn ? (_atPlanetSeconds ?? 0) + realSeconds : CalmSeconds;
        else if (_atPlanetSeconds is { } so)
        {
            bool stays = State == MissionState.Flying && Clock.IsMovingOn && goOn && (so < CalmSeconds || SecondsToGap() < CalmSeconds);
            _atPlanetSeconds = stays ? so + realSeconds : null;
        }
    }

    /// <summary>In how many real seconds the clock runs into the next gap of the path, at its speed now.</summary>
    private double SecondsToGap() => PathData.Default.Track(Session.Following!.NaifId).DaysToGap(AstroTime.ToJulianDayTT(Clock.Utc), Clock.IsReversed) * 86_400
        / Math.Abs(Clock.AutoSecondsPerSecond ?? Clock.Rate.SecondsPerSecond);

    /// <summary>A message that would be gone sooner than this, in real seconds, is not worth showing.</summary>
    private const double NoticeSeconds = 4;

    /// <summary>
    /// While the clock runs, the message of an event gives way once there was time to read it: in reverse when the clock has gone back over the event, and forward when the event is no longer near (<see cref="MissionMessages.At"/>).
    /// Then it says what comes next, or why the craft is not shown.
    /// </summary>
    private void SayWhatComes(double realSeconds)
    {
        if (!Clock.IsMovingOn || Message is null || _messageEvent is not { } told || Message != MissionMessages.For(told) || (Clock.IsReversed && told.Utc <= Clock.Utc))
        {
            _toldSeconds = 0;
            return;
        }
        _toldSeconds += realSeconds;
        if (_toldSeconds < Message.ReadingSeconds) return;
        bool toCome = told.Utc > Clock.Utc;
        var coming = toCome ? null : MissionMessages.At(Current!, told, Clock.Utc, _messageCraft);
        if (coming == Message) return; // still near
        // The next message is about to come, of the next event or of the stop after a landing: another before it would only flash up.
        double ahead = (Clock.AutoSecondsPerSecond ?? Clock.Rate.SecondsPerSecond) * NoticeSeconds;
        if (State == MissionState.Flying && (ShownState != State || Session.Following is { DocksWithId: null } && SecondsToGap() < NoticeSeconds)) return; // so too the one that says why no marker shows
        if (!toCome && (_stopAt is { } stop && stop > Clock.Utc && (stop - Clock.Utc).TotalSeconds < ahead || Events.Any(e => e.Utc > Clock.Utc && (e.Utc - Clock.Utc).TotalSeconds < ahead))) return;
        if (State is not (MissionState.Flying or MissionState.Landed)) (Message, _messageEvent, _messageCraft) = (MissionMessages.Hidden(Current!, Session.Following!, State, Clock.Utc), null, null);
        else if (coming is not null) Message = coming;
        else
        {
            (_messageEvent, _messageCraft) = (EventIndex >= 0 ? Events[EventIndex] : null, null);
            Message = MissionMessages.Next(Current!, Events[EventIndex + 1], _messageEvent);
        }
    }

    /// <summary>The craft that is followed has sent its last data while it fell, into a planet with no ground.</summary>
    private bool EndedInTheAir => State == MissionState.AfterEnd && Session.Following?.Landing is { HasGround: false };

    /// <summary>Shows the message of an event, or none for null.</summary>
    private void Show(MissionEvent? e)
    {
        (_messageEvent, _messageCraft, _toldSeconds) = (e, null, 0);
        if (e is not null) _closedEvent = null;
        Message = e is null ? null : MissionMessages.For(e);
    }

    /// <summary>The same for a date set by hand, with <paramref name="latest"/> the latest event by then: its message, or what comes next (<see cref="MissionMessages.At"/>).</summary>
    /// <param name="craft">With this craft, only its own events count, and <paramref name="latest"/> is one of them.</param>
    private void ShowForDate(MissionEvent? latest, MissionCraft? craft = null)
    {
        (_messageEvent, _messageCraft) = (latest, craft);
        if (latest is not null) _closedEvent = null;
        Message = latest is null ? null : MissionMessages.At(Current!, latest, Clock.Utc, craft);
    }

    /// <summary>
    /// What the craft does on the clock's date: its latest event, or what comes next for it, unless that message was closed. A craft with no event of its own yet,
    /// such as GRAIL's Flow, whose events are told with its twin's, has the mission's.
    /// </summary>
    private void ShowForCraft(MissionCraft craft)
    {
        var own = Events.LastOrDefault(e => e.Utc <= Clock.Utc && Current!.CraftFor(e.CraftId) == craft);
        var latest = own ?? (EventIndex >= 0 ? Events[EventIndex] : null);
        ShowForDate(latest == _closedEvent ? null : latest, own is null ? null : craft);
    }

    private void FollowClock()
    {
        // A craft that goes back into the one that carries it, as Huygens does running backwards over its separation, has nothing to see: follow the
        // carrier. So too before the launch, when both are on the ground, and while it is docked with another craft (an Apollo ascent stage).
        if (Session.StateAt(Clock.Utc) is MissionState.Carried or MissionState.BeforeLaunch && Session.Following is { } following
            && (Current!.CarrierAt(following, Clock.Utc)?.Id ?? following.CarriedById) is { } carrier) Session.Follow(carrier);
        FollowTheSessionsCraft();
        MarkCraftChoices();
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
            _easeFrom = null;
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

    /// <summary>
    /// What the automatic speed is doing: "Auto", "Auto, slowed for Saturn", or on the ground, "Auto, one hour a second on the ground" (Mars) or
    /// "Auto, 15.5 hours a second on the ground" (Titan) (<see cref="GroundFacts.GroundRateWords"/>).
    /// </summary>
    public string AutoText => AtGroundLimit && Session.Following?.Landing is { } site ? $"{TimeRate.Auto.Name}, {GroundFacts.For(site).GroundRateWords} on the ground"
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
        double? groundRate = State == MissionState.Landed && Session.Following?.Landing is { } site ? GroundFacts.For(site).GroundRate : null;
        if (_easeFrom is { } from) rate = Eased(from, rate, groundRate);
        Clock.AutoSecondsPerSecond = rate;
        SlowedFor = slowedFor;
        AtGroundLimit = rate >= groundRate;
    }

    /// <summary>
    /// After a craft button, the time in which the automatic speed goes from the old craft's to the new one's, in real seconds. From Huygens on Titan to
    /// Cassini in orbit it goes up 7.7 times; at once, the view would lurch.
    /// </summary>
    internal const double SwitchSeconds = 1;

    private double? _easeFrom; // the speed when a craft button was pressed, while the new one is still on its way
    private double _easeElapsed; // real seconds since then, while the clock ran

    /// <summary>
    /// The speed on its way from <paramref name="from"/> to <paramref name="to"/>, evenly by factors in <see cref="SwitchSeconds"/>. Onto the ground it
    /// comes down to the ground's limit by 3 times in a frame, and in the first frame to at most 3 times that limit, so that day and night pass slowly
    /// there again after two frames at most (<see cref="GroundFacts.GroundRate"/>: nothing flickers). Only from a speed above 9 times the limit,
    /// such as one set for a cruise, is the first step larger than 3 times.
    /// </summary>
    private double Eased(double from, double to, double? groundRate)
    {
        double fraction = _easeElapsed / SwitchSeconds;
        if (fraction >= 1 || !(from > 0) || !(to > 0))
        {
            _easeFrom = null;
            return to;
        }
        double rate = from * Math.Pow(to / from, fraction);
        if (rate > groundRate) rate = Math.Min(3 * groundRate.Value, Math.Max(groundRate.Value, (Clock.AutoSecondsPerSecond ?? rate) / 3));
        return rate;
    }

    // ------------------------------------------------------------------ two craft

    /// <summary>A button for each craft of a mission with two, the main one first. Empty for a mission with one craft, and with no mission.</summary>
    public IReadOnlyList<CraftChoice> CraftChoices { get; private set; } = [];

    public bool HasCraftChoices => CraftChoices.Count > 0;

    /// <summary>Why a craft cannot be followed, beside the buttons: "Huygens rides on Cassini until December 25, 2004." Empty when both can be.</summary>
    [ObservableProperty] private string _craftNote = "";

    /// <summary>
    /// Follows a craft of the mission: the view goes to it (the scene moves the camera), the selection with it, and the message says what is true of it.
    /// The automatic speed goes to the new craft's in about a second. Pressing the craft followed selects it again.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanFollow))]
    private void FollowCraft(MissionCraft? craft)
    {
        if (craft is null || !CanFollow(craft) || Current is null) return;
        if (craft == Session.Following)
        {
            BackToCraft();
            return;
        }
        (_easeFrom, _easeElapsed) = (IsAuto ? Clock.AutoSecondsPerSecond : null, 0);
        Session.Follow(craft.Id);
        ShowTheCraft();
        FollowClock();
        if (State is not (MissionState.Flying or MissionState.Landed)) (Message, _messageEvent) = (MissionMessages.Hidden(Current, craft, State, Clock.Utc), null);
        else if (Message is not null && !_stopShown && (_messageEvent is null || Message != MissionMessages.For(_messageEvent) || Current.CraftFor(_messageEvent.CraftId) != craft))
        {
            // It said why the other craft was not shown, as after Cassini's end, or was about an event of the other craft: now the latest event of this one,
            // or what comes next for it.
            ShowForCraft(craft);
        }
        _main.RefreshInfo();
    }

    private bool CanFollow(MissionCraft? craft) => craft is not null && CraftChoices.FirstOrDefault(c => c.Craft == craft) is { CanFollow: true };

    /// <summary>Which craft is followed, and which can be, on the clock's date.</summary>
    private void MarkCraftChoices()
    {
        bool changed = false;
        foreach (var choice in CraftChoices)
        {
            bool followed = choice.Craft == Session.Following;
            var state = Session.StateAt(choice.Craft, Clock.Utc);
            bool can = followed || state is not (MissionState.Carried or MissionState.BeforeLaunch);
            changed |= can != choice.CanFollow;
            (choice.IsFollowed, choice.CanFollow, choice.IsCarried) = (followed, can, !followed && state == MissionState.Carried);
            if (choice.IsCarried) choice.Carried = MissionMessages.Hidden(Current!, choice.Craft, MissionState.Carried, Clock.Utc).Text; // on which craft, on this date
        }
        CraftNote = CraftChoices.FirstOrDefault(c => c.Reason != "")?.Reason ?? "";
        if (changed) FollowCraftCommand.NotifyCanExecuteChanged();
    }
}
