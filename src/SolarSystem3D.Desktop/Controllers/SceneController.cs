using System.ComponentModel;
using Avalonia;
using AstroCore.Astronomy;
using SolarSystem3D.App.Missions;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Diagnostics;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.SmallWorlds;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Desktop.Scene;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Controllers;

/// <summary>Runs the clock and moves the camera: what clicks, the wheel, drags and commands do. It knows no window, only places in the view, in units of the window.</summary>
internal sealed class SceneController
{
    private const double AuKm = GlobeGeometry.AuKm;
    /// <summary>The nearest that the eye comes to the middle of a body, in its radii as drawn: near enough to look around over the ground.</summary>
    public const double ClosestInRadii = 1.05;
    /// <summary>After a pause in the pictures, as when the window was dragged, the clock does not jump.</summary>
    private const double LongestStep = 0.25;
    internal const double FlySeconds = 0.7;
    private const double RecenterSeconds = 0.6, ZoomSeconds = 0.2;
    /// <summary>How many greatest radii away a world with a measured shape is looked at from.</summary>
    private const double ShapeDistance = 6;
    private static readonly ViewPose Overview = ViewPose.At(-90, Math.Atan2(7.5, 11) * 180 / Math.PI, Math.Sqrt(11 * 11 + 7.5 * 7.5) * AuKm);

    private readonly MainViewModel _vm;
    private readonly SceneContent _scene;
    private CelestialBody? _zoomToward; // the body clicked on, until the wheel goes there
    private CameraFlight? _flight;
    private ViewPose _flightEnd;
    private (double From, double To, double Elapsed)? _zoom;
    private double _turnX, _turnY; // how fast the view still turns by itself, in units of the window a second
    private double _worked;
    private int _frames;

    public SceneController(MainViewModel vm, SceneContent scene)
    {
        (_vm, _scene) = (vm, scene);
        Missions = new(new MissionStage(this, scene), vm);
        Sky = new(vm, scene, this);
        vm.FocusRequested += (_, body) => Focus(body);
        vm.LookRequested += (_, place) => LookAt(place);
        vm.ResetViewRequested += (_, _) => ResetView();
        vm.StarsToSearch = scene.Stars.Find;
        vm.CatalogsReloadRequested += async (_, _) => await ReloadSmallBodiesAsync();
        vm.PropertyChanged += OnViewModelChanged;
        vm.Clock.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(vm.Clock.Utc) && !vm.Clock.IsMovingOn) ResetLapse(); };
    }

    /// <summary>The camera while a mission is on.</summary>
    internal MissionCamera Missions { get; }

    /// <summary>The telescope, eclipses and planets before the Sun.</summary>
    internal SkyStage Sky { get; }

    /// <summary>How much lower than usual the messages of a mission are, for the two buttons above them.</summary>
    internal double MessageTop { get; set; }

    /// <summary>The camera moves by itself: it flies, zooms or turns on.</summary>
    public bool IsMoving => IsOnItsWay || _turnX != 0 || _turnY != 0 || Missions.IsFlying;

    /// <summary>It flies or zooms to a place that this app chose, and not the camera of the missions.</summary>
    internal bool IsOnItsWay => _flight is not null || _zoom is not null;

    /// <summary>Where it will be then, or is.</summary>
    internal ViewPose WhereItGoes => _flight is not null ? _flightEnd : _zoom is { } zoom ? _scene.Camera.Pose with { DistanceKm = zoom.To } : _scene.Camera.Pose;

    /// <summary>What the next turn of the wheel makes the middle of things.</summary>
    internal CelestialBody? ZoomToward { get => _zoomToward; set => _zoomToward = value; }

    /// <summary>The work for a picture in ms, on average since this was last asked.</summary>
    public double TakeWork()
    {
        double mean = _frames == 0 ? 0 : _worked / _frames;
        (_worked, _frames) = (0, 0);
        return mean;
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.SelectedPlace)) _scene.Stars.Selected = _vm.SelectedPlace;
        if (e.PropertyName != nameof(MainViewModel.SelectedBody)) return;
        _scene.Selected = _vm.SelectedBody;
        _zoomToward = _vm.SelectedBody;
    }

    // ------------------------------------------------------------------ loading

    /// <summary>Loads the catalogs, on another thread, and shows them.</summary>
    public async Task LoadAsync()
    {
        var store = _vm.Store;
        _ = SmallWorldCatalog.PrepareShapes(); // so that none keeps a picture waiting later
        var (system, report) = await Task.Run(() => (new SolarSystemFactory(store).Create(out var r), r));
        Attach(system, report);
    }

    internal void Attach(SolarSystem system, CatalogLoadReport report)
    {
        system.Update(_vm.Clock.JulianDateTT);
        _scene.Attach(system);
        _scene.Update(_vm.Clock.JulianDateTT);
        _vm.AttachSystem(system, report);
        ResetView();
    }

    /// <summary>Shows the catalogs that are in the store now. A view centered on a small body goes on with the new one in its place, or goes back to the Sun if there is none.</summary>
    internal async Task ReloadSmallBodiesAsync()
    {
        if (_scene.System is not { } system) return;
        var store = _vm.Store;
        List<Asteroid> asteroids;
        List<Comet> comets;
        try
        {
            (asteroids, comets) = await Task.Run(() =>
            {
                using var ra = store.Open(CatalogStore.AsteroidsFile, out _);
                var (read, _) = CatalogReader.ReadAsteroids(ra);
                using var rc = store.Open(CatalogStore.CometsFile, out _);
                return (read, CatalogReader.ReadComets(rc));
            });
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or KeyNotFoundException or FormatException)
        {
            _vm.CatalogStatus = $"The new catalogs could not be read, so the ones from before are still shown: {e.Message}";
            return;
        }
        if (_vm.SelectedBody is Asteroid or Comet) _vm.SelectedBody = null;
        ReplaceSmallBodies(asteroids.Cast<CelestialBody>().Concat(comets));
        _vm.CatalogStatus = $"{system.Moons.Count():N0} moons, {system.DwarfPlanets.Count()} dwarf planets, {asteroids.Count:N0} asteroids, {comets.Count:N0} comets" +
                            (store.HasDownloadedCopy(CatalogStore.AsteroidsFile) ? "  (downloaded from JPL)" : "  (built-in snapshot)");
    }

    /// <summary>
    /// Puts other asteroids and comets in place of those there are. A view centered on one of them goes on with the new one in its place, as the old one no longer moves with the clock, or goes back to
    /// the Sun if there is none.
    /// </summary>
    internal void ReplaceSmallBodies(IEnumerable<CelestialBody> bodies)
    {
        var system = _scene.System!;
        system.ReplaceSmallBodies(bodies);
        _vm.SearchAgain();
        if (_zoomToward is Asteroid or Comet) _zoomToward = system.Current(_zoomToward);
        bool gone = _scene.Origin is Asteroid or Comet && system.Current(_scene.Origin) is null;
        _scene.Attach(system);
        _vm.FocusName = _scene.Origin!.Name; // the new catalog can have another name for it
        if (gone) ResetView();
    }

    // ------------------------------------------------------------------ each picture

    /// <summary>Moves on to the next picture.</summary>
    public void Frame(TimeSpan since)
    {
        if (_scene.System is null) return;
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        double seconds = Math.Min(since.TotalSeconds, LongestStep);
        if (!Missions.ClockWaits)
        {
            var state = _vm.Missions.ShownState;
            _vm.Clock.Advance(TimeSpan.FromSeconds(seconds));
            if (_vm.Missions.ShownState != state) Missions.StateChangedByItself();
        }
        _lapse.Pass(seconds);
        AdvanceLapse();
        MoveCamera(seconds);
        UpdateBodies();
        Missions.FollowClock();
        Missions.Move(seconds, bodiesMoved: true);
        Missions.KeepAboveGround();
        Sky.Aim();
        _scene.Update();
        var drawn = (_scene.Origin, _scene.Camera.RadiusKm);
        // A body that is made larger pushes the camera before it: as far as the wheel lets it come, which is outside its equator and outside Earth's air. Beside a craft the mission's own camera sees to that.
        if (_flight is null && drawn.Origin is not Spacecraft && (drawn.Origin == _drawn.Body && drawn.RadiusKm > _drawn.RadiusKm || _scene.Camera.DistanceKm < 1.0001 * drawn.RadiusKm) && _scene.Camera.DistanceKm < ClosestKm)
        {
            _scene.Camera.DistanceKm = ClosestKm;
            _scene.Update();
        }
        _drawn = drawn;
        _pictureTime += since.TotalSeconds;
        Missions.NotePath();
        _vm.Missions.RingNote = _ringNote.At(_scene.RingNote, _pictureTime, NotesAtOnce);
        _vm.Missions.ShapeNote = _shapeNote.At(_scene.ShapeNote, _pictureTime, NotesAtOnce);
        _vm.Missions.ShadowNote = _shadowNote.At(_scene.ShadowNote, _pictureTime, NotesAtOnce);
        _vm.Missions.StarNote = _scene.Stars.Note;
        _vm.Missions.LapseNote = _lapse.Note;
        _vm.SetSunPicture(_scene.Sun.Status, _scene.Sun.Credit);
        UpdateStatus();
        _worked += System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        _frames++;
    }

    /// <summary>Moves the bodies to the clock's date.</summary>
    internal void UpdateBodies() => _scene.MoveBodies(_vm.Clock.JulianDateTT);

    private void MoveCamera(double seconds)
    {
        var camera = _scene.Camera;
        if (_flight is { } flight)
        {
            var pose = flight.Advance(seconds);
            camera.Place(pose.Position * AuKm, pose.Look, pose.Up);
            if (flight.IsDone) (_flight, camera.Pose) = (null, _flightEnd);
        }
        if (_zoom is { } zoom)
        {
            double done = Math.Min(1, (zoom.Elapsed + seconds) / ZoomSeconds);
            camera.DistanceKm = zoom.To + (zoom.From - zoom.To) * (1 - done) * (1 - done);
            _zoom = done < 1 ? zoom with { Elapsed = zoom.Elapsed + seconds } : null;
        }
        if (_turnX != 0 || _turnY != 0)
        {
            const double kept = 0.93, each = 0.02; // of the speed, after each so many seconds, as in the app for Windows
            double slowing = -Math.Log(kept) / each, left = Math.Exp(-slowing * seconds), goes = (1 - left) / slowing;
            TurnBy(_turnX * goes, _turnY * goes);
            (_turnX, _turnY) = (_turnX * left, _turnY * left);
            if (Math.Abs(_turnX) + Math.Abs(_turnY) < 2) (_turnX, _turnY) = (0, 0);
        }
    }

    private (CelestialBody? Body, double RadiusKm) _drawn;
    private double _pictureTime, _namesNoteSince;
    private string _namesNoteToCome = "";

    /// <summary>
    /// Says why there are no names of places when they are asked for: near the ground there is often none within the view, and it would look as if the choice had done nothing. The note goes at once
    /// when a name shows. It comes, or changes, only after a second, so that it does not flicker while the ground passes by.
    /// </summary>
    public void NoteNames((CelestialBody World, string Nearest)? without)
    {
        string wanted = without is var (world, nearest) && _vm.Missions is not { IsOn: true, NamesAskedFor: false } ? $"None of the names on {MissionFacts.Called(world)} is in view. The nearest is {nearest}." : "";
        if (wanted != _namesNoteToCome) (_namesNoteToCome, _namesNoteSince) = (wanted, _pictureTime);
        if (wanted == "" || _pictureTime - _namesNoteSince >= 1) _vm.Missions.NamesNote = wanted;
    }

    /// <summary>A note that comes, changes and goes only after a second, so that it does not flicker while a world turns or passes by.</summary>
    private sealed class LateNote
    {
        private string _shown = "", _toCome = "";
        private double _since;
        public string At(string wanted, double now, bool atOnce)
        {
            if (wanted != _toCome) (_toCome, _since) = (wanted, now);
            return _shown = atOnce || now - _since >= 1 ? wanted : _shown;
        }
    }
    private readonly LateNote _ringNote = new(), _shapeNote = new(), _shadowNote = new();

    /// <summary>For a picture that is saved: what has to be said is there from the first moment.</summary>
    internal bool NotesAtOnce { get; set; }

    // ------------------------------------------------------------------ the time lapse

    /// <summary>Holds a small world still, or the craft that go round it, while the clock runs too fast to show their turns.</summary>
    private readonly SceneLapse _lapse = new();

    /// <summary>A date was set: everything is shown where it was then, with nothing to make up for.</summary>
    internal void ResetLapse()
    {
        _lapse.Reset(_scene.System);
        _scene.HeldWorlds = _lapse.Held;
    }

    private void AdvanceLapse()
    {
        _lapse.Advance(_scene.System!, _vm.Clock, Missions.ClockWaits, _scene.Origin, body => _scene.Shapes.Any(s => s.Body == body));
        _scene.HeldWorlds = _lapse.Held;
    }

    /// <summary>The picture of this moment, with everything that is said about it, without moving anything on.</summary>
    internal void RefreshNow()
    {
        UpdateBodies();
        Sky.Aim();
        _scene.Update();
        Missions.NotePath();
        (_vm.Missions.RingNote, _vm.Missions.ShapeNote, _vm.Missions.ShadowNote) = (_scene.RingNote, _scene.ShapeNote, _scene.ShadowNote);
    }

    private void UpdateStatus()
    {
        double km = _scene.Camera.DistanceKm, au = km / AuKm;
        string d = km < 1 ? $"{1000 * km:N0} m" : km < 10 ? $"{km:F1} km" : au < 0.01 ? $"{km:N0} km" : $"{au:F3} AU";
        int moons = NameLayer.MoonsInView(_scene);
        string telescope = _vm.Display.Telescope > 1 ? $"   ·   telescope ×{_vm.TelescopeText}" : "";
        _vm.StatusText = $"Centered on {_scene.Origin!.Name}   ·   camera distance {d}{telescope}   ·   {moons} {(moons == 1 ? "moon" : "moons")} in view";
    }

    // ------------------------------------------------------------------ clicks and the wheel

    /// <summary>Selects what is there. The wheel then goes toward it. A star is meant only where no body is, and says what it is.</summary>
    public void Click(Point at)
    {
        if (Picker.At(_scene, at) is not { } body)
        {
            if (_scene.Stars.At(at) is { } place) _vm.SelectedPlace = place;
            return;
        }
        _vm.SelectedBody = body;
        _zoomToward = body; // also when it was already selected: clicking it again points the wheel back at it
    }

    /// <summary>Selects what is there and flies to it.</summary>
    public void DoubleClick(Point at)
    {
        if (Picker.At(_scene, at) is not { } body) return;
        _vm.SelectedBody = body;
        Focus(body);
    }

    /// <summary>
    /// Comes nearer (positive) or goes away. The first turn after a click makes the body clicked on the middle of things. What gets smaller by equal parts is the height over the ground, so that
    /// one comes down gently.
    /// </summary>
    /// <param name="notches">Of a mouse wheel; two fingers on a touch pad give parts of one.</param>
    public void Wheel(double notches)
    {
        if (notches == 0 || _scene.System is null) return;
        if (Sky.IsWatching) { Sky.Enlarge(notches); return; }
        var camera = _scene.Camera;
        if (_zoomToward is Spacecraft { HasPosition: false }) _zoomToward = null; // it is hidden, so there is nothing to go to
        if (_zoomToward is { } body && body != _scene.Origin)
        {
            MakeOrigin(body);
            FlyTo(StraightAt(Nearer(camera.DistanceKm, notches)), RecenterSeconds, atFullSpeed: true);
            return;
        }
        _zoomToward = null;
        if (Missions.ZoomFlight((int)Math.Round(notches * 120, MidpointRounding.AwayFromZero), ClosestKm / AuKm)) return;
        Missions.HandOver();
        if (_flight is not null)
        {
            FlyTo(_flightEnd with { DistanceKm = Nearer(_flightEnd.DistanceKm, notches) }, Math.Max(ZoomSeconds, FlySeconds / 2), atFullSpeed: true);
            return;
        }
        double to = Nearer(_zoom?.To ?? camera.DistanceKm, notches); // from where it is heading, so that quick turns add up
        if (to != camera.DistanceKm) _zoom = (camera.DistanceKm, to, 0);
    }

    /// <summary>Two fingers on a touch screen, or a pinch on a touch pad: at once, by a factor of the distance over the ground.</summary>
    public void Pinch(double factor)
    {
        if (!(factor > 0) || _scene.System is null) return;
        if (Sky.IsWatching) { Sky.Enlarge(-Math.Log(factor) / Math.Log(1 / WheelZoom.StepFactor)); return; }
        Take();
        _scene.Camera.DistanceKm = Nearer(_scene.Camera.DistanceKm, Math.Log(factor) / Math.Log(WheelZoom.StepFactor));
    }

    private double Nearer(double distance, double notches)
    {
        double ground = _scene.DrawnRadius(_scene.Origin!);
        return ground + WheelZoom.NewDistance(distance - ground, (int)Math.Round(notches * 120, MidpointRounding.AwayFromZero), ClosestKm - ground, WheelZoom.MaxDistanceAu * AuKm - ground);
    }

    private double ClosestKm => _scene.Origin is Spacecraft craft ? Missions.ClosestToCraftAu(craft) * AuKm : Math.Max(_scene.DrawnRadius(_scene.Origin!) * ClosestInRadii, 1e-3);

    // ------------------------------------------------------------------ drags and keys

    /// <summary>Goes round the body in the middle, as if turning it with the hand, by a way in the view. Slower near the ground.</summary>
    public void Turn(double dx, double dy)
    {
        Take();
        TurnBy(dx, dy);
    }

    private void TurnBy(double dx, double dy)
    {
        var camera = _scene.Camera;
        double height = camera.RadiusKm > 0 ? camera.DistanceKm / camera.RadiusKm - 1 : double.PositiveInfinity, degrees = Math.Min(0.35, 0.12 * height) / Sky.Slower;
        camera.Turn(dx * degrees, dy * degrees);
    }

    /// <summary>Turns on by itself, slower and slower.</summary>
    /// <param name="x">In units of the window a second, added to what there is.</param>
    public void TurnOn(double x, double y)
    {
        Missions.HandOver();
        Sky.LetGo();
        _flight = null;
        (_turnX, _turnY) = (_turnX + x, _turnY + y);
    }

    /// <summary>The picture goes along with the mouse; near the ground one looks around.</summary>
    public void Slide(double dx, double dy)
    {
        Take();
        _scene.Camera.Slide(dx * _scene.DotsPerPixel, dy * _scene.DotsPerPixel);
    }

    /// <summary>A button or a finger is down in the view, or none any more. The camera of a mission waits meanwhile: this can be a click or a drag.</summary>
    public void Press() => Missions.Press();
    public void Release() => Missions.Release();

    /// <summary>The camera is the user's.</summary>
    private void Take()
    {
        Freeze();
        Sky.LetGo();
        Missions.HandOver();
    }

    /// <summary>Stops where the camera is now.</summary>
    public void Freeze()
    {
        (_flight, _zoom) = (null, null);
        (_turnX, _turnY) = (0, 0);
    }

    // ------------------------------------------------------------------ flights

    /// <summary>Puts a body in the middle and flies to where it is seen well.</summary>
    public void Focus(CelestialBody body)
    {
        if (_scene.System is null) return;
        if (body is Spacecraft)
        {
            _vm.Missions.RideAlongCommand.Execute(null); // its own view, which also knows where to look while it is hidden
            return;
        }
        MakeOrigin(body);
        FlyTo(StraightAt(ViewingDistanceKm(body)), FlySeconds);
    }

    /// <summary>Flies to where all the planets as far as Saturn are in view.</summary>
    public void ResetView()
    {
        if (_scene.System is not { } system) return;
        MakeOrigin(system.Sun);
        FlyTo(Overview, FlySeconds);
    }

    /// <summary>Flies round the body in the middle to one side of it, at the same distance; from there already, to the opposite side.</summary>
    /// <param name="side">The way out to that side, along an axis of the ecliptic.</param>
    public void LookFrom(Vector3d side)
    {
        if (_scene.System is null) return;
        if (Sky.IsWatching) Sky.Leave(goBack: true); // the sides are those of the body in the middle, and there one looks away from it
        double distance = _zoom?.To ?? (_flight is null ? _scene.Camera.DistanceKm : _flightEnd.DistanceKm);
        var now = _flight is null ? _scene.Camera.Pose : _flightEnd;
        ViewPose From(Vector3d way) => ViewPose.At(Math.Abs(way.Z) > 0.5 ? now.Longitude : Math.Atan2(way.Y, way.X) * 180 / Math.PI, Math.Asin(way.Z) * 180 / Math.PI, distance);
        var end = From(side);
        if (IsThere(now, end)) end = From(-side);
        Take();
        FlyTo(end, FlySeconds);

        static bool IsThere(ViewPose a, ViewPose b) =>
            Math.Abs(a.Latitude - b.Latitude) < 0.5 && (Math.Abs(b.Latitude) > 89 || Math.Abs(Math.IEEERemainder(a.Longitude - b.Longitude, 360)) < 0.5) && (a.Look - b.Look).Length < 0.01;
    }

    /// <summary>
    /// Turns the view to a star or another place in the sky, round the body in the middle, and turns the stars on if they are off. The body is then a little beside or under the place; if it is so
    /// near that it would cover it, the camera goes farther away.
    /// </summary>
    public void LookAt(SkyPlace place)
    {
        const double beside = 4, widest = 4; // in degrees
        if (_scene.System is null) return;
        if (Sky.IsWatching) Sky.Leave(goBack: true);
        (_vm.Display.ShowStars, _vm.Display.Telescope) = (true, 1);
        if (_scene.Stars.WayTo(place) is not { } way) return;
        double radius = _scene.DrawnRadius(_scene.Origin!), distance = Math.Max(WhereItGoes.DistanceKm, radius / Math.Sin(widest * Math.PI / 180));
        double off = beside + Math.Asin(radius / distance) * 180 / Math.PI, latitude = -Math.Asin(Math.Clamp(way.Z, -1, 1)) * 180 / Math.PI;
        Take();
        FlyTo(ViewPose.At(Math.Atan2(-way.Y, -way.X) * 180 / Math.PI, latitude > 0 ? latitude - off : latitude + off, distance), FlySeconds);
    }

    /// <summary>The camera is at once where it flies to.</summary>
    internal void Arrive()
    {
        if (_flight is not null) _scene.Camera.Pose = _flightEnd;
        if (_zoom is { } zoom) _scene.Camera.DistanceKm = zoom.To;
        Freeze();
    }

    /// <summary>For a picture: at once straight at a body, from one of three sides, from a distance or from where it fills a part of the view's height.</summary>
    internal void PlaceCamera(CelestialBody body, SnapshotView view, double heightFraction, double fieldOfView, double? distanceKm)
    {
        MakeOrigin(body);
        _scene.Update(_vm.Clock.JulianDateTT);
        var camera = _scene.Camera;
        var way = view switch
        {
            SnapshotView.FromSun => body.Position,
            SnapshotView.FromEarth => body.Position - _scene.System!.Find("Earth")!.Position,
            _ => new(0, 11, -7.5), // that of the overview
        };
        if (way.Length == 0) throw new ArgumentException($"There is no way to look at {body.Name} like that ({view}).");
        way = way.Normalized();
        camera.FieldOfView = fieldOfView;
        double dots = camera.Width / 2.0 / Math.Tan(fieldOfView * Math.PI / 360);
        camera.Pose = ViewPose.At(Math.Atan2(-way.Y, -way.X) * 180 / Math.PI, Math.Asin(-way.Z) * 180 / Math.PI, distanceKm ?? 2 * _scene.DrawnRadius(body) * dots / (heightFraction * camera.Height));
    }

    internal void MakeOrigin(CelestialBody body)
    {
        _zoomToward = null;
        Missions.CenteredByUser(body);
        CenterOn(body);
    }

    /// <summary>Puts a body in the middle. Nothing visibly moves; a move of the camera that is still going on stops.</summary>
    /// <param name="update">False leaves the bodies where they were last, though the clock may have moved on.</param>
    internal void CenterOn(CelestialBody body, bool update = true)
    {
        Freeze();
        Sky.Centering(body);
        _scene.SetOrigin(body);
        _vm.FocusName = body.Name;
        Missions.ChooseFrame();
        if (update) UpdateBodies();
    }

    /// <summary>From the side where one looks from now, straight at the body in the middle.</summary>
    private ViewPose StraightAt(double distanceKm)
    {
        var camera = _scene.Camera;
        var from = -camera.LookKm;
        bool above = Math.Abs(from.X) + Math.Abs(from.Y) < 1e-9; // then any longitude would do
        return ViewPose.At(above ? camera.Longitude : Math.Atan2(from.Y, from.X) * 180 / Math.PI, Math.Asin(Math.Clamp(from.Z, -1, 1)) * 180 / Math.PI, distanceKm);
    }

    /// <summary>The same to a view given in AU.</summary>
    internal void FlyTo(CameraPose end, double seconds)
    {
        var camera = _scene.Camera;
        var now = camera.Pose;
        camera.Place(end.Position * AuKm, end.Look, end.Up);
        var there = camera.Pose;
        camera.Pose = now;
        FlyTo(there, seconds);
    }

    internal void FlyTo(ViewPose end, double seconds, bool atFullSpeed = false)
    {
        var camera = _scene.Camera;
        CameraPose Now() => new(camera.EyeKm / AuKm, camera.LookKm * (camera.DistanceKm / AuKm), camera.UpKm);
        var (from, pose) = (Now(), camera.Pose);
        camera.Pose = end;
        var to = Now();
        camera.Pose = pose;
        (_flight, _flightEnd) = (new(from, to, seconds, atFullSpeed: atFullSpeed), end);
    }

    /// <summary>A comfortable distance for looking at a body, and its main moons.</summary>
    internal double ViewingDistanceKm(CelestialBody body)
    {
        if (body is Star) return 4 * AuKm;
        double larger = Math.Max(1, _vm.Display.BodyScale), radius = body.RadiusKm * larger;
        if (SmallWorldCatalog.TryGet(body.Id, out var world) && world.Shape is { } shape) return ShapeDistance * shape.GreatestRadiusKm * larger;
        double Far(CelestialBody moon) => (moon.Position - body.Position).Length * AuKm;
        var large = body.Satellites.Where(m => m.RadiusKm >= 200).ToList();
        if (large.Count > 0) return Math.Max(large.Max(Far) * 2.6, radius * 8);
        if (body.Satellites.Count > 0) return Math.Max(body.Satellites.Min(Far) * 3, radius * 8);
        return Math.Max(radius * 12, 2e-6 * AuKm);
    }
}
