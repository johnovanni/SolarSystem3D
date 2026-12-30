using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.ApolloChecks;

namespace SolarSystem3D.Tests;

/// <summary>
/// Apollo 12: Yankee Clipper, and Intrepid down to the Ocean of Storms beside Surveyor 3; its ascent stage back to Yankee Clipper, and later sent into the Moon. Worked out from the
/// mission report's table (tools/missions/build_apollo_paths.py, apollo/apollo12.json), dashed, within the limits the owner approved on 2026-12-21. The launch and the
/// orbits of Earth, which the table does not have, are from the flight evaluation report of its Saturn V, AS-507.
/// </summary>
public class ApolloTwelveTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "apollo12");
    private static readonly DateTime RangeZero = new(1969, 11, 14, 16, 22, 0, DateTimeKind.Utc);

    [Fact]
    public void NoCraftGoesUnderTheMoon() => ApolloChecks.StaysAboveTheMoon(M, output);

    [Fact]
    public void PassesThroughEveryRowOfItsTable() => PassesThroughEveryRow(M, output, 40);

    [Fact]
    public void EveryCoastIsWithinTheApprovedLimits() => CoastsAreWithinTheApprovedLimits(M, output);

    /// <summary>LRO's place of Intrepid's descent stage, and the ascent stage's lift-off from it at 142:03:47.8.</summary>
    [Fact]
    public void IntrepidLandsAndLiftsOffAtLrosPlace()
    {
        LandsAtItsSite(M, M.CraftFor("lm"), LandingSites.Intrepid, output);
        LiftsOffFromTheSite(M.CraftFor("ascent"), LandingSites.Intrepid, Get(RangeZero, "142:03:47.8"), output);
    }

    /// <summary>The ascent stage ends where the report's table puts its impact, 3.94 S, 21.20 W, at 149:55:16.4.</summary>
    [Fact]
    public void TheAscentStageStrikesTheMoonWhereTheTableSays()
    {
        var ascent = M.CraftFor("ascent");
        var site = new LandingSite("301", -3.94, -21.20, Get(RangeZero, "149:55:16.4"), "impact");
        var track = PathData.Default.Track(ascent.NaifId);
        double km = (From(ascent, "301", track.EndJd) - site.FromCenterAt(track.EndJd) * 149_597_870.7).Length;
        output.WriteLine($"impact {km * 1000:F0} m from the table's place");
        Assert.InRange(km, 0, 1);
    }

    /// <summary>SP-4029: "45 lunar orbits lasting 88 hours 58 minutes 11.52 seconds", from lunar orbit insertion to transearth injection.</summary>
    [Fact]
    public void YankeeClipperGoes45TimesRoundTheMoon()
    {
        double turns = Turns(M.CraftFor("csm"), Get(RangeZero, "83:25:23.4"), Get(RangeZero, "172:29:27.1"));
        output.WriteLine($"{turns:F2} turns");
        Assert.InRange(turns, 44.5, 45.6); // counted from the insertion's ignition: half an orbit either way is how the count is taken
    }

    [Fact]
    public void ItsEventsAreAsTheReportGives()
    {
        Assert.Equal(["Launch", "Toward the Moon", "Into orbit", "Intrepid undocks", "The way down", "Landing", "First step", "Lift-off", "Docking", "Impact on the Moon", "Toward home", "Into the air", "Home"],
            M.Events.Select(e => e.Name));
        Assert.Equal(LandingSites.Intrepid.TouchdownUtc, M.Events.Single(e => e.Name == "Landing").Utc);
        Assert.Contains("lightning", M.Events[0].Message);
        Assert.Contains("Surveyor 3", M.Events.Single(e => e.Name == "Landing").Message);
        foreach (string text in new[] { "apollo 12", "conrad", "gordon", "bean", "surveyor", "intrepid", "yankee clipper" })
            Assert.Contains(M, MissionCatalog.Search(text));
    }
}
