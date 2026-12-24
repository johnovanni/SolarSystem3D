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

        public PerspectiveCamera Camera => (PerspectiveCamera)Viewport.Camera;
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

    private static double Red(Brush glow, double part)
    {
        var line = (BitmapSource)((ImageBrush)glow).ImageSource;
        var dots = new byte[4 * line.PixelWidth];
        line.CopyPixels(dots, dots.Length, 0);
        return dots[4 * (int)(part * line.PixelWidth) + 2];
    }

    private static int Width(Material m) => ((BitmapSource)((ImageBrush)((DiffuseMaterial)((MaterialGroup)m).Children[0]).Brush).ImageSource).PixelWidth;
    private static Brush Glow(Material m) => ((EmissiveMaterial)((MaterialGroup)m).Children[1]).Brush;
    private static double GlowAt(Scene s, double km) => Red(Glow(s.Drawn.Surface!.Of(RingPaint.Most).Lit), (km - s.Drawn.InnerKm) / (s.Drawn.OuterKm - s.Drawn.InnerKm));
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
        double outer = Corners(s, true).Max(p => ((Vector3D)s.Drawn.All.Transform.Value.Transform(p)).Length) * AuKm;
        Assert.Equal(137_200 * scale, outer, 50 * scale); // where the profile ends; the A ring ends at 136,770 km
        double narrow = s.Drawn.Lines.Single().Points.Max(p => ((Vector3D)p).Length) * AuKm;
        Assert.Equal(140_219 * scale, narrow, 10 * scale);
    });

    [Fact]
    public void TheRingsHaveMoreDotsWhereSaturnIsLarger() => TestApp.OnUiThread(() =>
    {
        var s = new Scene(Saturn, CassiniHigh);
        foreach (int dots in new[] { 100, 600, 4000, 100 })
        {
            s.Look(s.KmFor(dots), 10);
            var proj = new Projector(s.Camera, 1150, 760);
            // The rings are 0.54 times as wide as Saturn on each side.
            int most = s.Drawn.Parts.Max(p => p.Width), least = s.Drawn.Parts.Min(p => p.Width);
            output.WriteLine($"Saturn {dots} dots wide: {least} to {most} dots across");
            // None finer than a dot of the screen, or the ring would glitter. From very near, the ring in front is wider still.
            Assert.InRange(most, 0.27 * dots, (dots > 1000 ? 1.1 : 0.7) * dots);
            Assert.True(least <= most / 4, "from 10 degrees above, the near and far parts are a sixth as wide");
            Assert.All(s.Drawn.Parts, p => Assert.Equal(p.Width, Width(p.Lit.Material)));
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
    public void JupiterAndNeptuneAreBrightenedAlikeAndJupiterMoreTowardTheSun() => TestApp.OnUiThread(() =>
    {
        var jupiter = new Scene(Jupiter, new DateTime(1979, 7, 10, 0, 0, 0, DateTimeKind.Utc));
        jupiter.Look(1_500_000, 20);
        double front = GlowAt(jupiter, 128_700);
        Assert.Equal(255 * RingPaint.Brightened, front, 1.0);
        Assert.True(GlowAt(jupiter, 126_000) > 1.5 * GlowAt(jupiter, 150_000));
        jupiter.LookTowardTheSun(1_500_000, 4);
        Assert.True(GlowAt(jupiter, 128_700) >= 2 * front, $"{GlowAt(jupiter, 128_700)} against {front}");

        var neptune = new Scene(Neptune, VoyagerAtNeptune);
        neptune.Look(400_000, 30);
        Assert.Equal(255 * RingPaint.Brightened, Paint(neptune.Drawn.Lines.Single(l => l.Name == "Adams")).R, 3.0);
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
            for (int k = 0; k < 60 && 2 * planet.RadiusKm / AuKm / ((PerspectiveCamera)w.Viewport.Camera).LookDirection.Length < 0.25; k++)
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
        var (material, mesh, points) = (s.Drawn.Parts[0].Lit.Material, s.Drawn.Parts[0].Lit.Geometry, s.Drawn.Lines[0].Points);
        s.Go(CassiniHigh.AddMinutes(10));
        s.Look(800_500, 25.01);
        Assert.Same(material, s.Drawn.Parts[0].Lit.Material);
        Assert.Same(mesh, s.Drawn.Parts[0].Lit.Geometry);
        Assert.Same(points, s.Drawn.Lines[0].Points);
        s.Look(800_000, 30);
        Assert.NotSame(material, s.Drawn.Parts[0].Lit.Material);
    });
}
