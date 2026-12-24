using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using SolarSystem3D.Core;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Sun;
using SolarSystem3D.Core.Viewing;
using static SolarSystem3D.App.Rendering.Palette;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// Builds and updates the 3D scene. Scene coordinates are AU in the J2000 ecliptic frame, shifted so that
/// the current <see cref="Origin"/> body sits at (0,0,0) — this keeps precision when zoomed in on a moon
/// and lets the camera follow a planet while time runs.
/// </summary>
public sealed class SceneRenderer
{
    private const double AuKm = 149_597_870.7;
    private static readonly double[] GridRadii = { 1, 2, 3, 5, 10, 20, 30, 40, 50, 100 };

    private readonly HelixViewport3D _viewport;
    private readonly LabelOverlay _labels;
    private readonly DisplayOptions _options;
    private readonly OrbitCache _orbitCache = new();
    private SolarSystem? _system;

    // Bodies drawn as true-scale (optionally exaggerated) spheres.
    private readonly MeshGeometry3D _sphereHi = MeshFactory.UnitSphere(48, 24);
    private readonly MeshGeometry3D _sphereLo = MeshFactory.UnitSphere(16, 10);
    private readonly MeshGeometry3D _sphereFine = MeshFactory.UnitSphere(180, 90); // for the few moons that look large
    private readonly Model3DGroup _sceneGroup = new();
    private readonly Model3DGroup _majorSpheres = new();
    private readonly Model3DGroup _moonSpheres = new();
    private readonly Dictionary<CelestialBody, GeometryModel3D> _spheres = new();
    private readonly GlobeRenderer _globes;
    private readonly ShapeRenderer _shapes = new();
    private readonly SunGlobe _sun;
    private readonly MissionRenderer _mission;
    /// <summary>Holds the Sun's edge-darkening disk; kept the last visual of the viewport (see <see cref="UpdateSun"/>).</summary>
    private readonly ModelVisual3D _sunDiskVisual = new();
    private readonly bool _drawGlobes;
    private GeometryModel3D? _rings;
    private Planet? _ringedPlanet;
    private readonly PointLight _sunLight = new(Colors.White, new Point3D());

    // Screen-space markers.
    private readonly QuickPoints _sunMarker = new() { Color = Color.FromRgb(255, 220, 90), Size = 9 };
    private readonly QuickPoints _dwarfMarkers = new() { Color = DwarfMarker, Size = 4.5 };
    private readonly QuickPoints _moonMarkers = new() { Color = MoonMarker, Size = 3.5 };
    private readonly QuickPoints _cometMarkers = new() { Color = CometMarker, Size = 2.5 };
    private readonly QuickPoints _passedMarkers = new() { Color = SmallBodyLabel, Size = PassedMarkerSize };
    private readonly QuickPoints _originMarker = new(); // an asteroid or a comet in the middle of the view
    private readonly Dictionary<Planet, QuickPoints> _planetMarkers = new();
    private readonly Dictionary<AsteroidGroup, QuickPoints> _asteroidMarkers = new();

    // Orbit and grid lines.
    private readonly Dictionary<Planet, ThinLines> _planetOrbits = new();
    private readonly ThinLines _dwarfOrbits = new() { Color = DwarfOrbit, Thickness = 1 };
    private readonly ThinLines _moonOrbits = new() { Color = MoonOrbit, Thickness = 1 };
    private readonly ThinLines _asteroidOrbits = new() { Color = AsteroidOrbit, Thickness = 0.8 };
    private readonly ThinLines _cometOrbits = new() { Color = CometOrbit, Thickness = 0.8 };
    private readonly ThinLines _selectedOrbit = new() { Color = Selection, Thickness = 1.6 };
    private readonly ThinLines _grid = new() { Color = Grid, Thickness = 0.8 };

    // Pre-sorted body lists.
    private readonly Dictionary<AsteroidGroup, List<Asteroid>> _asteroidGroups = new();
    private List<Asteroid> _asteroidsByBrightness = new();
    private List<Comet> _orbitComets = new();
    private List<Comet> _labelComets = new();
    private readonly List<NaturalSatellite> _visibleMoons = new();
    private string _moonOrbitSignature = "";
    private int _worldVersion;
    private double _layersJd = double.NaN;
    private bool _layersDirty = true;
    private readonly System.Diagnostics.Stopwatch _sinceSmallBodies = System.Diagnostics.Stopwatch.StartNew();
    private readonly Dictionary<CelestialBody, double> _orbitBuiltJd = new();

    /// <param name="drawGlobes">False draws every body as a plain ball (the <c>--no-globes</c> performance baseline).</param>
    /// <param name="sunPictures">Fetches the Sun's white-light pictures; null shows the plain Sun only.</param>
    public SceneRenderer(HelixViewport3D viewport, LabelOverlay labels, DisplayOptions options, bool drawGlobes = true,
        SunPictureService? sunPictures = null)
    {
        _viewport = viewport;
        _labels = labels;
        _options = options;
        _drawGlobes = drawGlobes;
        _options.PropertyChanged += (_, _) => _layersDirty = true;
        _globes = new GlobeRenderer(viewport);
        _globes.MapApplied += (_, _) => GlobeMapApplied?.Invoke(this, EventArgs.Empty);
        _shapes.MapApplied += (_, _) => GlobeMapApplied?.Invoke(this, EventArgs.Empty);
        _sun = new SunGlobe(sunPictures, viewport.Dispatcher, m => { if (_system?.Sun is { } s) _globes.SetPicture(s, m); });
        _sun.Changed += (_, _) => SunPictureChanged?.Invoke(this, EventArgs.Empty);

        _sceneGroup.Children.Add(new AmbientLight(Color.FromRgb(36, 36, 44)));
        _sceneGroup.Children.Add(_sunLight);
        _sceneGroup.Children.Add(_majorSpheres);
        _sceneGroup.Children.Add(_moonSpheres);

        _viewport.Children.Add(new ModelVisual3D { Content = _sceneGroup });
        _viewport.Children.Add(_grid);
        foreach (var v in new Visual3D[] { _dwarfOrbits, _moonOrbits, _asteroidOrbits, _cometOrbits, _selectedOrbit })
            _viewport.Children.Add(v);
        foreach (AsteroidGroup g in Enum.GetValues<AsteroidGroup>())
        {
            var pv = new QuickPoints { Color = ColorOf(g), Size = 2 };
            _asteroidMarkers[g] = pv;
            _asteroidGroups[g] = new List<Asteroid>();
            _viewport.Children.Add(pv);
        }
        foreach (var v in new Visual3D[] { _cometMarkers, _moonMarkers, _passedMarkers, _originMarker, _dwarfMarkers, _sunMarker })
            _viewport.Children.Add(v);
        _mission = new MissionRenderer(viewport); // before the Sun's disk, which UpdateSun keeps last
    }

    public CelestialBody? Origin { get; private set; }
    public CelestialBody? Selected
    {
        get => _selected;
        set { _selected = value; _layersDirty = true; }
    }
    private CelestialBody? _selected;
    public IReadOnlyCollection<NaturalSatellite> VisibleMoons => _visibleMoons;

    // ------------------------------------------------------------------ mission

    /// <summary>
    /// Shows a spacecraft with its marker, name and path, instead of any shown before, and has it move with the clock
    /// (<see cref="SolarSystem.Craft"/>). It can then be clicked, selected and made the origin. Nothing of it shows on dates when
    /// <see cref="Spacecraft.HasPosition"/> is false. The next <see cref="UpdateWorld"/> and <see cref="UpdateView"/> draw it.
    /// <para>
    /// If the scene is centered on the spacecraft shown before, it is centered on this one instead, and the camera keeps its place beside it.
    /// The selection is not changed: a spacecraft no longer shown gets no ring, so select another body.
    /// </para>
    /// </summary>
    /// <param name="landing">The landing of the craft, or null if it does not land.</param>
    /// <param name="others">The mission's other craft (<see cref="SolarSystem.OtherCraft"/>): each with its marker, name and a thin path, but not followed.</param>
    public void ShowMission(Spacecraft craft, PathFrame frame, LandingView? landing = null, IReadOnlyList<Spacecraft>? others = null)
    {
        _landing = landing;
        if (_system is null) throw new InvalidOperationException("The scene is not loaded.");
        _system.Craft = craft;
        _system.OtherCraft = others ?? [];
        if (Origin is Spacecraft) Origin = craft; // the one before stands still from now on
        _layersDirty = true; // Halley's Comet has another orbit during a mission to it
        _mission.Show(craft, frame, landing, others);
    }

    /// <summary>
    /// The orbits to draw in the view of the whole path while a craft is in orbit for years (<see cref="MissionRenderer.Orbits"/>), or null for the usual
    /// lines. Changing it moves neither the craft nor the camera.
    /// </summary>
    public (Spacecraft Craft, OrbitFrame Frame, PathExtent Extent)? MissionOrbits
    {
        get => _mission.Orbits;
        set => _mission.Orbits = value;
    }

    /// <summary>Where the path is seen from. Changing it moves neither the craft nor the camera.</summary>
    public PathFrame MissionFrame
    {
        get => _mission.Frame;
        set => _mission.Frame = value;
    }

    /// <summary>
    /// The Horizons id of the body the path is drawn around now: "10" for the Sun, or the planet being passed. Null while no path shows.
    /// </summary>
    public string? MissionFrameBodyId => _mission.FrameBodyId;

    /// <summary>Whether the path is drawn over the turning ground of the planet that the craft lands on.</summary>
    public bool MissionTurnsWithTheGround => _mission.TurnsWithTheGround;

    /// <summary>Whether a part of the path that was still being worked out is ready, so that <see cref="UpdateView"/> draws it.</summary>
    public bool MissionHasMoreToDraw => _mission.HasMoreToDraw;

    /// <summary>
    /// The ids of the asteroids that the mission passes about now (<see cref="MissionSession.AsteroidsToShow"/>). Each shows with its name, whatever the switches for
    /// asteroids say: as a small plain ball, or where that would be smaller than a dot, as a dot. Takes effect at the next <see cref="UpdateWorld"/>.
    /// </summary>
    public IReadOnlyList<string> MissionAsteroids { get; set; } = [];

    /// <summary>Those of them that are drawn now, and one with a measured shape in the middle of the view, also without a mission. A catalog that is loaded again has new ones.</summary>
    private IReadOnlyList<CelestialBody> _shownAsteroids = [];

    /// <summary>
    /// The asteroids and comets that the camera can be near: those passed, and the one in the middle of the view. They are left out of the layers of all of them. Those are drawn
    /// from the Sun, and WPF rounds every corner to single precision, some 36 km in the asteroid belt: from nearby, a dot there is torn into triangles that jump about.
    /// </summary>
    private IReadOnlyList<CelestialBody> _drawnApart = [];

    /// <summary>As a dwarf planet's dot: several times the size of the other asteroids', 2.</summary>
    private const double PassedMarkerSize = 4.5;

    internal (bool Ball, bool Dot) AsteroidShown(CelestialBody asteroid) =>
        (_spheres.TryGetValue(asteroid, out var ball) && _majorSpheres.Children.Contains(ball), _passedMarkers.Points.Contains(ToScene(asteroid)));

    /// <summary>The lines of the comets' orbits as drawn: pairs of ends.</summary>
    internal Point3DCollection CometOrbitLines => _cometOrbits.Points;

    /// <summary>The width of the map that a globe shows now, or 0 while it is plain.</summary>
    internal Material? MaterialShown(CelestialBody body) => _globes.MaterialShown(body);
    internal int MapWidthShown(CelestialBody body) => _globes.MapWidthShown(body);

    internal bool IsAmongTheSmallDots(CelestialBody body) => _asteroidMarkers.Values.Append(_cometMarkers).Any(m => m.Points.Contains(HelioPoint(body)));

    /// <summary>Takes the spacecraft and its path away. If it is the origin or selected, choose another origin and selection first.</summary>
    public void HideMission()
    {
        if (_system is not null) (_system.Craft, _system.OtherCraft) = (null, []);
        _landing = null;
        MissionAsteroids = [];
        _layersDirty = true;
        _mission.Hide();
    }

    /// <summary>Where the spacecraft's marker is on screen since the last <see cref="UpdateView"/>, or null while it is hidden.</summary>
    internal Point? CraftMarker { get; private set; }

    /// <summary>Where the markers of the mission's other craft are on screen since the last <see cref="UpdateView"/>, for those in view.</summary>
    internal IReadOnlyList<Point> OtherCraftMarkers { get; private set; } = [];
    internal MissionRenderer Mission => _mission;
    internal IEnumerable<string> LabelTexts => _labels.Texts;

    /// <summary>Where the mark of the place that the spacecraft will land on is on screen, or null without one.</summary>
    internal Point? LandingPlaceMarker { get; private set; }

    /// <summary>What to say about a globe in view that partly has no picture (<see cref="GlobeRenderer.BlackAreasInView"/>), or nothing.</summary>
    public string MapNote => _shapes.MissingNote != "" ? _shapes.MissingNote : _globes.BlackAreasInView?.MissingNote ?? "";

    /// <summary>With feature names on: the large globe in view of which none has a place there, and the named feature nearest to the point under the camera. Null if there are names, or no such globe.</summary>
    public (CelestialBody World, string Nearest)? WithoutNames => _globes.WithoutNames;

    private LandingView? _landing;

    private void UpdateMission()
    {
        if (_system is null || _viewport.Camera is not PerspectiveCamera camera) return;
        var proj = new Projector(camera, _viewport.ActualWidth, _viewport.ActualHeight);
        _mission.Update(_system.JulianDateTT, Origin?.Position ?? Vector3d.Zero,
            new PathView(new Vector3d(proj.Eye.X, proj.Eye.Y, proj.Eye.Z), proj.PixelsPerRadian));
    }

    /// <summary>Where the spacecraft's marker is on screen, or null if it has no position, is out of view, or is behind a ball.</summary>
    private Point? CraftOnScreen(Projector proj, List<(CelestialBody Body, Sphere Ball)> occluders) => CraftOnScreen(proj, occluders, _system?.Craft);

    /// <summary>The same for any of the mission's craft. Nothing is shown of one that has no position: before its path, or while another craft carries it.</summary>
    private Point? CraftOnScreen(Projector proj, List<(CelestialBody Body, Sphere Ball)> occluders, Spacecraft? craft)
    {
        if (craft is not { HasPosition: true }) return null;
        if (craft.IsLanded) return GroundOnScreen(proj, occluders, craft.Landing!);
        // Galileo's probe sinks below Jupiter's cloud tops, just inside the globe as it is drawn. Its marker shows as long as the cloud tops straight above it do.
        if (CloudTopsAbove(craft) is { } above)
            return !IsBehind(proj, occluders, above, craft.Landing) && proj.TryProject(ToScene(craft), out var at) && proj.IsOnScreen(at) ? at : null;
        return OnScreen(proj, occluders, ToScene(craft), craft.Landing);
    }

    /// <summary>
    /// The point of the globe's surface straight above a craft that has sunk a little way into a planet with no ground, or null: for any other craft, for one still outside, and with the
    /// planet drawn too large.
    /// </summary>
    private Point3D? CloudTopsAbove(Spacecraft craft)
    {
        if (craft.Landing is not { HasGround: false } site || _system!.MajorBodies.FirstOrDefault(b => b.Id == site.BodyId) is not { } planet || GlobeRenderer.DrawScale(planet, _options.BodyScale) > 1.001) return null;
        double height = SurfaceHeight.Km(planet, craft.Position, SimulationUtc);
        return height < 0 ? ToScene(craft.Position + (craft.Position - planet.Position).Normalized() * (-height / AuKm)) : null;
    }

    /// <summary>Where a point of the scene is on screen, or null if it is out of view or behind a ball.</summary>
    /// <param name="near">
    /// A landing place that the point is at, or may be near: the planet there hides everything round its edge, down to the ground. (A name may shine through
    /// a ball that it belongs to, so the usual rule does not hide what is just above the surface.)
    /// </param>
    private Point? OnScreen(Projector proj, List<(CelestialBody Body, Sphere Ball)> occluders, Point3D p, LandingSite? near) =>
        proj.TryProject(p, out var screen) && proj.IsOnScreen(screen) && !IsBehind(proj, occluders, p, near) ? screen : null;

    /// <summary>Whether a point of the scene is behind a ball, seen from the camera.</summary>
    /// <param name="near">As for <see cref="OnScreen"/>.</param>
    private bool IsBehind(Projector proj, List<(CelestialBody Body, Sphere Ball)> occluders, Point3D p, LandingSite? near)
    {
        var (eye, point) = (new Vector3d(proj.Eye.X, proj.Eye.Y, proj.Eye.Z), new Vector3d(p.X, p.Y, p.Z));
        foreach (var (body, ball) in occluders)
        {
            // A globe shows only from outside. With "Body size" far above 1 the camera can be inside one, as near Titan inside Saturn: that hides nothing.
            if (IsInside(eye, body, ball)) continue;
            bool hidden;
            if (_shapes.IsBetween(body, proj.Eye, p, onTheGround: body.Id == near?.BodyId) is { } between)
            {
                if (between) return true;
                continue;
            }
            if (body.Id == near?.BodyId && GlobeCatalog.TryGet(body.Id, out var ground))
            {
                var drawn = ball with { Radius = ground.EquatorialKm / AuKm * GlobeRenderer.DrawScale(body, _options.BodyScale) };
                hidden = Occlusion.IsOverTheHorizon(eye, point, drawn, near.AxesAt(_system!.JulianDateTT) * new Vector3d(0, 0, 1), ground.PolarRatio);
            }
            else
            {
                // A globe is flattened, and a craft passing over its pole is not behind it.
                var (pole, polarRatio) = _globes.OrientationOf(body) is { } orientation && GlobeCatalog.TryGet(body.Id, out var spec) ? (orientation * new Vector3d(0, 0, 1), spec.PolarRatio) : (new Vector3d(0, 0, 1), 1);
                // However low it flies: a balloon 53 km above Venus is hidden as soon as it is round the edge. Only a planet drawn too large does not hide a craft that is inside it.
                hidden = GlobeRenderer.DrawScale(body, _options.BodyScale) > 1.001 && IsInside(point, body, ball)
                    ? Occlusion.IsHidden(eye, point, ball, pole, polarRatio)
                    : Occlusion.IsOverTheHorizon(eye, point, ball, pole, polarRatio);
            }
            if (hidden) return true;
        }
        return false;
    }

    /// <summary>Whether a point is inside a ball as it is drawn: a globe flattened at its poles, or a round ball.</summary>
    private bool IsInside(Vector3d point, CelestialBody body, Sphere ball)
    {
        var offset = point - ball.Centre;
        if (_globes.OrientationOf(body) is { } orientation && GlobeCatalog.TryGet(body.Id, out var spec))
        {
            var pole = orientation * new Vector3d(0, 0, 1);
            offset += pole * (Vector3d.Dot(offset, pole) * (1 / spec.PolarRatio - 1));
        }
        return offset.Length < ball.Radius;
    }

    /// <summary>
    /// Where a landing place is on screen, or null if it is out of view, round the edge of its planet, or behind another ball. It is on the ground of the
    /// planet as that is drawn, also with "Body size" above 1.
    /// </summary>
    private Point? GroundOnScreen(Projector proj, List<(CelestialBody Body, Sphere Ball)> occluders, LandingSite site)
    {
        if (BodyOf(site) is not { } planet) return null;
        double scale = GlobeRenderer.DrawScale(planet, _options.BodyScale);
        double jd = HeldWorlds.FirstOrDefault(h => h.Id == site.BodyId) is { Id: not null } held ? AstroTime.ToJulianDayTT(held.Utc) : _system!.JulianDateTT; // as the world is shown turned
        return OnScreen(proj, occluders, ToScene(planet.Position + site.FromCenterAt(jd, scale)), site);
    }

    /// <summary>The planet, moon or small world of a landing place.</summary>
    private CelestialBody? BodyOf(LandingSite site) => BodyWith(site.BodyId);

    private CelestialBody? BodyWith(string? id) => _system!.MajorBodies.FirstOrDefault(b => b.Id == id) ?? _system.PassedSmallBodies.FirstOrDefault(b => b.Id == id);

    /// <summary>
    /// Whether the marker of a craft that is not followed would lie on the planet or moon that the craft is at, where that looks no larger than the marker: a lander left behind weeks ago. Its ring and
    /// name would take the place of the planet's own, and the planet is what there is to see from there.
    /// </summary>
    private bool CoversItsWorld(Projector proj, Spacecraft craft, Point at)
    {
        double jd = _system!.JulianDateTT;
        string? id = craft.IsLanded ? craft.Landing!.BodyId : craft.Track.Covers(jd) ? craft.Track.CenterIdAt(jd) : null;
        if (id is null || BodyWith(id) is not { } world || world is Star) return false;
        var p = ToScene(world);
        return proj.PixelSize(2 * world.RadiusKm / AuKm * GlobeRenderer.DrawScale(world, _options.BodyScale), p) < LostWorldPx && proj.TryProject(p, out var middle) && (middle - at).Length < LostWorldPx;
    }

    private const double LostWorldPx = 24;

    /// <summary>Where to mark the place that the craft will land on, or null: only while it comes in, not where its planet looks small, and not on a planet with no ground.</summary>
    private Point? LandingPlaceOnScreen(Projector proj, List<(CelestialBody Body, Sphere Ball)> occluders)
    {
        if (_landing is null || !_landing.IsComingDown(_system!.JulianDateTT) || _system.Craft is not { Lands: true, Landing: { } site }) return null;
        return occluders.Any(o => o.Body.Id == site.BodyId && proj.PixelSize(_shapes.Contains(o.Body) ? 2 * _shapes.GreatestKm(o.Body) / AuKm : 2 * o.Ball.Radius, new Point3D(o.Ball.Centre.X, o.Ball.Centre.Y, o.Ball.Centre.Z)) >= GlobeThresholds.NamesPx)
            ? GroundOnScreen(proj, occluders, site) : null;
    }

    /// <summary>
    /// Whether the craft comes in from the left, as seen on the screen: the pin is to its right. When the two are nearly one above the other, the whole way down
    /// decides, so that the answer stays the same at the end.
    /// </summary>
    private bool ComesFromLeft(Projector proj, Spacecraft craft, Point? marker, Point pin)
    {
        if (marker is { } m && Math.Abs(pin.X - m.X) > 10) return pin.X > m.X;
        var way = _landing!.IncomingAt(_system!.JulianDateTT) * 0.01;
        var at = ToScene(craft);
        return proj.TryProject(at, out var now) && proj.TryProject(at + new Vector3D(way.X, way.Y, way.Z), out var later) && later.X > now.X;
    }

    // ------------------------------------------------------------------

    /// <summary>The simulation instant (UTC) that globes are oriented for; set beside every ephemeris update.</summary>
    public DateTime SimulationUtc { get; set; }

    /// <summary>Completes when no globe map is being decoded. UI thread only.</summary>
    public Task WhenGlobesIdle() => Task.WhenAll(_globes.WhenIdle(), _shapes.WhenIdle());

    /// <summary>Raised when a globe's map has been applied, so the view can be refreshed (a larger map may now be due).</summary>
    public event EventHandler? GlobeMapApplied;

    /// <summary>The Sun's "Sun picture" info row, or null while a picture downloads (the row is then left out).</summary>
    public string? SunStatusText => _sun.StatusText;

    /// <summary>The credit of the Sun picture shown, or "" when the plain Sun shows.</summary>
    public string SunCredit => _sun.Credit;

    /// <summary>Raised on the UI thread when <see cref="SunStatusText"/> or <see cref="SunCredit"/> changed.</summary>
    public event EventHandler? SunPictureChanged;

    /// <summary>Completes when no Sun picture is downloading or due. UI thread only.</summary>
    public Task WhenSunIdle() => _sun.WhenIdle();

    /// <summary>Scene position of a heliocentric vector relative to the current origin.</summary>
    public Point3D ToScene(Vector3d helio)
    {
        var o = Origin?.Position ?? Vector3d.Zero;
        return new Point3D(helio.X - o.X, helio.Y - o.Y, helio.Z - o.Z);
    }

    public Point3D ToScene(CelestialBody body) => ToScene(body.Position);

    /// <summary>Changes the body at the scene origin. Returns the scene-space shift that was applied.</summary>
    public Vector3D SetOrigin(CelestialBody body)
    {
        var before = Origin?.Position ?? Vector3d.Zero;
        Origin = body;
        var d = before - body.Position;
        return new Vector3D(d.X, d.Y, d.Z);
    }

    /// <summary>Recreates per-body visuals after the set of bodies changed.</summary>
    public void Rebuild(SolarSystem system)
    {
        _system = system;
        Origin ??= system.Sun;
        _orbitCache.Clear();
        _orbitComets = new List<Comet>();
        _orbitBuiltJd.Clear();
        _layersDirty = true;

        _majorSpheres.Children.Clear();
        _moonSpheres.Children.Clear();
        _spheres.Clear();
        _globes.Clear();
        _shapes.Clear();
        foreach (var pm in _planetMarkers.Values) _viewport.Children.Remove(pm);
        foreach (var po in _planetOrbits.Values) _viewport.Children.Remove(po);
        _planetMarkers.Clear();
        _planetOrbits.Clear();

        // SolarSystem registers the Sun by name but keeps it out of MajorBodies, so until Stage 2 the Sun was drawn only as a
        // marker (the Star branch below never ran). It is now drawn as a ball too: the plain Sun, or its picture.
        var bodies = system.MajorBodies.Contains(system.Sun) ? system.MajorBodies : system.MajorBodies.Prepend(system.Sun);
        foreach (var body in bodies)
        {
            var color = FromArgb(body.ColorArgb);
            Material material = body is Star
                ? new MaterialGroup { Children = { new DiffuseMaterial(Brushes.Black), new EmissiveMaterial(new SolidColorBrush(color)) } }
                : new MaterialGroup { Children = { new DiffuseMaterial(new SolidColorBrush(color)), new EmissiveMaterial(new SolidColorBrush(Dim(color, 0.06))) } };
            material.Freeze();
            var model = new GeometryModel3D(body is NaturalSatellite ? _sphereLo : _sphereHi, material);
            _spheres[body] = model;
            (body is NaturalSatellite ? _moonSpheres : _majorSpheres).Children.Add(model);
            // Every globe body, and of the stars only the Sun (the catalog's one emissive globe).
            if (_drawGlobes && (body is not Star || body == system.Sun) && GlobeCatalog.TryGet(body.Id, out var globe))
            {
                _globes.Attach(body, model, globe);
                if (body == system.Sun) _sun.Color = color;
            }
            else _shapes.Attach(body, model); // Phobos, Deimos and Ceres

            if (body is Planet planet)
            {
                var marker = new QuickPoints { Color = color, Size = 6 };
                _planetMarkers[planet] = marker;
                _viewport.Children.Add(marker);
                var orbit = new ThinLines { Color = Dim(color, 0.55), Thickness = 1.1 };
                _planetOrbits[planet] = orbit;
                _viewport.Children.Insert(2, orbit);
            }
        }

        // The asteroids and the comet that a mission passes: its shape each, or a gray ball, put into the scene where it is large enough to see (UpdatePassedAsteroids).
        foreach (var body in system.PassedSmallBodies)
        {
            _spheres[body] = new GeometryModel3D(_sphereHi, ShapeRenderer.Rock);
            _shapes.Attach(body, _spheres[body]);
        }

        // Saturn's rings.
        if (_rings != null) _majorSpheres.Children.Remove(_rings);
        _ringedPlanet = system.Planets.FirstOrDefault(p => p.Rings.HasValue);
        if (_ringedPlanet?.Rings is { } rings)
        {
            var ringMat = new DiffuseMaterial(new SolidColorBrush(Color.FromArgb(150, 210, 190, 150)));
            ringMat.Freeze();
            _rings = new GeometryModel3D(MeshFactory.Ring(rings.Inner / rings.Outer, 128), ringMat) { BackMaterial = ringMat };
            _majorSpheres.Children.Add(_rings); // transparent — keep it last
        }

        if (_globes.Contains(system.Sun)) _sun.Reapply(); // the Sun's model is new: put its picture back
        else _sunDiskVisual.Content = null;

        foreach (var list in _asteroidGroups.Values) list.Clear();
        foreach (var a in system.Asteroids) _asteroidGroups[GroupOf(a)].Add(a);
        _asteroidsByBrightness = system.Asteroids.OrderBy(a => a.AbsoluteMagnitude).ToList();
    }

    // ------------------------------------------------------------------ world update

    /// <summary>Repositions everything after the time, origin or display options changed.</summary>
    /// <returns>True if some layers were deferred and another call is needed soon.</returns>
    public bool UpdateWorld()
    {
        if (_system is null) return false;
        _worldVersion++;
        double jd = _system.JulianDateTT;
        var sunP = ToScene(_system.Sun);
        _sunLight.Position = sunP;
        double markerScale = _options.MarkerSize;

        // Spheres.
        foreach (var (body, model) in _spheres)
        {
            if (_globes.Contains(body)) continue; // oriented and shaped below
            if (_shapes.Contains(body))
            {
                PlaceShape(body);
                continue;
            }
            double r = body.RadiusKm / AuKm * GlobeRenderer.DrawScale(body, _options.BodyScale);
            var p = ToScene(body);
            model.Transform = new MatrixTransform3D(new Matrix3D(r, 0, 0, 0, 0, r, 0, 0, 0, 0, r, 0, p.X, p.Y, p.Z, 1));
        }
        _globes.UpdateWorld(SimulationUtc, _options.BodyScale, ToScene, _system.Sun.Position);
        SetChildPresent(_sceneGroup, _moonSpheres, _options.ShowMoons);
        UpdateDwarfSpheres();
        _shownAsteroids = MissionAsteroids.Count == 0 && Origin is not (Asteroid or Comet) ? []
            : _system.PassedSmallBodies.Where(a => MissionAsteroids.Contains(a.Id) || (a == Origin && _shapes.Contains(a))).ToList();
        if (_rings != null && _ringedPlanet?.Rings is { } rings)
        {
            double outer = rings.Outer / AuKm * _options.BodyScale;
            var pole = Frames.PoleVector(_ringedPlanet.Pole.Ra, _ringedPlanet.Pole.Dec);
            var m = AlignZ(new Vector3D(pole.X, pole.Y, pole.Z));
            m.Scale(new Vector3D(outer, outer, outer));
            var p = ToScene(_ringedPlanet);
            m.Translate(new Vector3D(p.X, p.Y, p.Z));
            _rings.Transform = new MatrixTransform3D(m);
        }

        // Markers.
        _sunMarker.Points = new Point3DCollection { sunP };
        _sunMarker.Size = 9 * markerScale;
        foreach (var (planet, marker) in _planetMarkers)
        {
            marker.Points = new Point3DCollection { ToScene(planet) };
            marker.Size = 6 * markerScale;
        }
        _dwarfMarkers.Size = 4.5 * markerScale;
        _dwarfMarkers.Points = _options.ShowDwarfPlanets
            ? new Point3DCollection(_system.DwarfPlanets.Select(ToScene))
            : new Point3DCollection();
        // Heliocentric layers (asteroids, comets, their orbits, the grid) are built in Sun-centred coordinates
        // and moved with a single transform, so following a moving planet does not rebuild them every frame.
        var helio = new TranslateTransform3D(sunP.X, sunP.Y, sunP.Z);
        foreach (var v in HeliocentricLayers()) v.Transform = helio;

        // While time runs, the ~10,000 small-body markers are refreshed at most 10 times a second;
        // the controller calls again until the final state has been drawn.
        bool timeChanged = jd != _layersJd;
        bool smallBodiesDue = UpdateDrawnApart() || _layersDirty || (timeChanged && _sinceSmallBodies.ElapsedMilliseconds >= 100);
        bool pending = timeChanged && !smallBodiesDue;
        if (smallBodiesDue)
        {
            _sinceSmallBodies.Restart();
            foreach (var (group, marker) in _asteroidMarkers)
            {
                marker.Size = 2 * markerScale;
                marker.Points = _options.ShowAsteroids
                    ? new Point3DCollection(_asteroidGroups[group].Where(a => !_drawnApart.Contains(a)).Select(HelioPoint))
                    : new Point3DCollection();
            }
            _cometMarkers.Size = 2.5 * markerScale;
            _cometMarkers.Points = _options.ShowComets
                ? new Point3DCollection(_system.Comets.Where(c => HasDot(c, jd) && !_drawnApart.Contains(c)).Select(HelioPoint))
                : new Point3DCollection();

            var orbitComets = _options.ShowComets
                ? _system.Comets.Where(c =>
                        (_options.ShowCometOrbits && Math.Abs(jd - c.PerihelionJd) < 365) ||
                        (_options.ShowPeriodicCometOrbits && c.IsNumberedPeriodic))
                    .ToList()
                : new List<Comet>();
            if (_layersDirty || !orbitComets.SequenceEqual(_orbitComets))
            {
                _orbitComets = orbitComets;
                _cometOrbits.Points = Segments(_orbitComets.Select(c => _orbitCache.GetPath(c, jd, 96, 60)), new Point3D());
            }

            _labelComets = _system.Comets.Where(c => c.Position.Length < 6 && c.IsPlausiblyPresent(jd)).OrderBy(c => c.Position.Length)
                .Concat(_system.Comets.Where(c => c.IsNumberedPeriodic && c.Position.Length >= 6))
                .ToList();
        }
        if (_layersDirty)
        {
            _asteroidOrbits.Points = _options.ShowAsteroids && _options.ShowAsteroidOrbits
                ? Segments(_asteroidsByBrightness.Take(_options.AsteroidOrbitCount).Select(a => _orbitCache.GetPath(a, jd, 128)), new Point3D())
                : new Point3DCollection();
            _grid.Points = _options.ShowEclipticGrid ? BuildGrid(new Point3D()) : new Point3DCollection();
        }
        bool layersWereDirty = _layersDirty;
        if (smallBodiesDue) _layersJd = jd;
        _layersDirty = false;

        // Planet and dwarf-planet orbits are sampled densely around each body's current position (see DensePath)
        // and resampled only once the body has moved 1/720 of its period.
        foreach (var (planet, lines) in _planetOrbits)
        {
            if (!_options.ShowPlanetOrbits) { if (lines.Points.Count > 0) lines.Points = new Point3DCollection(); _orbitBuiltJd.Remove(planet); continue; }
            if (layersWereDirty || OrbitDue(planet, jd))
                lines.Points = planet == Selected && _options.ShowSelectedOrbit
                    ? new Point3DCollection() // drawn by the selection highlight instead
                    : Segments(DensePath(planet, jd, 360), new Point3D());
        }
        bool showDwarfOrbits = _options.ShowDwarfPlanets && _options.ShowDwarfPlanetOrbits;
        if (!showDwarfOrbits) _dwarfOrbits.Points = new Point3DCollection();
        else if (layersWereDirty || _system.DwarfPlanets.Any(d => OrbitDue(d, jd)))
        {
            foreach (var d in _system.DwarfPlanets) _orbitBuiltJd[d] = jd;
            _dwarfOrbits.Points = Segments(_system.DwarfPlanets.Select(d => DensePath(d, jd, 256)), new Point3D());
        }

        if (_options.ShowSelectedOrbit && Selected?.Orbit != null)
        {
            var parentP = Selected.Parent is null ? sunP : ToScene(Selected.Parent);
            _selectedOrbit.Points = Segments(DensePath(Selected, jd, 720), parentP);
        }
        else _selectedOrbit.Points = new Point3DCollection();
        if (!_mission.CanWait(jd)) UpdateMission(); // otherwise UpdateView does it, which always follows
        return pending;
    }

    private static bool HasDot(Comet comet, double jd) => comet.Position.LengthSquared < 100 * 100 && comet.IsPlausiblyPresent(jd);

    /// <summary>Finds the asteroids and comets to draw apart, and draws the one in the middle of the view. True if they are others than before.</summary>
    private bool UpdateDrawnApart()
    {
        var middle = Origin is Asteroid or Comet ? Origin : null;
        var apart = _shownAsteroids.Where(a => a != middle).Concat(middle is null ? [] : new[] { middle }).ToList<CelestialBody>();
        bool changed = !apart.SequenceEqual(_drawnApart);
        _drawnApart = apart;

        bool dot = middle switch
        {
            Asteroid a => _options.ShowAsteroids && !_shownAsteroids.Contains(a), // one that is passed has its own ball or dot
            Comet c => _options.ShowComets && !_shownAsteroids.Contains(c) && HasDot(c, _system!.JulianDateTT),
            _ => false,
        };
        _originMarker.Color = middle is Asteroid asteroid ? ColorOf(GroupOf(asteroid)) : CometMarker;
        _originMarker.Size = (middle is Asteroid ? 2 : 2.5) * _options.MarkerSize;
        if (dot != _originMarker.Points is { Count: > 0 }) _originMarker.Points = dot ? [new Point3D()] : []; // always at the scene's center
        return changed;
    }

    /// <summary>True (and records the time) when a body's orbit line should be resampled.</summary>
    private bool OrbitDue(CelestialBody body, double jd)
    {
        double period = body.Orbit?.PeriodDays ?? 365;
        if (_orbitBuiltJd.TryGetValue(body, out double built) && Math.Abs(jd - built) < period / 720) return false;
        _orbitBuiltJd[body] = jd;
        return true;
    }

    private static Point3D HelioPoint(CelestialBody b) => new(b.Position.X, b.Position.Y, b.Position.Z);

    private IEnumerable<Visual3D> HeliocentricLayers()
    {
        foreach (var m in _asteroidMarkers.Values) yield return m;
        yield return _cometMarkers;
        yield return _cometOrbits;
        yield return _asteroidOrbits;
        yield return _grid;
        yield return _dwarfOrbits;
        foreach (var o in _planetOrbits.Values) yield return o;
    }

    private void UpdateDwarfSpheres()
    {
        if (_system is null) return;
        foreach (var d in _system.DwarfPlanets)
            if (_spheres.TryGetValue(d, out var model))
                SetChildPresent(_majorSpheres, model, _options.ShowDwarfPlanets, insertAt: 0);
    }

    /// <summary>The small worlds that are not shown turned as they are now, and the dates whose turns they show: held by a time lapse, or catching up after one (<see cref="TimeLapse"/>). Two at most.</summary>
    public IReadOnlyList<(string Id, DateTime Utc)> HeldWorlds { get; set; } = [];

    private void PlaceShape(CelestialBody body) => _shapes.Place(body, HeldWorlds.FirstOrDefault(h => h.Id == body.Id) is { Id: not null } held ? held.Utc : SimulationUtc, GlobeRenderer.DrawScale(body, _options.BodyScale), ToScene(body));

    /// <summary>As large as a moon's dot: below that nothing can be seen of a shape.</summary>
    private bool IsLargeEnoughForItsShape(Projector proj, CelestialBody body) =>
        proj.PixelSize(2 * body.RadiusKm / AuKm * GlobeRenderer.DrawScale(body, _options.BodyScale), ToScene(body)) >= 3.5 * _options.MarkerSize && IsInView(proj, body);

    /// <summary>Whether a body is in the scene now with its measured shape, and not as a ball or a dot.</summary>
    internal bool IsDrawnAsShape(CelestialBody body) =>
        _shapes.HasItsShape(body) && _spheres.TryGetValue(body, out var model) && (_majorSpheres.Children.Contains(model) || (_options.ShowMoons && _moonSpheres.Children.Contains(model)));

    /// <summary>A point of the scene, if it is inside the shape of a world as that is drawn or hardly above its ground, moved to a little above it; null if it is well clear.</summary>
    internal Point3D? AboveShape(CelestialBody body, Point3D point, double clearRadii) => _shapes.Above(body, point, clearRadii);

    /// <summary>The axes that turn with a world, as it is drawn now.</summary>
    internal Matrix3d? ShapeAxes(CelestialBody body) => _shapes.AxesOf(body);

    /// <summary>How far the farthest point of a body is from its center, in km.</summary>
    internal double GreatestKm(CelestialBody body) => _shapes.GreatestKm(body);

    /// <summary>
    /// Each asteroid that the mission passes is a ball or a dot, never both: a ball about as large as the square dot covers its middle, and the rest looks broken.
    /// </summary>
    private void UpdatePassedAsteroids(Projector proj)
    {
        double dotPx = PassedMarkerSize * _options.MarkerSize;
        bool IsBall(CelestialBody a) => _shownAsteroids.Contains(a) && proj.PixelSize(2 * a.RadiusKm / AuKm * GlobeRenderer.DrawScale(a, _options.BodyScale), ToScene(a)) >= dotPx;
        var dots = new List<Point3D>();
        foreach (var asteroid in _system!.PassedSmallBodies)
        {
            bool ball = IsBall(asteroid);
            if (ball && _shapes.ShowShape(asteroid)) PlaceShape(asteroid);
            if (_spheres.TryGetValue(asteroid, out var model)) SetChildPresent(_majorSpheres, model, ball, insertAt: 0);
            if (!ball && _shownAsteroids.Contains(asteroid)) dots.Add(ToScene(asteroid));
        }
        _passedMarkers.Size = dotPx;
        if (!dots.SequenceEqual(_passedMarkers.Points)) _passedMarkers.Points = new Point3DCollection(dots);
    }

    /// <param name="insertAt">Where to insert a child that is not there yet; -1 adds it at the end.</param>
    private static void SetChildPresent(Model3DGroup parent, Model3D child, bool present, int insertAt = -1)
    {
        bool has = parent.Children.Contains(child);
        if (present && !has)
        {
            if (insertAt >= 0) parent.Children.Insert(insertAt, child);
            else parent.Children.Add(child);
        }
        else if (!present && has) parent.Children.Remove(child);
    }

    // ------------------------------------------------------------------ view update

    /// <summary>Updates everything that depends on the camera: moon level of detail, labels, selection ring, clip planes.</summary>
    public void UpdateView()
    {
        if (_system is null || _viewport.Camera is not PerspectiveCamera camera) return;
        AdjustClipPlanes(camera);
        var proj = new Projector(camera, _viewport.ActualWidth, _viewport.ActualHeight);
        double jd = _system.JulianDateTT;
        _globes.UpdateView(proj, _options.ShowMoons, _options.ShowDwarfPlanets, _options.LabelFeatures);
        UpdateSun(proj, camera);
        UpdatePassedAsteroids(proj);
        UpdateMission(); // the dashes are chosen for what the camera sees

        // Moons: show a moon only once its orbit is big enough on screen to separate it from its planet.
        _visibleMoons.Clear();
        var orbitMoons = new List<NaturalSatellite>();
        if (_options.ShowMoons)
        {
            foreach (var moon in _system.Moons)
            {
                var parentP = ToScene(moon.Parent!);
                double px = proj.PixelSize((moon.Position - moon.Parent!.Position).Length, parentP);
                if (px < (moon.IsIrregular ? 24 : 4)) continue;
                bool withPlanet = proj.TryProject(parentP, out var ps) && proj.IsOnScreen(ps, px);
                if (!withPlanet && !IsInView(proj, moon)) continue; // a moon can be in view with its planet far off to the side
                _visibleMoons.Add(moon);
                if (!withPlanet) continue;
                bool orbit = moon.IsIrregular ? _options.ShowIrregularMoonOrbits && px > 25 : px > 10;
                if (_options.ShowMoonOrbits && orbit) orbitMoons.Add(moon);
            }
        }
        UseFineBalls(proj);
        _shapes.UpdateView(proj, IsDrawnAsShape);
        var shown = new HashCode();
        foreach (var moon in _visibleMoons) shown.Add(moon);
        string signature = $"{_worldVersion}:{shown.ToHashCode()}:{orbitMoons.Count}:{orbitMoons.FirstOrDefault()?.Id}:{orbitMoons.LastOrDefault()?.Id}";
        if (signature != _moonOrbitSignature)
        {
            _moonOrbitSignature = signature;
            _moonMarkers.Size = 3.5 * _options.MarkerSize;
            _moonMarkers.Points = new Point3DCollection(_visibleMoons.Select(ToScene));
            var pts = new Point3DCollection();
            foreach (var m in orbitMoons)
                AppendSegments(pts, DensePath(m, jd, m.IsIrregular ? 96 : 192), ToScene(m.Parent!));
            _moonOrbits.Points = pts;
        }

        PlaceLabels(proj);
    }

    private bool IsInView(Projector proj, CelestialBody body) =>
        proj.SeesPartOf(ToScene(body), body.RadiusKm / AuKm * GlobeRenderer.DrawScale(body, _options.BodyScale));

    private bool LooksLarge(Projector proj, CelestialBody body) =>
        proj.PixelSize(2 * body.RadiusKm / AuKm * GlobeRenderer.DrawScale(body, _options.BodyScale), ToScene(body)) >= GlobeThresholds.FineBallPx && IsInView(proj, body);

    /// <summary>A moon that looks large gets a finer ball, while the corners of the simple one are still too small to see. There are hundreds of moons, so the others keep it.</summary>
    private void UseFineBalls(Projector proj)
    {
        if (_options.ShowDwarfPlanets)
            foreach (var dwarf in _system!.DwarfPlanets)
                if (_shapes.Contains(dwarf) && IsLargeEnoughForItsShape(proj, dwarf) && _shapes.ShowShape(dwarf)) PlaceShape(dwarf); // Ceres, with its map
        if (!_options.ShowMoons) return;
        foreach (var (body, model) in _spheres)
        {
            if (body is not NaturalSatellite || _globes.Contains(body)) continue;
            if (_shapes.Contains(body))
            {
                if (IsLargeEnoughForItsShape(proj, body) && _shapes.ShowShape(body)) PlaceShape(body);
                continue;
            }
            var mesh = LooksLarge(proj, body) ? _sphereFine : _sphereLo;
            if (!ReferenceEquals(model.Geometry, mesh)) model.Geometry = mesh;
        }
    }

    /// <summary>
    /// The Sun's edge darkening and picture (<see cref="SunGlobe"/>), when the Sun is a globe. The disk sits just in front of the Sun's
    /// near surface and is the <b>last visual</b> of the viewport, after every ball, line and marker: WPF writes depth for transparent
    /// pixels too, so whatever were drawn after it would be cut where it lies behind the disk plane (in the cap between that plane
    /// and the Sun's near side, up to about one solar radius deep near the limb). Drawn last, such lines and markers are darkened
    /// instead, and anything nearer the camera than the disk (a planet crossing the Sun) is not darkened at all.
    /// </summary>
    private void UpdateSun(Projector proj, PerspectiveCamera camera)
    {
        var sun = _system!.Sun;
        bool disk = false;
        if (_globes.Contains(sun) && GlobeCatalog.TryGet(sun.Id, out var spec))
        {
            double r = spec.EquatorialKm / AuKm * GlobeRenderer.DrawScale(sun, _options.BodyScale);
            disk = _sun.Update(proj, camera.NearPlaneDistance, ToScene(sun), r, SimulationUtc);
        }
        var content = disk ? _sun.LimbDisk : null;
        if (!ReferenceEquals(_sunDiskVisual.Content, content)) _sunDiskVisual.Content = content;
        var children = _viewport.Children;
        if (disk && (children.Count == 0 || !ReferenceEquals(children[^1], _sunDiskVisual)))
        {
            children.Remove(_sunDiskVisual); // other visuals were added since (Rebuild's markers, the globes' lines): go back to the end
            children.Add(_sunDiskVisual);
        }
    }

    private void PlaceLabels(Projector proj)
    {
        var sys = _system!;
        _labels.Begin();

        // Labels are drawn over the 3D view, so a label whose point is behind a ball would show on the ball's face.
        var balls = Occluders(proj);
        var occluders = balls.ConvertAll(b => b.Ball);
        var eye = new Vector3d(proj.Eye.X, proj.Eye.Y, proj.Eye.Z);
        bool Hidden(Point3D p) => occluders.Count > 0 && Occlusion.IsHidden(eye, new Vector3d(p.X, p.Y, p.Z), occluders);

        // The spacecraft before everything else, so that nothing takes its place.
        var craft = sys.Craft;
        var craftScreen = CraftMarker = CraftOnScreen(proj, balls);
        LandingPlaceMarker = LandingPlaceOnScreen(proj, balls);
        bool? fromLeft = LandingPlaceMarker is { } pin ? ComesFromLeft(proj, craft!, craftScreen, pin) : null;
        _labels.ShowCraft(craft?.Name ?? "", craftScreen, craft is { IsLanded: true }, fromLeft);
        _labels.ShowLandingPlace(LandingPlaceMarker, fromLeft ?? true);
        var others = new List<Point>();
        foreach (var other in sys.OtherCraft)
            if (CraftOnScreen(proj, balls, other) is { } at && !CoversItsWorld(proj, other, at))
            {
                _labels.ShowOtherCraft(other.Name, at);
                others.Add(at);
            }
        OtherCraftMarkers = others;

        // Then the selected body, so it wins the space among the rest.
        Point? selScreen = null;
        if (Selected is Spacecraft) selScreen = Selected == craft ? craftScreen : null; // its name is already there
        else if (Selected != null && proj.TryProject(ToScene(Selected), out var sp) && proj.IsOnScreen(sp, 20) && !Hidden(ToScene(Selected)))
        {
            selScreen = sp;
            _labels.TryAdd(Selected.Name, sp, Selection, force: true, fontSize: 13);
        }
        _labels.ShowSelection(selScreen);

        void Label(CelestialBody b, Color c, bool force, double size = 12)
        {
            if (b == Selected) return;
            var p = ToScene(b);
            if (proj.TryProject(p, out var s) && proj.IsOnScreen(s) && !Hidden(p)) _labels.TryAdd(b.Name, s, c, force, size);
        }

        foreach (var asteroid in _shownAsteroids) Label(asteroid, SmallBodyLabel, true, 14); // it is what the craft passes, so its name comes first

        if (_options.LabelPlanets)
        {
            Label(sys.Sun, PlanetLabel, true, 13);
            // Outer planets first so the crowded inner system gives way when zoomed out.
            foreach (var p in sys.Planets.Reverse()) Label(p, PlanetLabel, false, 13);
        }
        if (_options.LabelDwarfPlanets && _options.ShowDwarfPlanets)
            foreach (var d in sys.DwarfPlanets) Label(d, DwarfLabel, false);

        if (_options.LabelMoons && _options.ShowMoons)
        {
            var proj2 = proj;
            foreach (var m in _visibleMoons
                         .Where(m => (!m.IsIrregular || _options.LabelIrregularMoons) &&
                                     proj2.PixelSize((m.Position - m.Parent!.Position).Length, ToScene(m.Parent!)) > (m.IsIrregular ? 60 : 30))
                         .OrderBy(m => m.IsIrregular).ThenByDescending(m => m.RadiusKm))
                Label(m, MoonLabel, LooksLarge(proj2, m), 11); // a moon that is passed keeps its name, below that of the spacecraft if need be
        }
        _globes.PlaceFeatureLabels(proj, _labels, _options.LabelFeatures, _options.ShowMoons, _options.ShowDwarfPlanets, Hidden, () => _shapes.PlaceFeatureLabels(proj, _labels, IsDrawnAsShape, Hidden));
        if (_options.LabelAsteroids && _options.ShowAsteroids)
        {
            int placed = 0;
            foreach (var a in _asteroidsByBrightness.Take(5000))
            {
                if (_shownAsteroids.Contains(a)) continue; // named already
                var p = ToScene(a);
                if (proj.TryProject(p, out var s) && proj.IsOnScreen(s) && !Hidden(p) && _labels.TryAdd(a.Name, s, SmallBodyLabel, false, 11))
                    if (++placed >= 40) break;
            }
        }
        if (_options.LabelComets && _options.ShowComets)
        {
            int placed = 0;
            foreach (var c in _labelComets)
            {
                var p = ToScene(c);
                if (proj.TryProject(p, out var s) && proj.IsOnScreen(s) && !Hidden(p) && _labels.TryAdd(c.Name, s, CometMarker, false, 11))
                    if (++placed >= 30) break;
            }
        }
        if (_options.ShowEclipticGrid)
        {
            var sunP = ToScene(sys.Sun);
            foreach (double r in GridRadii)
            {
                double a = -60 * Math.PI / 180;
                var gp = sunP + new Vector3D(r * Math.Cos(a), r * Math.Sin(a), 0);
                if (proj.TryProject(gp, out var s) && proj.IsOnScreen(s) && !Hidden(gp))
                    _labels.TryAdd($"{r:0} AU", s, GridLabel, false, 10);
            }
            var eqP = sunP + new Vector3D(GridRadii[^1] * 1.05, 0, 0);
            if (proj.TryProject(eqP, out var eq) && proj.IsOnScreen(eq) && !Hidden(eqP))
                _labels.TryAdd("♈ Vernal equinox", eq, GridLabel, false, 10);
        }
        _labels.End();
    }

    /// <summary>
    /// Balls drawn now that are big enough on screen to hide a label (at least <see cref="MinOccluderPx"/> across). A globe
    /// counts at its surface's equatorial radius, also while it is drawn plain (Venus with names off).
    /// </summary>
    private List<(CelestialBody Body, Sphere Ball)> Occluders(Projector proj)
    {
        var list = new List<(CelestialBody, Sphere)>();
        foreach (var body in _spheres.Keys)
        {
            if (!GlobeLayers.IsShown(body, _options.ShowMoons, _options.ShowDwarfPlanets) || (body is Asteroid or Comet && !_shownAsteroids.Contains(body))) continue;
            double scale = GlobeRenderer.DrawScale(body, _options.BodyScale); // as drawn in UpdateWorld
            double? globeKm = _globes.Contains(body) && GlobeCatalog.TryGet(body.Id, out var spec) ? spec.EquatorialKm : null;
            var p = ToScene(body);
            // The size first: the ball inside a shape takes a tenth of a second to find while the shape is not ready yet (SmallWorldCatalog.PrepareShapes).
            if (proj.PixelSize(2 * (globeKm ?? _shapes.GreatestKm(body)) / AuKm * scale, p) < MinOccluderPx) continue;
            double r = (globeKm ?? _shapes.InnerKm(body)) / AuKm * scale;
            list.Add((body, new Sphere(new Vector3d(p.X, p.Y, p.Z), r)));
        }
        return list;
    }

    private const double MinOccluderPx = 3;

    /// <summary>A click this close to the center of the spacecraft's marker picks it: just over the ring.</summary>
    private const double CraftPickPx = 10;

    private static void AdjustClipPlanes(PerspectiveCamera camera)
    {
        double dist = camera.LookDirection.Length;
        double near = Math.Max(1e-10, dist * 1e-3);
        if (Math.Abs(camera.NearPlaneDistance - near) > near * 0.25) camera.NearPlaneDistance = near;
        if (!double.IsPositiveInfinity(camera.FarPlaneDistance)) camera.FarPlaneDistance = double.PositiveInfinity;
    }

    // ------------------------------------------------------------------ picking

    /// <summary>Returns the body drawn nearest to a screen point, or null.</summary>
    public CelestialBody? Pick(Point screen)
    {
        if (_system is null || _viewport.Camera is not PerspectiveCamera camera) return null;
        var proj = new Projector(camera, _viewport.ActualWidth, _viewport.ActualHeight);
        // The spacecraft's marker is drawn over everything, so a click on it means the spacecraft, also in front of a planet.
        if (CraftOnScreen(proj, Occluders(proj)) is Point marker && (marker - screen).Length <= CraftPickPx) return _system.Craft;

        CelestialBody? best = null;
        double bestScore = double.MaxValue;

        void Consider(CelestialBody b, double tolerancePx, double bias)
        {
            var p = ToScene(b);
            if (!proj.TryProject(p, out var s)) return;
            double d = (s - screen).Length;
            double scale = GlobeRenderer.DrawScale(b, _options.BodyScale);
            double radiusPx = proj.PixelSize(b.RadiusKm / AuKm * scale, p);
            if (d > Math.Max(tolerancePx, radiusPx)) return;
            double score = d + bias;
            if (score < bestScore) { bestScore = score; best = b; }
        }

        Consider(_system.Sun, 14, 0);
        foreach (var p in _system.Planets) Consider(p, 14, 0);
        if (_options.ShowDwarfPlanets) foreach (var d in _system.DwarfPlanets) Consider(d, 12, 1);
        foreach (var m in _visibleMoons) Consider(m, 10, 2);
        foreach (var a in _shownAsteroids) Consider(a, 10, 2);
        if (_options.ShowComets)
            foreach (var c in _system.Comets)
                if (c.Position.LengthSquared < 100 * 100 && c.IsPlausiblyPresent(_system.JulianDateTT))
                    Consider(c, 7, 4);
        if (_options.ShowAsteroids) foreach (var a in _asteroidsByBrightness) Consider(a, 7, 5);
        return best;
    }

    // ------------------------------------------------------------------ geometry helpers

    /// <summary>
    /// Samples a closed orbit by time, densely around the present moment (cubic spacing), so the body sits
    /// exactly on a vertex of its own orbit line and segments near a close-up camera stay short.
    /// Open orbits fall back to the cached geometric path.
    /// </summary>
    private IReadOnlyList<Vector3d> DensePath(CelestialBody body, double jd, int samples)
    {
        if (body.Orbit is not { PeriodDays: double period } orbit || !(period > 0) || period > 5e6)
            return _orbitCache.GetPath(body, jd, samples, 1000);
        var pts = new Vector3d[samples + 1];
        for (int k = 0; k <= samples; k++)
        {
            double u = -1 + 2.0 * k / samples;
            pts[k] = orbit.PositionAt(jd + period / 2 * u * u * u);
        }
        return pts;
    }

    private static Point3DCollection Segments(IReadOnlyList<Vector3d> path, Point3D offset)
    {
        var pts = new Point3DCollection(Math.Max(0, path.Count - 1) * 2);
        AppendSegments(pts, path, offset);
        return pts;
    }

    private static Point3DCollection Segments(IEnumerable<IReadOnlyList<Vector3d>> paths, Point3D offset)
    {
        var pts = new Point3DCollection();
        foreach (var p in paths) AppendSegments(pts, p, offset);
        return pts;
    }

    private static void AppendSegments(Point3DCollection pts, IReadOnlyList<Vector3d> path, Point3D o)
    {
        for (int k = 0; k + 1 < path.Count; k++)
        {
            pts.Add(new Point3D(o.X + path[k].X, o.Y + path[k].Y, o.Z + path[k].Z));
            pts.Add(new Point3D(o.X + path[k + 1].X, o.Y + path[k + 1].Y, o.Z + path[k + 1].Z));
        }
    }

    private static Point3DCollection BuildGrid(Point3D sun)
    {
        var pts = new Point3DCollection();
        const int seg = 120;
        foreach (double r in GridRadii)
            for (int k = 0; k < seg; k++)
            {
                double a0 = 2 * Math.PI * k / seg, a1 = 2 * Math.PI * (k + 1) / seg;
                pts.Add(sun + new Vector3D(r * Math.Cos(a0), r * Math.Sin(a0), 0));
                pts.Add(sun + new Vector3D(r * Math.Cos(a1), r * Math.Sin(a1), 0));
            }
        for (int k = 0; k < 12; k++)
        {
            double a = 2 * Math.PI * k / 12;
            var dir = new Vector3D(Math.Cos(a), Math.Sin(a), 0);
            pts.Add(sun + dir * (k == 0 ? 0 : GridRadii[0]));
            pts.Add(sun + dir * GridRadii[^1] * (k == 0 ? 1.05 : 1));
        }
        return pts;
    }

    /// <summary>Rotation that maps +Z onto <paramref name="target"/>.</summary>
    private static Matrix3D AlignZ(Vector3D target)
    {
        target.Normalize();
        var z = new Vector3D(0, 0, 1);
        var axis = Vector3D.CrossProduct(z, target);
        double angle = Vector3D.AngleBetween(z, target);
        var m = Matrix3D.Identity;
        if (axis.LengthSquared > 1e-12) m.Rotate(new Quaternion(axis, angle));
        return m;
    }
}
