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
/// Sun between the planets, and in the whole path, the path flown so far stays in view and clear of the messages. A drag or a turn of the wheel stops it at once and hands the camera to the user.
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

    /// <param name="Finish">Exactly where it ends, for a view to be restored to the last bit.</param>
    private sealed record Flight(CameraFlight Path, double Seconds, bool ClockWaits, (Point3D, Vector3D, Vector3D)? Finish)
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

    public void RideAlong(bool waitForCamera)
    {
        var craft = Missions.Craft!;
        _scene.UpdateBodies(); // first, so that the view stays beside its old center while the date changes
        if (_scene.System!.Craft != craft) _renderer.ShowMission(craft, PathFrame.Flyby);
        _scene.ZoomToward = null;
        _scene.CenterOn(Missions.State == MissionState.BeforeLaunch ? Earth : craft);
        _shownFor = Missions.State;
        FlyTo(RideView(), waitForCamera);
    }

    public void WholePath()
    {
        _scene.ZoomToward = null;
        _scene.CenterOn(_scene.System!.Sun);
        var direction = Extent().ViewDirection;
        FlyTo(WholePathView(direction, RideCamera.Level(direction, new Vector3d(0, 0, 1), 180)));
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
        if (!Missions.IsRideAlong || Camera is null) return;
        var toward = _scene.ZoomToward; // nobody asked for anything else than the date to change
        RideAlong(waitForCamera: false);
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
        (_extent, _extentOf) = (null, null);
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

    /// <summary>A turn of the wheel while flying changes how far off the flight ends. Returns false if there is no flight.</summary>
    public bool ZoomFlight(int delta, double closest)
    {
        if (_flight is not { } flight || Camera is not { } cam) return false;
        var end = flight.Path.End;
        double factor = WheelZoom.NewDistance(end.Look.Length, delta, closest) / end.Look.Length;
        end = end with { Position = end.Position * factor, Look = end.Look * factor };
        double seconds = Math.Max(0.4, flight.Seconds - flight.Elapsed);
        _flight = new Flight(new CameraFlight(ToPose(Read(cam)), end, seconds), seconds, flight.ClockWaits, flight.Finish is null ? null : FromPose(end));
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
        FollowState();
        _byItself = false;
        ChooseFrame(); // a flyby window may have begun or ended
    }

    /// <summary>Draws the path around the planet being passed or around the Sun, whichever suits the body in the middle.</summary>
    public void ChooseFrame()
    {
        if (Missions.IsOn && _renderer.Origin is { } center) _renderer.MissionFrame = Missions.Session.FrameFor(center, _vm.Clock.Utc);
    }

    /// <summary>Tells the user when the path is drawn around a planet, and when a planet in view has a map with black areas. Call after the view was drawn.</summary>
    public void NotePath()
    {
        Missions.PathSeenFrom = _renderer.MissionFrameBodyId is { } id && id != PathLines.SunId ? Body(id).Name : null;
        Missions.MapNote = Missions.IsOn ? _renderer.MapNote : "";
        if (Missions.CloseUpNote != "" && !IsFlying && !IsCloseUpNoteTrue()) // on the way there the camera may pass the dark side
            Missions.CloseUpNote = "";
    }

    /// <summary>The note says that a moon is seen from its sunlit side, and that the craft's side is mostly dark. The date and the view may have changed since.</summary>
    private bool IsCloseUpNoteTrue() =>
        Missions is { IsOn: true, State: MissionState.Flying } && _vm.Display.ShowMoons && _renderer.Origin is NaturalSatellite moon && Camera is { } cam &&
        !IsMostlyDark(moon, ToPose(Read(cam)).Look) && IsMostlyDark(moon, moon.Position - Missions.Craft!.Position);

    /// <summary>
    /// Riding along, the center changes between the craft and Earth when the clock passes the start of the path, and the view is chosen again
    /// when the craft disappears or comes back.
    /// </summary>
    private void FollowState()
    {
        var state = Missions.State;
        if (!Missions.IsRideAlong || state == _shownFor || Camera is not { } cam) return;
        bool wasEarth = _shownFor == MissionState.BeforeLaunch, toEarth = state == MissionState.BeforeLaunch;
        _shownFor = state;
        if (wasEarth != toEarth)
        {
            // The path starts near Earth. Moving the camera by that much keeps it where it is beside Earth.
            var craft = Missions.Craft!;
            var fromEarth = craft.Track.RelativeAt(craft.Track.StartJd);
            SceneController.FreezeCamera(cam);
            cam.Position += ToVector(toEarth ? fromEarth : -fromEarth);
            var center = toEarth ? Earth : craft;
            _renderer.SetOrigin(center);
            _vm.FocusName = center.Name;
        }
        if (!_pressed) FlyTo(RideView(), gently: _byItself);
    }

    /// <summary>Moves the camera on by some real time. Call after the bodies have moved.</summary>
    /// <param name="bodiesMoved">
    /// Whether they did in this frame. They move about 33 times a second, and every change of the camera has all the lines in the view made again,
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
            var pose = flight.Path.Advance(seconds);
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
            next = _guide.Next(now, RideAim(), seconds);
        }
        else
        {
            _guide.Rest();
            return;
        }
        if (next != now) Write(cam, FromPose(next));
    }

    // ------------------------------------------------------------------ the views

    private CelestialBody Earth => Body(EarthId);

    private CelestialBody Body(string id) => _scene.System!.MajorBodies.First(b => b.Id == id);

    private CelestialBody? BodyToWatch() => Missions.Session.BodyToWatch(_vm.Clock.Utc) is { } id ? Body(id) : null;

    /// <summary>
    /// The path grows all the time, and any change of the camera has every line in the view made again. So the camera waits until the whole path is
    /// off by this part, half a pixel to a pixel at the edge of the view, and then goes on until it is off by only the second number.
    /// </summary>
    private const double NoticeableZoom = 0.002, FramedWell = 0.0005;

    private double DrawnRadius(CelestialBody body) => body.RadiusKm / AuKm * GlobeRenderer.DrawScale(body, _vm.Display.BodyScale);

    /// <summary>
    /// The planet or moon being passed behind the craft, or the Sun and the planets if nothing is near. That is also the view of the craft's
    /// last place after its path has ended. Before the path starts, the day side of Earth.
    /// </summary>
    private CameraPose RideView()
    {
        var sun = _scene.System!.Sun;
        var up = new Vector3d(0, 0, 1);
        if (Missions.State == MissionState.BeforeLaunch)
            return CameraPose.Toward(RideCamera.DirectionToward(sun.Position, Earth.Position), RideCamera.Distance(0, DrawnRadius(Earth)), up);
        var (direction, distance) = RideAim();
        return CameraPose.Toward(direction, distance, up);
    }

    /// <summary>Where to look at the craft from while riding along, and how far off.</summary>
    private (Vector3d Direction, double Distance) RideAim()
    {
        var craft = Missions.Craft!.Position;
        var body = BodyToWatch() ?? _scene.System!.Sun;
        return Missions.Session.LeavingDirection(body.Id, _vm.Clock.Utc) is { } leaving
            ? RideCamera.LaunchAim(craft - body.Position, _scene.System!.Sun.Position - body.Position, leaving, DrawnRadius(body))
            : (RideCamera.DirectionToward(craft, body.Position), RideCamera.Distance((body.Position - craft).Length, DrawnRadius(body)));
    }

    private PathExtent Extent()
    {
        var craft = Missions.Craft!;
        if (_extent is null || _extentOf != craft) (_extent, _extentOf) = (new PathExtent(craft.Track, craft.BodyPositionAt), craft);
        return _extent;
    }

    private CameraPose WholePathView(Vector3d direction, Vector3d up)
    {
        double width = Math.Max(1, _viewport.ActualWidth), height = Math.Max(1, _viewport.ActualHeight);
        double across = Math.Tan(Camera!.FieldOfView * Math.PI / 360); // WPF's FieldOfView is horizontal
        return RideCamera.WholePathView(Extent().FlownBy(_vm.Clock.JulianDateTT), direction, up, across, across * height / width,
            RideCamera.MessageHeight(width) / height);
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
        _flight = new Flight(new CameraFlight(from, end, seconds), seconds, clockWaits, finish);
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
