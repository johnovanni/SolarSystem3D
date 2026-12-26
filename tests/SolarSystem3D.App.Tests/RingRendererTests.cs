using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using HelixToolkit.Wpf;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Rings;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>The rings of the four outer planets, as they are put into the scene.</summary>
public class RingRendererTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;
    private const string Jupiter = "599", Saturn = "699", Uranus = "799", Neptune = "899";
    private static readonly DateTime CassiniHigh = new(2005, 5, 1, 0, 0, 0, DateTimeKind.Utc); // the Sun 22 degrees south of the rings
    private static readonly DateTime Equinox = new(2009, 8, 11, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime VoyagerAtUranus = new(1986, 1, 24, 18, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime VoyagerAtNeptune = new(1989, 8, 25, 4, 0, 0, DateTimeKind.Utc);

    /// <summary>One planet in the middle of a view of 1,150 x 760.</summary>
    private sealed class Scene
    {
        public readonly HelixViewport3D Viewport = new() { Camera = new PerspectiveCamera(new Point3D(0, -1, 0), new Vector3D(0, 1, 0), new Vector3D(0, 0, 1), 45) };
        public readonly SolarSystem System = MajorBodyCatalog.CreateSkeleton();
        public readonly RingRenderer Rings;
        public readonly CelestialBody Planet;
        private readonly double _scale;

        public Scene(string id, DateTime utc, double bodyScale = 1)
        {
            _scale = bodyScale;
            Viewport.Measure(new System.Windows.Size(1150, 760));
            Viewport.Arrange(new System.Windows.Rect(0, 0, 1150, 760));
            Rings = new RingRenderer(Viewport);
            Planet = System.Body(id);
            Rings.Attach(System);
            Go(utc);
        }

        public PerspectiveCamera Camera => (PerspectiveCamera)Viewport.Camera!;
        /// <summary>The camera along the rings' axes, in km.</summary>
        public Vector3d Eye => Axes.Transpose() * new Vector3d(Camera.Position.X, Camera.Position.Y, Camera.Position.Z) * AuKm;
        public RingRenderer.Drawn Drawn => Rings.Of(Planet)!;
        public Vector3d ToSun { get; private set; }
        /// <summary>The plane of the rings: x and y in it, z along its pole.</summary>
        public Matrix3d Axes => Drawn.Axes;

        public void Go(DateTime utc)
        {
            System.Update(AstroTime.ToJulianDayTT(utc));
            ToSun = (System.Sun.Position - Planet.Position).Normalized();
            Rings.UpdateWorld(utc, System.JulianDateTT, _scale, b => { var p = b.Position - Planet.Position; return new Point3D(p.X, p.Y, p.Z); }, System.Sun.Position);
        }

        /// <summary>Looks at the planet from a place given along the rings' axes, in km.</summary>
        public void LookFrom(Vector3d km)
        {
            var eye = Axes * km * (1 / AuKm);
            Camera.Position = new Point3D(eye.X, eye.Y, eye.Z);
            Camera.LookDirection = new Point3D() - Camera.Position;
            Camera.NearPlaneDistance = Camera.LookDirection.Length / 1000;
            Rings.UpdateCamera(new Projector(Camera, 1150, 760));
        }

        /// <summary>Looks at a place from another, both given along the rings' axes and in km; the second is the way that the camera looks.</summary>
        public void LookAt(Vector3d km, Vector3d way)
        {
            var (at, look) = (Axes * (km - way) * (1 / AuKm), Axes * way * (1 / AuKm));
            Camera.Position = new Point3D(at.X, at.Y, at.Z);
            Camera.LookDirection = new Vector3D(look.X, look.Y, look.Z);
            Camera.NearPlaneDistance = Camera.LookDirection.Length / 1000;
            Rings.UpdateCamera(new Projector(Camera, 1150, 760));
        }

        /// <summary>From some degrees above the plane, on the Sun's side or not, and some degrees around from the Sun.</summary>
        public void Look(double km, double up, bool sunny = true, double around = 40)
        {
            var sun = Axes.Transpose() * ToSun;
            double side = (sun.Z >= 0) == sunny ? 1 : -1, a = Math.Atan2(sun.Y, sun.X) + around * Frames.Deg;
            LookFrom(new Vector3d(Math.Cos(a) * Math.Cos(up * Frames.Deg), Math.Sin(a) * Math.Cos(up * Frames.Deg), side * Math.Sin(up * Frames.Deg)) * km);
        }

        /// <summary>Straight along the way to the Sun, with the planet between, some degrees off.</summary>
        public void LookTowardTheSun(double km, double off)
        {
            var sun = Axes.Transpose() * ToSun;
            var aside = Vector3d.Cross(sun, new Vector3d(0, 0, 1)).Normalized();
            LookFrom((sun * -Math.Cos(off * Frames.Deg) + aside * Math.Sin(off * Frames.Deg)) * km);
        }

        /// <summary>The distance that shows the planet as wide as so many dots.</summary>
        public double KmFor(double dots) => 2 * Planet.RadiusKm / dots * new Projector(Camera, 1150, 760).PixelsPerRadian;
    }

    private static Brush Hide(Material m) => ((DiffuseMaterial)((MaterialGroup)m).Children[0]).Brush;
    private static Brush Glow(Material m) => ((EmissiveMaterial)((MaterialGroup)m).Children[1]).Brush;
    private static BitmapSource Dots(Brush brush) => (BitmapSource)((ImageBrush)brush).ImageSource;

    /// <summary>The line of dots from the inner to the outer edge that is nearest to an angle, in radians along the rings' axes: how opaque or how red, 0 to 255.</summary>
    private static double[] Row(Scene s, double angle, bool glow)
    {
        double turn = Frames.NormalizeDegrees(angle / Frames.Deg) / 360 * s.Drawn.Parts.Count;
        var part = s.Drawn.Parts[(int)turn];
        var material = part.Lit.Material;
        var dots = Dots(glow ? Glow(material) : Hide(material));
        var row = new byte[4 * dots.PixelWidth];
        dots.CopyPixels(new System.Windows.Int32Rect(0, part.Sheet.FirstRow + (int)Math.Round((turn - (int)turn) * (part.Sheet.PaintedRows - 1)), dots.PixelWidth, 1), row, row.Length, 0);
        return [.. Enumerable.Range(0, dots.PixelWidth).Select(k => (double)row[4 * k + (glow ? 2 : 3)])];
    }

    /// <summary>The mean between two distances from the planet.</summary>
    private static double Mean(Scene s, double angle, bool glow, double fromKm, double toKm)
    {
        var row = Row(s, angle, glow);
        double At(double km) => (km - s.Drawn.InnerKm) / (s.Drawn.OuterKm - s.Drawn.InnerKm) * row.Length;
        int from = (int)At(fromKm), to = Math.Max(from, (int)At(toKm));
        return row[from..(to + 1)].Average();
    }

    /// <summary>How bright the ring is at a distance, a quarter of the way around from the camera.</summary>
    private static double GlowAt(Scene s, double km)
    {
        var eye = s.Eye;
        return Mean(s, Math.Atan2(eye.Y, eye.X) + Math.PI / 2, true, km, km);
    }

    /// <summary>How many dots of the screen a kilometer of the ring is wide at a place, straight across its lines. Measured by looking at places a little apart.</summary>
    private static double DotsPerKm(Scene s, double km, double angle)
    {
        var eye = s.Eye;
        Vector3d way(double r, double a) => (new Vector3d(r * Math.Cos(a), r * Math.Sin(a), 0) - eye).Normalized();
        var outward = (way(km + 1, angle) - way(km - 1, angle)) * 0.5;
        var along = (way(km, angle + 1e-5) - way(km, angle - 1e-5)).Normalized();
        return (outward - along * Vector3d.Dot(outward, along)).Length * new Projector(s.Camera, 1150, 760).PixelsPerRadian;
    }

    private static Color Paint(RingRenderer.Line line) => ((SolidColorBrush)Glow(line.Paint!)).Color;
    private static List<Point3D> Corners(Scene s, bool lit) => s.Drawn.Parts.Select(p => (lit ? p.Lit : p.Shaded).Geometry).OfType<MeshGeometry3D>().SelectMany(m => m.Positions).ToList();
    private static double FromCenter(Point3D p) => Math.Sqrt(p.X * p.X + p.Y * p.Y);

    [Fact]
    public void TheRingsLieAboveTheEquatorOfTheGlobe() => TestApp.OnUiThread(() =>
    {
        foreach (string id in new[] { Jupiter, Saturn, Uranus, Neptune })
        {
            var s = new Scene(id, CassiniHigh);
            Assert.True(GlobeCatalog.TryGet(id, out var globe));
            var pole = globe.Rotation.BodyFixedToEcliptic(CassiniHigh) * new Vector3d(0, 0, 1);
            double off = Math.Acos(Math.Min(1, Math.Abs(Vector3d.Dot(pole, s.Axes * new Vector3d(0, 0, 1))))) / Frames.Deg;
            Assert.True(off < 0.001, $"{id}: {off} degrees");
        }
    });

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    public void SaturnsRingsEndWhereTheyDo(double scale) => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Saturn, CassiniHigh, scale);
        s.Look(1_000_000 * scale, 25);
        Assert.Equal(137_200, Corners(s, true).Max(FromCenter), 1.0); // where the profile ends; the A ring ends at 136,770 km
        OnScreenWhereTheyBelong(s, scale);
        double narrow = s.Drawn.Lines.Single().Points.Max(p => ((Vector3D)p).Length) * AuKm;
        Assert.Equal(140_219 * scale, narrow, 10 * scale);
    });

    /// <summary>The wide rings are drawn farther off, under the lines in their plane. That must not be seen: each place stays where it is on the screen.</summary>
    private static void OnScreenWhereTheyBelong(Scene s, double scale)
    {
        var proj = new Projector(s.Camera, 1150, 760);
        var move = s.Drawn.All.Transform.Value;
        int seen = 0;
        var around = Enumerable.Range(0, 400).SelectMany(k => new[] { 100_000.0, 130_000, 133_400, 133_584, 133_800, 136_700 }.Select(r => new Point3D(r * Math.Cos((k - 200) * 1e-3), r * Math.Sin((k - 200) * 1e-3), 0)));
        foreach (var corner in Corners(s, true).Concat(around))
        {
            var p = s.Axes * new Vector3d(corner.X, corner.Y, 0) * (scale / AuKm);
            var there = new Point3D(p.X, p.Y, p.Z);
            var drawn = move.Transform(corner);
            if (!proj.TryProject(there, out var belongs) || !proj.IsOnScreen(belongs)) continue;
            Assert.True(proj.TryProject(drawn, out var at));
            Assert.True((at - belongs).Length < 0.05, $"{(at - belongs).Length} dots off");
            seen++;
            Assert.True((drawn - proj.Eye).Length > (there - proj.Eye).Length * (1 + 1e-4), "not under the lines");
        }
        Assert.True(seen > 5);
    }

    /// <summary>Pan goes around in the Encke gap, 161 km from each side. The rings may not be moved aside behind it.</summary>
    [Fact]
    public void ThereIsRoomForPanInItsGap() => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Saturn, CassiniHigh);
        s.LookAt(new Vector3d(133_584, 0, 0), new Vector3d(-0.866, 0, -0.5) * 2000);
        OnScreenWhereTheyBelong(s, 1);
    });

    /// <summary>Two thousand km from the A ring the camera looks down on it by 30 degrees, and along the C ring, far off, by one.</summary>
    [Fact]
    public void CloseUpEverySpotIsSeenByItsOwnAngle() => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Saturn, CassiniHigh);
        s.LookAt(new Vector3d(133_584, 0, 0), new Vector3d(-0.866, 0, -0.5) * 2000);
        var eye = s.Eye;
        int fine = 0;
        foreach (var (from, to) in new[] { (75_000.0, 80_000.0), (118_500, 121_000), (125_000, 130_000), (133_500, 133_650), (134_500, 136_000) })
        foreach (double angle in new[] { 0, 0.05, -0.05, 0.5 })
        {
            double wide = (to - from) * DotsPerKm(s, (from + to) / 2, angle);
            if (wide < 1)
            {
                output.WriteLine($"{from:F0} to {to:F0} km, {angle} around: {wide:F2} dots wide, too fine to be shown apart");
                fine++;
                continue;
            }
            double expected = Enumerable.Range(0, 200).Average(k =>
            {
                double r = from + (to - from) * (k + 0.5) / 200;
                var way = eye - new Vector3d(r * Math.Cos(angle), r * Math.Sin(angle), 0);
                return 255 * RingLight.Opacity(s.Drawn.Rings.TauAt(r), Math.Abs(way.Z) / way.Length);
            });
            double found = Mean(s, angle, false, from, to);
            output.WriteLine($"{from:F0} to {to:F0} km, {angle} around: hides {found:F0}, expected {expected:F0}");
            Assert.True(Math.Abs(found - expected) < 12, $"{from} to {to} km, {angle} around: {found:F0} instead of {expected:F0}");
        }
        Assert.InRange(fine, 0, 2);
    });

    /// <summary>
    /// From afar the angles are worked out at a few places only. Halfway between them, along the ring and across it, the rings must still be as the formulas have them: here in the middle of the B ring and of the A
    /// ring, where there is little fine detail that the screen could not show.
    /// </summary>
    [Theory]
    [InlineData(150_000, 60)]
    [InlineData(180_000, 20)]
    [InlineData(300_000, 5)]
    [InlineData(700_000, 25)]
    public void FromAfarTheRingsAreAsTheFormulasHaveThem(double km, double up) => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Saturn, CassiniHigh);
        s.Look(km, up);
        var eye = s.Eye;
        var sun = s.Axes.Transpose() * s.ToSun;
        double worst = 0;
        foreach (var (from, to) in new[] { (80_000.0, 90_000.0), (100_000, 115_000), (124_000, 132_000) })
            for (double angle = 0.02; angle < 2 * Math.PI; angle += 0.041)
            {
                double expected = Enumerable.Range(0, 300).Average(k =>
                {
                    double r = from + (to - from) * (k + 0.5) / 300;
                    var way = eye - new Vector3d(r * Math.Cos(angle), r * Math.Sin(angle), 0);
                    double phase = Math.Acos(Math.Clamp(Vector3d.Dot(way, sun) / way.Length, -1, 1)) / Frames.Deg;
                    return 255 * Math.Min(1, RingPaint.At(s.Drawn.Rings, r, Math.Abs(sun.Z), Math.Abs(way.Z) / way.Length, true).Glows * RingPaint.Sunward(RingLook.AsTheyAre, phase));
                });
                double off = Math.Abs(Mean(s, angle, true, from, to) - expected);
                worst = Math.Max(worst, off);
            }
        output.WriteLine($"{km} km, {up} degrees up: at worst {worst:F1} of 255 off");
        Assert.True(worst < 8, $"{worst:F1} of 255 off");
    });

    /// <summary>Near the rings the camera's every move changes how the nearest pieces look, but not those on the other side of the planet. Painting is slow, so those are left as they are.</summary>
    [Theory]
    [InlineData(Jupiter)]
    [InlineData(Saturn)]
    public void OnlyThePiecesThatLookDifferentArePaintedAgain(string id) => TestApp.OnUiThread(() =>
    {
        var s = new Scene(id, CassiniHigh);
        double km = s.Drawn.OuterKm - 5000;
        s.LookFrom(new Vector3d(km, 0, 5000));
        var before = s.Drawn.Parts.Select(p => p.Sheet.PaintedFor).ToList();
        s.LookFrom(new Vector3d(km - 150, 0, 5000));
        int again = s.Drawn.Parts.Where((p, k) => p.Sheet.PaintedFor != before[k]).Count();
        output.WriteLine($"{again} of {before.Count} pieces painted again");
        Assert.InRange(again, 1, before.Count / 3);
    });

    /// <summary>
    /// The farthest that the camera may go before a piece is painted again, in every direction and from many places: how much brighter or darker the formulas have the ring there. Worked out from the formulas
    /// alone, so it holds for each spot and not only on average.
    /// </summary>
    [Theory]
    [InlineData(Saturn)]
    [InlineData(Jupiter)]
    public void ColorsALittleOldCannotBeSeen(string id)
    {
        var rings = RingCatalog.For(id)!;
        var (inner, outer) = id == Saturn ? (SaturnProfile.Default.InnerKm, SaturnProfile.Default.OuterKm) : (rings.Bands.Min(b => b.InnerKm), rings.Bands.Max(b => b.OuterKm));
        var profile = new RingProfile(rings, inner, outer);
        double worst = 0;
        string where = "";
        foreach (double sunUp in new[] { 0.5, 3, 26 })
        foreach (double km in new[] { 1.2, 2, 5, 20 })
        foreach (double up in new[] { -60, -10, -1, 0.2, 1, 5, 20, 80.0 })
        foreach (double around in new[] { 0, 60, 120, 170, 179.9 })
        {
            var sun = new Vector3d(Math.Cos(sunUp * Frames.Deg), 0, Math.Sin(sunUp * Frames.Deg));
            var eye = new Vector3d(Math.Cos(around * Frames.Deg) * Math.Cos(up * Frames.Deg), Math.Sin(around * Frames.Deg) * Math.Cos(up * Frames.Deg), Math.Sin(up * Frames.Deg)) * (km * outer);
            var before = new RingSeen(eye, sun, 900, 1);
            foreach (var way in new[] { new Vector3d(1, 0, 0), new Vector3d(-1, 0, 0), new Vector3d(0, 1, 0), new Vector3d(0, -1, 0), new Vector3d(0, 0, 1), new Vector3d(0, 0, -1) })
            for (int piece = 0; piece < 48; piece += 8)
            {
                double from = 2 * Math.PI * piece / 48, to = 2 * Math.PI * (piece + 1) / 48, low = 0, high = 0.1 * km * outer;
                for (int k = 0; k < 30; k++)
                    if (before.LooksLike(before with { Eye = eye + way * ((low + high) / 2) }, profile, from, to)) low = (low + high) / 2; else high = (low + high) / 2;
                var after = before with { Eye = eye + way * low };
                for (int k = 0; k <= 10; k++)
                {
                    double r = inner + (outer - inner) * (0.02 + 0.096 * k), a = (from + to) / 2;
                    var place = new Vector3d(r * Math.Cos(a), r * Math.Sin(a), 0);
                    double Bright(RingSeen seen) => 255 * Math.Min(1, RingPaint.At(rings, r, sun.Z, seen.At(Math.Cos(a), Math.Sin(a), r).Sin, seen.Eye.Z > 0).Glows * RingPaint.Sunward(rings.Look, seen.PhaseAt(place)));
                    double off = Math.Abs(Bright(after) - Bright(before));
                    if (off > worst) (worst, where) = (off, $"Sun {sunUp} up, camera {km} rings away, {up} up, {around} around, piece {piece}, {r:F0} km, moved {low:F0} km along {way}: {Bright(before):F1} to {Bright(after):F1}");
                }
            }
        }
        output.WriteLine($"old by {worst:F2} of 255 at worst: {where}");
        Assert.True(worst <= 2.5, $"{worst:F2} of 255: {where}");
    }

    /// <summary>While the camera moves the colors may be a little old, by so little that it cannot be seen. When it stands still every piece is painted for where it stands.</summary>
    [Fact]
    public void WhenTheCameraStopsEveryPieceIsPaintedForWhereItIs() => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Saturn, CassiniHigh);
        var from = new Vector3d(300_000, 0, 60_000);
        s.LookFrom(from);
        Assert.False(s.Rings.HasMoreToDraw);
        s.LookFrom(from + new Vector3d(0, 0, 900)); // 1.5% higher
        Assert.All(s.Drawn.Parts, p => Assert.Equal(60_000, p.Sheet.PaintedFor!.Value.Eye.Z, 1.0));
        Assert.True(s.Rings.HasMoreToDraw);
        s.LookFrom(from + new Vector3d(0, 0, 900));
        Assert.All(s.Drawn.Parts, p => Assert.Equal(60_900, p.Sheet.PaintedFor!.Value.Eye.Z, 1.0));
        Assert.False(s.Rings.HasMoreToDraw);
        s.LookFrom(from + new Vector3d(0, 0, 2700)); // 3% higher
        Assert.All(s.Drawn.Parts, p => Assert.Equal(62_700, p.Sheet.PaintedFor!.Value.Eye.Z, 1.0));
    });

    /// <summary>The rings of dust are drawn alike wherever the Sun is, but for the angle at which each spot is seen.</summary>
    [Fact]
    public void JupitersTableIsNotMadeAgainWhenTheSunMoves() => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Jupiter, new DateTime(1979, 7, 10, 0, 0, 0, DateTimeKind.Utc));
        s.Look(300_000, 40);
        var table = s.Drawn.Table;
        Assert.NotNull(table);
        s.Go(new DateTime(1981, 7, 10, 0, 0, 0, DateTimeKind.Utc));
        s.Look(300_000, 40, sunny: false);
        Assert.Same(table, s.Drawn.Table);
    });

    /// <summary>
    /// As the Sun rises over the rings they brighten in steps, each with a table of its own. A step is about one of the screen's 255 at most, where the ring is brightest and the camera one degree or more over the
    /// plane; in the first hours, with the rings nearly dark, up to three. In the first ten days or so the Sun moves in every picture, so there may not be many more steps than that needs.
    /// </summary>
    [Fact]
    public void TheSunRisesOverTheRingsInStepsTooSmallToSee()
    {
        var rings = RingCatalog.For(Saturn)!;
        var profile = new RingProfile(rings, SaturnProfile.Default.InnerKm, SaturnProfile.Default.OuterKm);
        double worst = 0, first = 0;
        int steps = 0;
        for (double sun = 2e-5; sun < 0.45;)
        {
            var table = new RingTable(profile, sun, true);
            double next = sun;
            while (table.IsFor(next * 1.0005, true)) next *= 1.0005;
            double brighter = new[] { 0.0175, 0.1, 0.4, 1 }.Max(view => 255 * (RingPaint.At(rings, 105_000, next, view, true).Glows - RingPaint.At(rings, 105_000, sun, view, true).Glows));
            if (sun < 2e-4) first = Math.Max(first, brighter);
            else worst = Math.Max(worst, brighter);
            if (sun < 2.5e-3) steps++;
            sun = next * 1.0005;
        }
        output.WriteLine($"{steps} steps in the first days; at worst {first:F2} of 255 in the first hours, then {worst:F2}");
        Assert.True(first <= 3, $"{first:F2} of 255 in the first hours");
        Assert.True(worst <= 1.25, $"{worst:F2} of 255");
        Assert.True(steps <= 120, $"{steps} steps");
        Assert.False(new RingTable(profile, 0.1, true).IsFor(0.1, false));
    }

    /// <summary>The table is made by a shorter way than the formulas, so it is held against them, with the Sun high, low and level with the rings.</summary>
    [Theory]
    [InlineData(Saturn, 0.4)]
    [InlineData(Saturn, 0.05)]
    [InlineData(Saturn, 0.001)]
    [InlineData(Saturn, 0.00001)]
    [InlineData(Jupiter, 0.03)]
    public void TheTableAgreesWithTheFormulas(string id, double sinSun)
    {
        var rings = RingCatalog.For(id)!;
        var (inner, outer) = id == Saturn ? (SaturnProfile.Default.InnerKm, SaturnProfile.Default.OuterKm) : (rings.Bands.Min(b => b.InnerKm), rings.Bands.Max(b => b.OuterKm));
        var profile = new RingProfile(rings, inner, outer);
        foreach (bool lit in new[] { true, false })
        {
            var table = new RingTable(profile, sinSun, lit);
            var random = new Random(1);
            double worst = 0;
            for (int k = 0; k < 20_000; k++)
            {
                double across = (random.Next(profile.Most) + 0.5) / profile.Most;
                int height = random.Next(64);
                double sin = Math.Pow(1e-4, 1 - height / 63.0);
                var found = table.At(across, RingTable.HeightAt(sin), 0);
                var (hides, glows) = RingPaint.At(rings, inner + (outer - inner) * across, sinSun, sin, lit);
                worst = Math.Max(worst, Math.Max(Math.Abs(found.Hides - hides), Math.Abs(found.Glows - glows)));
            }
            output.WriteLine($"{id}, Sun {sinSun}, lit {lit}: at worst {255 * worst:F2} of 255 off");
            Assert.True(255 * worst < 1, $"lit {lit}: {255 * worst:F2} of 255 off");
        }
    }

    /// <summary>A picture with more lines than the screen has dots would glitter when the camera moves. Counted across the ring's lines as they run on the screen, which matters where they run aslant.</summary>
    [Theory]
    [InlineData(25)]
    [InlineData(10)]
    [InlineData(5)]
    [InlineData(2)]
    public void TheRingsHaveNoFinerLinesThanTheScreen(double up) => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Saturn, CassiniHigh);
        s.Look(700_000, up, sunny: false); // there the fine lines are the plainest
        var proj = new Projector(s.Camera, 1150, 760);
        System.Windows.Point On(double r, double a)
        {
            var p = s.Axes * new Vector3d(r * Math.Cos(a), r * Math.Sin(a), 0) * (1 / AuKm);
            Assert.True(proj.TryProject(new Point3D(p.X, p.Y, p.Z), out var at));
            return at;
        }
        double worst = 0;
        for (double angle = 0.01; angle < 2 * Math.PI; angle += 0.04)
        {
            var row = Row(s, angle, true);
            var along = On(105_000, angle + 1e-3) - On(105_000, angle - 1e-3);
            along.Normalize();
            double dots = Math.Abs(System.Windows.Vector.CrossProduct(On(137_000, angle) - On(74_600, angle), along));
            int peaks = 0;
            bool rising = false; // a line grows brighter and then darker again; a step on a long slope is not one
            for (int k = 1; k < row.Length; k++)
            {
                if (rising && row[k] < row[k - 1]) peaks++;
                if (row[k] != row[k - 1]) rising = row[k] > row[k - 1];
            }
            worst = Math.Max(worst, peaks / (dots / 2 + 2));
        }
        output.WriteLine($"{up} degrees up: at worst {worst:F2} of the lines that the screen can show");
        Assert.True(worst <= 1, $"{worst:F2} times as many lines as the screen can show");
    });

    /// <summary>As Cassini came to Saturn in 2004: near the F ring, and low above it.</summary>
    [Fact]
    public void TheNarrowRingOfSaturnDoesNotBreakUpNearTheCamera() => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Saturn, CassiniHigh);
        var line = s.Drawn.Lines.Single();
        double before = 0;
        foreach (double km in new[] { 400_000.0, 250_000, 200_000, 180_000, 165_000, 158_000, 150_000 })
        {
            s.LookFrom(new Vector3d(km, 0, 5000));
            Assert.True(line.Shows, $"no line from {km} km");
            Assert.True(Paint(line).A >= before, "it grows fainter as the camera comes nearer");
            before = Paint(line).A;
        }
        Assert.True(line.ShowsWidth);
    });

    /// <summary>A bright sheet behind the C ring, drawn in truth: it must shine through, as WPF would leave it out if it were drawn after the ring.</summary>
    [Fact]
    public void WhatIsBehindAThinRingShowsThroughIt() => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Saturn, CassiniHigh);
        double day = Math.Sign((s.Axes.Transpose() * s.ToSun).X); // not where Saturn's shadow lies
        s.LookAt(new Vector3d(80_000 * day, 0, 0), new Vector3d(-0.1 * day, 0, -1) * 50_000);
        s.Viewport.Children.Remove(s.Rings.Visual);
        var view = new System.Windows.Controls.Viewport3D { Camera = s.Camera, Width = 201, Height = 201 };
        double Middle()
        {
            view.Measure(new System.Windows.Size(201, 201));
            view.Arrange(new System.Windows.Rect(0, 0, 201, 201));
            var picture = new RenderTargetBitmap(201, 201, 96, 96, PixelFormats.Pbgra32);
            var black = new DrawingVisual();
            using (var dc = black.RenderOpen()) dc.DrawRectangle(Brushes.Black, null, new System.Windows.Rect(0, 0, 201, 201));
            picture.Render(black);
            picture.Render(view);
            var dots = new byte[4 * 9];
            picture.CopyPixels(new System.Windows.Int32Rect(99, 99, 3, 3), dots, 12, 0);
            return dots.Where((_, k) => k % 4 == 2).Average(d => d);
        }
        view.Children.Add(s.Rings.Visual);
        double ring = Middle();
        view.Children.Clear();
        var white = new EmissiveMaterial(Brushes.White);
        view.Children.Add(new ModelVisual3D { Content = new GeometryModel3D(Sheet(s, new Vector3d(79_000 * day, 0, -10_000 * Math.Sign(s.Eye.Z)), 5000), white) { BackMaterial = white } });
        view.Children.Add(s.Rings.Visual);
        double both = Middle();
        output.WriteLine($"the ring {ring:F0}, with the sheet behind it {both:F0}");
        Assert.InRange(ring, 5, 150);
        Assert.True(both > ring + 80);
    });

    /// <summary>A square sheet in the plane of the rings' axes given, as wide as <paramref name="half"/> to each side.</summary>
    private static MeshGeometry3D Sheet(Scene s, Vector3d middle, double half)
    {
        var mesh = new MeshGeometry3D();
        foreach (var (x, y) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
        {
            var p = s.Axes * (middle + new Vector3d(x * half, y * half, 0)) * (1 / AuKm);
            mesh.Positions.Add(new Point3D(p.X, p.Y, p.Z));
        }
        mesh.TriangleIndices = [0, 1, 2, 0, 2, 3];
        return mesh;
    }

    [Fact]
    public void TheRingsHaveMoreDotsWhereSaturnIsLarger() => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Saturn, CassiniHigh);
        foreach (int dots in new[] { 100, 600, 1000, 100 })
        {
            s.Look(s.KmFor(dots), 10);
            Check($"Saturn {dots} dots wide");
        }
        s.LookAt(new Vector3d(120_000, 0, 0), new Vector3d(-0.866, 0, -0.5) * 40_000);
        Check("40,000 km from the rings");

        // One to two for each dot of the screen, where a piece is seen the widest.
        void Check(string from)
        {
            double span = s.Drawn.OuterKm - s.Drawn.InnerKm, least = double.MaxValue, most = 0;
            for (int k = 0; k < s.Drawn.Parts.Count; k++)
            {
                double widest = 0;
                for (int a = 0; a <= 8; a++)
                    for (int i = 0; i <= 40; i++) widest = Math.Max(widest, span * DotsPerKm(s, s.Drawn.InnerKm + span * i / 40, 2 * Math.PI * (k + a / 8.0) / s.Drawn.Parts.Count));
                int width = s.Drawn.Parts[k].Sheet.Width;
                Assert.True(s.Drawn.Parts[k].Sheet.Picture!.Width >= width);
                if (width == RingPaint.Fewest) continue;
                (least, most) = (Math.Min(least, width / widest), Math.Max(most, width / widest));
            }
            output.WriteLine($"{from}: {least:F2} to {most:F2} dots of the picture for one of the screen, {s.Drawn.Parts.Min(p => p.Sheet.Width)} to {s.Drawn.Parts.Max(p => p.Sheet.Width)} across");
            Assert.True(least >= 0.9, $"{from}: {least:F2}, so it is blurred");
            Assert.True(most <= 2.1, $"{from}: {most:F2}, more than needed");
        }
    });

    [Fact]
    public void TheSideAwayFromTheSunLooksLikeANegative() => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Saturn, CassiniHigh);
        s.Look(800_000, 25);
        var (b, division) = (GlowAt(s, 105_000), GlowAt(s, 119_500));
        output.WriteLine($"lit: B {b}, Division {division}, C {GlowAt(s, 80_000)}, A {GlowAt(s, 128_000)}");
        Assert.True(b > 1.3 * division);
        s.Look(800_000, 25, sunny: false);
        output.WriteLine($"unlit: B {GlowAt(s, 105_000)}, Division {GlowAt(s, 119_500)}, C {GlowAt(s, 80_000)}, A {GlowAt(s, 128_000)}");
        Assert.True(GlowAt(s, 105_000) < 0.5 * GlowAt(s, 119_500));
    });

    [Fact]
    public void ACameraInThePlaneOrInsideTheRingsBreaksNothing() => TestApp.OnUiThread(() =>
    {
        foreach (string id in new[] { Jupiter, Saturn, Uranus, Neptune })
        {
            var s = new Scene(id, Equinox);
            foreach (double z in new[] { 0, 1e-9, -1e-9, 5.0 })
            foreach (double km in new[] { 90_000.0, 128_000, 2_000_000, 9e9 }) s.LookFrom(new Vector3d(km, 0, z));
            s.LookFrom(new Vector3d(0, 0, 200_000)); // over the pole
            s.LookFrom(new Vector3d(0, 1, 0)); // inside the planet
        }
    });

    /// <summary>WPF leaves out what is drawn behind a transparent surface after it. So the rings come after the moons, the orbits and everything else that is not the Sun.</summary>
    [Fact]
    public void TheRingsAreDrawnAfterWhatCanBeSeenThroughThem() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        var children = s.Viewport.Children;
        var rings = s.Controller.Rings;
        Assert.True(children.IndexOf(rings.Visual) >= children.Count - 2, $"{children.IndexOf(rings.Visual)} of {children.Count}");
    });

    [Fact]
    public void WithTheSunHighTheShadowEndsOnTheRingsAndAtTheEquinoxItCrossesThem() => TestApp.OnUiThread(() =>
    {
        var south = new DateTime(2002, 7, 1, 0, 0, 0, DateTimeKind.Utc); // the Sun 26 degrees south
        var s = new Scene(Saturn, south);
        s.Look(800_000, 25);
        var sun = s.Axes.Transpose() * s.ToSun;
        output.WriteLine($"Sun {Math.Asin(sun.Z) / Frames.Deg:F2} degrees");
        var shaded = Corners(s, false);
        Assert.InRange(shaded.Max(FromCenter), 110_000, 136_000);
        // Only on the side away from the Sun.
        foreach (var p in shaded.Where(p => FromCenter(p) > s.Drawn.InnerKm + 1)) Assert.True(p.X * sun.X + p.Y * sun.Y < 0);

        s.Go(Equinox);
        s.Look(800_000, 25);
        sun = s.Axes.Transpose() * s.ToSun;
        shaded = Corners(s, false);
        double flat = Math.Sqrt(sun.X * sun.X + sun.Y * sun.Y);
        var beyond = shaded.Where(p => FromCenter(p) > s.Drawn.InnerKm + 1).ToList();
        Assert.InRange(beyond.Max(p => Math.Abs(p.X * sun.Y - p.Y * sun.X) / flat), 59_500, 60_400); // as wide as Saturn
        Assert.Equal(s.Drawn.OuterKm, shaded.Max(FromCenter), 1.0);

        var turned = Math.Atan2(sun.Y, sun.X);
        s.Go(Equinox.AddYears(5));
        s.Look(800_000, 25);
        sun = s.Axes.Transpose() * s.ToSun;
        Assert.InRange(Math.Abs(Frames.NormalizeDegrees((Math.Atan2(sun.Y, sun.X) - turned) / Frames.Deg + 180) - 180), 40, 90);
        foreach (var p in Corners(s, false).Where(p => FromCenter(p) > s.Drawn.InnerKm + 1)) Assert.True(p.X * sun.X + p.Y * sun.Y < 0);
    });

    /// <summary>What the shadow covers, worked out in another way: whether the line from a point to the Sun meets the planet.</summary>
    [Theory]
    [InlineData(2002)]
    [InlineData(2008)]
    [InlineData(2017)]
    public void AShadedPointIsBehindThePlanet(int year) => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Saturn, new DateTime(year, 7, 1, 0, 0, 0, DateTimeKind.Utc));
        var sun = s.Axes.Transpose() * s.ToSun;
        for (double angle = 0; angle < 2 * Math.PI; angle += 0.037)
        {
            double reach = RingShape.ShadowReach(sun, 60_268, 54_364 / 60_268.0, angle);
            foreach (double r in new[] { 75_000.0, 95_000, 120_000, 136_000 })
            {
                bool meets = false;
                for (double t = 0; t < 300_000 && !meets; t += 100)
                {
                    var p = new Vector3d(r * Math.Cos(angle), r * Math.Sin(angle), 0) + sun * t;
                    meets = (p.X * p.X + p.Y * p.Y) / (60_268.0 * 60_268) + p.Z * p.Z / (54_364.0 * 54_364) < 1;
                }
                if (Math.Abs(r - reach) > 50) Assert.Equal(meets, r < reach);
            }
        }
    });

    /// <summary>Behind Jupiter its rings are in the dark, and so are those of Uranus when the Sun stands over its equator.</summary>
    [Fact]
    public void EveryPlanetShadesItsRings() => TestApp.OnUiThread(() =>
    {
        var jupiter = new Scene(Jupiter, VoyagerAtNeptune);
        jupiter.Look(1_000_000, 25);
        Assert.Equal(jupiter.Drawn.OuterKm, Corners(jupiter, false).Max(FromCenter), 1.0);
        var uranus = new Scene(Uranus, new DateTime(2007, 12, 7, 0, 0, 0, DateTimeKind.Utc)); // its equinox
        uranus.Look(400_000, 40);
        var sun = uranus.Axes.Transpose() * uranus.ToSun;
        foreach (var line in uranus.Drawn.Lines)
        {
            var on = line.Points.Select(p => uranus.Axes.Transpose() * new Vector3d(p.X, p.Y, p.Z) * AuKm).ToList();
            Assert.NotEmpty(on);
            Assert.DoesNotContain(on, p => p.X * sun.X + p.Y * sun.Y < 0 && Math.Abs(p.X * sun.Y - p.Y * sun.X) < 25_000);
        }
    });

    [Fact]
    public void UranusHasTenLinesAndEpsilonIsOffCenter() => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Uranus, VoyagerAtUranus);
        s.Look(400_000, 40);
        var lines = s.Drawn.Lines;
        Assert.Equal(10, lines.Count);
        Assert.Empty(s.Drawn.Parts);
        var epsilon = lines[^1];
        var near = epsilon.Points.MinBy(p => ((Vector3D)p).Length);
        double least = ((Vector3D)near).Length * AuKm, most = epsilon.Points.Max(p => ((Vector3D)p).Length) * AuKm;
        Assert.Equal(50_743.4, least, 0.5);
        Assert.Equal(51_555.2, most, 0.5);
        var on = s.Axes.Transpose() * new Vector3d(near.X, near.Y, near.Z);
        double expected = RingCatalog.For(Uranus)!.Narrow[^1].PeriapsisDegAt(s.System.JulianDateTT), found = Math.Atan2(on.Y, on.X) / Frames.Deg;
        Assert.True(Math.Abs(Frames.NormalizeDegrees(found - expected + 180) - 180) < 2, $"nearest at {found:F1}, expected {expected:F1}");
        Assert.All(lines, l => Assert.True(l.Visual.Thickness >= 1));
    });

    [Fact]
    public void UranusRingsAreDarkAndFadeWithDistance() => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Uranus, VoyagerAtUranus);
        foreach (bool sunny in new[] { true, false })
        {
            s.Look(s.KmFor(300), 40, sunny);
            foreach (var line in s.Drawn.Lines)
            {
                var color = Paint(line);
                Assert.Equal(255, color.A);
                Assert.InRange(color.R, 20, 66); // coal: 0.018 of the light, times the exposure, as a screen shows it
            }
        }
        s.Look(s.KmFor(90), 40);
        Assert.All(s.Drawn.Lines, l => Assert.InRange(Paint(l).A, 60, 200));
        s.Look(s.KmFor(59), 40);
        Assert.All(s.Drawn.Lines, l => Assert.False(l.Shows));
        s.Look(s.KmFor(300), 40);
        Assert.All(s.Drawn.Lines, l => Assert.True(l.Shows));
    });

    [Fact]
    public void EpsilonShowsItsRealWidthWhenItIsNear() => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Uranus, VoyagerAtUranus);
        s.Look(500_000, 40);
        Assert.False(s.Drawn.Lines[^1].ShowsWidth);
        s.Look(75_000, 40);
        Assert.True(s.Drawn.Lines[^1].ShowsWidth);
        Assert.False(s.Drawn.Lines[0].ShowsWidth); // ring 6, 1.5 km
        double widest = 0, narrowest = double.MaxValue;
        var strip = ((MeshGeometry3D)s.Drawn.Lines[^1].Ribbon.Geometry).Positions;
        for (int k = 0; k < strip.Count; k += 2)
        {
            double width = (strip[k + 1] - strip[k]).Length;
            (widest, narrowest) = (Math.Max(widest, width), Math.Min(narrowest, width));
        }
        Assert.Equal(96, widest, 0.5);
        Assert.Equal(20, narrowest, 0.5);
    });

    [Fact]
    public void JupiterAndNeptuneAreBrightenedAndJupiterMoreTowardTheSun() => TestApp.OnUiThread(() =>
    {
        var jupiter = new Scene(Jupiter, new DateTime(1979, 7, 10, 0, 0, 0, DateTimeKind.Utc));
        jupiter.Look(300_000, 40);
        double front = GlowAt(jupiter, 128_700);
        Assert.Equal(255 * jupiter.Drawn.Rings.Shine.Brightest, front, 1.0);
        Assert.True(GlowAt(jupiter, 126_000) > 1.5 * GlowAt(jupiter, 150_000));
        // From the same height above the rings, with the Sun behind the camera and in front of it.
        jupiter.LookTowardTheSun(1_000_000, 176);
        double sunBehind = Mean(jupiter, 1, true, 101_000, 221_000);
        jupiter.LookTowardTheSun(1_000_000, 4);
        double sunAhead = Mean(jupiter, 1, true, 101_000, 221_000);
        double ahead = Dust();
        jupiter.LookTowardTheSun(1_000_000, 176);
        double expected = ahead / Dust();
        output.WriteLine($"the Sun behind {sunBehind:F0}, ahead {sunAhead:F0}: {sunAhead / sunBehind:F2} times, expected {expected:F2}");
        Assert.True(expected > 1.5);
        Assert.Equal(expected, sunAhead / sunBehind, 0.06 * expected);
        // What the dust gives in the middle of those rings, at the angle to the Sun that it has there and not at the planet.
        double Dust()
        {
            var place = new Vector3d(Math.Cos(1), Math.Sin(1), 0) * 161_000;
            double off = Vector3d.Dot((jupiter.Eye - place).Normalized(), jupiter.Axes.Transpose() * jupiter.ToSun);
            return 1 + 0.5 * Math.Log10(RingLight.AgainstSun(Math.Acos(off) / Frames.Deg));
        }
        // From nearby only the part toward the Sun shines.
        jupiter.LookTowardTheSun(200_000, 10);
        double toward = Math.Atan2(-jupiter.Eye.Y, -jupiter.Eye.X);
        double there = Mean(jupiter, toward, true, 124_000, 128_000), beside = Mean(jupiter, toward + Math.PI / 2, true, 124_000, 128_000);
        output.WriteLine($"toward the Sun {there:F0}, beside {beside:F0}");
        Assert.True(there > 1.15 * beside);

        var neptune = new Scene(Neptune, VoyagerAtNeptune);
        neptune.Look(400_000, 30);
        var adams = neptune.Drawn.Lines.Single(l => l.Name == "Adams");
        Assert.Equal(255 * RingPaint.Brightened, Paint(adams).R, 3.0);
        // The arcs shine toward the Sun as the ring around them does.
        neptune.LookTowardTheSun(400_000, 5);
        Assert.True(Paint(adams).R > 1.5 * 255 * RingPaint.Brightened);
        Assert.All(neptune.Drawn.Lines.Where(l => l.IsArc && l.Shows), l => Assert.True(Paint(l).R > Paint(adams).R));
    });

    [Theory]
    [InlineData(1989, 5)]
    [InlineData(2016, 3)]
    public void NeptunesArcsStandOutWhereTheyAre(int year, int count) => TestApp.OnUiThread(() =>
    {
        var utc = new DateTime(year, 8, 25, 4, 0, 0, DateTimeKind.Utc);
        var s = new Scene(Neptune, utc);
        s.Look(400_000, 30);
        var arcs = s.Drawn.Lines.Where(l => l.IsArc).ToList();
        Assert.Equal(count, arcs.Count(a => a.Shows));
        var adams = s.Drawn.Lines.Single(l => l.Name == "Adams");
        foreach (var arc in RingCatalog.For(Neptune)!.Arcs.Where(a => a.IsThere(s.System.JulianDateTT)))
        {
            var line = arcs.Single(l => l.Name == arc.Name);
            Assert.True(Paint(line).R > 1.4 * Paint(adams).R && line.Visual.Thickness > adams.Visual.Thickness);
            var middle = line.Points.Aggregate(new Vector3D(), (sum, p) => sum + (Vector3D)p);
            var on = s.Axes.Transpose() * new Vector3d(middle.X, middle.Y, middle.Z);
            double off = Frames.NormalizeDegrees(Math.Atan2(on.Y, on.X) / Frames.Deg - arc.MiddleDeg(s.System.JulianDateTT) + 180) - 180;
            Assert.True(Math.Abs(off) < 0.3, $"{arc.Name} {off:F2} degrees off");
        }
        // Five hours later they have gone 171 degrees on.
        var before = arcs[0].Points[0];
        s.Go(utc.AddHours(5));
        s.Look(400_000, 30);
        Assert.InRange(Vector3D.AngleBetween((Vector3D)before, (Vector3D)s.Drawn.Lines.First(l => l.IsArc).Points[0]), 165, 175);
    });

    [Fact]
    public void TheNoteIsThereWhenTheRingsAreAndOnlyThen() => TestApp.OnUiThread(() =>
    {
        foreach (string id in new[] { Jupiter, Saturn, Uranus, Neptune })
        {
            var s = new Scene(id, VoyagerAtNeptune);
            s.Look(s.KmFor(300), 30);
            Assert.Equal(RingCatalog.For(id)!.Note, s.Rings.Note);
            s.Look(s.KmFor(140), 30);
            Assert.Equal("", s.Rings.Note);
            // Turned away from the planet.
            s.Look(s.KmFor(300), 30);
            s.Camera.LookDirection = (Vector3D)s.Camera.Position;
            s.Rings.UpdateCamera(new Projector(s.Camera, 1150, 760));
            Assert.Equal("", s.Rings.Note);
            // Down at the clouds, from between them and the rings: large, but no ring is in view.
            s.LookFrom(new Vector3d(s.Planet.RadiusKm * 1.02, 0, 0));
            Assert.Equal("", s.Rings.Note);
        }
    });

    /// <summary>Galileo passes Amalthea within the faint ring that dust from that moon makes. Drawn brighter than it is, the ring grays the whole sky there, with none of the others in view: that needs the words too.</summary>
    [Fact]
    public void TheNoteIsThereInTheMiddleOfAFaintRing() => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Jupiter, VoyagerAtNeptune);
        var down = new Vector3d(0, 1000, -1700);
        s.LookAt(new Vector3d(150_000, 0, 0), down);
        Assert.Equal(RingCatalog.For(Jupiter)!.Note, s.Rings.Note);
        s.LookAt(new Vector3d(150_000, 0, 5000), down * -1); // away from the ring, at the stars
        Assert.Equal("", s.Rings.Note);
        s.LookAt(new Vector3d(300_000, 0, 0), down); // outside the faintest one
        Assert.Equal("", s.Rings.Note);
    });

    /// <summary>In the app's own window: the words come up at each planet that needs them, large enough to read, and are gone at Saturn.</summary>
    [Fact]
    public void TheWordsAreOnTheScreen() => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        w.Vm.Clock.IsRunning = false;
        foreach (string id in new[] { Jupiter, Saturn, Uranus, Neptune })
        {
            string wanted = RingCatalog.For(id)!.Note;
            w.Vm.SelectedBody = w.Controller.System!.AllBodies.Single(b => b.Id == id);
            w.Vm.CenterOnSelectedCommand.Execute(null);
            w.StopAnimations();
            w.Seconds(1.5); // the words of the planet before go after a second
            Assert.Equal("", w.Vm.Missions.RingNote); // from there the planet is small, with its moons around it
            var planet = w.Vm.SelectedBody;
            for (int k = 0; k < 60 && 2 * planet.RadiusKm / AuKm / ((PerspectiveCamera)w.Viewport.Camera!).LookDirection.Length < 0.25; k++)
            {
                w.Controller.Wheel(120);
                w.StopAnimations();
            }
            w.Seconds(3);
            Assert.Equal(RingCatalog.For(id)!.Facts, w.Vm.InfoRows.Single(r => r.Label == "Rings").Value);
            Assert.Equal(wanted, w.Vm.Missions.RingNote);
            w.Layout();
            if (wanted == "") continue;
            var note = TestWindow.Visible<System.Windows.Controls.TextBlock>(w.Root).Single(t => t.Text == wanted);
            Assert.True(note.FontSize >= 14 && note.TextWrapping == System.Windows.TextWrapping.Wrap);
        }
    });

    [Fact]
    public void NothingIsMadeAgainWhileNothingChanges() => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Saturn, CassiniHigh);
        s.Look(800_000, 25);
        var (picture, mesh, points) = (Dots(Hide(s.Drawn.Parts[0].Lit.Material)), s.Drawn.Parts[0].Lit.Geometry, s.Drawn.Lines[0].Points);
        s.Go(CassiniHigh.AddMinutes(10));
        s.Look(800_500, 25.01);
        Assert.Same(picture, Dots(Hide(s.Drawn.Parts[0].Lit.Material)));
        Assert.Same(mesh, s.Drawn.Parts[0].Lit.Geometry);
        Assert.Same(points, s.Drawn.Lines[0].Points);
        s.Look(800_000, 30);
        Assert.NotSame(picture, Dots(Hide(s.Drawn.Parts[0].Lit.Material)));
    });
}
