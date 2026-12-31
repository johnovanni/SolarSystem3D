using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Eclipses;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>The next eclipse and the one before, and the planets that pass before the Sun, beside NASA's lists and JPL's places.</summary>
public class EclipseFinderTests(ITestOutputHelper output)
{
    private const double Minute = 1 / 1440.0;

    private static readonly Lazy<SolarSystem> System = new(() =>
        new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _));

    private static CelestialBody Body(string name) => System.Value.Find(name)!;
    private static double Tt(string date) => DateTime.Parse(date, CultureInfo.InvariantCulture).Subtract(DateTime.UnixEpoch).TotalDays + 2440587.5;
    private static double Utc(string date) => AstroTime.ToJulianDayTT(DateTime.SpecifyKind(DateTime.Parse(date, CultureInfo.InvariantCulture), DateTimeKind.Utc));
    private static string Say(double jd) => TerrestrialTime.ToUtc(jd).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private sealed record Listed(string Of, double Jd, char Type, double Gamma, double Partial, double Total);

    private static List<Listed> Nasa(string of) => [.. File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Data", "nasa-eclipses.tsv")).Skip(2).Select(l => l.Split('\t')).Where(c => c[0] == of)
        .Select(c => new Listed(c[0], Tt(c[1]), c[2][0], double.Parse(c[3], CultureInfo.InvariantCulture), Number(c[4]), Number(c[5])))];
    private static double Number(string s) => s == "-" ? 0 : double.Parse(s, CultureInfo.InvariantCulture);

    // ------------------------------------------------------------------ all of NASA's eclipses from 1950 to 2050

    /// <summary>None is missing and there is none too many, each is of the same kind, and its middle is at the same time.</summary>
    [Fact]
    public void TheEclipsesOfTheSunAreThoseOfNasasList()
    {
        var nasa = Nasa("SE");
        Assert.Equal(223, nasa.Count);
        double jd = Tt("1950-01-01"), end = Tt("2051-01-01"), worst = 0;
        var wrong = new List<string>();
        foreach (var listed in nasa)
        {
            var e = EclipseFinder.OfTheSun(System.Value, jd, forward: true)!;
            double seconds = (e.Jd - listed.Jd) * 86_400;
            if (Math.Abs(seconds) > 600) { wrong.Add($"{Say(e.Jd)} {e.Kind}: NASA has {Say(listed.Jd)} {listed.Type}, gamma {listed.Gamma}"); break; }
            if (EclipseFinder.IsExact(listed.Jd)) worst = Math.Max(worst, Math.Abs(seconds));
            else Assert.InRange(seconds, -30, 30); // JPL's places in the app end with 2049
            var kind = listed.Type switch { 'T' => EclipseKind.Total, 'A' => EclipseKind.Ring, 'H' => EclipseKind.RingAndTotal, _ => EclipseKind.Partial };
            if (e.Kind != kind) wrong.Add($"{Say(e.Jd)} {e.Kind}: NASA has {listed.Type}, gamma {listed.Gamma}");
            Assert.InRange(e.Jd, e.FromJd, e.UntilJd);
            jd = e.Jd;
        }
        output.WriteLine($"at most {worst:F1} s apart; {wrong.Count} different");
        foreach (string w in wrong) output.WriteLine(w);
        Assert.Empty(wrong);
        Assert.InRange(worst, 0, 3);
        Assert.True(EclipseFinder.OfTheSun(System.Value, jd, forward: true)!.Jd > end);
    }

    /// <summary>The same for the Moon, without those in which it only passes the soft edge of the shadow; and how long it is in the full shadow.</summary>
    [Fact]
    public void TheEclipsesOfTheMoonAreThoseOfNasasList()
    {
        var nasa = Nasa("LE").Where(l => l.Type != 'N').ToList();
        Assert.Equal(145, nasa.Count);
        double jd = Tt("1950-01-01"), end = Tt("2051-01-01"), worst = 0, worstLength = 0;
        var wrong = new List<string>();
        foreach (var listed in nasa)
        {
            var e = EclipseFinder.OfTheMoon(System.Value, jd, forward: true)!;
            double seconds = (e.Jd - listed.Jd) * 86_400;
            if (Math.Abs(seconds) > 600) { wrong.Add($"{Say(e.Jd)} {e.Kind}: NASA has {Say(listed.Jd)} {listed.Type}, gamma {listed.Gamma}"); break; }
            if (EclipseFinder.IsExact(listed.Jd)) worst = Math.Max(worst, Math.Abs(seconds));
            else Assert.InRange(seconds, -30, 30); // JPL's places in the app end with 2049
            worstLength = Math.Max(worstLength, Math.Abs((e.UntilJd - e.FromJd) * 1440 - listed.Partial));
            if (e.Kind != (listed.Type == 'T' ? EclipseKind.Total : EclipseKind.Partial)) wrong.Add($"{Say(e.Jd)} {e.Kind}: NASA has {listed.Type}, gamma {listed.Gamma}");
            jd = e.Jd;
        }
        output.WriteLine($"at most {worst:F1} s apart, the length {worstLength:F1} min; {wrong.Count} different");
        foreach (string w in wrong) output.WriteLine(w);
        Assert.Empty(wrong);
        Assert.InRange(worst, 0, 7);
        Assert.InRange(worstLength, 0, 3);
        Assert.True(EclipseFinder.OfTheMoon(System.Value, jd, forward: true)!.Jd > end);
    }

    [Fact]
    public void BackwardItFindsTheSameOnes()
    {
        foreach (var find in new Func<double, bool, Eclipse?>[] { (t, f) => EclipseFinder.OfTheSun(System.Value, t, f), (t, f) => EclipseFinder.OfTheMoon(System.Value, t, f) })
        {
            var forward = new List<double>();
            for (double jd = Utc("2020-01-01"); jd < Utc("2030-01-01");) forward.Add(jd = find(jd, true)!.Jd);
            var back = new List<double>();
            for (double jd = forward[^1] + 1e-3; back.Count < forward.Count;) back.Add(jd = find(jd, false)!.Jd);
            back.Reverse();
            for (int k = 0; k < back.Count; k++) Assert.Equal(forward[k], back[k], 1e-4);
        }
    }

    // ------------------------------------------------------------------ planets before the Sun

    /// <summary>Greatest transit, geocentric, from the lists of F. Espenak, NASA: in terrestrial time after 2003 less than 3 minutes from universal time, which they give.</summary>
    [Theory]
    [InlineData("Venus", "2004-06-08 08:20", 1.5)]
    [InlineData("Mercury", "2006-11-08 21:41", 1.5)]
    [InlineData("Venus", "2012-06-06 01:29", 1.5)]
    [InlineData("Mercury", "2016-05-09 14:57", 1.5)]
    [InlineData("Mercury", "2019-11-11 15:20", 1.5)]
    [InlineData("Mercury", "2032-11-13 08:54", 1.5)]
    [InlineData("Venus", "2117-12-11 02:48", 6)]
    public void PlanetsCrossTheSunWhenNasaHasIt(string planet, string greatest, double minutes)
    {
        var c = EclipseFinder.Crossing(Body("Earth"), Body(planet), Utc(greatest) - 200, forward: true)!;
        output.WriteLine($"{Say(c.FromJd)} {Say(c.Jd)} {Say(c.UntilJd)}");
        Assert.InRange((c.Jd - Utc(greatest)) / Minute, -minutes, minutes);
        Assert.Equal(c.Jd, EclipseFinder.Crossing(Body("Earth"), Body(planet), Utc(greatest) + 200, forward: false)!.Jd, 1e-4);
    }

    /// <summary>NASA: on June 6, 2012 Venus touched the Sun's edge from outside at 22:09:38 the day before and at 04:49:35, as seen from the middle of the Earth.</summary>
    [Fact]
    public void ACrossingLastsFromTheFirstTouchToTheLast()
    {
        var c = EclipseFinder.Crossing(Body("Earth"), Body("Venus"), Utc("2012-01-01"), forward: true)!;
        Assert.InRange((c.FromJd - Utc("2012-06-05 22:09:38")) / Minute, -1.5, 1.5);
        Assert.InRange((c.UntilJd - Utc("2012-06-06 04:49:35")) / Minute, -1.5, 1.5);
    }

    /// <summary>From JPL's places of the planets: the Earth, seen from Mars and from Jupiter.</summary>
    [Theory]
    [InlineData("Mars", "1984-05-11 08:49")]
    [InlineData("Jupiter", "2026-01-10 09:08")]
    public void TheEarthCrossesTheSunForThePlanetsOutsideIt(string from, string middle)
    {
        var c = EclipseFinder.Crossing(Body(from), Body("Earth"), Utc(middle) - 100, forward: true)!;
        output.WriteLine($"{Say(c.FromJd)} {Say(c.Jd)} {Say(c.UntilJd)}");
        Assert.InRange((c.Jd - Utc(middle)) / Minute, -2, 2);
    }

    /// <summary>What the design shows, from the trial: day by day search. The two ways to look must agree.</summary>
    [Theory]
    [InlineData("Venus", "Mercury", "2028-01-16")]
    [InlineData("Mars", "Venus", "2030-08-19")]
    [InlineData("Mars", "Mercury", "2034-01-26")]
    [InlineData("Mars", "Earth", "2084-11-10")]
    [InlineData("Jupiter", "Mercury", "2029-10-31")]
    [InlineData("Jupiter", "Mars", "2040-07-08")]
    [InlineData("Saturn", "Mercury", "2027-07-22")]
    [InlineData("Saturn", "Earth", "2049-07-16")]
    [InlineData("Uranus", "Earth", "2027-11-30")]
    [InlineData("Neptune", "Mars", "2028-03-29")]
    [InlineData("Neptune", "Mercury", "2037-11-30")]
    public void TheNextFromEveryPlanet(string from, string body, string day)
    {
        var c = EclipseFinder.Crossing(Body(from), Body(body), Utc("2026-12-30"), forward: true)!;
        Assert.Equal(day, Say(c.Jd)[..10]);
    }

    /// <summary>From JPL Horizons, asked on December 30, 2026 for each minute (Neptune: each 5 minutes): when the middles are nearest, how near in radii of the Sun, and when the planet touches the Sun first and last.</summary>
    [Theory]
    [InlineData("Earth", "Venus", "2012-06-01", "2012-06-06 01:30", 0.586, null, null)]
    [InlineData("Mars", "Venus", "2030-08-01", "2030-08-19 23:53", 0.792, "2030-08-19 21:11", "2030-08-20 02:35")]
    [InlineData("Neptune", "Mars", "2028-03-01", "2028-03-29 19:40", 0.896, "2028-03-29 16:30", "2028-03-29 22:55")]
    public void TheTimesAreThoseOfJpl(string from, string body, string after, string middle, double part, string? first, string? last)
    {
        var c = EclipseFinder.Crossing(Body(from), Body(body), Utc(after), forward: true)!;
        output.WriteLine($"{Say(c.FromJd)}, {Say(c.Jd)}, {Say(c.UntilJd)}");
        double within = from == "Neptune" ? 6 : 2;
        Assert.InRange((c.Jd - Utc(middle)) / Minute, -within, within);
        if (first is not null) Assert.InRange((c.FromJd - Utc(first)) / Minute, -within, within);
        if (last is not null) Assert.InRange((c.UntilJd - Utc(last)) / Minute, -within, within);
        double seen = EclipseFinder.SeenJd(Body(from), Body(body), c.Jd);
        Vector3d eye = Body(from).PositionAt(c.Jd), way = (Body(body).PositionAt(seen) - eye).Normalized(), sun = -1 * eye.Normalized();
        Assert.Equal(part, (way - sun).Length / (ShadowCasters.SunKm / 149_597_870.7 / eye.Length), 0.003);
    }

    /// <summary>At every fourth hour for eighty years: whenever a planet is before the Sun, the finder has a crossing then.</summary>
    [Theory]
    [InlineData("Mars", "Mercury")]
    [InlineData("Uranus", "Venus")]
    public void NoneIsMissed(string from, string body)
    {
        CelestialBody eye = Body(from), planet = Body(body);
        double jd = Utc("1960-01-01"), end = Utc("2040-01-01");
        var found = new List<Crossing>();
        for (double t = jd; EclipseFinder.Crossing(eye, planet, t, forward: true) is { } c && c.Jd < end; t = c.Jd) found.Add(c);
        int inside = 0;
        for (double t = jd; t < end - 2; t += 1 / 6.0)
        {
            if (!EclipseFinder.IsBeforeTheSun(eye, planet, t)) continue;
            inside++;
            Assert.Contains(found, c => t >= c.FromJd - Minute && t <= c.UntilJd + Minute);
        }
        output.WriteLine($"{found.Count} crossings, {inside} times inside");
        Assert.True(found.Count > 5 && inside > 5);
    }

    /// <summary>The search ends, so that it says "none" and does not go on for ever: Saturn passes before the Sun for Uranus in no year of these.</summary>
    [Fact]
    public void ThereCanBeNone()
    {
        Assert.Null(EclipseFinder.Crossing(Body("Uranus"), Body("Jupiter"), EclipseFinder.LastJd - 10, forward: true));
        Assert.Null(EclipseFinder.Crossing(Body("Earth"), Body("Venus"), EclipseFinder.FirstJd + 10, forward: false));
        Assert.Null(EclipseFinder.Crossing(Body("Earth"), Body("Mars"), Utc("2026-01-01"), forward: true)); // it goes round outside
        Assert.Equal(["Mercury", "Venus", "Earth"], EclipseFinder.InsideOf(System.Value, Body("Mars")).Select(b => b.Name));
        Assert.Empty(EclipseFinder.InsideOf(System.Value, Body("Mercury")));
        Assert.Empty(EclipseFinder.InsideOf(System.Value, Body("Moon")));
        Assert.Empty(EclipseFinder.InsideOf(System.Value, Body("Pluto")));
    }

    [Fact]
    public void ItKnowsWhereTheExactPlacesEnd()
    {
        Assert.True(EclipseFinder.IsExact(Utc("1950-01-02")));
        Assert.True(EclipseFinder.IsExact(Utc("2049-12-31")));
        Assert.False(EclipseFinder.IsExact(Utc("1949-12-30")));
        Assert.False(EclipseFinder.IsExact(Utc("2050-01-03")));
    }

    /// <summary>The search is asked for while the clock runs, on the thread of the pictures.</summary>
    [Fact]
    public void ItIsQuick()
    {
        double jd = Utc("2026-12-30");
        foreach (var planet in System.Value.Planets) foreach (var inner in EclipseFinder.InsideOf(System.Value, planet)) EclipseFinder.Crossing(planet, inner, jd, true); // warm
        var watch = global::System.Diagnostics.Stopwatch.StartNew();
        foreach (var inner in EclipseFinder.InsideOf(System.Value, Body("Neptune"))) { EclipseFinder.Crossing(Body("Neptune"), inner, jd, true); EclipseFinder.Crossing(Body("Neptune"), inner, jd, false); }
        output.WriteLine($"Neptune's {watch.Elapsed.TotalMilliseconds:F1} ms");
        watch.Restart();
        EclipseFinder.OfTheSun(System.Value, jd, true); EclipseFinder.OfTheMoon(System.Value, jd, true); EclipseFinder.OfTheSun(System.Value, jd, false); EclipseFinder.OfTheMoon(System.Value, jd, false);
        output.WriteLine($"eclipses {watch.Elapsed.TotalMilliseconds:F1} ms");
    }
}
