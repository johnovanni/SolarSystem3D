using System.Text.Json;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// Apollo 8: the first people around the Moon. No tracked path was published: the path is worked out from the mission report's table of places and speeds
/// (tools/missions/build_apollo_paths.py, apollo/apollo8.json), dashed, within the limits the owner approved on 2026-12-21.
/// </summary>
public class ApolloEightTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "apollo8");
    private static Spacecraft Craft => Spacecraft.For(M.Main, Sky);
    private const double AuKm = 149_597_870.7, NmiKm = 1.852, MoonKm = 1737.4;
    private static readonly DateTime RangeZero = new(1968, 12, 21, 12, 51, 0, DateTimeKind.Utc);

    /// <summary>A time from the launch as the report prints it ("69:08:20.4"), as a TT Julian date.</summary>
    private static double Get(string get)
    {
        var parts = get.Split(':');
        double seconds = int.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture) * 3600 + int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) * 60
                         + double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);
        return AstroTime.ToJulianDayTT(RangeZero.AddSeconds(seconds));
    }

    /// <summary>Where the craft is from a body's center, km.</summary>
    private static Vector3d From(string bodyId, double jd)
    {
        var track = Craft.Track;
        return (track.RelativeAt(jd) + Sky.PositionAt(track.CenterIdAt(jd), jd) - Sky.PositionAt(bodyId, jd)) * AuKm;
    }

    /// <summary>The path goes through the place of every row of the report's table that it uses, and ends at the splashdown: within 1 km.</summary>
    [Fact]
    public void NoCraftGoesUnderTheMoon() => ApolloChecks.StaysAboveTheMoon(M, output);

    [Fact]
    public void PassesThroughEveryRowOfItsTable()
    {
        var doc = Load("apollo8");
        int count = 0;
        foreach (var r in doc.GetProperty("rows").EnumerateArray())
        {
            double jd = r.GetProperty("jdTdb").GetDouble();
            var want = new Vector3d(r.GetProperty("xKm").GetDouble(), r.GetProperty("yKm").GetDouble(), r.GetProperty("zKm").GetDouble());
            double km = (From(r.GetProperty("center").GetInt32().ToString(System.Globalization.CultureInfo.InvariantCulture), jd) - want).Length;
            output.WriteLine($"{r.GetProperty("event").GetString(),-42} {km,8:F3} km");
            Assert.True(km < 1, $"{r.GetProperty("event").GetString()}: {km:F3} km from the row's place");
            count++;
        }
        Assert.Equal(23, count);
    }

    /// <summary>
    /// Each coast between two rows is within the limits the owner approved on 2026-12-21: through both places with the speed changed by at most 30 m/s at either end, or two
    /// halves that come within 200 km of each other near the Moon and 800 km on the way.
    /// </summary>
    [Fact]
    public void EveryCoastIsWithinTheApprovedLimits()
    {
        var doc = Load("apollo8");
        foreach (var c in doc.GetProperty("coasts").EnumerateArray())
        {
            string way = c.GetProperty("way").GetString()!, name = $"{c.GetProperty("start").GetString()} -> {c.GetProperty("end").GetString()}";
            output.WriteLine($"{name}: {way}");
            if (way.EndsWith("through both places", StringComparison.Ordinal))
            {
                Assert.InRange(c.GetProperty("startMs").GetDouble(), 0, 30);
                Assert.InRange(c.GetProperty("endMs").GetDouble(), 0, 30);
            }
            else Assert.InRange(c.GetProperty("meetKm").GetDouble(), 0, c.GetProperty("nearMoon").GetBoolean() ? 200 : 800);
        }
    }

    /// <summary>NASA, Apollo by the Numbers (SP-4029): "after ten revolutions and 20 hours 10 minutes 13.0 seconds in lunar orbit".</summary>
    [Fact]
    public void GoesTenTimesRoundTheMoon()
    {
        double turns = Craft.Track.TurnsAround(Get("69:08:20.4"), Get("89:22:40.3"));
        output.WriteLine($"{turns:F2} turns");
        Assert.InRange(turns, 9.9, 10.5);
    }

    /// <summary>
    /// SP-4029: lunar orbit insertion "resulted in an orbit of 168.5 by 60.0 n mi"; circularization "resulted in an orbit of 60.7 by 59.7 n mi". The report's own rows give
    /// 159.6 by 59.9 and 63.6 by 60.7 by Kepler (scientific-inconsistencies.md, 93), and the path, which keeps each row's speed in orbit, lies between: within 3% of NASA's.
    /// </summary>
    [Theory]
    [InlineData("69:12:27.3", "73:35:07", 168.5, 60.0)]
    [InlineData("73:35:16", "75:45:16", 60.7, 59.7)]
    public void TheOrbitsAreAsPublishedWithinTheRowsDisagreement(string from, string to, double highest, double lowest)
    {
        double a = Get(from) + 60 / 86400.0, b = Get(to);
        var heights = Enumerable.Range(0, 1001).Select(k => (From("301", a + (b - a) * k / 1000).Length - MoonKm) / NmiKm).ToList();
        output.WriteLine($"{heights.Max():F1} by {heights.Min():F1} n mi");
        Assert.InRange(heights.Max() / highest, 0.97, 1.04);
        Assert.InRange(heights.Min() / lowest, 0.97, 1.03);
    }

    /// <summary>Seen from Earth, all of it; it starts at the launch pad and ends at the splashdown.</summary>
    [Fact]
    public void FromTheLaunchPadToTheSplashdown()
    {
        var track = Craft.Track;
        Assert.Equal("399", track.WholeFrameId);
        Assert.True(M.StaysNearEarth);
        Assert.InRange((track.RelativeAt(track.StartJd).Length * AuKm) - 6_373, 0, 10);   // on the ground in Florida, about 6,373 km from the center
        Assert.Equal(new DateTime(1968, 12, 27, 15, 51, 42, DateTimeKind.Utc), M.Main.Landing!.TouchdownUtc);
        Assert.All(track.Stretches, s => Assert.Equal(PathLabel.Calculated, s.Label));
    }

    /// <summary>The events, and "Earthrise" on December 24: NASA's reconstruction of that moment begins at 16:37:19 UTC (science.nasa.gov/svs/earthrise-in-4k).</summary>
    [Fact]
    public void ItsEventsAreAsTheReportGives()
    {
        Assert.Equal(["Launch", "Toward the Moon", "Into orbit", "Earthrise", "Toward home", "Into the air", "Home"], M.Events.Select(e => e.Name));
        var earthrise = M.Events.Single(e => e.Name == "Earthrise");
        Assert.Equal(new DateTime(1968, 12, 24, 16, 37, 19, DateTimeKind.Utc), earthrise.Utc);
        Assert.Contains("Earthrise", earthrise.Message);
        Assert.Equal(AstroTime.ToJulianDayTT(M.Events.Single(e => e.Name == "Into orbit").Utc), Get("69:08:20.4"), 1.0 / 86_400);   // events are to the second
        Assert.Equal(AstroTime.ToJulianDayTT(M.Events.Single(e => e.Name == "Toward home").Utc), Get("89:19:16.6"), 1.0 / 86_400);
        foreach (string text in new[] { "apollo 8", "borman", "lovell", "anders", "earthrise" })
            Assert.Contains(M, MissionCatalog.Search(text));
    }

    /// <summary>The panel says how far it may be off, in the words approved on 2026-12-21.</summary>
    [Fact]
    public void ThePanelSaysHowFarItMayBeOff()
    {
        string said = M.Main.AccuracyOf![PathLabel.Calculated];
        Assert.Contains("passes through each of them", said);
        Assert.Contains("200 km around the Moon", said);
        Assert.Contains("800 km on the way", said);
    }
}
