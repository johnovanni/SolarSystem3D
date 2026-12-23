using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using HelixToolkit.Wpf;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.App.Controllers;

/// <summary>
/// The camera during a mission. It flies to the view asked for, then keeps it: riding along, the planet being passed stays behind the craft, or the
/// Sun between the planets, and a landing is seen from the side (<see cref="LandingView"/>); in the whole path, the path flown so far stays in view and
/// clear of the messages, or while the mission's craft is in orbit for years, all of its orbits around the planet. A drag or a turn of the wheel stops it at
/// once and hands the camera to the user.
/// <para>
/// A mission can have two craft. The view follows one (<see cref="MissionsViewModel.Craft"/>), and the other is shown with a thin path. When the craft
/// followed changes, at an event of the other one, the camera moves to it without a jump.
/// </para>
/// </summary>
/// <remarks>
/// It moves the camera once a frame (<see cref="Move"/>), as <see cref="RideCamera"/>, <see cref="CameraFlight"/> and <see cref="RideGuide"/>
/// work out. Positions are relative to the body at the scene's center, as for the rest of the app.
/// </remarks>
internal sealed class MissionController : IMissionScene
{
    private const double AuKm = 149_597_870.7;
    private const double FlightSeconds = 1.5;
    private const string EarthId = "399";

    /// <summary>How far from a body's center a close-up is, in its radii: it fills about half the width of the view.</summary>
    private const double CloseUpRadii = 5;

    /// <summary>With the Sun this far to the side, three quarters of a body's disk is in sunlight.</summary>
    private const double WellLitDegrees = 60;

    /// <summary>Whether less than half of a body's disk is in sunlight, looking at it in a direction.</summary>
    private bool IsMostlyDark(CelestialBody body, Vector3d look) => RideCamera.AngleDegrees(look, body.Position - _scene.System!.Sun.Position) > 90;

    private readonly SceneController _scene;
    private readonly SceneRenderer _renderer;
    private readonly HelixViewport3D _viewport;
    private readonly MainViewModel _vm;
    private readonly RideGuide _guide = new();

    private Flight? _flight;
    private bool _guided; // the camera is ours, not the user's
    private (Point3D, Vector3D, Vector3D) _left; // how we last left the camera
    private Vector3D _lookedAt; // where we last pointed it, from the scene's center
    private bool _pressed, _clicked;
    private double _saved; // real time that the camera has yet to move for
    private bool _zooming; // the whole path is being framed again
    private MissionState _shownFor; // what the ride-along view was chosen for
    private bool _byItself; // the clock ran into that state, so nobody asked for the view to change
    private PathExtent? _extent;
    private Spacecraft? _extentOf;
    private LandingView? _landing; // null for a craft that does not land
    private double _turnedTo; // the date that the camera has turned with the ground to
    private double _turnedWorldTo; // the date whose turn of a small world was shown then

    /// <param name="Finish">Exactly where it ends, for a view to be restored to the last bit.</param>
    /// <param name="StartJd">When it began. On the ground of a planet the whole flight turns on with it from there.</param>
    private sealed record Flight(CameraFlight Path, double Seconds, bool ClockWaits, (Point3D, Vector3D, Vector3D)? Finish, double StartJd, double StartWorldJd)
    {
        public double Elapsed { get; set; }
    }

    private sealed record SavedView(CelestialBody Center, Point3D Position, Vector3D Look, Vector3D Up, CelestialBody? ZoomToward);

    public MissionController(SceneController scene, SceneRenderer renderer, HelixViewport3D viewport, MainViewModel vm)
    {
        (_scene, _renderer, _viewport, _vm) = (scene, renderer, viewport, vm);
        vm.Missions.Scene = this;
    }

    /// <summary>The clock stands still until the camera has arrived at an event, so that the event is seen as it was.</summary>
    public bool ClockWaits => _flight is { ClockWaits: true };

    /// <summary>The camera is on its way to a view.</summary>
    public bool IsFlying => _flight is not null;

    /// <summary>
    /// The work started in the background when a mission's craft were first shown (<see cref="PathExtent.FindOrbits(PathTrack)"/>,
    /// <see cref="Spacecraft.FindStays"/>). For a snapshot, which waits for it, and for tests.
    /// </summary>
    internal Task OrbitsFound { get; private set; } = Task.CompletedTask;

    private PerspectiveCamera? Camera => _viewport.Camera as PerspectiveCamera;
    private MissionsViewModel Missions => _vm.Missions;

    // ------------------------------------------------------------------ what the view model asks

    public object CaptureView()
    {
        var cam = Camera!;
        // Where the camera is heading, if a move is still running: our own flight back from a mission, or one that WPF animates.
        var (position, look, up) = _flight?.Finish ?? (
            (Point3D)cam.GetAnimationBaseValue(ProjectionCamera.PositionProperty),
            (Vector3D)cam.GetAnimationBaseValue(ProjectionCamera.LookDirectionProperty),
            (Vector3D)cam.GetAnimationBaseValue(ProjectionCamera.UpDirectionProperty));
        return new SavedView(_renderer.Origin!, position, look, up, _scene.ZoomToward);
    }

    public void RideAlong(bool waitForCamera) => Ride(waitForCamera, atOnce: false);

    /// <param name="atOnce">Puts the camera at the view without a flight.</param>
    private void Ride(bool waitForCamera, bool atOnce)
    {
        _scene.UpdateBodies(); // first, so that the view stays beside its old center while the date changes
        bool fromOther = ShowFollowed();
        _flight = null;
        TurnWithTheGround();
        _scene.ZoomToward = null;
        _scene.CenterOn(RideCenter(Missions.State));
        _shownFor = Missions.State;
        if (fromOther && _scene.Center == Missions.Craft) FlyToOtherCraft(waitForCamera);
        else if (atOnce) PutAt(RideView());
        else FlyTo(RideView(), waitForCamera);
    }

    public void WholePath()
    {
        _scene.ZoomToward = null;
        _scene.CenterOn(WholePathCenter());
        var direction = Extent().ViewDirectionAt(_vm.Clock.JulianDateTT);
        FlyTo(WholePathView(direction, RideCamera.Level(direction, new Vector3d(0, 0, 1), 180)));
    }

    // ------------------------------------------------------------------ two craft

    /// <summary>
    /// Shows the craft followed, with the mission's other craft, if it is not shown yet. If the view was centered on another craft of the same mission, the
    /// center becomes this one and the camera stays where it was, so that nothing jumps: returns true, and the camera is still to move to it.
    /// </summary>
    private bool ShowFollowed()
    {
        var craft = Missions.Craft!;
        var shown = _scene.System!.Craft;
        if (shown == craft) return false;
        bool fromOther = shown is not null && _renderer.Origin == shown && Missions.OtherCraft.Contains(shown) && Camera is not null;
        if (fromOther)
        {
            SceneController.FreezeCamera(Camera!);
            Camera!.Position += ToVector(shown!.Position - craft.Position);
        }
        _landing = craft.Landing is null ? null : new LandingView(Missions.Current!, craft);
        _renderer.ShowMission(craft, PathFrame.Flyby, _landing, Missions.OtherCraft);
        if (!fromOther && Missions.MainCraft is { } main)
        {
            // A date typed in Cassini's 13 years at Saturn then draws its line at once, and the first view of the whole path there shows all of its
            // orbits without a pause. The line seen from the Sun, from three days after launch, has those years in it too.
            var (track, mainTrack) = (craft.Track, main.Track);
            var orbits = Task.Run(() =>
            {
                track.FindOrbits();
                PathExtent.FindOrbits(mainTrack);
            });
            OrbitsFound = Task.WhenAll([orbits, .. Missions.OtherCraft.Prepend(craft).Select(c => c.FindStays())]);
        }
        (_turnedTo, _turnedWorldTo) = (Now, ShownWorldJd);
        if (fromOther) _vm.FocusName = craft.Name;
        return fromOther;
    }

    /// <summary>
    /// The most the view turns while it moves to another craft: in <see cref="FlightSeconds"/> a flight turns at most this fast in its middle, as fast as the
    /// guide ever turns (<see cref="RideGuide.FastestTurn"/>, 40 degrees a second). The guide turns the rest of the way once the craft is in the middle.
    /// </summary>
    private const double OtherCraftTurnDegrees = 25;

    /// <summary>
    /// Moves to the craft now followed, which is in the scene's center, from where the camera is: there in <see cref="FlightSeconds"/>, turning by at most
    /// <see cref="OtherCraftTurnDegrees"/> and not rolling. From there the guide turns toward the usual view of it at its own pace.
    /// </summary>
    private void FlyToOtherCraft(bool clockWaits)
    {
        var cam = Camera!;
        Take(cam);
        var from = ToPose(Read(cam));
        var aim = RideView();
        var look = from.Look.Normalized();
        var direction = RideCamera.Turn(look, aim.Look.Normalized(), OtherCraftTurnDegrees);
        double distance = aim.Look.Length;
        var end = new CameraPose(-direction * distance, direction * distance, RideCamera.Carry(from.Up, look, direction));
        _flight = new Flight(new CameraFlight(from, end, FlightSeconds), FlightSeconds, clockWaits, null, Now, ShownWorldJd);
        _scene.Redraw();
    }

    /// <summary>
    /// The clock has reached an event of the craft not followed, or the one followed has gone back into the craft that carries it: the view goes to the
    /// other one. Riding along, the camera moves to it; in any other view only the lines and markers change.
    /// </summary>
    private void SwitchCraft()
    {
        if (!Missions.IsOn || Missions.Craft is not { } craft || _scene.System!.Craft is null || _scene.System.Craft == craft) return;
        bool fromOther = ShowFollowed();
        _shownFor = Missions.State;
        if (!Missions.IsRideAlong || _pressed || Camera is null) return;
        if (fromOther && _scene.Center == craft) FlyToOtherCraft(clockWaits: false);
        else
        {
            _scene.CenterOn(RideCenter(Missions.State));
            FlyTo(RideView(), gently: true);
        }
    }

    // ------------------------------------------------------------------ the whole path at a planet

    /// <summary>
    /// The orbits that frame the whole path on the clock's date, while the mission's craft is in orbit for years (<see cref="PathExtent.OrbitsAt"/>), or null.
    /// </summary>
    private OrbitFrame? WholeOrbits => Extent().OrbitsAt(_vm.Clock.JulianDateTT);

    /// <summary>What the whole path is centered on: the body orbited, as Saturn for Cassini's 13 years, and otherwise the Sun, or Earth for a mission to the Moon.</summary>
    private CelestialBody WholePathCenter() =>
        WholeOrbits is { } orbits ? Body(orbits.BodyId) : Extent().FrameBodyId is var id && id != PathLines.SunId ? Body(id) : _scene.System!.Sun;

    /// <summary>
    /// In the whole path the clock can run into a long stay in orbit, or back out of it. The view is then centered on the body orbited, or on the Sun again,
    /// without a jump, and framed again unless the user has the camera.
    /// </summary>
    private void FollowWholePath()
    {
        if (!Missions.IsWholePath || Camera is null) return;
        var center = WholePathCenter();
        if (_scene.Center == center) return;
        _scene.CenterOn(center);
        if (!_guided || _pressed) return;
        // The direction stays, but for orbits that are seen from another one, as Juno's are.
        var extent = Extent();
        var now = ToPose(Read(Camera));
        var (look, up) = (now.Look.Normalized(), now.Up);
        if (extent.TurnsForOrbits)
        {
            look = extent.ViewDirectionAt(_vm.Clock.JulianDateTT);
            up = RideCamera.Level(look, new Vector3d(0, 0, 1), 180);
        }
        FlyTo(WholePathView(look, up));
    }

    public bool CloseUp(CelestialBody body)
    {
        _scene.UpdateBodies();
        var seen = (body.Position - Missions.Craft!.Position).Normalized();
        bool turned = IsMostlyDark(body, seen);
        var direction = turned ? RideCamera.Turn(body.Position - _scene.System!.Sun.Position, seen, WellLitDegrees) : seen;
        _scene.ZoomToward = null;
        _scene.CenterOn(body);
        _shownFor = Missions.State;
        FlyTo(CameraPose.Toward(direction, CloseUpRadii * DrawnRadius(body), new Vector3d(0, 0, 1)));
        return turned;
    }

    public void DateSet()
    {
        _scene.ResetLapse(); // before the bodies are moved and the camera is aimed at them
        if (!Missions.IsRideAlong || Camera is null) return;
        var toward = _scene.ZoomToward; // nobody asked for anything else than the date to change
        Ride(waitForCamera: false, atOnce: IsInALongStay());
        _scene.ZoomToward = toward;
    }

    public void EventReached()
    {
        if (!Missions.IsRideAlong || _guided || _pressed || Camera is not { } cam) return;
        Take(cam);
    }

    public void Leave(object? view)
    {
        _flight = null;
        _guided = false;
        (_extent, _extentOf, _landing) = (null, null, null);
        // By way of the Sun, which does not move, so that the camera sets out from where it was and not from where the craft is on the old date.
        _scene.CenterOn(_scene.System!.Sun, update: false);
        _renderer.HideMission();
        _scene.UpdateBodies();
        if (view is SavedView saved && _scene.System.Current(saved.Center) is { } center)
        {
            _scene.CenterOn(center);
            var end = (saved.Position, saved.Look, saved.Up);
            FlyTo(ToPose(end), finish: end);
            _guided = false;
        }
        else _scene.ResetView();
        // The wheel goes toward what it would have before, if that is still there.
        _scene.ZoomToward = view is SavedView { ZoomToward: { } body } ? _scene.System.Current(body) : null;
    }

    // ------------------------------------------------------------------ what the user does

    /// <summary>A mouse button went down in the view. The camera waits until it is known whether this is a click or a drag.</summary>
    public void Press() => _pressed = true;

    /// <summary>The mouse has moved with a button down: the camera is the user's.</summary>
    public void Drag()
    {
        if (_pressed) HandOver();
    }

    public void Release()
    {
        _clicked |= _pressed;
        _pressed = false;
    }

    /// <summary>The user has the camera until the next event, or until a view is asked for.</summary>
    public void HandOver()
    {
        _flight = null;
        _guided = _clicked = false;
        _guide.Rest();
    }

    /// <summary>
    /// A turn of the wheel while flying changes how far off the flight ends. On the ground of a planet, which turns on while the camera moves, it starts a
    /// short flight. Returns false in any other view.
    /// </summary>
    public bool ZoomFlight(int delta, double closest)
    {
        if (Camera is not { } cam || (_flight is null && !IsOnTheGround)) return false;
        if (_flight is null) Take(cam);
        var end = _flight is { } flying ? Turned(flying.Path.End, flying) : ToPose(Read(cam));
        double factor = WheelZoom.NewDistance(end.Look.Length, delta, closest) / end.Look.Length;
        end = end with { Position = end.Position * factor, Look = end.Look * factor };
        double seconds = Math.Max(0.4, _flight is null ? 0 : _flight.Seconds - _flight.Elapsed);
        _flight = new Flight(new CameraFlight(ToPose(Read(cam)), end, seconds), seconds, ClockWaits, _flight?.Finish is null ? null : FromPose(end), Now, ShownWorldJd);
        _guided = false;
        return true;
    }

    /// <summary>
    /// Where a turn of the wheel takes the camera in the view of the whole path, which looks over the Sun and not at it: the Sun stays where it is
    /// on the screen. Null if this is another view, or the user has moved it to look at something else. Turning it does not count.
    /// </summary>
    public Point3D? ZoomWholePath(Point3D position, Vector3D look, double factor)
    {
        if (!Missions.IsWholePath || ((Vector3D)position + look - _lookedAt).Length > 1e-6 * look.Length) return null;
        _lookedAt *= factor;
        return (Point3D)((Vector3D)position * factor);
    }

    /// <summary>The user has centered the view on a body by another way than the two mission views.</summary>
    public void CenteredByUser(CelestialBody body)
    {
        HandOver();
        if (!Missions.IsOn) return;
        _shownFor = Missions.State;
        Missions.CloseUpNote = "";
        Missions.View = body == Missions.Craft ? MissionView.RideAlong : MissionView.Elsewhere;
    }

    // ------------------------------------------------------------------ every frame

    /// <summary>The clock has run past the start or the end of the path. Call before <see cref="FollowClock"/>.</summary>
    public void StateChangedByItself() => _byItself = true;

    /// <summary>Call after the bodies have moved and before they are drawn.</summary>
    public void FollowClock()
    {
        TurnWithTheGround();
        SwitchCraft();
        FollowState();
        _byItself = false;
        FollowWholePath();
        ChooseFrame(); // a flyby window may have begun or ended
    }

    /// <summary>
    /// Draws the path around the planet being passed or around the Sun, whichever suits the body in the middle. In the whole path centered on a body that
    /// the mission's craft orbits for years, it draws every orbit. An asteroid that the mission passes shows around its event, and while the path is
    /// drawn around it.
    /// </summary>
    public void ChooseFrame()
    {
        if (!Missions.IsOn || _renderer.Origin is not { } center) return;
        // The whole path of a mission to the Moon is seen from Earth, as the ride is near Earth; but there it is all of it, not the way home alone.
        _renderer.MissionFrame = Missions is { IsWholePath: true, Craft: { } whole } && center.Id == PathLines.EarthId && whole.Track.WholeFrameId == PathLines.EarthId
            ? PathFrame.Sun : Missions.Session.FrameFor(center, _vm.Clock.Utc);
        _renderer.MissionAsteroids = Missions.Session.AsteroidsToShow(_vm.Clock.Utc);
        _renderer.MissionOrbits = Missions.IsWholePath && Missions.MainCraft is { } main && WholeOrbits is { } orbits && orbits.BodyId == center.Id
            ? (main, orbits, Extent()) : null;
    }

    /// <summary>Tells the user when the path is drawn around a planet, and when a planet in view has a map with black areas. Call after the view was drawn.</summary>
    public void NotePath()
    {
        Missions.PathTurnsWithTheGround = _renderer.MissionTurnsWithTheGround;
        Missions.PathSeenFrom = _renderer.MissionFrameBodyId is { } id && id != PathLines.SunId ? MissionFacts.Called(Body(id)) : null;
        Missions.MapNote = Missions.IsOn ? _renderer.MapNote : "";
        Missions.OrbitsNote = Missions is { IsOn: true, IsWholePath: true } && _renderer.MissionOrbits is not null && WholeOrbits is { } orbits ? orbits.Note : "";
        Missions.SmallWorldNear = Missions is { IsOn: true, Craft: { } near } && SmallWorldAt(near) is { } small ? small.Name : null;
        Missions.DepthNote = IsBelowTheCloudTops ? $"{Missions.Session.Following!.InSentence} is below the cloud tops" : "";
        if (Missions.CloseUpNote != "" && !IsFlying && !IsCloseUpNoteTrue()) // on the way there the camera may pass the dark side
            Missions.CloseUpNote = "";
    }

    /// <summary>The craft followed has sunk below the 1-bar level of a planet with no ground, as Galileo's probe did.</summary>
    private bool IsBelowTheCloudTops => Missions is { State: MissionState.Flying, Craft: { Landing: { HasGround: false } site } craft } &&
        (craft.Position - Body(site.BodyId).Position).Length * AuKm < site.GreatestRadiusKm && SurfaceHeight.Km(Body(site.BodyId), craft.Position, _vm.Clock.Utc) < 0;

    /// <summary>The note says that a moon is seen from its sunlit side, and that the craft's side is mostly dark. The date and the view may have changed since.</summary>
    private bool IsCloseUpNoteTrue() =>
        Missions is { IsOn: true, State: MissionState.Flying } && _vm.Display.ShowMoons && _renderer.Origin is NaturalSatellite moon && Camera is { } cam &&
        !IsMostlyDark(moon, ToPose(Read(cam)).Look) && IsMostlyDark(moon, moon.Position - Missions.Craft!.Position);

    /// <summary>
    /// Riding along, the center changes between the craft and a planet when the clock passes the start of the path at Earth, or a time in orbit that is not
    /// drawn, and the view is chosen again when the craft disappears or comes back. A touchdown changes neither: the same view goes on.
    /// </summary>
    private void FollowState()
    {
        var state = Missions.State;
        if (!Missions.IsRideAlong || state == _shownFor || Camera is not { } cam) return;
        CelestialBody from = RideCenter(_shownFor), to = RideCenter(state);
        bool touchdown = (_shownFor, state) is (MissionState.Flying, MissionState.Landed) or (MissionState.Landed, MissionState.Flying);
        _shownFor = state;
        if (touchdown) return;
        if (from != to)
        {
            // The path starts near Earth, and an orbit near its planet. Moving the camera by that much keeps it where it is beside the planet.
            SceneController.FreezeCamera(cam);
            cam.Position += ToVector(to is Spacecraft ? -BesidePlanet(from) : from is Spacecraft ? BesidePlanet(to) : from.Position - to.Position);
            _renderer.SetOrigin(to);
            _vm.FocusName = to.Name;
        }
        if (!_pressed) FlyTo(RideView(), gently: _byItself);
    }

    /// <summary>Where the craft is, from a planet's center, at the end of its path that is nearest in time: the start at Earth, or an edge of its time in orbit.</summary>
    private Vector3d BesidePlanet(CelestialBody planet)
    {
        var track = Missions.Craft!.Track;
        double nearest = track.Stretches.Where(s => s.CenterId == planet.Id).SelectMany(s => new[] { s.Start, s.End }).MinBy(jd => Math.Abs(jd - Now));
        return planet == Earth ? track.RelativeAt(track.StartJd) : track.RelativeAt(nearest);
    }

    /// <summary>What is in the middle while riding along: the craft, or while it is hidden the planet that it is at.</summary>
    private CelestialBody RideCenter(MissionState state) => state switch
    {
        MissionState.BeforeLaunch => Earth,
        MissionState.InOrbit => Orbited,
        _ => Missions.Craft!,
    };

    /// <summary>Moves the camera on by some real time. Call after the bodies have moved.</summary>
    /// <param name="bodiesMoved">
    /// Whether they did in this frame. They move in every picture, up to a hundred a second, and every change of the camera has all the lines in the view made again,
    /// so while the clock runs the camera moves together with them, unless it swings round to another body.
    /// </param>
    public void Move(double seconds, bool bodiesMoved)
    {
        if (Camera is not { } cam) return;
        if (_flight is { } flight)
        {
            if (MovedByAnother(cam))
            {
                HandOver();
                return;
            }
            flight.Elapsed += seconds;
            var pose = Turned(flight.Path.Advance(seconds), flight);
            bool done = flight.Path.IsDone;
            Write(cam, done && flight.Finish is { } exact ? exact : FromPose(pose));
            if (done) _flight = null;
            _clicked = false;
            return;
        }
        if (!_guided || _pressed) return;
        // Anything else that moves the camera is the user's: the view cube, the arrow keys, a touch. But after a click that only selects,
        // the mouse may have turned the view by a hair and set it spinning. That does not count, and is stopped.
        if (MovedByAnother(cam) || (!_clicked && _left != Read(cam)))
        {
            HandOver();
            return;
        }
        if (_clicked)
        {
            _clicked = false;
            Take(cam);
        }

        if (!bodiesMoved && _vm.Clock.IsRunning && _guide.MovesWithTheBodies)
        {
            _saved += seconds;
            return;
        }
        (seconds, _saved) = (seconds + _saved, 0);

        var now = ToPose(Read(cam));
        CameraPose next;
        if (Missions.IsWholePath)
        {
            var view = WholePathView(now.Look.Normalized(), now.Up);
            if ((view.Position * (now.Look.Length / view.Look.Length) - now.Position).Length > 1e-3 * now.Look.Length)
            {
                FlyTo(view); // the window has another size, and so another part of the view is left under the messages
                return;
            }
            double off = Math.Abs(view.Look.Length / now.Look.Length - 1);
            if (off > NoticeableZoom) _zooming = true;
            else if (off < FramedWell) _zooming = false;
            if (!_zooming)
            {
                _guide.Rest();
                return;
            }
            next = _guide.Zoom(now, view.Look.Length, seconds);
        }
        else if (Missions.IsRideAlong && Missions.State != MissionState.BeforeLaunch)
        {
            if ((now.Position + now.Look).Length > 1e-6 * now.Look.Length)
            {
                FlyTo(new CameraPose(-now.Look, now.Look, now.Up)); // the user had moved the craft out of the middle: slide back, without turning
                return;
            }
            var (direction, distance, north) = RideAim();
            next = _guide.Next(now, (direction, distance), seconds, north, levelsSoon: Missions.Craft is { } craftHere && SmallWorldAt(craftHere) is not null);
            if (north is not null && IsSame(now, next)) return; // it has arrived, and only the last digits still change
        }
        else
        {
            _guide.Rest();
            return;
        }
        if (next != now) Write(cam, FromPose(next));
    }

    // ------------------------------------------------------------------ the views

    /// <summary>The date that the bodies were last moved to, up to a frame behind the clock.</summary>
    private double Now => _scene.System!.JulianDateTT;

    private CelestialBody Earth => Body(EarthId);

    /// <summary>The planet that the craft went into orbit around, for a mission with a time in orbit that is not drawn. Its path around it ends before that time.</summary>
    private CelestialBody Orbited
    {
        get
        {
            var all = Missions.Craft!.Track.Stretches;
            return Body(all.Zip(all.Skip(1)).First(p => p.First.End != p.Second.Start).First.CenterId);
        }
    }

    private CelestialBody Body(string id) => _scene.System!.Body(id);

    /// <summary>
    /// The planet or moon to keep behind the craft (<see cref="MissionSession.BodyToWatch"/>). After the end of a path that ends at a planet without a landing,
    /// as Cassini's does in Saturn and the probe's in Jupiter, that planet: the marker is gone, and the view stays on it.
    /// </summary>
    private CelestialBody? BodyToWatch()
    {
        if (Missions.Session.BodyToWatch(_vm.Clock.Utc) is { } id) return Body(id);
        if (Missions is { State: MissionState.AfterEnd, Craft: { Lands: false } craft } && craft.Track.CenterIdAt(craft.Track.EndJd) is var last && last != PathLines.SunId)
            return Body(last);
        return null;
    }

    /// <summary>Whether the craft followed is in a long stay in orbit, where the line is the orbit it is on (<see cref="PathLines.OrbitAt"/>).</summary>
    private bool IsInALongStay() =>
        Missions is { State: MissionState.Flying, Craft: { } craft } && _vm.Clock.JulianDateTT is var jd && craft.Track.Covers(jd) &&
        PathLines.OrbitAt(craft.Track, craft.Track.CenterIdAt(jd), jd) is not null;

    /// <summary>
    /// The path grows all the time, and any change of the camera has every line in the view made again. So the camera waits until the whole path is
    /// off by this part, half a pixel to a pixel at the edge of the view, and then goes on until it is off by only the second number.
    /// </summary>
    private const double NoticeableZoom = 0.002, FramedWell = 0.0005;

    /// <summary>The small world that a craft is at, by its path, or null: one with view limits of its own (<see cref="ViewLimits"/>).</summary>
    internal CelestialBody? SmallWorldAt(Spacecraft craft)
    {
        string? id = craft.IsLanded ? craft.Landing!.BodyId : craft.Track.Covers(Now) ? craft.Track.CenterIdAt(Now) : null;
        return id is { } at && ViewLimits.IsSmall(at, out _) ? Body(at) : null;
    }

    private double DrawnRadius(CelestialBody body) => _renderer.GreatestKm(body) / AuKm * GlobeRenderer.DrawScale(body, _vm.Display.BodyScale);

    /// <summary>
    /// The planet or moon being passed behind the craft, or the Sun and the planets if nothing is near. That is also the view of the craft's
    /// last place after its path has ended. Before the path starts, the day side of Earth. A landing has its own view.
    /// </summary>
    private CameraPose RideView()
    {
        var up = new Vector3d(0, 0, 1);
        if (Missions.State == MissionState.BeforeLaunch)
        {
            var (toEarth, away) = DaySide(Earth);
            return CameraPose.Toward(toEarth, away, up);
        }
        var (direction, distance, north) = RideAim();
        return CameraPose.Toward(direction, distance, up, north);
    }

    private (Vector3d Direction, double Distance) DaySide(CelestialBody planet) =>
        (RideCamera.DirectionToward(_scene.System!.Sun.Position, planet.Position), RideCamera.Distance(0, DrawnRadius(planet)));

    /// <summary>Where to look at the craft from while riding along, how far off, and what is upright: null for the north of the ecliptic, as in most views.</summary>
    private (Vector3d Direction, double Distance, Vector3d? North) RideAim()
    {
        if (_shownFor == MissionState.InOrbit)
        {
            var (toPlanet, away) = DaySide(Orbited);
            return (toPlanet, away, null);
        }
        var craft = Missions.Craft!.Position;
        if (_landing is not null)
        {
            var planet = Body(_landing.BodyId);
            if (_landing.At(Now, craft - planet.Position, DrawnRadius(planet), GlobeRenderer.DrawScale(planet, _vm.Display.BodyScale)) is { } view)
                return (view.Look.Normalized(), view.Look.Length, view.Up);
        }
        var body = BodyToWatch() ?? _scene.System!.Sun;
        var (direction, distance) = Missions.Session.LeavingDirection(body.Id, _vm.Clock.Utc) is { } leaving
            ? RideCamera.LaunchAim(craft - body.Position, _scene.System!.Sun.Position - body.Position, leaving, DrawnRadius(body))
            : (RideCamera.DirectionToward(craft, body.Position), RideCamera.Distance((body.Position - craft).Length, DrawnRadius(body), ClosestKm(body, craft)));
        return (direction, distance, null);
    }

    /// <summary>How near the camera may come to a craft in flight, by the world that it is at or passes.</summary>
    private static double ClosestKm(CelestialBody body, Vector3d craft) => ViewLimits.For(body.Id, (body.Position - craft).Length * AuKm).ClosestKm;

    // ------------------------------------------------------------------ on the ground

    /// <summary>The craft has landed and is in the middle of the view.</summary>
    private bool IsOnTheGround => Missions.State == MissionState.Landed && _landing is not null && _scene.Center == Missions.Craft;

    /// <summary>
    /// With a landed craft in the middle the camera turns with the planet, also when the user has it. If it did not, the planet would carry the craft
    /// round under it, and turn its own ground into a camera that is near. Back in the air nothing turns. Call when the bodies have moved.
    /// </summary>
    private void TurnWithTheGround()
    {
        double world = ShownWorldJd;
        var turn = _landing?.GroundTurn(_turnedTo, Now, _turnedWorldTo, world);
        (_turnedTo, _turnedWorldTo) = (Now, world);
        // An animation of WPF's, such as a click on the view cube, goes where it was told to.
        if (turn is not { } by || _scene.Center != Missions.Craft || _flight is not null || Camera is not { HasAnimatedProperties: false } cam) return;
        var (seen, left) = (Read(cam), FromPose(ToPose(_left).Turned(by)));
        bool touched = seen != _left; // by the user, since we last left it: Move must still find that out
        (cam.Position, cam.LookDirection, cam.UpDirection) = FromPose(ToPose(seen).Turned(by));
        _left = touched ? left : Read(cam);
    }

    /// <summary>The date whose turn of the ground is on the screen: the clock's, but for a small world that a time lapse holds.</summary>
    private double ShownWorldJd => _landing?.WorldJd(Now) ?? Now;

    /// <summary>A view of a flight, turned with the planet since it started, as that is shown, if the craft is on the ground.</summary>
    private CameraPose Turned(CameraPose view, Flight flight) =>
        _scene.Center == Missions.Craft && _landing?.GroundTurn(flight.StartJd, Now, flight.StartWorldJd, ShownWorldJd) is { } turn ? view.Turned(turn) : view;

    /// <summary>How far the mission's main craft's path reaches, which frames the whole path also while the view follows another one.</summary>
    private PathExtent Extent()
    {
        var craft = Missions.MainCraft!;
        if (_extent is null || _extentOf != craft) (_extent, _extentOf) = (new PathExtent(craft.Track, craft.BodyPositionAt), craft);
        return _extent;
    }

    /// <summary>
    /// The view of the whole path, with what is at the scene's center in the middle of what is left under the messages: the path flown so far around the Sun,
    /// or every orbit around the body that the craft is in orbit about for years, which does not grow orbit by orbit.
    /// </summary>
    private CameraPose WholePathView(Vector3d direction, Vector3d up)
    {
        double width = Math.Max(1, _viewport.ActualWidth), height = Math.Max(1, _viewport.ActualHeight);
        double across = Math.Tan(Camera!.FieldOfView * Math.PI / 360); // WPF's FieldOfView is horizontal
        var points = WholeOrbits is { } orbits && _renderer.Origin?.Id == orbits.BodyId ? orbits.Points : Extent().FlownBy(_vm.Clock.JulianDateTT);
        return RideCamera.WholePathView(points, direction, up, across, across * height / width, RideCamera.MessageHeight(width) / height);
    }

    // ------------------------------------------------------------------ above the ground

    /// <summary>How near the ground the camera may come, in km.</summary>
    private const double LowestKm = 50;

    /// <summary>How long our own flight takes that replaces an animation which would end under the ground.</summary>
    private const double ReplacedSeconds = 0.5;

    /// <summary>
    /// With a craft that lands in the middle, the camera stays above the ground of its planet as that is drawn: under it there would be nothing to see, as a
    /// globe shows only from outside. Whatever moved the camera (a drag, the spin after it, the wheel, a key, the view cube), this raises it again before the
    /// picture is drawn. HelixToolkit turns the view on from where it is, so it is not fought with. Call at the end of every frame.
    /// </summary>
    public void KeepAboveGround()
    {
        if (Missions.State is (MissionState.Flying or MissionState.Landed) && _scene.Center == Missions.Craft && Camera is { } close && SmallWorldAt(Missions.Craft!) is { } small)
        {
            KeepOutOfASmallWorld(close, small);
            return;
        }
        if (_landing is null || Missions.State is not (MissionState.Flying or MissionState.Landed) || _scene.Center != Missions.Craft || Camera is not { } cam) return;
        var planet = Body(_landing.BodyId);
        var craft = Missions.Craft!.Position - planet.Position;
        double lowest = (_landing.GroundRadiusKm * GlobeRenderer.DrawScale(planet, _vm.Display.BodyScale) + LowestKm) / AuKm;
        CameraPose Kept(CameraPose view) => RideCamera.KeptAbove(view, craft, lowest);

        if (cam.HasAnimatedProperties)
        {
            var end = ToPose(((Point3D)cam.GetAnimationBaseValue(ProjectionCamera.PositionProperty), (Vector3D)cam.GetAnimationBaseValue(ProjectionCamera.LookDirectionProperty),
                (Vector3D)cam.GetAnimationBaseValue(ProjectionCamera.UpDirectionProperty)));
            if (Kept(end) == end && Kept(ToPose(Read(cam))) == ToPose(Read(cam))) return;
            // An animation of WPF's cannot be raised on its way. A flight of our own goes there instead, or to just above the ground.
            Take(cam);
            _guided = false;
            _flight = new Flight(new CameraFlight(ToPose(Read(cam)), Kept(end), ReplacedSeconds), ReplacedSeconds, false, null, Now, ShownWorldJd);
        }
        var (seen, view) = (Read(cam), ToPose(Read(cam)));
        var kept = Kept(view);
        if (kept == view) return;
        (cam.Position, cam.LookDirection, cam.UpDirection) = FromPose(kept);
        if (seen == _left) _left = Read(cam); // otherwise the user moved it, and Move must still find that out
    }

    /// <summary>The camera stays this far above the ground of a small world, in km, or this part of its greatest radius if that is less: the landing's own view comes within 36 m.</summary>
    private const double ClearOfTheGroundKm = 0.03, ClearOfTheGroundRadii = 0.02;

    /// <summary>
    /// The same at a small world, for any craft there: its ground is nothing like a ball, so the camera is raised straight away from the world's center to just above the ground there. It keeps
    /// looking at the craft.
    /// </summary>
    private void KeepOutOfASmallWorld(PerspectiveCamera cam, CelestialBody world)
    {
        double clear = Math.Min(ClearOfTheGroundRadii, ClearOfTheGroundKm / _renderer.GreatestKm(world));
        if (cam.HasAnimatedProperties)
        {
            // An animation of WPF's goes straight to its end and cannot be raised on its way. If the ground is there, a flight of our own goes instead, which is raised below, and ends above the ground.
            var (from, to, look) = (cam.Position, (Point3D)cam.GetAnimationBaseValue(ProjectionCamera.PositionProperty), (Vector3D)cam.GetAnimationBaseValue(ProjectionCamera.LookDirectionProperty));
            const int steps = 40;
            if (!Enumerable.Range(0, steps + 1).Any(k => _renderer.AboveShape(world, from + (double)k / steps * (to - from), clear) is not null)) return;
            var up = (Vector3D)cam.GetAnimationBaseValue(ProjectionCamera.UpDirectionProperty);
            if (_renderer.AboveShape(world, to, clear) is { } above) (to, look) = (above, (Vector3D)to + look - (Vector3D)above);
            Take(cam);
            _guided = false;
            _flight = new Flight(new CameraFlight(ToPose(Read(cam)), ToPose((to, look, up)), ReplacedSeconds), ReplacedSeconds, false, null, Now, ShownWorldJd);
        }
        if (_renderer.AboveShape(world, cam.Position, clear) is not { } raised) return;
        bool ours = Read(cam) == _left;
        var toCraft = (Vector3D)cam.Position + cam.LookDirection - (Vector3D)raised;
        (cam.Position, cam.LookDirection) = (raised, toCraft);
        if (ours) _left = Read(cam);
    }

    // ------------------------------------------------------------------ the camera

    /// <summary>Flies from what is on screen now. Afterwards the camera is kept on the view.</summary>
    /// <param name="gently">Takes longer for a wide turn, for a flight that the user did not ask for.</param>
    private void FlyTo(CameraPose end, bool clockWaits = false, (Point3D, Vector3D, Vector3D)? finish = null, bool gently = false)
    {
        var cam = Camera!;
        Take(cam);
        var from = ToPose(Read(cam));
        double seconds = gently ? CameraFlight.GentleSeconds(from, end, FlightSeconds) : FlightSeconds;
        _flight = new Flight(new CameraFlight(from, end, seconds), seconds, clockWaits, finish, Now, ShownWorldJd);
        _scene.Redraw();
    }

    /// <summary>
    /// Puts the camera at a view at once, and keeps it there. For a date typed in a long stay in orbit: the orbit it is on is another one, and the planet would
    /// be out of view during a flight.
    /// </summary>
    private void PutAt(CameraPose view)
    {
        var cam = Camera!;
        Take(cam);
        _flight = null;
        Write(cam, FromPose(view));
        _scene.Redraw();
    }

    /// <summary>
    /// Whether something else is moving the camera or has moved it far: a click on the view cube, a double-click of the right or middle button,
    /// or the mouse's "back" button. The few pixels that a hand moves during a click turn it by much less.
    /// </summary>
    private bool MovedByAnother(PerspectiveCamera cam)
    {
        var (position, look, _) = _left;
        double far = 0.1 * look.Length;
        return cam.HasAnimatedProperties || (cam.Position - position).Length > far || (cam.LookDirection - look).Length > far;
    }

    /// <summary>Takes the camera as it is on screen, and stops whatever was moving it.</summary>
    private void Take(PerspectiveCamera cam)
    {
        (_zooming, _saved) = (false, 0);
        SceneController.FreezeCamera(cam);
        _viewport.CameraController?.StopSpin();
        _guide.Rest();
        _left = Read(cam);
        _guided = true;
    }

    /// <summary>Whether two views differ by less than could ever be seen.</summary>
    private static bool IsSame(CameraPose a, CameraPose b)
    {
        double least = 1e-9 * a.Look.Length;
        return (a.Position - b.Position).Length < least && (a.Look - b.Look).Length < least && (a.Up - b.Up).Length < 1e-9;
    }

    private static (Point3D, Vector3D, Vector3D) Read(PerspectiveCamera cam) => (cam.Position, cam.LookDirection, cam.UpDirection);

    private void Write(PerspectiveCamera cam, (Point3D Position, Vector3D Look, Vector3D Up) view)
    {
        (cam.Position, cam.LookDirection, cam.UpDirection) = view;
        _left = Read(cam);
        _lookedAt = (Vector3D)view.Position + view.Look;
    }

    private static CameraPose ToPose((Point3D Position, Vector3D Look, Vector3D Up) view) =>
        new(new(view.Position.X, view.Position.Y, view.Position.Z), new(view.Look.X, view.Look.Y, view.Look.Z), new(view.Up.X, view.Up.Y, view.Up.Z));

    private static (Point3D, Vector3D, Vector3D) FromPose(CameraPose pose) =>
        (new(pose.Position.X, pose.Position.Y, pose.Position.Z), ToVector(pose.Look), ToVector(pose.Up));

    private static Vector3D ToVector(Vector3d v) => new(v.X, v.Y, v.Z);
}
