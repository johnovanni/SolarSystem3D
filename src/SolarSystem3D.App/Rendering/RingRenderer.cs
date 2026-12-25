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
    /// Wide rings are drawn a little farther from the camera than they are, and larger to match, so that nothing moves on the screen: then a narrow ring or the orbit of a moon in the same plane lies on them.
    /// A line is a dot wide and faces the camera, so without this half of it would be under the ring. This is by how many dots, and at most how many km.
    /// </summary>
    private const double UnderPx = 0.8, UnderKm = 3000;

    /// <summary>A wide ring is made of so many pieces around the planet. Each has a picture of its own, for how it is seen.</summary>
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
        public (byte Level, byte Alpha, byte Strip)? Painted { get; set; }
        /// <summary>The angle it was made for: where it is nearest to the planet, or an arc's middle.</summary>
        public double MadeFor { get; set; } = double.NaN;
        /// <summary>For an arc: whether there was one on the date that it was made for. It may still have no points, in the planet's shadow.</summary>
        public bool WasThere { get; set; }
        public bool Shows => Visual.Points is { Count: > 0 };
        public bool ShowsWidth => RibbonVisual.Content is not null;
    }

    internal sealed class Part
    {
        public GeometryModel3D Lit { get; } = new();
        public GeometryModel3D Shaded { get; } = new();
        public RingSheet Sheet { get; } = new();
        /// <summary>A picture for this piece alone, when it is near the camera.</summary>
        public RingPicture Own { get; } = new();
    }

    /// <summary>The rings of one planet, as they are drawn.</summary>
    internal sealed class Drawn(Planet planet, RingSystem rings)
    {
        public Planet Planet => planet;
        public RingSystem Rings => rings;
        public double InnerKm { get; } = rings.Look == RingLook.AsTheyAre ? SaturnProfile.Default.InnerKm : rings.Bands.Count > 0 ? rings.Bands.Min(b => b.InnerKm) : 0;
        public double OuterKm { get; } = rings.Look == RingLook.AsTheyAre ? SaturnProfile.Default.OuterKm : rings.Bands.Count > 0 ? rings.Bands.Max(b => b.OuterKm) : 0;
        /// <summary>The pieces of the wide rings around the planet: what is in the Sun and what is in the planet's shadow.</summary>
        public IReadOnlyList<Part> Parts { get; } = rings.Bands.Count > 0 ? [.. Enumerable.Range(0, RingRenderer.Parts).Select(_ => new Part())] : [];
        /// <summary>The picture of all pieces that are not near the camera.</summary>
        public RingPicture Shared { get; } = new();
        public Model3DGroup All { get; } = new();
        /// <summary>What never changes about how the wide rings look; made when they are first seen.</summary>
        public RingProfile? Profile { get; set; }
        public RingTable? Table { get; set; }
        /// <summary>From where the wide rings were seen last.</summary>
        public RingSeen? Seen { get; set; }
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

    /// <summary>Whether some rings are painted for where the camera was a moment ago. If it stands still now, the next <see cref="UpdateCamera"/> paints them for where it is.</summary>
    public bool HasMoreToDraw { get; private set; }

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
        HasMoreToDraw = false;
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
            if (d.Rings.Bands.Count > 0) ShowBands(d, proj, view, toEye, alpha);
            ShowLines(d, proj, view, alpha, distance);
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
        d.CutFor = sun;
        d.LinesMadeWith = null; // the narrow ones are in the dark there too
        if (d.Rings.Bands.Count == 0) return;
        d.All.Children.Clear();
        for (int k = 0; k < Parts; k++)
        {
            var part = d.Parts[k];
            Cut(d, part, k);
            if (part.Lit.Geometry is not null) d.All.Children.Add(part.Lit);
            if (part.Shaded.Geometry is not null) d.All.Children.Add(part.Shaded);
        }
    }

    private static void Cut(Drawn d, Part part, int k)
    {
        var sun = d.CutFor!.Value;
        (part.Lit.Geometry, part.Shaded.Geometry) = RingShape.Cut(d.InnerKm, d.OuterKm, a => Reach(d, sun, a), k, Parts, Math.Max(2, part.Sheet.PaintedRows), part.Sheet.FirstRow, part.Sheet.Picture?.Rows ?? 0);
    }

    private static MatrixTransform3D Transform(Drawn d, double farther = 0, Point3D eye = default)
    {
        double s = d.Scale / AuKm;
        Vector3d x = d.Axes * new Vector3d(s, 0, 0), y = d.Axes * new Vector3d(0, s, 0), z = d.Axes * new Vector3d(0, 0, s);
        double larger = 1 + farther;
        x *= larger;
        y *= larger;
        z *= larger;
        var p = d.Place + (d.Place - eye) * farther;
        return new MatrixTransform3D(new Matrix3D(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, p.X, p.Y, p.Z, 1));
    }

    private void ShowBands(Drawn d, Projector proj, RingView view, Vector3d toEye, double alpha)
    {
        double unit = d.Scale / AuKm;
        var seen = new RingSeen(d.Axes.Transpose() * toEye * (1 / unit), Flattened(d), proj.PixelsPerRadian, alpha);
        double farther = Math.Min(UnderPx / proj.PixelsPerRadian / Math.Max(view.SinView, 0.02), UnderKm / Math.Max(1, seen.Eye.Length));
        d.All.Transform = Transform(d, farther, proj.Eye);

        var table = d.Table;
        if (table is null || !table.IsFor(view.SinSun, view.Lit))
            table = d.Table = new RingTable(d.Profile ??= new RingProfile(d.Rings, d.InnerKm, d.OuterKm), view.SinSun, view.Lit);
        bool still = d.Seen == seen;
        d.Seen = seen;
        var again = new bool[Parts];
        int width = RingPaint.Fewest;
        for (int k = 0; k < Parts; k++)
        {
            var sheet = d.Parts[k].Sheet;
            again[k] = sheet.Begin(table, seen, 2 * Math.PI * k / Parts, 2 * Math.PI * (k + 1) / Parts, still);
            HasMoreToDraw |= sheet.PaintedFor != seen;
            if (sheet.Shares) width = Math.Max(width, sheet.Width);
        }
        bool resized = width > d.Shared.Width || 4 * width <= d.Shared.Width;
        if (resized) d.Shared.Resize(width, Parts * RingSheet.SharedRows);
        var rows = new List<(RingSheet Sheet, int Row)>();
        var pictures = new HashSet<RingPicture>();
        for (int k = 0; k < Parts; k++)
        {
            var part = d.Parts[k];
            var sheet = part.Sheet;
            if (!again[k] && !(resized && sheet.Shares)) continue;
            bool moved;
            if (sheet.Shares) moved = sheet.Put(d.Shared, k * RingSheet.SharedRows, RingSheet.SharedRows);
            else
            {
                part.Own.Resize(sheet.Width, sheet.Rows);
                moved = sheet.Put(part.Own, 0, sheet.Rows);
            }
            if (moved)
            {
                Cut(d, part, k);
                part.Lit.Material = part.Lit.BackMaterial = sheet.Picture!.Lit;
                part.Shaded.Material = part.Shaded.BackMaterial = sheet.Picture.Shaded;
            }
            pictures.Add(sheet.Picture!);
            for (int row = 0; row < sheet.PaintedRows; row++) rows.Add((sheet, row));
        }
        // Row by row on all cores: near the camera a few pieces have nearly all the dots.
        if (rows.Count > 0) Parallel.For(0, rows.Count, k => rows[k].Sheet.Work(rows[k].Row));
        foreach (var picture in pictures) picture.Show();
        if (d.Bands.Content is null) d.Bands.Content = d.All;
    }

    private void ShowLines(Drawn d, Projector proj, RingView view, double alpha, double distance)
    {
        if (d.Lines.Count == 0) return;
        MakeLines(d);
        double nearest = NearestToRings(d, proj);
        var place = new TranslateTransform3D(d.Place.X, d.Place.Y, d.Place.Z);
        var ribbons = Transform(d);
        double beyond = distance + d.Planet.RadiusKm / AuKm * d.Scale;
        foreach (var line in d.Lines)
        {
            double level = line.IsArc ? RingPaint.Arc(d.Rings, view) : RingPaint.Narrow(d.Rings, line.Ring!, view);
            double widthPx = line.Ring is { } ring ? ring.MaxWidthKm / AuKm * d.Scale / nearest * proj.PixelsPerRadian : 0;
            double shows = alpha, strip = alpha;
            if (d.Rings.Look == RingLook.AsTheyAre)
            {
                // The line is as faint as one so far under a dot wide really looks, all around the planet: between how it is in front of the camera and how it is beside the planet. Near the camera
                // the strip of its true width comes over it, little by little.
                double hides = RingLight.Opacity(line.Ring!.Tau, view.SinView);
                shows *= hides * Math.Min(1, widthPx * Math.Sqrt(nearest / Math.Max(nearest, distance)));
                strip *= hides * Math.Clamp(widthPx - 1, 0, 1);
            }
            bool thin = line.Points.Count > 0;
            Paint(line, d.Rings, level, shows, strip);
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

    private static void Paint(Line line, RingSystem rings, double level, double alpha, double strip)
    {
        var painted = (RingPaint.ToByte(level), RingPaint.ToByte(alpha), RingPaint.ToByte(strip));
        if (line.Painted == painted) return;
        line.Painted = painted;
        line.Paint = RingPaint.Plain(rings, level, alpha);
        line.Visual.SetPaint(line.Paint);
        line.Ribbon.Material = line.Ribbon.BackMaterial = strip == alpha ? line.Paint : RingPaint.Plain(rings, level, strip);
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
            if (!all && Math.Abs(Frames.NormalizeDegrees(angle - line.MadeFor + 180) - 180) < (line.IsArc ? 0.1 : line.Ring!.Eccentricity > 0 ? 0.5 : 360) && (line.Arc is null || line.Arc.IsThere(_jd) == line.WasThere)) continue;
            line.MadeFor = angle;
            if (line.Arc is { } arc)
            {
                line.WasThere = arc.IsThere(_jd);
                line.Points = arc.IsThere(_jd) ? Around(d, a => d.Rings.ArcRadiusKm < Reach(d, sun, a * Frames.Deg) ? double.NaN : d.Rings.ArcRadiusKm, angle - arc.LengthDeg / 2, angle + arc.LengthDeg / 2, 16) : [];
                continue;
            }
            var ring = line.Ring!;
            double jd = _jd;
            // In the planet's shadow there is nothing to see of it.
            double radius(double a) => ring.At(a, jd).RadiusKm is var r && r < Reach(d, sun, a * Frames.Deg) ? double.NaN : r;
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

    /// <summary>Whether some part of the brightest ring is in the picture and not behind the planet, or a wide ring lies behind some of the places in the picture that are looked at: near a faint one it can fill the view.</summary>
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
        if (d.Rings.Bands.Count == 0) return false;
        double unit = d.Scale / AuKm;
        var from = d.Axes.Transpose() * (eye - center) * (1 / unit);
        for (int k = 0; k < 15; k++)
        {
            var look = proj.WayTo(new System.Windows.Point(proj.Width * (k % 5 + 0.5) / 5, proj.Height * (k / 5 + 0.5) / 3));
            var way = d.Axes.Transpose() * new Vector3d(look.X, look.Y, look.Z);
            double far = -from.Z / way.Z;
            if (!(far > 0) || double.IsInfinity(far)) continue; // the plane of the rings is not there
            var at = from + way * far;
            if (at.Length < d.InnerKm || at.Length > d.OuterKm) continue;
            double part = Math.Clamp(-Vector3d.Dot(from, way) / way.LengthSquared, 0, far);
            if ((from + way * part).Length > d.Planet.RadiusKm) return true;
        }
        return false;
    }
}
