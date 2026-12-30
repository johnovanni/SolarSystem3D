using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Eclipses;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Rings;
using SolarSystem3D.Core.Viewing;
using Xunit.Abstractions;

namespace SolarSystem3D.Drawing.Tests;

/// <summary>The shadows that bodies and rings throw on others: dot by dot beside what Core reckons.</summary>
public class ShadeTests(Drawn drawn, ITestOutputHelper output) : IClassFixture<Drawn>
{
    private static readonly Rgb White = new(255, 255, 255);

    private static double Tt(string utc) => AstroTime.ToJulianDayTT(DateTime.SpecifyKind(DateTime.Parse(utc, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc));

    private sealed record Scene(CelestialBody Body, GlobeSpec Spec, Matrix3d Turn, Vector3d SunKm, IReadOnlyList<ShadowCaster> Casters, double Jd)
    {
        public Shading Shading => new(Spec.EquatorialKm, SunKm, ShadowCasters.SunKm, [.. Casters.Select(c => new Shade(c.Km, c.RadiusKm, c.Pole, c.PolarRatio, c.IsRed ? (0.105, 0.030, 0.014) : null))]);
        public Globe Globe(double larger = 1) => new(Vector3d.Zero, Spec.EquatorialKm * larger, Spec.PolarRatio, Turn, White) { Shading = Shading };
    }

    private static Scene At(string body, string utc)
    {
        var b = Drawn.System.Find(body)!;
        double jd = Tt(utc);
        Assert.True(GlobeCatalog.TryGet(b.Id, out var spec));
        return new(b, spec, spec.Rotation.BodyFixedToEcliptic(TerrestrialTime.ToUtc(jd)), b.PositionAt(jd) * -Drawn.AuKm, ShadowCasters.On(b, jd), jd);
    }

    /// <summary>A camera on the side of the Sun, some degrees round from it.</summary>
    private static ViewCamera Camera(Scene s, double radii, double aside = 12)
    {
        var way = s.SunKm.Normalized();
        var camera = new ViewCamera { RadiusKm = s.Spec.EquatorialKm, DistanceKm = s.Spec.EquatorialKm * radii, Longitude = Math.Atan2(way.Y, way.X) / Frames.Deg + aside, Latitude = Math.Asin(way.Z) / Frames.Deg };
        camera.Resize(Drawn.Width, Drawn.Height);
        return camera;
    }

    private Picture Draw(ViewCamera camera, Vector3d sun, Globe globe, params IPainter[] more)
    {
        drawn.Globes.Set([globe], sun);
        var picture = drawn.Draw(camera, 0, [drawn.Globes, .. more]);
        drawn.Card.ThrowIfRefused();
        return picture;
    }

    /// <summary>The place on the globe that a dot shows, in its own axes in km, or null.</summary>
    private static Vector3d? PlaceAt(Scene s, ViewCamera camera, double x, double y)
    {
        double k = 1 / s.Spec.PolarRatio, r = s.Spec.EquatorialKm;
        var back = s.Turn.Transpose();
        Vector3d eye = back * camera.EyeKm, way = back * camera.WayTo(x + 0.5, y + 0.5);
        Vector3d e = eye with { Z = eye.Z * k }, w = way with { Z = way.Z * k };
        double a = w.LengthSquared, b = Vector3d.Dot(e, w), c = b * b - a * (e.LengthSquared - r * r);
        return c <= 0 ? null : eye + way * ((-b - Math.Sqrt(c)) / a);
    }

    /// <summary>How much of the Sun is seen from a place on the ground, by Core.</summary>
    private static double OpenAt(Scene s, Vector3d own)
    {
        var place = s.Turn * own;
        double open = 1;
        foreach (var c in s.Casters)
        {
            Vector3d Ball(Vector3d v) => v + c.Pole * (Vector3d.Dot(v, c.Pole) * (1 / c.PolarRatio - 1));
            Vector3d toBody = Ball(c.Km - place), toSun = Ball(s.SunKm - place);
            open *= SunCover.Open(ShadowCasters.SunKm / toSun.Length, Math.Asin(Math.Min(1, c.RadiusKm / toBody.Length)), Math.Atan2(Vector3d.Cross(toBody, toSun).Length, Vector3d.Dot(toBody, toSun)));
        }
        return open;
    }

    /// <summary>The sine of the Sun's height over the ground.</summary>
    private static double HighAt(Scene s, Vector3d own)
    {
        double k = 1 / (s.Spec.PolarRatio * s.Spec.PolarRatio);
        return Vector3d.Dot((own with { Z = own.Z * k }).Normalized(), (s.Turn.Transpose() * s.SunKm).Normalized());
    }

    private static double Value(double light) => 255 * (light <= 0.0031308 ? 12.92 * light : 1.055 * Math.Pow(Math.Min(light, 1), 1 / 2.4) - 0.055);
    private static readonly double Night = MapPicture.Decode(0.2);

    [Theory]
    [InlineData("Earth", "2024-04-08 18:17", "Moon", 3.2)]
    [InlineData("Earth", "2012-05-20 23:52", "Moon", 3.2)] // the ring of the Sun stays round the Moon
    [InlineData("Jupiter", "2015-01-24 05:52", "Callisto Europa Io", 3.2)]
    [InlineData("Saturn", "", "Titan", 3.2)]
    [InlineData("Io", "", "Jupiter", 3.2)]
    [InlineData("Titan", "", "Saturn", 3.2)]
    [InlineData("Triton", "", "Neptune", 3.2)]
    [InlineData("Moon", "2026-03-03 10:20", "Earth", 3.2)] // half in, half out
    public void EveryDotHasTheLightThatCoreReckons(string body, string utc, string casters, double radii)
    {
        // For a moon that goes through its planet's shadow at every turn, and for Saturn: a time when the edge of a shadow is on it.
        if (utc == "") utc = EdgeOn(body, casters);
        var s = At(body, utc);
        output.WriteLine($"{utc}: {string.Join(", ", s.Casters.Select(c => $"{c.Body.Name} {c.Covers:F3}"))}");
        Assert.Subset(s.Casters.Select(c => c.Body.Name).ToHashSet(), casters.Split(' ').ToHashSet());
        var camera = Camera(s, radii);
        var picture = Draw(camera, s.SunKm, s.Globe());
        int compared = 0, soft = 0, dark = 0;
        double worst = 0;
        for (int y = 2; y < Drawn.Height; y += 3)
            for (int x = 1; x < Drawn.Width; x += 3)
            {
                if (PlaceAt(s, camera, x, y) is not { } own || PlaceAt(s, camera, x - 2, y) is null || PlaceAt(s, camera, x + 2, y) is null || PlaceAt(s, camera, x, y - 2) is null || PlaceAt(s, camera, x, y + 2) is null) continue;
                double high = HighAt(s, own), open = OpenAt(s, own);
                // Where the shadow is not even over the dot, the mean of it counts
                double[] corners = [.. new[] { (-0.5, -0.5), (0.5, -0.5), (-0.5, 0.5), (0.5, 0.5) }.Select(c => OpenAt(s, PlaceAt(s, camera, x + c.Item1, y + c.Item2)!.Value))];
                bool uneven = corners.Max() - corners.Min() > 0.03;
                if (uneven) open = Enumerable.Range(0, 64).Average(k => OpenAt(s, PlaceAt(s, camera, x + (k % 8 - 3.5) / 8, y + (k / 8 - 3.5) / 8)!.Value));
                double light = Night + (1 - Night) * Math.Max(high, 0) * open, red = light, green = light;
                if (s.Casters.Any(c => c.IsRed))
                {
                    double t = Math.Clamp(high / 0.3, 0, 1), full = Math.Clamp(1 - open / 0.015, 0, 1) * t * t * (3 - 2 * t);
                    (red, green) = (light + (0.105 - light) * full, light + (0.030 - light) * full);
                }
                compared++;
                if (high > 0 && open is > 0.02 and < 0.98) soft++;
                if (high > 0 && open == 0) dark++;
                double off = Math.Max(Math.Abs(picture.Color(x, y, 0) - Value(red)), Math.Abs(picture.Color(x, y, 1) - Value(green)));
                worst = Math.Max(worst, off);
                Assert.True(off <= (uneven ? 12 : 2.5), $"at {x}, {y}: {picture.Color(x, y, 0)} {picture.Color(x, y, 1)} and not {Value(red):F1} {Value(green):F1}; open {open:F4}, high {high:F3}");
            }
        output.WriteLine($"{compared} places, {soft} in the soft edge, {dark} dark, worst {worst:F1} of 255");
        Assert.True(compared > 20000);
        Assert.True(soft > 20, "no shadow is on it");
    }

    private static string EdgeOn(string body, string caster)
    {
        var b = Drawn.System.Find(body)!;
        double start = Tt(body == "Triton" ? "2046-01-01 00:00" : "2025-05-01 00:00"); // when the Sun is over the planet's equator, or nearly
        for (int k = 0; k < 40000; k++)
        {
            double jd = start + k * 0.004;
            foreach (var c in ShadowCasters.On(b, jd))
            {
                if (c.Body.Name != caster || c.Covers < 1) continue;
                var axis = ShadowCasters.AxisOf(c.Body, b, jd);
                if (c.Body is NaturalSatellite ? axis.OffKm < b.RadiusKm * 0.5 : Math.Abs(axis.OffKm - c.RadiusKm) < b.RadiusKm * 0.5) return TerrestrialTime.ToUtc(jd).ToString("yyyy-MM-dd HH:mm:ss");
            }
        }
        throw new InvalidOperationException($"{body} has no such shadow on it.");
    }

    /// <summary>
    /// What stands before the Sun for nobody, or is not there, changes no dot. With the air, the same picture drawn again now and then has a few values at its rim one step of 255 off, with or without shadows (measured
    /// 2026-12-30: 1 to 5 values in one picture of a hundred, also before there were shadows): so much is let through there, and without the air nothing.
    /// </summary>
    [Fact]
    public void WithoutAShadowThePictureIsTheSameDotForDot()
    {
        static void Same(byte[] a, byte[] b, bool air)
        {
            if (a.AsSpan().SequenceEqual(b)) return;
            int off = 0, most = 0;
            for (int k = 0; k < a.Length; k++) if (a[k] != b[k]) (off, most) = (off + 1, Math.Max(most, Math.Abs(a[k] - b[k])));
            Assert.True(air && most == 1 && off <= 20, $"{off} values differ, by up to {most}");
        }
        foreach (var (body, air) in new[] { ("Earth", 0.0), ("Earth", 1.0), ("Mars", 0) })
        {
            var s = At(body, "2025-06-10 03:00");
            Assert.Empty(s.Casters);
            var camera = Camera(s, 3.2, 70);
            var plain = Draw(camera, s.SunKm, s.Globe() with { Shading = null, Air = air }, drawn.Globes.Air).Dots;
            Same(plain, Draw(camera, s.SunKm, s.Globe() with { Air = air }, drawn.Globes.Air).Dots, air > 0);
            var aside = s.Shading with { Shades = [new(s.SunKm.Normalized() * -400_000, 1737, new(0, 0, 1), 1), new(new(0, 0, 400_000), 1737, new(0, 0, 1), 1)] }; // behind it, and far aside
            Same(plain, Draw(camera, s.SunKm, s.Globe() with { Air = air, Shading = aside }, drawn.Globes.Air).Dots, air > 0);
        }
    }

    /// <summary>The shadows are true on the ground, however large the globe is drawn.</summary>
    [Fact]
    public void AGlobeDrawnLargerHasTheSameShadows()
    {
        var s = At("Jupiter", "2015-01-24 06:20");
        var camera = Camera(s, 3.2);
        var small = Draw(camera, s.SunKm, s.Globe());
        camera.RadiusKm *= 40;
        camera.DistanceKm *= 40;
        var large = Draw(camera, s.SunKm.Normalized() * 1e9 * 40, s.Globe(40));
        int off = 0;
        for (int k = 0; k < small.Dots.Length; k++) if (Math.Abs(small.Dots[k] - large.Dots[k]) > 2) off++;
        output.WriteLine($"{off} of {small.Dots.Length} differ");
        Assert.InRange(off, 0, 60); // on the edge of the globe
    }

    /// <summary>In the middle of an eclipse the air over the shadow is dark too, and a thousand km farther it is not.</summary>
    [Fact]
    public void TheAirOfTheEarthLiesInTheShadowToo()
    {
        var s = At("Earth", "2024-04-08 18:17");
        var camera = Camera(s, 3.2);
        var with = Draw(camera, s.SunKm, s.Globe() with { Air = 1 }, drawn.Globes.Air);
        var without = Draw(camera, s.SunKm, s.Globe() with { Air = 1, Shading = null }, drawn.Globes.Air);
        double darkest = 1, blue = 0;
        for (int y = 0; y < Drawn.Height; y += 2)
            for (int x = 0; x < Drawn.Width; x += 2)
            {
                if (PlaceAt(s, camera, x, y) is not { } own || HighAt(s, own) < 0.3) continue;
                double open = OpenAt(s, own), part = with.Color(x, y, 2) / Math.Max(without.Color(x, y, 2), 1.0);
                if (open == 0) (darkest, blue) = (Math.Min(darkest, part), Math.Max(blue, with.Color(x, y, 2)));
                if (open == 1) Assert.InRange(with.Color(x, y, 2) - without.Color(x, y, 2), -1, 1);
            }
        output.WriteLine($"in the shadow at most {blue} of blue");
        Assert.InRange(blue, 1, 75); // 51 is the night
        Assert.InRange(darkest, 0.05, 0.4);
    }

    /// <summary>A plain ball has the same shadows as a globe of its shape. A dot has none.</summary>
    [Fact]
    public void ABallHasTheShadowsOfAGlobe()
    {
        var s = At("Io", EdgeOn("Io", "Jupiter"));
        s = s with { Spec = s.Spec with { PolarKm = s.Spec.EquatorialKm } };
        var camera = Camera(s, 3.2);
        var globe = Draw(camera, s.SunKm, s.Globe());
        drawn.Balls.Set([new Ball(Vector3d.Zero, s.Spec.EquatorialKm, White, false, 4) { Shading = s.Shading }], s.SunKm);
        var ball = drawn.Draw(camera, 0, drawn.Balls);
        drawn.Card.ThrowIfRefused();
        int different = 0;
        for (int y = 0; y < Drawn.Height; y += 3)
            for (int x = 0; x < Drawn.Width; x += 3)
                if (Math.Abs(globe.Color(x, y, 1) - ball.Color(x, y, 1)) > 3) different++;
        Assert.InRange(different, 0, 100); // along the edge of the ball
        camera.DistanceKm = 5e7;
        drawn.Balls.Set([new Ball(Vector3d.Zero, s.Spec.EquatorialKm, White, false, 4) { Shading = s.Shading with { Shades = [new(s.SunKm.Normalized() * 1e5, 7e4, new(0, 0, 1), 1)] } }], s.SunKm);
        Assert.Equal(255, drawn.Draw(camera, 0, drawn.Balls).Color(Drawn.Width / 2, Drawn.Height / 2, 0));
    }

    // ------------------------------------------------------------------ the rings

    private static Rings RingsOf(Scene s) => new(RingCatalog.For(s.Body.Id)!, Vector3d.Zero, 1, s.Turn, s.Spec.EquatorialKm, s.Spec.PolarRatio, s.Jd);

    /// <summary>On Saturn in 2016 the Sun stood 26 degrees over the north of the rings, and their shadow lay on the south. The light on every dot is that which the measured rings let through on its way.</summary>
    [Theory]
    [InlineData("2016-06-01 00:00", 3.4, 0)]
    [InlineData("2028-09-01 00:00", 3.4, 0)]
    [InlineData("2016-06-01 00:00", 1.4, -35)]
    public void TheRingsLetAsMuchLightThroughAsTheirProfileSays(string utc, double radii, double north)
    {
        var s = At("Saturn", utc) with { Casters = [] };
        var rings = RingsOf(s);
        var globe = s.Globe() with { Shading = s.Shading with { Rings = rings } };
        var camera = Camera(s, radii, 25);
        camera.Latitude += north;
        var picture = Draw(camera, s.SunKm, globe);
        var sun = (s.Turn.Transpose() * s.SunKm).Normalized();
        double size = 2 * ShadowCasters.SunKm / s.SunKm.Length;
        int shaded = 0, compared = 0, far = 0;
        double worst = 0, sum = 0;
        double KmAt(Vector3d own, out double way) { way = -own.Z / sun.Z; var on = own + sun * way; return Math.Sqrt(on.X * on.X + on.Y * on.Y); }
        for (int y = 4; y < Drawn.Height; y += 7)
            for (int x = 4; x < Drawn.Width; x += 7)
            {
                if (PlaceAt(s, camera, x, y) is not { } own || PlaceAt(s, camera, x + 3, y) is null || PlaceAt(s, camera, x - 3, y) is null || PlaceAt(s, camera, x, y - 3) is null || PlaceAt(s, camera, x, y + 3) is null) continue;
                double high = HighAt(s, own), km = KmAt(own, out double way), open = 1;
                if (high < 0.05) continue;
                if (way > 0)
                {
                    // Over the dot and over the Sun: many ways through it
                    double through = 0;
                    const int n = 14;
                    var across = Vector3d.Cross(sun, new(0, 0, 1)).Normalized();
                    var up = Vector3d.Cross(across, sun);
                    for (int i = 0; i < n * n; i++)
                    {
                        double u = (i % n + 0.5) / n - 0.5, v = (i / n + 0.5) / n - 0.5;
                        var place = PlaceIn(x + 0.5 + u, y + 0.5 + v);
                        double t = -place.Z / sun.Z, a = ((i * 7 % (n * n)) + 0.5) / (n * n), turn = i * 2.399963;
                        var on = place + sun * t + (across * Math.Cos(turn) + up * Math.Sin(turn)) * (Math.Sqrt(a) * size / 2 * t);
                        on += sun * (-on.Z / sun.Z);
                        through += Math.Exp(-SaturnProfile.Default.TauAt(Math.Sqrt(on.X * on.X + on.Y * on.Y)) / Math.Abs(sun.Z));
                    }
                    open = through / (n * n);
                }
                double off = Math.Abs(picture.Color(x, y, 1) - Value(Night + (1 - Night) * high * open));
                compared++;
                if (open < 0.9) shaded++;
                sum += off;
                worst = Math.Max(worst, off);
                if (off > 12) far++;
                if (way <= 0) Assert.InRange(off, 0, 2);
            }
        output.WriteLine($"{compared} places, {shaded} in the shadow, mean {sum / compared:F2}, worst {worst:F1} of 255, {far} far off");
        Assert.True(shaded > 300);
        Assert.InRange(sum / compared, 0, 1.0);
        Assert.InRange(far, 0, shaded / 50); // at the sharp edges of rings
        Assert.InRange(worst, 0, 40);

        Vector3d PlaceIn(double x, double y)
        {
            double k = 1 / s.Spec.PolarRatio, r = s.Spec.EquatorialKm;
            var back = s.Turn.Transpose();
            Vector3d eye = back * camera.EyeKm, look = back * camera.WayTo(x, y);
            Vector3d e = eye with { Z = eye.Z * k }, w = look with { Z = look.Z * k };
            double a = w.LengthSquared, b = Vector3d.Dot(e, w);
            return eye + look * ((-b - Math.Sqrt(Math.Max(0, b * b - a * (e.LengthSquared - r * r)))) / a);
        }
    }

    /// <summary>The wide B ring keeps the Sun out, the thin C ring lets most of it through; the side where the Sun is has no shadow of rings. Rings of dust throw none.</summary>
    [Fact]
    public void TheShadowIsOnTheSideAwayFromTheSun()
    {
        var s = At("Saturn", "2016-06-01 00:00") with { Casters = [] };
        var camera = Camera(s, 3.4, 5);
        var plain = Draw(camera, s.SunKm, s.Globe());
        var ringed = Draw(camera, s.SunKm, s.Globe() with { Shading = s.Shading with { Rings = RingsOf(s) } });
        var sun = (s.Turn.Transpose() * s.SunKm).Normalized();
        double b = 0, c = 0;
        int inB = 0, inC = 0;
        for (int y = 0; y < Drawn.Height; y += 2)
            for (int x = 0; x < Drawn.Width; x += 2)
            {
                if (PlaceAt(s, camera, x, y) is not { } own || HighAt(s, own) < 0.2) continue;
                if (Math.Sign(own.Z) == Math.Sign(sun.Z)) { Assert.InRange(ringed.Color(x, y, 1) - plain.Color(x, y, 1), -1, 1); continue; }
                var on = own + sun * (-own.Z / sun.Z);
                double km = Math.Sqrt(on.X * on.X + on.Y * on.Y), part = MapPicture.Decode(ringed.Color(x, y, 1) / 255.0) / MapPicture.Decode(plain.Color(x, y, 1) / 255.0);
                if (km is > 100_000 and < 116_000) (b, inB) = (b + part, inB + 1);
                if (km is > 76_000 and < 90_000) (c, inC) = (c + part, inC + 1);
            }
        output.WriteLine($"B lets {b / inB:P1} through and C {c / inC:P1}");
        Assert.InRange(b / inB, 0.03, 0.2); // the night side is not black, and that is in it
        Assert.InRange(c / inC, 0.6, 0.9);
        var jupiter = At("Jupiter", "2016-06-01 00:00") with { Casters = [] };
        var view = Camera(jupiter, 3.4);
        Assert.True(Draw(view, jupiter.SunKm, jupiter.Globe()).Dots.AsSpan().SequenceEqual(Draw(view, jupiter.SunKm, jupiter.Globe() with { Shading = jupiter.Shading with { Rings = RingsOf(jupiter) } }).Dots));
    }

    /// <summary>The rings of Uranus are narrow: at most a hundred km. From near, their shadow is a line where the nearest and the farthest place of each ring say.</summary>
    [Fact]
    public void TheNarrowRingsOfUranusThrowLines()
    {
        var s = At("Uranus", "2014-01-01 00:00") with { Casters = [] };
        var rings = RingsOf(s);
        var sun = (s.Turn.Transpose() * s.SunKm).Normalized();
        var widest = rings.System.Narrow.MaxBy(n => n.MaxWidthKm)!;
        // A place on the ground whose way to the Sun goes through the middle of the widest ring
        Vector3d ground = default;
        double best = double.MaxValue;
        for (double lat = -80; lat <= 80; lat += 0.05)
        {
            if (lat * sun.Z >= 0) continue;
            double lon = Math.Atan2(sun.Y, sun.X), z = Math.Sin(lat * Frames.Deg), r = Math.Cos(lat * Frames.Deg);
            var own = new Vector3d(r * Math.Cos(lon), r * Math.Sin(lon), z * s.Spec.PolarRatio) * s.Spec.EquatorialKm;
            if (HighAt(s, own) < 0.1) continue;
            var on = own + sun * (-own.Z / sun.Z);
            double off = Math.Abs(Math.Sqrt(on.X * on.X + on.Y * on.Y) - widest.At(Math.Atan2(on.Y, on.X) / Frames.Deg, s.Jd).RadiusKm);
            if (off < best) (best, ground) = (off, own);
        }
        Assert.True(best < 200, $"no way through the ring: {best:F0} km");
        var over = s.Turn * ground;
        var camera = new ViewCamera { RadiusKm = s.Spec.EquatorialKm, DistanceKm = s.Spec.EquatorialKm * 1.15, Longitude = Math.Atan2(over.Y, over.X) / Frames.Deg, Latitude = Math.Asin(over.Z / over.Length) / Frames.Deg };
        camera.Resize(Drawn.Width, Drawn.Height);
        var globe = s.Globe() with { Shading = s.Shading with { Rings = rings } };
        var plain = Draw(camera, s.SunKm, s.Globe());
        var lined = Draw(camera, s.SunKm, globe);
        int right = 0, wrong = 0;
        for (int y = 3; y < Drawn.Height; y += 3)
            for (int x = 3; x < Drawn.Width; x += 3)
            {
                if (lined.Color(x, y, 1) > plain.Color(x, y, 1) - 25 || PlaceAt(s, camera, x, y) is not { } own) continue;
                var on = own + sun * (-own.Z / sun.Z);
                double km = Math.Sqrt(on.X * on.X + on.Y * on.Y), longitude = Math.Atan2(on.Y, on.X) / Frames.Deg;
                if (rings.System.Narrow.Any(n => n.At(longitude, s.Jd) is var (r, w) && Math.Abs(km - r) < w / 2 + 60)) right++;
                else wrong++;
            }
        output.WriteLine($"{right} dark dots under a ring, {wrong} elsewhere");
        Assert.True(right > 30);
        Assert.Equal(0, wrong);
    }

    /// <summary>The Sun moves slowly over the rings: their profile is not summed up for every picture.</summary>
    [Fact]
    public void TheProfileIsSummedUpSeldom()
    {
        var s = At("Saturn", "2016-06-01 00:00");
        var globe = s.Globe() with { Shading = s.Shading with { Rings = RingsOf(s) } };
        var camera = Camera(s, 3.4);
        Draw(camera, s.SunKm, globe);
        int made = drawn.Globes.RingSumsMade;
        for (int k = 0; k < 5; k++) Draw(camera, s.SunKm + new Vector3d(0, 0, k * 1000), globe);
        Assert.Equal(made, drawn.Globes.RingSumsMade);
    }
}
