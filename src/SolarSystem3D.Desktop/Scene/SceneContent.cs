using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Eclipses;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Orbits;
using SolarSystem3D.Core.SmallWorlds;
using SolarSystem3D.Core.Sun;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Scene;

/// <summary>What a line or a layer of dots belongs to. They are painted in this order: the craft's path over the orbits.</summary>
internal enum Part { Grid, Asteroids, Comets, Dwarfs, Moons, Planets, Worlds, Selected, Mission, Middle }

/// <summary>
/// Decides what is in the picture: which moons, orbits and dots show, where, and in which color, by the display options and by where the camera is. All places are km from the body in the middle, so that
/// they are exact there. The card moves the dots of nearly all asteroids and comets by itself.
/// </summary>
internal sealed class SceneContent : IScene
{
    private const double AuKm = GlobeGeometry.AuKm;
    /// <summary>Sizes of dots and widths of lines, in units of the window. A dot of a body is the least size of its ball.</summary>
    private const double SunDot = 9, PlanetDot = 6, DwarfDot = 4.5, MoonDot = 3.5, CometDot = 2.5, AsteroidDot = 2, PassedDot = 4.5;
    /// <summary>A moon shows when its orbit has this radius on the screen; its orbit shows from the second size on.</summary>
    private const double MoonFrom = 4, IrregularFrom = 24, MoonOrbitFrom = 10, IrregularOrbitFrom = 25;
    private static readonly Rgb SunMarker = new(255, 220, 90);

    private readonly DisplayOptions _options;
    private readonly OrbitLines _orbits = new();
    private SolarSystem? _system;
    private readonly List<(CelestialBody Body, Ball Ball)> _balls = [];
    private readonly List<(CelestialBody Body, GlobeSpec Spec, Globe Globe)> _globes = [];
    private readonly List<NaturalSatellite> _visibleMoons = [];
    private readonly HashSet<CelestialBody> _moonsShown = [], _moonsWithOrbit = [];

    /// <summary>The small bodies that the card cannot move: their places come from Core.</summary>
    private sealed record Placed(int Id, Rgb Color, double Size, IReadOnlyList<CelestialBody> Bodies);
    private readonly List<Placed> _placed = [];
    private List<Asteroid> _asteroidsByBrightness = [];
    private (bool Asteroids, bool Comets, IReadOnlyList<CelestialBody> Apart)? _smallBodiesFor; // what their layers were made for

    /// <summary>For each line: whose it is, the date it was made for, and the points it was made from.</summary>
    private readonly Dictionary<int, (CelestialBody? Of, double Jd, object? Path)> _lines = [];
    private readonly HashSet<int> _wanted = [];

    /// <param name="readMap">Reads a map in another way, for tests.</param>
    /// <param name="sun">Gets the Sun's picture. Without it the Sun is plain.</param>
    /// <param name="starFolder">Where the star set is, for tests. Null: beside the program.</param>
    public SceneContent(DisplayOptions options, Func<string, int, MapPicture>? readMap = null, SunPicture? sun = null, string? starFolder = null) =>
        (_options, Maps, Sun, Mission, Stars) = (options, new(Layers, readMap ?? GlobeMaps.Read), sun ?? new(null, () => DateTime.UtcNow), new(this), new(this, starFolder));

    public DisplayOptions Options => _options;
    public ViewCamera Camera { get; } = new() { DistanceKm = 13 * AuKm };
    public double JdTT { get; private set; }
    public Rgb Background => Palette.Background;
    /// <summary>The dots of the screen for one unit of the window: 1.5 where Windows draws everything half as large again.</summary>
    public double DotsPerPixel { get; set; } = 1;
    /// <summary>Where controls lie over the picture, in units of the window: no names go there.</summary>
    public IReadOnlyList<Avalonia.Rect> Covered { get; set; } = [];

    /// <summary>The body in the middle of things, which the camera goes with.</summary>
    public CelestialBody? Origin { get; private set; }
    public CelestialBody? Selected { get; set; }
    public SolarSystem? System => _system;
    /// <summary>The craft of the mission that is on, and their paths.</summary>
    public MissionPicture Mission { get; }
    /// <summary>The ids of the asteroids that the mission passes about now. Each shows with its name, whatever the switches for asteroids say. One that has no measured shape is a plain ball.</summary>
    public IReadOnlyList<string> PassedAsteroids { get; set; } = [];
    /// <summary>The ids of all worlds of the mission that is on. Those that are no planets or moons have their orbits drawn, whatever the switches say (SS-078).</summary>
    public IReadOnlyList<string> MissionWorlds { get; set; } = [];
    /// <summary>The small bodies that are shown apart from the layers of all of them, from their exact places: those passed, and a world with a measured shape in the middle.</summary>
    public IReadOnlyList<CelestialBody> ShownApart => _apart;
    private List<CelestialBody> _apart = [];

    /// <summary>The moons that are far enough from their planet in the picture, as of the last <see cref="Update"/>.</summary>
    public IReadOnlyList<NaturalSatellite> VisibleMoons => _visibleMoons;
    /// <summary>The balls in the picture and whose they are.</summary>
    public IReadOnlyList<(CelestialBody Body, Ball Ball)> Balls => _balls;
    /// <summary>Those that are painted as globes, with a map if they have one. They are among the <see cref="Balls"/> too.</summary>
    public IReadOnlyList<(CelestialBody Body, GlobeSpec Spec, Globe Globe)> Globes => _globes;
    /// <summary>The worlds that are painted with their measured shape. They are among the <see cref="Balls"/> too.</summary>
    public IReadOnlyList<(CelestialBody Body, SmallWorld World, Shape Shape)> Shapes => _shapes;
    private readonly List<(CelestialBody Body, SmallWorld World, Shape Shape)> _shapes = [];
    /// <summary>What has to be said of a shape in view, or nothing.</summary>
    public string ShapeNote { get; private set; } = "";
    /// <summary>The small worlds that are not shown turned as they are now, and the dates whose turns they show; for one that tumbles, how it is shown turned (<see cref="TimeLapse"/>).</summary>
    public IReadOnlyList<(string Id, DateTime Utc, Matrix3d? Axes)> HeldWorlds { get; set; } = [];
    /// <summary>The rings in the picture and whose they are, and what has to be said of how they are drawn.</summary>
    public IReadOnlyList<(Planet Planet, Rings Rings)> Rings { get; private set; } = [];
    public string RingNote { get; private set; } = "";
    /// <summary>What has to be said while the Moon is in the shadow of the Earth, or nothing.</summary>
    public string ShadowNote { get; private set; } = "";
    /// <summary>What is behind all bodies: the stars, the ecliptic and the constellations.</summary>
    public StarSky Stars { get; }
    public GlobeMaps Maps { get; }
    /// <summary>The Sun's picture for the date.</summary>
    public SunPicture Sun { get; }
    /// <summary>False for plain balls only, to measure what the globes cost.</summary>
    public bool DrawsGlobes { get; set; } = true;
    /// <summary>The largest globe in view of which a clear part has no picture in its map, or null.</summary>
    public GlobeSpec? BlackAreasInView { get; private set; }
    /// <summary>The date of the picture on the clock.</summary>
    public DateTime Utc { get; private set; }
    public IReadOnlyList<Asteroid> AsteroidsByBrightness => _asteroidsByBrightness;
    public Layers Layers { get; } = new();
    /// <summary>
    /// The planet that is watched before the Sun from the body in the middle, if any. It and its moons are then where they were when the light left them that arrives now: from Neptune that is a third of the Sun's width from
    /// where they are. No dot is larger than the body itself, and what is only a sign, lines and dots, is not drawn: on the bright Sun it would look like something that is there.
    /// </summary>
    public Crossing? Watched { get; set; }

    public static Part PartOf(int id) => (Part)(id >> 20);
    internal static int Id(Part part, int number) => ((int)part << 20) + number;

    // ------------------------------------------------------------------ the card

    public void Open(GraphicsCard card) => Layers.Open(card);
    public void Close() => Layers.Close();
    public void Draw(Frame frame) => Layers.Draw(frame);

    // ------------------------------------------------------------------ bodies

    /// <summary>Shows a solar system, or the same one with other asteroids and comets. If the body in the middle is one that is gone, the Sun takes its place.</summary>
    public void Attach(SolarSystem system)
    {
        bool same = system == _system;
        _system = system;
        _asteroidsByBrightness = [.. system.Asteroids.OrderBy(a => double.IsNaN(a.AbsoluteMagnitude) ? double.MaxValue : a.AbsoluteMagnitude)];
        if (!same)
        {
            _transits = new(system);
            Sun.ShowsPlanet = _transits.ShowsPlanet;
        }
        _orbits.Clear();
        foreach (int id in Layers.Lines.Keys.Where(id => PartOf(id) != Part.Mission).ToList()) Layers.RemoveLine(id);
        _lines.Clear();
        _smallBodiesFor = null;
        if (!same) Origin = null;
        // A spacecraft belongs to its mission and is in no catalog, so new catalogs leave it where it is.
        CelestialBody? Still(CelestialBody? body) => body is null || same && body is Spacecraft ? body : system.Current(body);
        SetOrigin(Still(Origin) ?? system.Sun);
        Selected = Still(Selected);
    }

    /// <summary>Where a body is, in km from the one in the middle.</summary>
    public Vector3d At(CelestialBody body) => (body.Position - (Origin?.Position ?? Vector3d.Zero)) * AuKm;

    /// <summary>Puts a body in the middle. Nothing moves in the picture: the eye stays where it is.</summary>
    public void SetOrigin(CelestialBody body)
    {
        if (body is Asteroid or Comet && JdTT != 0) body.UpdatePosition(JdTT);
        var shift = Origin is null ? Vector3d.Zero : At(body);
        Origin = body;
        Camera.MoveOrigin(shift, DrawnRadius(body));
    }

    /// <summary>Another body takes the place of the one in the middle, and the camera has the same place beside it.</summary>
    internal void ReplaceOrigin(CelestialBody body)
    {
        Origin = body;
        Camera.RadiusKm = DrawnRadius(body);
    }

    /// <summary>The radius that a body is drawn with, in km. For one with a measured shape: to its farthest point.</summary>
    public double DrawnRadius(CelestialBody body) => SmallWorlds.GreatestKm(body) * GlobeLayers.DrawScale(body, _options.BodyScale);

    /// <summary>The size in the picture of a length at a place, in units of the window.</summary>
    public double PixelsAcross(double km, Vector3d at) => Camera.DotsAcross(km, at) / DotsPerPixel;

    /// <summary>Brings the asteroids and comets to the date of the picture too. It is not done for each picture, as the card needs it not; there can be 200,000.</summary>
    public void UpdateSmallBodies()
    {
        if (_smallBodiesAt == JdTT || _system is null) return;
        _system.Update(JdTT);
        _smallBodiesAt = JdTT;
    }
    private double _smallBodiesAt = double.NaN;

    // ------------------------------------------------------------------ a picture

    /// <summary>Puts everything where it is on a date, as the camera sees it now.</summary>
    public void Update(double jdTT)
    {
        MoveBodies(jdTT);
        Update();
    }

    /// <summary>Moves the bodies to a date, without a picture yet. The camera goes with the one in the middle.</summary>
    public void MoveBodies(double jdTT)
    {
        if (_system is null) return;
        JdTT = jdTT;
        Utc = TerrestrialTime.ToUtc(jdTT);
        _system.UpdateMajorBodies(jdTT);
        foreach (var body in new[] { Origin, Selected }) if (body is Asteroid or Comet) body.UpdatePosition(jdTT);
        if (Watched is not { } watched) return;
        double seen = EclipseFinder.SeenJd(watched.From, watched.Body, jdTT);
        watched.Body.UpdatePosition(seen);
        foreach (var moon in watched.Body.Satellites) moon.UpdatePosition(seen);
    }

    /// <summary>Puts everything where it is as the camera sees it now, on the date that the bodies were moved to.</summary>
    public void Update()
    {
        if (_system is null) return;
        Camera.RadiusKm = DrawnRadius(Origin!);
        _apart = [.. _system.PassedSmallBodies.Where(b => PassedAsteroids.Contains(b.Id))];
        if (IsShownAsWorld(Origin!) && !_apart.Contains(Origin!)) _apart.Add(Origin!);
        FindMoons();
        UpdateBalls();
        UpdateRings();
        UpdateGlobes(); // the rings throw shadows on them
        ShapeNote = SmallWorlds.NoteOf(this);
        ShadowNote = Shadows.NoteOf(this);
        UpdateSmallDots();
        UpdateLines();
        Mission.Update();
        Stars.Update();
    }

    private bool IsSelectedOrbitShown => _options.ShowSelectedOrbit && Selected?.Orbit is not null;

    /// <summary>A moon shows once its orbit is large enough to tell it from its planet. One can also be in view with its planet far off to the side.</summary>
    private void FindMoons()
    {
        _visibleMoons.Clear();
        _moonsShown.Clear();
        _moonsWithOrbit.Clear();
        if (!_options.ShowMoons) return;
        foreach (var moon in _system!.Moons)
        {
            var parent = At(moon.Parent!);
            double size = PixelsAcross((moon.Position - moon.Parent!.Position).Length * AuKm, parent);
            if (size < (moon.IsIrregular ? IrregularFrom : MoonFrom)) continue;
            bool withPlanet = Camera.Project(parent) is { } p && Camera.IsInPicture(p, size * DotsPerPixel);
            if (!withPlanet && !Camera.Sees(At(moon), DrawnRadius(moon))) continue;
            _visibleMoons.Add(moon);
            _moonsShown.Add(moon);
            bool orbit = moon.IsIrregular ? _options.ShowIrregularMoonOrbits && size > IrregularOrbitFrom : size > MoonOrbitFrom;
            if (withPlanet && orbit && _options.ShowMoonOrbits) _moonsWithOrbit.Add(moon);
        }
    }

    private void UpdateBalls()
    {
        _balls.Clear();
        Add(_system!.Sun, SunDot, SunMarker);
        foreach (var body in _system.MajorBodies)
        {
            switch (body)
            {
                case Planet: Add(body, PlanetDot, Rgb.FromArgb(body.ColorArgb)); break;
                case DwarfPlanet when _options.ShowDwarfPlanets: Add(body, DwarfDot, Palette.DwarfMarker); break;
                case NaturalSatellite when _options.ShowMoons && !_moonsShown.Contains(body): // no dot of its own, but it may be a ball already, drawn too large
                    if (Camera.DotsAcross(2 * DrawnRadius(body), At(body)) >= 1) Add(body, 0, default);
                    break;
            }
        }
        foreach (var moon in _visibleMoons) Add(moon, MoonDot, Palette.MoonMarker);
        foreach (var body in _apart) Add(body, PassedDot, Palette.SmallBodyLabel);
        // Nothing that is drawn may be nearer than the nearest distance of the picture. With the Sun in the middle that was a hundredth of the way to it, and the Earth vanished 1.5 million km from the eye (SS-087).
        double nearest = double.PositiveInfinity;
        foreach (var (body, ball) in _balls) if (body != Origin) nearest = Math.Min(nearest, (ball.Km - Camera.EyeKm).Length - Math.Max(ball.RadiusKm, DrawnRadius(body)));
        Camera.ClearKm = nearest;
    }

    /// <summary>A small world that the app knows the shape of. In the middle it is a ball, whatever the switch for asteroids says.</summary>
    private static bool IsShownAsWorld(CelestialBody body) => body is Asteroid or Comet && SmallWorlds.Has(body, out _);

    /// <param name="marker">The color while it is only a dot. It goes over to the ball's own while the ball grows out of it.</param>
    private void Add(CelestialBody body, double dot, Rgb marker)
    {
        var at = At(body);
        double radius = body.RadiusKm * GlobeLayers.DrawScale(body, _options.BodyScale), least = Watched is not null ? Math.Min(dot, 1) : dot * _options.MarkerSize * DotsPerPixel;
        var color = body is Asteroid or Comet || SmallWorlds.Has(body, out _) ? Palette.RockBall : Rgb.FromArgb(body.ColorArgb);
        if (least > 0 && Watched is null) color = Between(marker, color, Math.Clamp(Camera.DotsAcross(2 * radius, at) / least - 1, 0, 1));
        _balls.Add((body, new Ball(at, radius, color, body is Star, least)));
    }

    // ------------------------------------------------------------------ globes

    /// <summary>A body becomes a globe when it is so many times as wide as its dot, and this wide at least. Its map is fully there at twice that size.</summary>
    private const double GlobeFrom = 2, GlobeFromDots = 8;
    private const double NightSide = 0.2, TerminatorWidth = 1.2;
    private const string EarthId = "399";

    /// <summary>Paints the bodies with a map that are large enough as globes, and all others as balls.</summary>
    private void UpdateGlobes()
    {
        _globes.Clear();
        _shapes.Clear();
        Maps.Begin();
        GlobeSpec? black = null;
        double widest = 0;
        var balls = new List<Ball>(_balls.Count);
        foreach (var (body, ball) in _balls)
        {
            double from = Math.Max(GlobeFrom * ball.LeastDots, GlobeFromDots);
            var dark = ball;
            if (SmallWorlds.Has(body, out var world))
            {
                if (!DrawsGlobes || !AddShape(body, world, ball, from)) balls.Add(ball);
                continue;
            }
            if (body is not Star && DrawsGlobes && Shadows.Of(this, body, ball.Km, ball.RadiusKm, body.RadiusKm) is { } shading) dark = ball with { Shading = shading };
            if (!DrawsGlobes || !(Camera.DotsAcross(2.2 * ball.RadiusKm, ball.Km) >= from) || body is not (Star or Planet or DwarfPlanet or NaturalSatellite) || !GlobeCatalog.TryGet(body.Id, out var spec))
            {
                balls.Add(dark);
                continue;
            }
            double radius = spec.EquatorialKm * GlobeLayers.DrawScale(body, _options.BodyScale), dots = Camera.DotsAcross(2 * radius, ball.Km), part = Math.Clamp(dots / from - 1, 0, 1);
            if (dots < from) { balls.Add(dark); continue; }
            bool withMap = GlobeLayers.ShowSurfaceMap(spec, _options.LabelFeatures), large = dots >= GlobeThresholds.TerminatorPx * DotsPerPixel;
            int number = GlobeMaps.NumberOf(spec);
            var turn = spec.Rotation.BodyFixedToEcliptic(Utc);
            var globe = new Globe(ball.Km, radius, spec.PolarRatio, turn, Rgb.FromArgb(body.ColorArgb))
            {
                Map = withMap ? number : null, MapPart = part, Glows = spec.Emissive, LineColor = Palette.Terminator, LineWidth = large && !spec.Emissive ? TerminatorWidth * DotsPerPixel : 0,
                Night = withMap && spec.OwnLight > 0 ? NightSide + (1 - NightSide) * spec.OwnLight : NightSide, Air = _options.ShowEarthAir && body.Id == EarthId ? part : 0,
                Shading = spec.Emissive ? null : Shadows.Of(this, body, ball.Km, radius, spec.EquatorialKm),
            };
            _globes.Add((body, spec, globe));
            if (!Camera.Sees(ball.Km, radius)) continue;
            if (withMap) Maps.Want(spec, dots);
            if (withMap && large && dots > widest && Maps.ShowsBlackAreas(spec, turn.Transpose() * (Camera.EyeKm - ball.Km) * (1 / radius))) (black, widest) = (spec, dots);
        }
        BlackAreasInView = black;
        Layers.SetBalls(balls);
        Layers.SetShapes([.. _shapes.Select(s => s.Shape)]);
        Layers.SetGlobes([.. _globes.Select(g => g.Globe)]);
        Layers.SetLight(At(_system!.Sun));
        UpdateSunPicture();

        bool AddShape(CelestialBody body, SmallWorld world, Ball ball, double from)
        {
            double radius = DrawnRadius(body), dots = Camera.DotsAcross(2 * radius, ball.Km);
            if (!(dots >= from) || !SmallWorlds.IsReady(world.Shape!)) return false;
            double part = Math.Clamp(dots / from - 1, 0, 1);
            var turn = TurnOf(world);
            var map = SmallWorlds.MapOf(world);
            _shapes.Add((body, world, new Shape(SmallWorlds.MeshOf(world), ball.Km, radius / world.Shape!.GreatestRadiusKm, turn, Palette.RockBall)
            {
                Map = map is null ? null : GlobeMaps.NumberOf(map), MapPart = part, Night = NightSide, ShadesItself = !world.IsSmooth, Dust = SmallWorlds.DustOf(body, world, part), Sunlight = Shadows.SunFor(this, body),
            }));
            if (map is null || !Camera.Sees(ball.Km, radius)) return true;
            Maps.Want(map, dots);
            if (dots >= GlobeThresholds.TerminatorPx * DotsPerPixel && dots > widest && Maps.ShowsBlackAreas(map, turn.Transpose() * (Camera.EyeKm - ball.Km) * (1 / radius))) (black, widest) = (map, dots);
            return true;
        }
    }

    /// <summary>A planet, moon or small world that a craft of a mission can be at, by its Horizons id.</summary>
    internal CelestialBody? WorldOf(string? id) => _system?.MajorBodies.FirstOrDefault(b => b.Id == id) ?? _system?.PassedSmallBodies.FirstOrDefault(b => b.Id == id);

    /// <summary>The date for which a world is shown turned: another than the picture's while a time lapse holds it.</summary>
    internal double TurnedAsOnJd(string id) => HeldWorlds.FirstOrDefault(h => h.Id == id) is { Id: not null } held ? AstroTime.ToJulianDayTT(held.Utc) : JdTT;

    /// <summary>How a small world is shown turned.</summary>
    private Matrix3d TurnOf(SmallWorld world)
    {
        var held = HeldWorlds.FirstOrDefault(h => h.Id == world.Id);
        return held.Axes ?? world.Spin!.BodyFixedToEcliptic(held.Id is null ? Utc : held.Utc);
    }

    /// <summary>
    /// A place, in km from the one in the middle, that is inside a small world as it is drawn or hardly above its ground: moved straight up to a little above it. Null if it is well clear.
    /// </summary>
    /// <param name="clearRadii">How far above, in greatest radii of the world.</param>
    public Vector3d? AboveShape(CelestialBody body, Vector3d km, double clearRadii)
    {
        if (!SmallWorlds.Has(body, out var world) || !SmallWorlds.IsReady(world.Shape!)) return null;
        var (shape, turn, middle) = (world.Shape!, TurnOf(world), At(body));
        double larger = GlobeLayers.DrawScale(body, _options.BodyScale), clear = clearRadii * shape.GreatestRadiusKm;
        var own = turn.Transpose() * (km - middle) * (1 / larger);
        if (own.Length > shape.GreatestRadiusKm + clear || !(own.Length > 0) || shape.HeightKm(own) >= clear) return null;
        var way = own.Normalized();
        double low = Math.Max(own.Length, shape.GroundBelow(own)?.Length ?? 0), high = shape.GreatestRadiusKm + clear;
        for (int k = 0; k < 30 && high - low > 1e-4 * clear; k++)
        {
            double between = (low + high) / 2;
            if (shape.HeightKm(way * between) < clear) low = between;
            else high = between;
        }
        return middle + turn * way * (high * larger);
    }

    private void UpdateRings()
    {
        (Rings, RingNote) = DrawsGlobes ? PlanetRings.Of(this) : ([], "");
        Layers.SetRings([.. Rings.Select(r => r.Rings)]);
    }

    /// <summary>The body as it is drawn, for what it hides: the radius of its equator, its axis, and how much shorter it is from pole to pole. A plain ball is round. Of a measured shape only the ball that is all inside it: for the rest see <see cref="ShapesInView"/>.</summary>
    public (Sphere Ball, Vector3d Pole, double PolarRatio) FormOf(CelestialBody body, Ball ball)
    {
        foreach (var (b, _, globe) in _globes) if (b == body) return (new(globe.Km, globe.RadiusKm), globe.Turn * new Vector3d(0, 0, 1), globe.PolarRatio);
        foreach (var (b, world, shape) in _shapes) if (b == body) return (new(shape.Km, SmallWorlds.InnerKm(world) * shape.Scale), new(0, 0, 1), 1);
        return (new(ball.Km, ball.RadiusKm), new(0, 0, 1), 1);
    }

    /// <summary>The worlds with their shapes, to ask what they hide.</summary>
    public List<(CelestialBody Body, SmallWorld World, ShapeInView Shape)> ShapesInView() => [.. _shapes.Select(s => (s.Body, s.World, new ShapeInView(s.World, s.Shape, Camera.EyeKm)))];

    private (MapPicture? Picture, int Card) _onTheSun;
    private SunTransits? _transits;

    private void UpdateSunPicture()
    {
        var sun = _globes.Find(g => g.Spec.Emissive);
        Sun.Update(sun.Globe is { } globe && Camera.Sees(globe.Km, globe.RadiusKm) ? PixelsAcross(2 * globe.RadiusKm, globe.Km) : 0, _transits!.PictureDate(Utc));
        if (_onTheSun == (Sun.Picture, Layers.Cards) || !Layers.IsOpen) return;
        _onTheSun = (Sun.Picture, Layers.Cards);
        int number = GlobeMaps.NumberOf(GlobeCatalog.All.First(g => g.Emissive));
        if (Sun.Picture is { } picture) Layers.SetMap(number, picture);
        else Layers.RemoveMap(number);
    }

    private static Rgb Between(Rgb a, Rgb b, double part)
    {
        byte Mix(byte x, byte y) => (byte)Math.Round(x + (y - x) * part);
        return new(Mix(a.R, b.R), Mix(a.G, b.G), Mix(a.B, b.B));
    }

    // ------------------------------------------------------------------ asteroids and comets

    private void UpdateSmallDots()
    {
        double marker = _options.MarkerSize * DotsPerPixel;
        var middle = Origin is Asteroid or Comet ? Origin : null;
        IReadOnlyList<CelestialBody> apart = middle is null || _apart.Contains(middle) ? _apart : [.. _apart, middle];
        var show = (Asteroids: _options.ShowAsteroids && Watched is null, Comets: _options.ShowComets && Watched is null);
        if (_smallBodiesFor is not { } made || (made.Asteroids, made.Comets) != show || !made.Apart.SequenceEqual(apart))
        {
            _smallBodiesFor = (show.Asteroids, show.Comets, apart);
            foreach (int id in Layers.Dots.Keys.ToList()) Layers.RemoveDots(id);
            _placed.Clear();
            if (show.Asteroids)
                foreach (var group in _system!.Asteroids.Where(a => !apart.Contains(a)).GroupBy(Palette.GroupOf))
                    Share(Part.Asteroids, 2 * (int)group.Key, group, Palette.ColorOf(group.Key), AsteroidDot);
            if (show.Comets)
                Share(Part.Comets, 0, _system!.Comets.Where(c => !apart.Contains(c)), Palette.CometMarker, CometDot);
        }
        var sun = At(_system!.Sun);
        foreach (var layer in _placed)
            Layers.SetPlaces(layer.Id, [.. layer.Bodies.Where(b => b is not Comet c || c.IsPlausiblyPresent(JdTT)).Select(Moved).Where(b => b is not Comet c || c.HasDot(JdTT)).Select(b => b.Position * AuKm)], layer.Color, layer.Size * marker);
        foreach (var (id, dots) in Layers.Dots.Where(d => PartOf(d.Key) != Part.Middle).ToList())
        {
            Layers.PlaceDots(id, sun);
            Layers.StyleDots(id, dots.Color, (PartOf(id) == Part.Asteroids ? AsteroidDot : CometDot) * marker);
        }

        // The one in the middle is drawn from its exact place: the card's is some km off, which would be seen from nearby.
        int own = Id(Part.Middle, 0);
        bool shown = middle is not null && !IsShownAsWorld(middle) && middle switch { Asteroid => _options.ShowAsteroids, Comet c => _options.ShowComets && c.HasDot(JdTT), _ => false };
        if (shown) Layers.SetPlaces(own, [Vector3d.Zero], middle is Asteroid a ? Palette.ColorOf(Palette.GroupOf(a)) : Palette.CometMarker, (middle is Asteroid ? AsteroidDot : CometDot) * marker);
        else Layers.RemoveDots(own);

        CelestialBody Moved(CelestialBody body) { body.UpdatePosition(JdTT); return body; }
    }

    /// <summary>Gives each body to the card if that can move it, and else to the list of those that are placed for each picture.</summary>
    private void Share(Part part, int number, IEnumerable<CelestialBody> bodies, Rgb color, double size)
    {
        List<OrbitDot> moved = [];
        List<CelestialBody> placed = [];
        foreach (var body in bodies)
        {
            if (body.Orbit is not KeplerOrbit orbit || !DotPainter.CanMove(orbit)) placed.Add(body);
            else if (body is Comet comet) moved.Add(new(orbit, comet.PlausiblyPresent.FromJd, comet.PlausiblyPresent.UntilJd, Comet.FarthestDotAu));
            else moved.Add(new(orbit));
        }
        if (moved.Count > 0) Layers.SetOrbits(Id(part, number), moved, color, size);
        if (placed.Count > 0) _placed.Add(new(Id(part, number + 1), color, size, placed));
    }

    // ------------------------------------------------------------------ lines

    private void UpdateLines()
    {
        _wanted.Clear();
        double jd = JdTT;
        var sun = At(_system!.Sun);
        if (Watched is null) KeepLines(jd, sun);
        foreach (int id in _lines.Keys.Where(id => !_wanted.Contains(id)).ToList())
        {
            _lines.Remove(id);
            Layers.RemoveLine(id);
        }
    }
    private IReadOnlyList<IReadOnlyList<Vector3d>>? _grid;

    private void KeepLines(double jd, Vector3d sun)
    {
        if (_options.ShowEclipticGrid)
        {
            _grid ??= [.. OrbitLines.Grid()];
            for (int k = 0; k < _grid.Count; k++) Keep(Id(Part.Grid, k), null, _grid[k], sun, Palette.Grid, 0.8);
        }
        if (_options.ShowAsteroids && _options.ShowAsteroidOrbits)
            for (int k = 0; k < Math.Min(_options.AsteroidOrbitCount, _asteroidsByBrightness.Count); k++)
                Keep(Id(Part.Asteroids, k), _asteroidsByBrightness[k], _orbits.Kept(_asteroidsByBrightness[k], jd, 128), sun, Palette.AsteroidOrbit, 0.8);
        if (_options.ShowComets && (_options.ShowCometOrbits || _options.ShowPeriodicCometOrbits))
        {
            int k = 0;
            foreach (var comet in _system!.Comets)
            {
                if ((_options.ShowCometOrbits && Math.Abs(jd - comet.PerihelionJd) < 365) || (_options.ShowPeriodicCometOrbits && comet.IsNumberedPeriodic))
                    Keep(Id(Part.Comets, k), comet, _orbits.Kept(comet, jd, 96, 60), sun, Palette.CometOrbit, 0.8);
                k++;
            }
        }
        int number = 0;
        foreach (var body in _system!.MajorBodies)
        {
            number++;
            if (body is Planet && _options.ShowPlanetOrbits && !(body == Selected && _options.ShowSelectedOrbit)) KeepAround(Id(Part.Planets, number), body, 360, sun, Rgb.FromArgb(body.ColorArgb).Dim(0.55), 1.1);
            else if (body is DwarfPlanet && _options.ShowDwarfPlanets && _options.ShowDwarfPlanetOrbits) KeepAround(Id(Part.Dwarfs, number), body, 256, sun, Palette.DwarfOrbit, 1);
            else if (body is NaturalSatellite moon && _moonsWithOrbit.Contains(moon)) KeepAround(Id(Part.Moons, number), moon, moon.IsIrregular ? 96 : 192, At(moon.Parent!), Palette.MoonOrbit, 1);
        }
        for (int k = 0; k < MissionWorlds.Count; k++)
        {
            if (WorldOf(MissionWorlds[k]) is not (Asteroid or Comet or DwarfPlanet) || WorldOf(MissionWorlds[k]) is not { } world || (IsSelectedOrbitShown && world.Id == Selected!.Id)) continue;
            if (world is DwarfPlanet && _options.ShowDwarfPlanets && _options.ShowDwarfPlanetOrbits) continue; // it has its line
            KeepAround(Id(Part.Worlds, k), world, 720, sun, world is DwarfPlanet ? Palette.DwarfOrbit : Palette.SmallBodyLabel.Dim(0.85), 1.2, exactly: (At(world) - Camera.EyeKm).Length < 0.1 * AuKm); // in the color of its name, to be seen among thousands of dots
        }
        if (IsSelectedOrbitShown) KeepAround(Id(Part.Selected, 0), Selected!, 720, Selected!.Parent is null ? sun : At(Selected.Parent), Palette.Selection, 1.6, exactly: true);
    }

    /// <summary>A line through points that stay as they are until there is another list of them.</summary>
    private void Keep(int id, CelestialBody? of, IReadOnlyList<Vector3d> path, Vector3d zero, Rgb color, double width)
    {
        if (!_lines.TryGetValue(id, out var made) || made.Of != of || !ReferenceEquals(made.Path, path)) Draw(id, of, path, color, width);
        Finish(id, zero, color, width);
    }

    /// <summary>A line that is made round the place where the body is, and anew when it has gone on.</summary>
    /// <param name="exactly">For every date anew, however little the body has moved. So it is also for the body in the middle and the one that it goes round: a planet with a large moon swings about, by
    /// thousands of km, and a line made some days before would miss it.</param>
    private void KeepAround(int id, CelestialBody body, int pieces, Vector3d zero, Rgb color, double width, bool exactly = false)
    {
        if (!_lines.TryGetValue(id, out var made) || made.Of != body || (exactly || body == Origin || body == Origin!.Parent ? made.Jd != JdTT : !OrbitLines.StillHolds(body, made.Jd, JdTT))) Draw(id, body, _orbits.Around(body, JdTT, pieces), color, width);
        Finish(id, zero, color, width);
    }

    private void Draw(int id, CelestialBody? of, IReadOnlyList<Vector3d> path, Rgb color, double width)
    {
        var km = new Vector3d[path.Count];
        for (int k = 0; k < km.Length; k++) km[k] = path[k] * AuKm;
        Layers.SetLine(id, km, color, width * DotsPerPixel);
        _lines[id] = (of, JdTT, path);
    }

    private void Finish(int id, Vector3d zero, Rgb color, double width)
    {
        _wanted.Add(id);
        Layers.StyleLine(id, color, width * DotsPerPixel);
        Layers.PlaceLine(id, zero);
    }
}
