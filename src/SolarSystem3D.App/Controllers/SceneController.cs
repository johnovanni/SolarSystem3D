using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using HelixToolkit.Wpf;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Diagnostics;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Sun;
using SolarSystem3D.Core.SmallWorlds;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.App.Controllers;

/// <summary>
/// Drives the simulation: advances the clock every frame, recomputes positions, keeps the renderer in
/// sync with the view model, handles picking and camera focusing.
/// </summary>
public sealed class SceneController
{
    private const double AuKm = 149_597_870.7;
    /// <summary>The bodies are moved at most this often: in every picture of a screen that shows up to a hundred a second. (At 30 ms, on a screen of 60 they moved in every other picture and jumped.)</summary>
    private static readonly TimeSpan MinWorldInterval = TimeSpan.FromMilliseconds(9);

    private readonly HelixViewport3D _viewport;
    private readonly MainViewModel _vm;
    private readonly SceneRenderer _renderer;
    private readonly Stopwatch _frameClock = Stopwatch.StartNew();
    private SolarSystem? _system;

    private TimeSpan _lastFrame, _lastWorldUpdate, _fpsWindowStart;
    private int _fpsFrames;
    private double _ephemerisMs, _sceneMs, _viewMs;
    private bool _worldDirty = true, _viewDirty = true;
    private Point _mouseDown;

    /// <summary>
    /// The body the next wheel turn zooms toward: the most recently selected one, until a centring command (double-click,
    /// Centre on it, Centre on Sun, a Go to button, Overview) or a wheel turn takes over.
    /// </summary>
    private CelestialBody? _zoomToward;

    private readonly MissionController _missions;

    /// <param name="drawGlobes">False draws every body as a plain ball (the <c>--no-globes</c> snapshot baseline).</param>
    /// <param name="sunPictures">Fetches the Sun's white-light pictures; null shows the plain Sun only.</param>
    public SceneController(HelixViewport3D viewport, LabelOverlay overlay, MainViewModel vm, bool drawGlobes = true,
        SunPictureService? sunPictures = null)
    {
        _viewport = viewport;
        _vm = vm;
        _renderer = new SceneRenderer(viewport, overlay, vm.Display, drawGlobes, sunPictures);
        _renderer.SunPictureChanged += (_, _) => _vm.SetSunPicture(_renderer.SunStatusText, _renderer.SunCredit);

        _missions = new MissionController(this, _renderer, viewport, vm);

        vm.Clock.PropertyChanged += (_, e) =>
        {
            _worldDirty = true; // also for another speed, or none: a time lapse may begin or end
            if (e.PropertyName == nameof(vm.Clock.Utc) && !vm.Clock.IsMovingOn) ResetLapse(); // a date was set: everything is shown where it was then
        };
        vm.Display.PropertyChanged += (_, _) => _worldDirty = true;
        vm.PropertyChanged += OnViewModelChanged;
        vm.FocusRequested += (_, body) => Focus(body, zoom: true);
        vm.ResetViewRequested += (_, _) => ResetView();
        vm.CatalogsReloadRequested += async (_, _) => await ReloadSmallBodiesAsync();

        viewport.CameraChanged += (_, _) => _viewDirty = true;
        _renderer.GlobeMapApplied += (_, _) => _viewDirty = true; // a larger map may now be due
        viewport.SizeChanged += (_, _) => _viewDirty = true;
        viewport.PreviewMouseLeftButtonDown += OnMouseDown;
        viewport.PreviewMouseLeftButtonUp += OnMouseUp;
        viewport.PreviewMouseWheel += OnMouseWheel; // replaces HelixToolkit's wheel zoom, which stops ~473,000 km out
        viewport.PreviewMouseDown += OnAnyButtonDown;
        viewport.PreviewMouseMove += OnMouseMove;
        viewport.PreviewMouseUp += OnAnyButtonUp;

        CompositionTarget.Rendering += OnRendering;
    }

    /// <summary>Loads the catalogs (off the UI thread) and builds the scene.</summary>
    public async Task LoadAsync()
    {
        var store = _vm.Store;
        var (system, report) = await Task.Run(() =>
        {
            var s = new SolarSystemFactory(store).Create(out var r);
            return (s, r);
        });
        Attach(system, report);
    }

    /// <summary>Builds the scene of a loaded solar system.</summary>
    internal void Attach(SolarSystem system, CatalogLoadReport report)
    {
        _ = SmallWorldCatalog.PrepareShapes(); // so that no height keeps the picture waiting later
        _system = system;
        _system.Update(_vm.Clock.JulianDateTT);
        _renderer.SimulationUtc = _vm.Clock.Utc;
        _renderer.Rebuild(system);
        _vm.AttachSystem(system, report);
        ResetView();
        _worldDirty = true;
    }

    private async Task ReloadSmallBodiesAsync()
    {
        if (_system is null) return;
        var store = _vm.Store;
        var (asteroids, comets) = await Task.Run(() =>
        {
            using var ra = store.Open(CatalogStore.AsteroidsFile, out _);
            var (ast, _) = CatalogReader.ReadAsteroids(ra);
            using var rc = store.Open(CatalogStore.CometsFile, out _);
            return (ast, CatalogReader.ReadComets(rc));
        });
        if (_vm.SelectedBody is Asteroid or Comet) _vm.SelectedBody = null;
        ReplaceSmallBodies(asteroids.Cast<CelestialBody>().Concat(comets));
        _vm.CatalogStatus = $"{_system.Moons.Count():N0} moons, {_system.DwarfPlanets.Count()} dwarf planets, " +
                            $"{asteroids.Count:N0} asteroids, {comets.Count:N0} comets" +
                            (store.HasDownloadedCopy(CatalogStore.AsteroidsFile) ? "  (downloaded from JPL)" : "  (built-in snapshot)");
    }

    /// <summary>
    /// Puts other asteroids and comets in place of those there are. A view centered on one of them goes on with the new one in its place, as the old one no longer
    /// moves with the clock, or goes back to the Sun if there is none.
    /// </summary>
    internal void ReplaceSmallBodies(IEnumerable<CelestialBody> bodies)
    {
        _system!.ReplaceSmallBodies(bodies);
        if (_zoomToward is Asteroid or Comet) _zoomToward = _system.Current(_zoomToward);
        var center = _renderer.Origin is Asteroid or Comet ? _system.Current(_renderer.Origin) : _renderer.Origin;
        if (center is not null)
        {
            _renderer.SetOrigin(center); // the camera keeps its place beside it
            _vm.FocusName = center.Name; // the new catalog can have another name for it
        }
        _renderer.Rebuild(_system);
        if (center is null) ResetView();
        _worldDirty = true;
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.SelectedBody))
        {
            _renderer.Selected = _vm.SelectedBody;
            _zoomToward = _vm.SelectedBody;
            _worldDirty = true;
        }
    }

    // ------------------------------------------------------------------ frame loop

    private void OnRendering(object? sender, EventArgs e)
    {
        Frame(_frameClock.Elapsed);
        // HelixToolkit has a handler of its own, in which the view spins on after a drag. Added again in every frame, this one always comes after it.
        CompositionTarget.Rendering -= OnRendered;
        CompositionTarget.Rendering += OnRendered;
    }

    private void OnRendered(object? sender, EventArgs e) => _missions.KeepAboveGround();

    /// <summary>Advances the clock and the camera to <paramref name="now"/>, in real time since the app started, and redraws what has changed.</summary>
    internal void Frame(TimeSpan now)
    {
        var elapsed = now - _lastFrame;
        _lastFrame = now;
        if (_system is null) return;

        if (elapsed > TimeSpan.FromSeconds(0.25)) elapsed = TimeSpan.FromSeconds(0.25); // after a stall, don't jump
        if (!_missions.ClockWaits)
        {
            var state = _vm.Missions.State;
            _vm.Clock.Advance(elapsed);
            if (_vm.Missions.State != state) _missions.StateChangedByItself();
        }

        _lapseSeconds = Math.Min(0.25, _lapseSeconds + elapsed.TotalSeconds);
        bool bodiesMoved = _worldDirty && now - _lastWorldUpdate >= MinWorldInterval;
        if (bodiesMoved)
        {
            _worldDirty = false;
            _lastWorldUpdate = now;
            var t0 = _frameClock.Elapsed;
            AdvanceLapse();
            UpdateBodies();
            _missions.FollowClock();
            var t1 = _frameClock.Elapsed;
            if (_renderer.UpdateWorld()) _worldDirty = true; // some layers deferred — finish them shortly
            _ephemerisMs = (t1 - t0).TotalMilliseconds;
            _sceneMs = (_frameClock.Elapsed - t1).TotalMilliseconds;
            _viewDirty = true;
        }
        _missions.Move(elapsed.TotalSeconds, bodiesMoved);
        _missions.KeepAboveGround();
        if (_renderer.MissionHasMoreToDraw || _renderer.Rings.HasMoreToDraw) _viewDirty = true; // also with the clock stopped and the camera still
        if (_viewDirty)
        {
            _viewDirty = false;
            var t0 = _frameClock.Elapsed;
            _renderer.UpdateView();
            _missions.NotePath();
            _viewMs = (_frameClock.Elapsed - t0).TotalMilliseconds;
            UpdateStatus();
        }
        NoteNames(now);
        NoteRings(now);
        NoteShape(now);

        _fpsFrames++;
        if (now - _fpsWindowStart > TimeSpan.FromSeconds(1))
        {
            _vm.FrameRateText = $"{_fpsFrames / (now - _fpsWindowStart).TotalSeconds:F0} fps   ·   ephemeris {_ephemerisMs:F1} ms, scene {_sceneMs:F1} ms, view {_viewMs:F1} ms";
            _fpsFrames = 0;
            _fpsWindowStart = now;
        }
    }

    private string _namesNoteToCome = "";
    private TimeSpan _namesNoteSince;

    /// <summary>
    /// Says why there are no feature names when they are asked for: near the ground there is often none within the view, and then it looks as if the choice had done nothing. The note goes at once when a
    /// name shows. It comes, or changes, only after a second, so that it does not flicker while the ground passes by.
    /// </summary>
    private void NoteNames(TimeSpan now)
    {
        string wanted = _renderer.WithoutNames is var (world, nearest) ? $"None of the names on {MissionFacts.Called(world)} is in view. The nearest is {nearest}." : "";
        if (wanted != _namesNoteToCome) (_namesNoteToCome, _namesNoteSince) = (wanted, now);
        if (wanted == "" || now - _namesNoteSince >= TimeSpan.FromSeconds(1)) _vm.Missions.NamesNote = wanted;
    }

    private string _ringNoteToCome = "";
    private TimeSpan _ringNoteSince;

    /// <summary>Says how the rings in view are drawn, where they do not look so in truth. It comes, changes and goes only after a second, so that it does not flicker while a planet turns away.</summary>
    private void NoteRings(TimeSpan now)
    {
        string wanted = _renderer.Rings.Note;
        if (wanted != _ringNoteToCome) (_ringNoteToCome, _ringNoteSince) = (wanted, now);
        if (now - _ringNoteSince >= TimeSpan.FromSeconds(1)) _vm.Missions.RingNote = wanted;
    }

    private string _shapeNoteToCome = "";
    private TimeSpan _shapeNoteSince;

    /// <summary>Says how well the shape of the world in view is known, where that is little: Halley's Comet. It comes, changes and goes only after a second, as the one about the rings.</summary>
    private void NoteShape(TimeSpan now)
    {
        string wanted = _renderer.ShapeNote;
        if (wanted != _shapeNoteToCome) (_shapeNoteToCome, _shapeNoteSince) = (wanted, now);
        if (now - _shapeNoteSince >= TimeSpan.FromSeconds(1)) _vm.Missions.ShapeNote = wanted;
    }

    // ------------------------------------------------------------------ time lapse at a small world

    /// <summary>For a small world in the middle of the view that the mission's craft is not at, or without a mission. A spacecraft has its own.</summary>
    private readonly TimeLapse _lapse = new();
    private double _lapseSeconds; // of real time since it was brought up to date

    /// <summary>A date was set: everything is shown where it was then, with nothing to make up for.</summary>
    internal void ResetLapse()
    {
        _lapse.Reset();
        if (_system is null) return;
        _system.Craft?.Lapse.Reset();
        foreach (var other in _system.OtherCraft) other.Lapse.Reset();
        _renderer.HeldWorlds = [];
    }

    /// <summary>
    /// Holds the small world that the mission's craft is at, or that is in the middle of the view, and the markers of the craft that go round it, while the clock runs too fast to show their turns
    /// (<see cref="TimeLapse"/>). Call before the bodies are moved to the clock's date.
    /// </summary>
    private void AdvanceLapse()
    {
        double seconds = _lapseSeconds, jd = _vm.Clock.JulianDateTT;
        _lapseSeconds = 0;
        double rate = _vm.Clock.IsRunning && !_missions.ClockWaits ? (_vm.Clock.AutoSecondsPerSecond ?? _vm.Clock.Rate.SecondsPerSecond) * (_vm.Clock.IsReversed ? -1 : 1) : 0;
        var craft = _system!.Craft;
        string? WorldOf(Spacecraft c) => c.IsLandedAt(jd) ? c.Landing!.BodyId : c.Track.Covers(jd) ? c.Track.CenterIdAt(jd) : null;
        string? id = craft is null ? null : WorldOf(craft), inTheMiddle = _renderer.Origin?.Id;
        IsHeldWorld(id ?? "", out var world);
        IsHeldWorld(inTheMiddle ?? "", out var middle);
        if (middle == world) middle = null;
        // At a planet only the trips round it are held, never the planet (Cassini's last orbits took a week).
        (string, string)? PlanetOf(Spacecraft c) => c.LongStayAt(jd) is { } at && WorldOf(c) == at && _system.MajorBodies.FirstOrDefault(b => b.Id == at) is { } p ? (p.Id, p.Name) : null;
        craft?.Lapse.Advance(jd, rate, seconds, craft, world, craft is null ? null : PlanetOf(craft));
        foreach (var other in _system.OtherCraft)
        {
            var at = middle is not null && WorldOf(other) == middle.Id ? middle : world; // MASCOT lies on Ryugu also when Hayabusa2 has left
            other.Lapse.Advance(jd, rate, seconds, other, at, at is null ? PlanetOf(other) : null);
        }
        _lapse.Advance(jd, rate, seconds, null, middle);
        var held = new List<(string, DateTime, Matrix3d?)>();
        foreach (var lapse in new[] { craft?.Lapse, _lapse })
            if (lapse?.WorldId is { } shownId && (lapse.WorldJd(jd), lapse.WorldAxes(jd)) is var (shown, axes) && (shown != jd || axes is not null)) held.Add((shownId, LandingSite.UtcOf(shown), axes));
        _renderer.HeldWorlds = held;
        // Of what is in view: the craft and the world that it is at, or the other world in the middle.
        _vm.Missions.LapseNote = middle is not null ? NoteOf(_lapse) : craft is not null && (inTheMiddle == craft.Id || (inTheMiddle == id && (world is not null || craft.Lapse.HoldsCraft))) ? NoteOf(craft.Lapse) : "";
        if (_lapse.IsCatchingUp || craft is { Lapse.IsCatchingUp: true } || _system.OtherCraft.Any(c => c.Lapse.IsCatchingUp)) _worldDirty = true; // also with the clock stopped
    }

    /// <summary>What a time lapse says, if that can be seen: not about the turns of a world that is only a dot.</summary>
    private string NoteOf(TimeLapse lapse) => lapse.HoldsCraft || (lapse.HoldsWorld && _system!.PassedSmallBodies.Concat(_system.DwarfPlanets).FirstOrDefault(b => b.Id == lapse.WorldId) is { } world && IsDrawnAsShape(world)) ? lapse.Note : "";

    /// <summary>
    /// Whether a body is a small world where a time lapse can be: not a moon, which keeps one face to its planet while it goes round. The craft's trips are held also round a world whose own
    /// turning is not known (Apophis).
    /// </summary>
    private static bool IsHeldWorld(string id, out SmallWorld? world) => SmallWorldCatalog.TryGet(id, out world) && world.TrackId is not null || (world = null) is not null;

    private void UpdateStatus()
    {
        if (_viewport.Camera is not ProjectionCamera cam || _system is null) return;
        double dist = cam.LookDirection.Length;
        double km = dist * AuKm;
        string d = km < 1 ? $"{1000 * km:N0} m" : km < 10 ? $"{km:F1} km" : dist < 0.01 ? $"{km:N0} km" : $"{dist:F3} AU";
        int moons = _renderer.VisibleMoons.Count;
        _vm.StatusText = $"Centered on {_renderer.Origin?.Name}   ·   camera distance {d}   ·   {moons} {(moons == 1 ? "moon" : "moons")} in view";
    }

    // ------------------------------------------------------------------ picking

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        _mouseDown = e.GetPosition(_viewport);
        if (e.ClickCount == 2)
        {
            var body = _renderer.Pick(_mouseDown);
            if (body != null)
            {
                _vm.SelectedBody = body;
                Focus(body, zoom: true);
                e.Handled = true;
            }
        }
    }

    private void OnMouseUp(object sender, MouseButtonEventArgs e)
    {
        var p = e.GetPosition(_viewport);
        if ((p - _mouseDown).Length > 4) return; // that was a drag (rotation), not a click
        var body = _renderer.Pick(p);
        if (body == null) return;
        _vm.SelectedBody = body;
        _zoomToward = body; // also when it was already selected: clicking it again points the wheel back at it
    }

    private void OnAnyButtonDown(object sender, MouseButtonEventArgs e)
    {
        _pressedAt = e.GetPosition(_viewport);
        _missions.Press();
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!IsAnyButtonDown(e)) _missions.Release(); // also if the button was let go outside the view
        else if ((e.GetPosition(_viewport) - _pressedAt).Length > 4) _missions.Drag();
    }

    private void OnAnyButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!IsAnyButtonDown(e)) _missions.Release();
    }

    private static bool IsAnyButtonDown(MouseEventArgs e) =>
        e.LeftButton == MouseButtonState.Pressed || e.RightButton == MouseButtonState.Pressed || e.MiddleButton == MouseButtonState.Pressed ||
        e.XButton1 == MouseButtonState.Pressed || e.XButton2 == MouseButtonState.Pressed;

    private Point _pressedAt;

    // ------------------------------------------------------------------ what the mission camera uses

    internal SolarSystem? System => _system;

    /// <summary>The camera during a mission.</summary>
    internal MissionController Missions => _missions;

    /// <summary>The body in the scene's center.</summary>
    internal CelestialBody? Center => _renderer.Origin;

    /// <summary>The Horizons id of the body that the path is drawn around now; null while no path shows.</summary>
    internal string? PathSeenFrom => _renderer.MissionFrameBodyId;

    /// <summary>Where the spacecraft's marker is on screen, or null while it is hidden.</summary>
    internal Point? CraftMarker => _renderer.CraftMarker;

    /// <summary>Where the mark of the coming landing is on screen, or null without one.</summary>
    internal Point? LandingPlaceMarker => _renderer.LandingPlaceMarker;

    /// <summary>Where the markers of the mission's other craft are on screen, for those in view.</summary>
    internal IReadOnlyList<Point> OtherCraftMarkers => _renderer.OtherCraftMarkers;

    /// <summary>The lines of the mission.</summary>
    internal MissionRenderer MissionLines => _renderer.Mission;

    internal RingRenderer Rings => _renderer.Rings;
    internal IReadOnlyCollection<NaturalSatellite> MoonsInView => _renderer.VisibleMoons;

    /// <summary>The names on the view now.</summary>
    internal IEnumerable<string> Labels => _renderer.LabelTexts;

    /// <summary>Whether an asteroid that the mission passes is shown as a ball, and as a dot (<see cref="SceneRenderer.MissionAsteroids"/>).</summary>
    internal (bool Ball, bool Dot) AsteroidShown(CelestialBody asteroid) => _renderer.AsteroidShown(asteroid);

    /// <summary>Whether an asteroid or a comet has a dot in the layers of all of them, which are drawn from the Sun.</summary>
    internal System.Windows.Media.Media3D.Point3DCollection CometOrbitLines => _renderer.CometOrbitLines;
    internal System.Windows.Media.Media3D.Point3DCollection SelectedOrbitLine => _renderer.SelectedOrbitLine;
    internal System.Windows.Media.Media3D.Material? MaterialShown(CelestialBody body) => _renderer.MaterialShown(body);
    internal int MapWidthShown(CelestialBody body) => _renderer.MapWidthShown(body);
    internal bool IsAmongTheSmallDots(CelestialBody body) => _renderer.IsAmongTheSmallDots(body);
    internal bool IsDrawnAsShape(CelestialBody body) => _renderer.IsDrawnAsShape(body);
    internal AstroCore.Astronomy.Matrix3d? ShapeAxes(CelestialBody body) => _renderer.ShapeAxes(body);

    /// <summary>What a click at a point of the view would select.</summary>
    internal CelestialBody? BodyAt(Point screen) => _renderer.Pick(screen);

    internal CelestialBody? ZoomToward { get => _zoomToward; set => _zoomToward = value; }

    /// <summary>Centers the scene on a body. Nothing visibly moves.</summary>
    /// <param name="update">False leaves the bodies where they were last, though the clock may have moved on.</param>
    internal void CenterOn(CelestialBody body, bool update = true)
    {
        if (_viewport.Camera is PerspectiveCamera cam) MakeOrigin(cam, body, update);
    }

    /// <summary>Moves the bodies to the clock's date.</summary>
    internal void UpdateBodies()
    {
        _system!.Update(_vm.Clock.JulianDateTT);
        _renderer.SimulationUtc = _vm.Clock.Utc;
    }

    internal void Redraw() => _worldDirty = _viewDirty = true;

    // ------------------------------------------------------------------ camera

    /// <summary>
    /// Wheel zoom. After a body is selected, the first turn makes it the centre (the camera slides so it is in the middle,
    /// keeping its direction, as double-click does) and zooms toward it. Otherwise it zooms toward the camera target, as
    /// HelixToolkit did, but right down to the centred body's surface (see <see cref="WheelZoom"/>). Handling the preview
    /// event keeps HelixToolkit's own wheel zoom, which stops ~473,000 km out, from running.
    /// </summary>
    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_system is null) return;
        e.Handled = true;
        Wheel(e.Delta);
    }

    internal void Wheel(int delta)
    {
        if (delta == 0 || _system is null || _viewport.Camera is not PerspectiveCamera cam) return;

        if (_zoomToward is Spacecraft { HasPosition: false }) _zoomToward = null; // it is hidden, so there is nothing to go to
        if (_zoomToward is { } body && body != _renderer.Origin)
        {
            _zoomToward = null;
            _missions.CenteredByUser(body);
            MakeOrigin(cam, body);
            var dir = cam.LookDirection;
            dir.Normalize();
            double fromBody = ((Vector3D)cam.Position).Length;
            double to = WheelZoom.NewDistance(fromBody, delta, ClosestApproach());
            AnimateCamera(cam, new Point3D(-dir.X * to, -dir.Y * to, -dir.Z * to), dir * to, RecentreMs);
            return;
        }
        _zoomToward = null;
        if (_missions.ZoomFlight(delta, ClosestApproach())) return;
        _missions.HandOver();

        // Zoom from where the camera is heading (the end of any animation still running), so quick turns add up.
        var pos = (Point3D)cam.GetAnimationBaseValue(ProjectionCamera.PositionProperty);
        var look = (Vector3D)cam.GetAnimationBaseValue(ProjectionCamera.LookDirectionProperty);
        double dist = look.Length;
        if (!(dist > 0)) return;
        double minDistance = ClosestApproach();
        double next = WheelZoom.NewDistance(dist, delta, minDistance);
        if (next == dist) return;
        var target = pos + look;
        var newLook = look * (next / dist);
        var newPos = _missions.ZoomWholePath(pos, look, next / dist) ?? target - newLook;
        // After a pan the target is not the body's centre: never move into the body either way.
        double newFromCentre = ((Vector3D)newPos).Length;
        if (delta > 0 && newFromCentre < minDistance && newFromCentre < ((Vector3D)pos).Length) return;
        AnimateCamera(cam, newPos, newLook, ZoomStepMs);
    }

    private const double RecentreMs = 600, ZoomStepMs = 200;

    /// <summary>
    /// Moves the camera to <paramref name="position"/> / <paramref name="look"/> over <paramref name="ms"/>, starting from
    /// what is on screen now and slowing to a stop. Starting at full speed means a new wheel turn mid-move carries on smoothly.
    /// </summary>
    private void AnimateCamera(ProjectionCamera cam, Point3D position, Vector3D look, double ms)
    {
        var fromPos = cam.Position; // the animated values, if a move is running
        var fromLook = cam.LookDirection;
        cam.Position = position; // base values: where the camera ends up
        cam.LookDirection = look;
        var duration = new Duration(TimeSpan.FromMilliseconds(ms));
        cam.BeginAnimation(ProjectionCamera.PositionProperty,
            new Point3DAnimation(fromPos, position, duration) { DecelerationRatio = 1, FillBehavior = FillBehavior.Stop });
        cam.BeginAnimation(ProjectionCamera.LookDirectionProperty,
            new Vector3DAnimation(fromLook, look, duration) { DecelerationRatio = 1, FillBehavior = FillBehavior.Stop });
        _viewDirty = true;
    }

    /// <summary>Stops any camera animation, keeping the camera where it is on screen now.</summary>
    internal static void FreezeCamera(ProjectionCamera cam)
    {
        var (p, l, u) = (cam.Position, cam.LookDirection, cam.UpDirection);
        StopCameraAnimation(cam);
        (cam.Position, cam.LookDirection, cam.UpDirection) = (p, l, u);
    }

    /// <summary>
    /// Makes <paramref name="body"/> the scene origin, shifting the camera by the same amount as the scene so nothing
    /// visibly jumps, and brings positions up to date. Any camera move still running is stopped where it is first: it
    /// would carry on in the old origin's coordinates.
    /// </summary>
    private void MakeOrigin(ProjectionCamera cam, CelestialBody body, bool update = true)
    {
        FreezeCamera(cam);
        var shift = _renderer.SetOrigin(body);
        cam.Position += shift;
        _vm.FocusName = body.Name;
        _missions.ChooseFrame();
        if (!update) return;
        UpdateBodies();
        _renderer.UpdateWorld();
        _viewDirty = true; // the mission's line can wait for that
    }

    /// <summary>The closest the camera may come to the centre of the body at the scene origin (AU).</summary>
    private double ClosestApproach()
    {
        var body = _renderer.Origin;
        if (body is null) return 0;
        if (body is Spacecraft craft) return ClosestToCraft(craft); // it has no surface to stop at
        double scale = GlobeRenderer.DrawScale(body, _vm.Display.BodyScale); // as SceneRenderer draws it
        return _renderer.GreatestKm(body) / AuKm * scale * WheelZoom.SurfaceMargin;
    }

    /// <summary>A craft that is landing, or has landed, may be looked at from nearer by, as there is ground to see. With its planet drawn too large, from as near above that.</summary>
    private double ClosestToCraft(Spacecraft craft)
    {
        if (craft.HasPosition && _missions.SmallWorldAt(craft) is { } world)
        {
            double far = (craft.Position - world.Position).Length * AuKm;
            var limits = ViewLimits.For(world.Id, far);
            double larger = Math.Max(0, GlobeRenderer.DrawScale(world, _vm.Display.BodyScale) - 1);
            return ((craft.IsLanded || far < limits.NearGroundKm ? limits.ClosestNearGroundKm : limits.ClosestKm) + (craft.IsLanded ? far * larger : 0)) / AuKm;
        }
        if (craft is not { HasPosition: true, Landing: { } site } || _system!.MajorBodies.FirstOrDefault(b => b.Id == site.BodyId) is not { } planet)
            return Spacecraft.ClosestViewKm / AuKm;
        double height = (craft.Position - planet.Position).Length * AuKm - planet.RadiusKm;
        double extra = craft.IsLanded ? planet.RadiusKm * Math.Max(0, GlobeRenderer.DrawScale(planet, _vm.Display.BodyScale) - 1) : 0;
        return ((height < craft.NearGroundKm ? Spacecraft.ClosestNearGroundKm : Spacecraft.ClosestViewKm) + extra) / AuKm;
    }

    private static void StopCameraAnimation(ProjectionCamera cam)
    {
        foreach (var dp in new[] { ProjectionCamera.PositionProperty, ProjectionCamera.LookDirectionProperty, ProjectionCamera.UpDirectionProperty })
            cam.BeginAnimation(dp, null);
    }

    /// <summary>Makes <paramref name="body"/> the scene origin and flies the camera to it.</summary>
    public void Focus(CelestialBody body, bool zoom)
    {
        if (_system is null || _viewport.Camera is not PerspectiveCamera cam) return;
        if (body is Spacecraft)
        {
            _vm.Missions.RideAlongCommand.Execute(null); // its own view, which also knows where to look while it is hidden
            return;
        }
        _zoomToward = null;
        _missions.CenteredByUser(body);
        MakeOrigin(cam, body);

        var dir = cam.LookDirection;
        dir.Normalize();
        double distance = zoom ? ViewingDistance(body) : (new Point3D(0, 0, 0) - cam.Position).Length;
        var newPos = new Point3D(-dir.X * distance, -dir.Y * distance, -dir.Z * distance);
        CameraHelper.AnimateTo(cam, newPos, dir * distance, UpFor(dir, cam.UpDirection), 700);
        _viewDirty = true;
    }

    /// <summary>
    /// What is up on the screen: north, except when the camera looks within about 3 degrees of straight north or south, as after a click on N or S of the view
    /// cube. Looking along its own up, a camera has no view, and HelixToolkit turns it to places that are no numbers. Then it is <paramref name="other"/>, if
    /// that is far enough from the way it looks, or else the +Y axis.
    /// </summary>
    /// <param name="look">A unit vector.</param>
    private static Vector3D UpFor(Vector3D look, Vector3D other)
    {
        if (Math.Abs(look.Z) < StraightNorth) return new Vector3D(0, 0, 1);
        other.Normalize(); // no numbers if it has no length, and then the comparison is false
        return Math.Abs(Vector3D.DotProduct(look, other)) < StraightNorth ? other : new Vector3D(0, 1, 0);
    }

    /// <summary>The cosine of 3 degrees.</summary>
    private const double StraightNorth = 0.99863;

    /// <summary>How many greatest radii away a world with a measured shape is looked at from.</summary>
    private const double ShapeDistance = 6;

    /// <summary>A comfortable camera distance for looking at a body (and its main moons).</summary>
    private double ViewingDistance(CelestialBody body)
    {
        if (body is Star) return 4.0;
        if (body is Spacecraft) return 2 * Spacecraft.ClosestViewKm / AuKm;
        if (SmallWorldCatalog.TryGet(body.Id, out var world) && world.Shape is { } shape) return ShapeDistance * shape.GreatestRadiusKm / AuKm * Math.Max(1, _vm.Display.BodyScale);
        double radiusAu = body.RadiusKm / AuKm * Math.Max(1, _vm.Display.BodyScale);
        var bigMoons = body.Satellites.Where(m => m.RadiusKm >= 200).ToList();
        if (bigMoons.Count > 0)
        {
            double extent = bigMoons.Max(m => (m.Position - body.Position).Length);
            return Math.Max(extent * 2.6, radiusAu * 8);
        }
        if (body.Satellites.Count > 0)
        {
            double extent = body.Satellites.Min(m => (m.Position - body.Position).Length);
            return Math.Max(extent * 3, radiusAu * 8);
        }
        return Math.Max(radiusAu * 12, 2e-6);
    }

    public void ResetView()
    {
        if (_system is null || _viewport.Camera is not PerspectiveCamera cam) return;
        _zoomToward = null;
        _missions.CenteredByUser(_system.Sun);
        MakeOrigin(cam, _system.Sun);
        _worldDirty = true;
        var pos = new Point3D(0, -11, 7.5);
        CameraHelper.AnimateTo(cam, pos, new Point3D(0, 0, 0) - pos, new Vector3D(0, 0, 1), 700);
        _viewDirty = true;
    }

    // ------------------------------------------------------------------ snapshot diagnostic

    /// <summary>Completes when no globe map is being decoded. UI thread only.</summary>
    public Task WhenGlobesIdle() => _renderer.WhenGlobesIdle();

    /// <summary>Completes when no Sun picture is downloading or due. UI thread only.</summary>
    public Task WhenSunIdle() => _renderer.WhenSunIdle();

    /// <summary>Finds a body by name or JPL id.</summary>
    public CelestialBody? FindBody(string nameOrId) =>
        _system?.Find(nameOrId) ?? _system?.AllBodies.FirstOrDefault(b => b.Id == nameOrId);

    /// <summary>
    /// Snapshot camera: centres <paramref name="body"/> and places the camera, without animation, so that the body is
    /// <paramref name="heightFraction"/> of the view's height, looking along <paramref name="view"/>. A narrow field of view
    /// keeps the camera far away, so the visible hemisphere is nearly what a distant observer sees.
    /// </summary>
    /// <param name="distanceKm">From the middle of the body, instead of what the height asks for.</param>
    public void PlaceSnapshotCamera(CelestialBody body, SnapshotView view, double heightFraction, double fieldOfViewDeg, double? distanceKm = null)
    {
        if (_system is null || _viewport.Camera is not PerspectiveCamera cam) return;
        StopCameraAnimation(cam); // stop the start-up fly-in
        _missions.CenteredByUser(body);
        _renderer.SetOrigin(body);
        _vm.FocusName = body.Name;
        _system.Update(_vm.Clock.JulianDateTT);
        _renderer.SimulationUtc = _vm.Clock.Utc;

        Vector3D dir = view switch
        {
            SnapshotView.FromSun => ToVector(body.Position),
            SnapshotView.FromEarth => ToVector(body.Position - (_system.Find("Earth") ?? throw new InvalidOperationException("Earth not found")).Position),
            _ => new Vector3D(0, 11, -7.5), // the overview camera's direction
        };
        if (dir.LengthSquared == 0) throw new InvalidOperationException($"No view direction for {body.Name} ({view}).");
        dir.Normalize();

        double radiusAu = _renderer.GreatestKm(body) / AuKm * GlobeRenderer.DrawScale(body, _vm.Display.BodyScale);
        double width = Math.Max(1, _viewport.ActualWidth), height = Math.Max(1, _viewport.ActualHeight);
        double focal = width / 2 / Math.Tan(fieldOfViewDeg * Math.PI / 360); // WPF's FieldOfView is horizontal
        double distance = distanceKm / AuKm ?? 2 * radiusAu * focal / (heightFraction * height);
        cam.FieldOfView = fieldOfViewDeg;
        cam.Position = new Point3D(-dir.X * distance, -dir.Y * distance, -dir.Z * distance);
        cam.LookDirection = dir * distance;
        cam.UpDirection = UpFor(dir, new Vector3D(0, 1, 0));
        RefreshNow();
    }

    /// <summary>Recomputes positions and updates the scene and view now (not on the next frame).</summary>
    public void RefreshNow()
    {
        if (_system is null) return;
        _system.Update(_vm.Clock.JulianDateTT);
        _renderer.SimulationUtc = _vm.Clock.Utc;
        _renderer.UpdateWorld();
        _renderer.UpdateView();
        _missions.NotePath();
        _vm.Missions.RingNote = _ringNoteToCome = _renderer.Rings.Note;
        _vm.Missions.ShapeNote = _shapeNoteToCome = _renderer.ShapeNote;
        _worldDirty = _viewDirty = false;
    }

    /// <summary>
    /// Steps the clock <paramref name="steps"/> times by <paramref name="stepDays"/> and times the scene work of each step
    /// (<see cref="SceneRenderer.UpdateWorld"/> + <see cref="SceneRenderer.UpdateView"/>, and the mission camera if there is a mission; the
    /// ephemeris is not timed, nor what WPF does with the result).
    /// Returns the milliseconds of each step.
    /// </summary>
    public double[] Benchmark(int steps, double stepDays)
    {
        if (_system is null) throw new InvalidOperationException("The scene is not loaded.");
        var watch = new Stopwatch();
        var ms = new double[steps];
        for (int i = 0; i < steps; i++)
        {
            _vm.Clock.AddSeconds(stepDays * 86400);
            _system.Update(_vm.Clock.JulianDateTT);
            _renderer.SimulationUtc = _vm.Clock.Utc;
            watch.Restart();
            _missions.FollowClock();
            _renderer.UpdateWorld();
            _missions.Move(MinWorldInterval.TotalSeconds, bodiesMoved: true);
            _renderer.UpdateView();
            _missions.NotePath();
            ms[i] = watch.Elapsed.TotalMilliseconds;
        }
        _worldDirty = _viewDirty = false;
        return ms;
    }

    private static Vector3D ToVector(AstroCore.Astronomy.Vector3d v) => new(v.X, v.Y, v.Z);
}
