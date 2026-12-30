using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Eclipses;
using SolarSystem3D.Core.Globes;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>Who covers the Sun, for whom, when, and how much of it, beside NASA's lists of eclipses and a picture by Hubble.</summary>
public class EclipseTests(ITestOutputHelper output)
{
    private const double Second = 1 / 86400.0;

    private static readonly Lazy<SolarSystem> System = new(() =>
        new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _));

    private static CelestialBody Body(string name) => System.Value.Find(name)!;
    private static double Tt(string date) => DateTime.Parse(date, global::System.Globalization.CultureInfo.InvariantCulture).Subtract(DateTime.UnixEpoch).TotalDays + 2440587.5;
    private static double Utc(string date) => AstroTime.ToJulianDayTT(DateTime.SpecifyKind(DateTime.Parse(date, global::System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc));

    /// <summary>The time at which something is least, between two others.</summary>
    private static double Least(Func<double, double> f, double a, double b)
    {
        for (int i = 0; i < 80; i++) { double x = a + (b - a) / 3, y = b - (b - a) / 3; if (f(x) < f(y)) b = y; else a = x; }
        return (a + b) / 2;
    }

    // ------------------------------------------------------------------ how much is covered

    [Theory]
    [InlineData(1, 1, 2, 1)] // side by side
    [InlineData(1, 1, 0, 0)] // one behind the other
    [InlineData(1, 0.5, 0.2, 0.75)] // a ring is left
    [InlineData(1, 0.5, 0.5, 0.75)] // it touches the edge from within
    [InlineData(1, 3, 2, 0)]
    [InlineData(1, 1, 1, 0.608998)] // the edge of each goes through the middle of the other: 2/3 - sqrt(3)/(2 pi) is covered
    [InlineData(1, 1e6, 1e6, 0.5)] // a straight edge through the middle
    public void AsMuchOfTheSunIsOpenAsTheDisksSay(double sun, double body, double apart, double open) => Assert.Equal(open, SunCover.Open(sun * 0.005, body * 0.005, apart * 0.005), 5);

    /// <summary>Counted out in small squares, for sizes and distances of every kind.</summary>
    [Fact]
    public void TheOpenPartIsWhatCountingGives()
    {
        var random = new Random(3);
        for (int k = 0; k < 60; k++)
        {
            double body = Math.Pow(10, random.NextDouble() * 2 - 1), apart = random.NextDouble() * (1.1 + body);
            const int n = 700;
            int inside = 0, open = 0;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    double x = (i + 0.5) / n * 2 - 1, y = (j + 0.5) / n * 2 - 1;
                    if (x * x + y * y >= 1) continue;
                    inside++;
                    if ((x - apart) * (x - apart) + y * y >= body * body) open++;
                }
            Assert.Equal((double)open / inside, SunCover.Open(1, body, apart), 0.002);
        }
    }

    // ------------------------------------------------------------------ eclipses of the Sun, on the Earth

    /// <summary>NASA's list of eclipses of the Sun (F. Espenak and J. Meeus): when the axis of the shadow is nearest to the middle of the Earth, in terrestrial time, and where it meets the ground then.</summary>
    [Theory]
    [InlineData("2012-05-20 23:53:54", 49.1, 176.3)]
    [InlineData("2017-08-21 18:26:40", 37.0, -87.7)]
    [InlineData("2024-04-08 18:18:29", 25.3, -104.1)]
    [InlineData("2026-08-12 17:47:06", 65.2, -25.2)]
    [InlineData("2027-08-02 10:07:50", 25.5, 33.2)]
    public void TheMoonsShadowIsWhereNasaHasIt(string greatest, double latitude, double longitude)
    {
        CelestialBody earth = Body("Earth"), moon = Body("Moon");
        double jd = Least(t => ShadowCasters.AxisOf(moon, earth, t).OffKm, Tt(greatest) - 0.1, Tt(greatest) + 0.1);
        var axis = ShadowCasters.AxisOf(moon, earth, jd);
        Assert.True(GlobeCatalog.TryGet("399", out var globe));
        // Where the axis meets the ground, in the Earth's own axes, stretched along the pole to a ball
        var turn = globe.Rotation.BodyFixedToEcliptic(TerrestrialTime.ToUtc(jd)).Transpose();
        double k = 1 / globe.PolarRatio;
        Vector3d body = turn * axis.Km, way = turn * axis.Way;
        body = body with { Z = body.Z * k };
        way = way with { Z = way.Z * k };
        double a = way.LengthSquared, b = Vector3d.Dot(body, way), root = Math.Sqrt(b * b - a * (body.LengthSquared - globe.EquatorialKm * globe.EquatorialKm));
        var ground = body + way * ((-b - root) / a);
        double north = Math.Atan2(ground.Z * k, Math.Sqrt(ground.X * ground.X + ground.Y * ground.Y)) / Frames.Deg, east = Math.Atan2(ground.Y, ground.X) / Frames.Deg;
        output.WriteLine($"{(jd - Tt(greatest)) / Second:F1} s after NASA, {north:F2} N {east:F2} E");
        Assert.InRange(jd - Tt(greatest), -2 * Second, 2 * Second);
        Assert.Equal(latitude, north, 0.1);
        Assert.Equal(longitude, east, 0.1);
    }

    /// <summary>The Moon throws its shadow on the Earth for the hours of an eclipse only, and on other days there is none, new Moon or not.</summary>
    [Fact]
    public void OnlyTheMoonCoversTheSunForTheEarth()
    {
        var one = Assert.Single(ShadowCasters.On(Body("Earth"), Utc("2024-04-08 18:17")));
        Assert.Equal("Moon", one.Body.Name);
        Assert.False(one.IsRed);
        Assert.Equal(1, one.Covers);
        Assert.Equal(1737.4, one.RadiusKm, 0.5);
        var ring = Assert.Single(ShadowCasters.On(Body("Earth"), Utc("2012-05-20 23:52"))); // the Moon was too far away to cover all of the Sun
        Assert.InRange(ring.Covers, 0.85, 0.93);
        foreach (string date in new[] { "2024-04-08 12:00", "2024-04-09 00:00", "2024-04-23 23:50", "2024-06-06 12:38" }) Assert.Empty(ShadowCasters.On(Body("Earth"), Utc(date)));
        Assert.Empty(ShadowCasters.On(Body("Earth"), Utc("2024-04-08 18:17"), body => body.Name != "Moon")); // the moons are switched off
    }

    // ------------------------------------------------------------------ eclipses of the Moon

    /// <summary>NASA's list of eclipses of the Moon: the middle in terrestrial time, and how many minutes some of the Moon and all of it was in the full shadow.</summary>
    [Theory]
    [InlineData("2025-03-14 06:59:56", 218.3, 65.4)]
    [InlineData("2025-09-07 18:12:58", 209.4, 82.1)]
    [InlineData("2026-03-03 11:34:52", 207.2, 58.3)]
    [InlineData("2028-12-31 16:53:15", 208.8, 71.3)]
    public void TheEarthsShadowIsOnTheMoonWhenNasaHasIt(string greatest, double some, double all)
    {
        CelestialBody earth = Body("Earth"), moon = Body("Moon");
        double middle = Least(t => ShadowCasters.AxisOf(earth, moon, t).OffKm, Tt(greatest) - 0.1, Tt(greatest) + 0.1);
        double radius = Assert.Single(ShadowCasters.On(moon, middle)).RadiusKm;
        double Minutes(double reach)
        {
            bool Is(double t) => ShadowCasters.AxisOf(earth, moon, t) is var a && a.OffKm < a.FullKm(radius) + reach;
            double Edge(int way) { double a = 0, b = 0.2; for (int i = 0; i < 40; i++) { double c = (a + b) / 2; if (Is(middle + way * c)) a = c; else b = c; } return a; }
            return (Edge(1) + Edge(-1)) * 1440;
        }
        double partial = Minutes(moon.RadiusKm), total = Minutes(-moon.RadiusKm);
        output.WriteLine($"{(middle - Tt(greatest)) / Second:F1} s after NASA, partial {partial:F1} min, total {total:F1} min");
        Assert.InRange(middle - Tt(greatest), -4 * Second, 4 * Second);
        Assert.Equal(some, partial, 1.5);
        Assert.Equal(all, total, 1.5);
        Assert.True(ShadowCasters.On(moon, middle)[0].IsRed);
        Assert.Equal(0, ShadowCasters.OpenAt(moon, ShadowCasters.On(moon, middle), middle));
        Assert.Empty(ShadowCasters.On(moon, middle - 3));
    }

    // ------------------------------------------------------------------ the giants

    /// <summary>
    /// On January 24, 2015 Hubble took pictures of three moons and their shadows on Jupiter (NASA and the Hubble Heritage Team, released February 5, 2015). At 6:28 UT the shadows of Europa, Callisto and Io were on it, from
    /// left to right, with east to the left; at 7:10 Io's had left. What was seen had happened 36 minutes before, as the light takes that long.
    /// </summary>
    [Theory]
    [InlineData("2015-01-24 06:28", "Europa Callisto Io")]
    [InlineData("2015-01-24 07:10", "Europa Callisto")]
    public void HubbleSawTheseShadowsOnJupiter(string seen, string fromLeft)
    {
        CelestialBody jupiter = Body("Jupiter"), earth = Body("Earth");
        double jd = Utc(seen);
        for (int i = 0; i < 4; i++) jd = Utc(seen) - (jupiter.PositionAt(jd) - earth.PositionAt(Utc(seen))).Length * GlobeGeometry.AuKm / 299_792.458 / 86_400;
        var toJupiter = (jupiter.PositionAt(jd) - earth.PositionAt(Utc(seen))).Normalized();
        Assert.True(GlobeCatalog.TryGet("599", out var globe));
        var right = Vector3d.Cross(toJupiter, globe.Rotation.BodyFixedToEcliptic(TerrestrialTime.ToUtc(jd)) * new Vector3d(0, 0, 1)).Normalized();
        var shadows = new List<(string Name, double At)>();
        foreach (var caster in ShadowCasters.On(jupiter, jd).Where(c => c.RadiusKm > 1000))
        {
            var axis = ShadowCasters.AxisOf(caster.Body, jupiter, jd);
            if (axis.OffKm > globe.EquatorialKm) continue; // only its soft edge is on the clouds
            var ground = axis.Km + axis.Way * (axis.AlongKm - Math.Sqrt(globe.EquatorialKm * globe.EquatorialKm - axis.OffKm * axis.OffKm));
            Assert.True(Vector3d.Dot(ground, toJupiter) < 0, $"{caster.Body.Name}'s shadow is on the far side");
            shadows.Add((caster.Body.Name, Vector3d.Dot(ground, right) / globe.EquatorialKm));
        }
        foreach (var (name, at) in shadows.OrderBy(s => s.At)) output.WriteLine($"{name} {at:F2}");
        Assert.Equal(fromLeft, string.Join(" ", shadows.OrderBy(s => s.At).Select(s => s.Name)));
    }

    /// <summary>The giants, Mars and Pluto over two years and a quarter from 2025, when the Sun stood nearly over the edge of Saturn's rings and its moons threw shadows. Bodies far too small for it are never asked.</summary>
    [Fact]
    public void ManyCanCoverTheSunAtOnceAndNoneMoreThanThereIsRoomFor()
    {
        int most = 0;
        var seen = new HashSet<string>();
        foreach (var planet in new[] { "Mars", "Jupiter", "Saturn", "Uranus", "Neptune", "Pluto" }.Select(Body))
            for (int k = 0; k < 6000; k++)
            {
                var casters = ShadowCasters.On(planet, Utc("2025-01-01") + k * 0.137);
                most = Math.Max(most, casters.Count);
                foreach (var c in casters) seen.Add(c.Body.Name);
                Assert.Equal(casters.Select(c => c.Covers).OrderDescending(), casters.Select(c => c.Covers));
                Assert.All(casters, c => Assert.InRange(c.Covers, ShadowCasters.Least, 1));
            }
        output.WriteLine($"at most {most}: {string.Join(", ", seen.Order())}");
        Assert.InRange(most, 2, ShadowCasters.Most);
        Assert.Superset(new HashSet<string> { "Phobos", "Io", "Europa", "Ganymede", "Amalthea", "Mimas", "Tethys", "Titan" }, seen);
        Assert.DoesNotContain("Himalia", seen);
    }

    /// <summary>A moon goes into its planet's shadow, and one moon can stand before the Sun for another.</summary>
    [Fact]
    public void MoonsAreEclipsedByTheirPlanet()
    {
        var io = Body("Io");
        int dark = 0, byMoons = 0;
        const int steps = 4000;
        for (int k = 0; k < steps; k++)
        {
            double jd = Utc("2026-01-01") + k * io.Orbit!.PeriodDays!.Value * 100 / steps;
            var casters = ShadowCasters.On(io, jd);
            if (casters.Any(c => c.Body.Name == "Jupiter") && ShadowCasters.OpenAt(io, casters, jd) == 0) dark++;
            byMoons += casters.Count(c => c.Body is NaturalSatellite);
        }
        output.WriteLine($"Io dark {(double)dark / steps:P1} of the time, a moon before the Sun {byMoons} times");
        Assert.InRange((double)dark / steps, 0.045, 0.06); // two hours and a quarter of 42
        Assert.True(byMoons > 0);
        Assert.Empty(ShadowCasters.On(Body("Sun"), Utc("2026-01-01")));
        Assert.Empty(ShadowCasters.On(Body("Ceres"), Utc("2026-01-01")));
    }

    /// <summary>
    /// Where the line from the middle of the Sun just touches Mars, half of the Sun is covered. Phobos is so near that Mars looks 21 degrees in radius: there the angle of the edge (its sine is radius by distance) must be
    /// told from the plain quotient, or the shadow comes over half a minute too late.
    /// </summary>
    [Fact]
    public void PhobosIsInHalfTheLightAtTheEdgeOfMars()
    {
        CelestialBody mars = Body("Mars"), phobos = Body("Phobos");
        double jd = Utc("2026-01-01");
        double Off(double t) => ShadowCasters.AxisOf(mars, phobos, t).OffKm;
        double Radius(double t) => ShadowCasters.On(phobos, t).Single(c => c.Body == mars).RadiusKm;
        while (!(ShadowCasters.On(phobos, jd) is { Count: > 0 } casters && ShadowCasters.OpenAt(phobos, casters, jd) == 0)) jd += 0.002;
        double dark = jd, light = jd - 0.04, radius = Radius(dark);
        for (int k = 0; k < 40; k++)
        {
            double middle = (dark + light) / 2;
            if (Off(middle) < radius) dark = middle; else light = middle;
        }
        Assert.InRange(ShadowCasters.OpenAt(phobos, ShadowCasters.On(phobos, dark), dark), 0.4, 0.6);
    }
}
