using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using HelixToolkit.Wpf;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Rings;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// Draws the rings of Jupiter, Saturn, Uranus and Neptune from <see cref="RingCatalog"/>. A wide ring is a flat surface, cut along the edge of its planet's shadow. A narrow one is a line at least one dot
/// wide, with a strip of its true width on it where that is more than a dot.
/// </summary>
internal sealed class RingRenderer
{
    private const double AuKm = 149_597_870.7;

    /// <summary>The planet is this wide on the screen, in dots, when its thin or brightened rings begin to show, and when they show fully: nearer together they would run into one bright patch.</summary>
    private const double FadeFrom = 60, FadeUntil = 120;

    /// <summary>The planet is at least this wide on the screen, in dots, when a note says how its rings are drawn.</summary>
    private const double NotePx = 150;

    /// <summary>The shadow is cut anew when the Sun has moved by this much, seen from the planet.</summary>
    private const double SunMovesDeg = 0.1;

    /// <summary>
    /// Wide rings are moved away from the camera by this many dots on the screen, and at least by this part of their size, so that a narrow ring or the orbit of a moon in the same plane lies on them. A line
    /// is a dot wide and faces the camera, so without this half of it would be under the ring.
    /// </summary>
    private const double UnderPx = 0.8, Under = 1e-3;

    /// <summary>A wide ring is made of so many pieces around the planet. Each has as many dots across as it needs: seen from low above the plane, the near and far parts are much narrower than the sides.</summary>
    private const int Parts = 48;

    /// <summary>A narrow ring or an arc, as it is drawn.</summary>
    internal sealed class Line(string name, NarrowRing? ring, RingArc? arc)
    {
        public string Name => name;
        public NarrowRing? Ring => ring;
        public bool IsArc => arc is not null;
        public RingArc? Arc => arc;
        public ThinLines Visual { get; } = new();
        /// <summary>The strip of the ring's true width, in km along the rings' axes; empty for an arc.</summary>
        public GeometryModel3D Ribbon { get; } = new();
        public ModelVisual3D RibbonVisual { get; } = new();
        /// <summary>The line around the planet, in AU from its center, along the axes of the scene.</summary>
        public Point3DCollection Points { get; set; } = [];
        public Material? Paint { get; set; }
        public (byte Level, byte Alpha)? Painted { get; set; }
        /// <summary>The angle it was made for: where it is nearest to the planet, or an arc's middle.</summary>
        public double MadeFor { get; set; } = double.NaN;
        public bool Shows => Visual.Points is { Count: > 0 };
        public bool ShowsWidth => RibbonVisual.Content is not null;
    }

    internal sealed class Part
    {
        public GeometryModel3D Lit { get; } = new();
        public GeometryModel3D Shaded { get; } = new();
        public int Width { get; set; }
    }

    /// <summary>The rings of one planet, as they are drawn.</summary>
    internal sealed class Drawn(Planet planet, RingSystem rings)
    {
        public Planet Planet => planet;
        public RingSystem Rings => rings;
        public double InnerKm { get; } = rings.Look == RingLook.AsTheyAre ? SaturnProfile.Default.InnerKm : rings.Bands.Count > 0 ? rings.Bands.Min(b => b.InnerKm) : 0;
        public double OuterKm { get; } = rings.Look == RingLook.AsTheyAre ? SaturnProfile.Default.OuterKm : rings.Bands.Count > 0 ? rings.Bands.Max(b => b.OuterKm) : 0;
        /// <summary>The pieces of the wide rings around the planet: what is in the Sun and what is in the planet's shadow, and how many dots they have across.</summary>
        public IReadOnlyList<Part> Parts { get; } = rings.Bands.Count > 0 ? [.. Enumerable.Range(0, RingRenderer.Parts).Select(_ => new Part())] : [];
        public Model3DGroup All { get; } = new();
        public RingSurface? Surface { get; set; }
        public ModelVisual3D Bands { get; } = new();
        public IReadOnlyList<Line> Lines { get; } = [.. rings.Narrow.Select(r => new Line(r.Name, r, null)), .. rings.Arcs.Select(a => new Line(a.Name, null, a))];
        /// <summary>From the plane of the rings (z along its pole) to the scene's axes.</summary>
        public Matrix3d Axes { get; set; }
        public Point3D Place { get; set; }
        public double Scale { get; set; } = double.NaN;
        public Vector3d ToSun { get; set; }
        /// <summary>The direction of the Sun, along the plane's axes, that the shadow was cut for.</summary>
        public Vector3d? CutFor { get; set; }
        /// <summary>The axes and the scale that the lines were made with.</summary>
        public (Vector3d Pole, double Scale)? LinesMadeWith { get; set; }
        public RingView? PaintedFor { get; set; }
        public byte PaintedWith { get; set; }
    }

    private readonly HelixViewport3D _viewport;
    private readonly List<Drawn> _drawn = [];
    private double _jd;

    public RingRenderer(HelixViewport3D viewport)
    {
        _viewport = viewport;
        _viewport.Children.Add(Visual);
    }

    /// <summary>
    /// All the rings. They must be drawn after everything that can be seen through them: WPF writes the depth of transparent surfaces too, and leaves out what comes after and lies behind.
    /// </summary>
    public ModelVisual3D Visual { get; } = new();

    /// <summary>What to say about how the rings in view are drawn; empty if there is nothing to say.</summary>
    public string Note { get; private set; } = "";

    internal Drawn? Of(CelestialBody planet) => _drawn.Find(d => d.Planet == planet);

    /// <summary>Makes the rings of the planets of a system, in place of those before.</summary>
    public void Attach(SolarSystem system)
    {
        Visual.Children.Clear();
        _drawn.Clear();
        Note = "";
        foreach (var planet in system.Planets)
        {
            if (RingCatalog.For(planet.Id) is not { } rings) continue;
            var d = new Drawn(planet, rings);
            // The wide rings first: a narrow one lies on them.
            if (rings.Bands.Count > 0) Visual.Children.Add(d.Bands);
            foreach (var line in d.Lines)
            {
                if (line.Ring is not null) Visual.Children.Add(line.RibbonVisual);
                Visual.Children.Add(line.Visual);
            }
            _drawn.Add(d);
        }
    }

    /// <summary>Puts the visual back to where it is drawn after all others but <paramref name="last"/>.</summary>
    public void KeepLast(Visual3D last)
    {
        var children = _viewport.Children;
        int at = children.Count - 1;
        if (at >= 0 && ReferenceEquals(children[at], last)) at--;
        if (at >= 0 && ReferenceEquals(children[at], Visual)) return;
        children.Remove(Visual);
        children.Insert(children.Count > 0 && ReferenceEquals(children[^1], last) ? children.Count - 1 : children.Count, Visual);
    }

    /// <summary>Places the rings and turns them to where they are at a time.</summary>
    /// <param name="jdTT">The time, in Terrestrial Time.</param>
    public void UpdateWorld(DateTime utc, double jdTT, double bodyScale, Func<CelestialBody, Point3D> toScene, Vector3d sunHelio)
    {
        _jd = jdTT;
        foreach (var d in _drawn)
        {
            d.Place = toScene(d.Planet);
            d.ToSun = (sunHelio - d.Planet.Position).Normalized();
            d.Scale = bodyScale;
            d.Axes = AxesAt(d.Planet, utc);
        }
    }

    /// <summary>The plane of the planet's equator, with the pole that the planet turns eastward around: the pole of the globe, or the opposite one.</summary>
    private static Matrix3d AxesAt(Planet planet, DateTime utc)
    {
        var (ra, dec) = planet.Pole;
        if (GlobeCatalog.TryGet(planet.Id, out var globe))
        {
            var pole = globe.Rotation.BodyFixedToEcliptic(utc) * new Vector3d(0, 0, 1);
            if (Vector3d.Dot(pole, Frames.PoleVector(ra, dec)) < 0) pole = -pole;
            pole = Frames.EclipticFromEquatorial.Transpose() * pole;
            (ra, dec) = (Math.Atan2(pole.Y, pole.X) / Frames.Deg, Math.Asin(Math.Clamp(pole.Z, -1, 1)) / Frames.Deg);
        }
        return Frames.EclipticFromPlaneWithPole(ra, dec);
    }

    /// <summary>Makes what the camera needs to see: the colors for its height above the rings, and the widths.</summary>
    public void UpdateCamera(Projector proj)
    {
        Note = "";
        double widest = NotePx;
        foreach (var d in _drawn)
        {
            if (double.IsNaN(d.Scale)) continue; // not placed yet
            double px = proj.PixelSize(2 * d.Planet.RadiusKm / AuKm * d.Scale, d.Place);
            double alpha = d.Rings.Look == RingLook.AsTheyAre ? 1 : Math.Clamp((px - FadeFrom) / (FadeUntil - FadeFrom), 0, 1);
            bool shown = alpha > 0 && (d.Rings.Look != RingLook.AsTheyAre || px > 1) && proj.SeesPartOf(d.Place, d.Rings.OuterKm / AuKm * d.Scale);
            if (!shown)
            {
                Hide(d);
                continue;
            }
            var pole = d.Axes * new Vector3d(0, 0, 1);
            var toEye = new Vector3d(proj.Eye.X - d.Place.X, proj.Eye.Y - d.Place.Y, proj.Eye.Z - d.Place.Z);
            double distance = toEye.Length;
            double sun = Vector3d.Dot(d.ToSun, pole), eye = distance > 0 ? Vector3d.Dot(toEye, pole) / distance : 1;
            var view = new RingView(Math.Abs(sun), Math.Abs(eye), sun >= 0 == eye >= 0, distance > 0 ? Math.Acos(Math.Clamp(Vector3d.Dot(toEye, d.ToSun) / distance, -1, 1)) / Frames.Deg : 0);
            CutShadow(d);
            if (d.Rings.Bands.Count > 0) ShowBands(d, proj, view, eye >= 0 ? 1 : -1, distance, alpha);
            ShowLines(d, proj, view, alpha, distance);
            d.PaintedFor = d.PaintedFor is { } before && before.LooksLike(view) ? before : view;
            if (px >= widest && d.Rings.Note != "" && RingInView(d, proj)) (Note, widest) = (d.Rings.Note, px);
        }
    }

    private static void Hide(Drawn d)
    {
        d.Bands.Content = null;
        foreach (var line in d.Lines)
        {
            if (line.Shows) line.Visual.Points = [];
            line.RibbonVisual.Content = null;
        }
    }

    private static Vector3d Flattened(Drawn d) => d.Axes.Transpose() * d.ToSun;

    private static double Reach(Drawn d, Vector3d sun, double angle) =>
        GlobeCatalog.TryGet(d.Planet.Id, out var globe) ? RingShape.ShadowReach(sun, globe.EquatorialKm, globe.PolarRatio, angle) : RingShape.ShadowReach(sun, d.Planet.RadiusKm, 1, angle);

    /// <summary>Cuts the wide rings along the edge of the shadow, if the Sun has moved.</summary>
    private static void CutShadow(Drawn d)
    {
        var sun = Flattened(d);
        if (d.CutFor is { } before && Math.Acos(Math.Clamp(Vector3d.Dot(before, sun), -1, 1)) < SunMovesDeg * Frames.Deg) return;
        bool shadow = d.Rings.Look == RingLook.AsTheyAre;
        if (d.CutFor is not null && !shadow) return; // round, whatever the Sun does
        d.CutFor = sun;
        if (shadow) d.LinesMadeWith = null; // the narrow ones are in the dark there too
        if (d.Rings.Bands.Count == 0) return;
        d.All.Children.Clear();
        for (int k = 0; k < Parts; k++)
        {
            var part = d.Parts[k];
            (part.Lit.Geometry, part.Shaded.Geometry) = RingShape.Cut(d.InnerKm, d.OuterKm, shadow ? a => Reach(d, sun, a) : null, k, Parts);
            if (part.Lit.Geometry is not null) d.All.Children.Add(part.Lit);
            if (part.Shaded.Geometry is not null) d.All.Children.Add(part.Shaded);
        }
    }

    private static MatrixTransform3D Transform(Drawn d, double offKm)
    {
        double s = d.Scale / AuKm;
        Vector3d x = d.Axes * new Vector3d(s, 0, 0), y = d.Axes * new Vector3d(0, s, 0), z = d.Axes * new Vector3d(0, 0, s), p = z * offKm;
        return new MatrixTransform3D(new Matrix3D(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, d.Place.X + p.X, d.Place.Y + p.Y, d.Place.Z + p.Z, 1));
    }

    private static void ShowBands(Drawn d, Projector proj, RingView view, int side, double distance, double alpha)
    {
        byte shows = RingPaint.ToByte(alpha);
        bool repaint = d.Surface is null || d.PaintedWith != shows || d.PaintedFor is not { } before || !before.LooksLike(view);
        if (repaint)
        {
            d.Surface = new RingSurface(d.Rings, d.InnerKm, d.OuterKm, view, alpha);
            (d.PaintedWith, d.PaintedFor) = (shows, view);
        }
        double under = Math.Max(Under * d.OuterKm, UnderPx * distance / proj.PixelsPerRadian * AuKm / d.Scale);
        var transform = Transform(d, -side * under);
        if (d.All.Transform.Value != transform.Value) d.All.Transform = transform;
        for (int k = 0; k < Parts; k++)
        {
            var part = d.Parts[k];
            int width = RingPaint.WidthFor(Across(d, proj, transform.Value, (k + 0.5) / Parts));
            if (!repaint && part.Width == width) continue;
            part.Width = width;
            var (lit, shaded) = d.Surface!.Of(width);
            part.Lit.Material = part.Lit.BackMaterial = lit;
            part.Shaded.Material = part.Shaded.BackMaterial = shaded;
        }
        if (d.Bands.Content is null) d.Bands.Content = d.All;
    }

    /// <summary>How many dots on the screen a part of the ring is wide from edge to edge; without end if an edge is not in front of the camera.</summary>
    private static double Across(Drawn d, Projector proj, Matrix3D toScene, double around)
    {
        double a = 2 * Math.PI * around, cos = Math.Cos(a), sin = Math.Sin(a);
        return proj.TryProject(toScene.Transform(new Point3D(d.InnerKm * cos, d.InnerKm * sin, 0)), out var inner) && proj.TryProject(toScene.Transform(new Point3D(d.OuterKm * cos, d.OuterKm * sin, 0)), out var outer)
            ? (outer - inner).Length : double.PositiveInfinity;
    }

    private void ShowLines(Drawn d, Projector proj, RingView view, double alpha, double distance)
    {
        if (d.Lines.Count == 0) return;
        MakeLines(d);
        double nearest = NearestToRings(d, proj);
        var place = new TranslateTransform3D(d.Place.X, d.Place.Y, d.Place.Z);
        var ribbons = Transform(d, 0);
        double beyond = distance + d.Planet.RadiusKm / AuKm * d.Scale;
        foreach (var line in d.Lines)
        {
            double level = line.IsArc ? RingPaint.ArcLevel : RingPaint.Narrow(d.Rings, line.Ring!, view);
            double widthPx = line.Ring is { } ring ? ring.MaxWidthKm / AuKm * d.Scale / nearest * proj.PixelsPerRadian : 0;
            double shows = alpha;
            bool thin = true;
            if (d.Rings.Look == RingLook.AsTheyAre)
            {
                // As faint as a line under a dot wide really looks; wider than that it is only the strip.
                shows *= RingLight.Opacity(line.Ring!.Tau, view.SinView) * Math.Min(1, widthPx);
                thin = widthPx < 1;
            }
            if (line.Points.Count == 0) thin = false;
            Paint(line, d.Rings, level, shows);
            line.Visual.Thickness = line.IsArc ? 2.5 : 1;
            line.Visual.ClearFrom = beyond;
            if (line.Visual.Transform.Value != place.Value) line.Visual.Transform = place;
            var points = thin && line.Painted!.Value.Alpha > 0 ? line.Points : null;
            if (points is null) { if (line.Shows) line.Visual.Points = []; }
            else if (!ReferenceEquals(line.Visual.Points, points)) line.Visual.Points = points;

            bool wide = line.Ring is not null && widthPx >= 1;
            if (wide && line.Ribbon.Transform.Value != ribbons.Value) line.Ribbon.Transform = ribbons;
            var content = wide ? line.Ribbon : null;
            if (!ReferenceEquals(line.RibbonVisual.Content, content)) line.RibbonVisual.Content = content;
        }
    }

    private static void Paint(Line line, RingSystem rings, double level, double alpha)
    {
        var painted = (RingPaint.ToByte(level), RingPaint.ToByte(alpha));
        if (line.Painted == painted) return;
        line.Painted = painted;
        line.Paint = RingPaint.Plain(rings, level, alpha);
        line.Visual.SetPaint(line.Paint);
        line.Ribbon.Material = line.Ribbon.BackMaterial = line.Paint;
    }

    /// <summary>Makes the lines and strips again where they have turned, by half a degree for a ring and a tenth for an arc.</summary>
    private void MakeLines(Drawn d)
    {
        var made = (Pole: d.Axes * new Vector3d(0, 0, 1), d.Scale);
        bool all = d.LinesMadeWith is not { } before || before.Scale != made.Scale || (before.Pole - made.Pole).Length > 1e-5;
        if (all) d.LinesMadeWith = made;
        var sun = Flattened(d);
        foreach (var line in d.Lines)
        {
            double angle = line.Arc?.MiddleDeg(_jd) ?? line.Ring!.PeriapsisDegAt(_jd);
            if (!all && Math.Abs(Frames.NormalizeDegrees(angle - line.MadeFor + 180) - 180) < (line.IsArc ? 0.1 : line.Ring!.Eccentricity > 0 ? 0.5 : 360) && (line.Arc is null || line.Arc.IsThere(_jd) == line.Points.Count > 0)) continue;
            line.MadeFor = angle;
            if (line.Arc is { } arc)
            {
                line.Points = arc.IsThere(_jd) ? Around(d, _ => d.Rings.ArcRadiusKm, angle - arc.LengthDeg / 2, angle + arc.LengthDeg / 2, 16) : [];
                continue;
            }
            var ring = line.Ring!;
            double jd = _jd;
            // In the planet's shadow there is nothing to see of it.
            Func<double, double> radius = d.Rings.Look == RingLook.AsTheyAre
                ? a => ring.At(a, jd).RadiusKm is var r && r < Reach(d, sun, a * Frames.Deg) ? double.NaN : r
                : a => ring.At(a, jd).RadiusKm;
            line.Points = Around(d, radius, 0, 360, RingShape.Steps);
            line.Ribbon.Geometry = RingShape.Between(a =>
            {
                double r = radius(a / Frames.Deg), half = ring.At(a / Frames.Deg, jd).WidthKm / 2;
                return double.IsNaN(r) ? (0, 0) : (r - half, r + half);
            });
        }
    }

    /// <summary>Pieces of line around the planet between two longitudes, in AU from its center along the axes of the scene.</summary>
    private static Point3DCollection Around(Drawn d, Func<double, double> radiusKm, double fromDeg, double toDeg, int pieces)
    {
        var points = new Point3DCollection(2 * pieces);
        Point3D? last = null;
        for (int k = 0; k <= pieces; k++)
        {
            double angle = fromDeg + (toDeg - fromDeg) * k / pieces, r = radiusKm(angle);
            if (double.IsNaN(r))
            {
                last = null;
                continue;
            }
            var p = d.Axes * new Vector3d(Math.Cos(angle * Frames.Deg), Math.Sin(angle * Frames.Deg), 0) * (r / AuKm * d.Scale);
            var point = new Point3D(p.X, p.Y, p.Z);
            if (last is { } from)
            {
                points.Add(from);
                points.Add(point);
            }
            last = point;
        }
        points.Freeze();
        return points;
    }

    /// <summary>How far the camera is from the nearest part of the rings' plane that has narrow rings, in AU.</summary>
    private static double NearestToRings(Drawn d, Projector proj)
    {
        var at = d.Axes.Transpose() * new Vector3d(proj.Eye.X - d.Place.X, proj.Eye.Y - d.Place.Y, proj.Eye.Z - d.Place.Z);
        double flat = Math.Sqrt(at.X * at.X + at.Y * at.Y), unit = d.Scale / AuKm;
        double inner = d.Rings.Narrow.Min(r => r.SemiMajorKm * (1 - r.Eccentricity)) * unit, outer = d.Rings.Narrow.Max(r => r.SemiMajorKm * (1 + r.Eccentricity)) * unit;
        double aside = flat - Math.Clamp(flat, inner, outer);
        return Math.Max(Math.Sqrt(aside * aside + at.Z * at.Z), unit); // not under a kilometer
    }

    /// <summary>Whether some part of the brightest ring is in the picture and not behind the planet.</summary>
    private static bool RingInView(Drawn d, Projector proj)
    {
        double r = (d.Rings.Narrow.Count > 0 ? d.Rings.Narrow[^1].SemiMajorKm : d.Rings.Bands.MaxBy(b => b.Tau)!.OuterKm) / AuKm * d.Scale;
        var eye = new Vector3d(proj.Eye.X, proj.Eye.Y, proj.Eye.Z);
        var center = new Vector3d(d.Place.X, d.Place.Y, d.Place.Z);
        double ball = d.Planet.RadiusKm / AuKm * d.Scale;
        for (int k = 0; k < 120; k++)
        {
            double a = 2 * Math.PI * k / 120;
            var p = center + d.Axes * new Vector3d(r * Math.Cos(a), r * Math.Sin(a), 0);
            if (!proj.TryProject(new Point3D(p.X, p.Y, p.Z), out var at) || !proj.IsOnScreen(at)) continue;
            var way = p - eye;
            double part = Math.Clamp(Vector3d.Dot(center - eye, way) / way.LengthSquared, 0, 1);
            if ((eye + way * part - center).Length > ball) return true;
        }
        return false;
    }
}
