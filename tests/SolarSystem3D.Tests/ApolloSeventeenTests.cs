using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.ApolloChecks;

namespace SolarSystem3D.Tests;

/// <summary>
/// Apollo 17: America, Challenger down to the valley of Taurus-Littrow, and Challenger's ascent stage back to America and later into the Moon, where the report says it struck.
/// Worked out from the mission report's table (JSC-07904; tools/missions/build_apollo_paths.py, apollo/apollo17.json), dashed, within the limits the owner approved on 2026-12-21.
/// Its headings at the Moon count from the Moon's own north.
/// </summary>
public class ApolloSeventeenTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "apollo17");
    private static readonly DateTime RangeZero = new(1972, 12, 7, 5, 33, 0, DateTimeKind.Utc);

    [Fact]
    public void NoCraftGoesUnderTheMoon() => ApolloChecks.StaysAboveTheMoon(M, output);

    [Fact]
    public void PassesThroughEveryRowOfItsTable() => PassesThroughEveryRow(M, output, 25);

    [Fact]
    public void EveryCoastIsWithinTheApprovedLimits() => CoastsAreWithinTheApprovedLimits(M, output);

    [Fact]
    public void ChallengerLandsAndLiftsOffAtLrosPlace()
    {
        LandsAtItsSite(M, M.CraftFor("lm"), LandingSites.Challenger, output);
        LiftsOffFromTheSite(M.CraftFor("ascent"), LandingSites.Challenger, Get(RangeZero, "185:21:37"), output);
    }

    /// <summary>SP-4029: "75 lunar orbits lasting 147 hours 43 minutes 37.11 seconds", from lunar orbit insertion to transearth injection.</summary>
    [Fact]
    public void AmericaGoes75TimesRoundTheMoon()
    {
        double turns = Turns(M.CraftFor("csm"), Get(RangeZero, "86:14:23"), Get(RangeZero, "234:04:33"));
        output.WriteLine($"{turns:F2} turns");
        Assert.InRange(turns, 74.5, 75.6);
    }

    [Fact]
    public void ItsEventsAreAsTheReportGives()
    {
        Assert.Equal(["Launch", "Toward the Moon", "Into orbit", "A lower orbit", "Challenger separates", "The way down", "Landing", "Lift-off", "Docking", "Impact on the Moon",
                      "Toward home", "Into the air", "Home"], M.Events.Select(e => e.Name));
        Assert.Equal(LandingSites.Challenger.TouchdownUtc, M.Events.Single(e => e.Name == "Landing").Utc);
        foreach (string text in new[] { "apollo 17", "cernan", "evans", "schmitt", "taurus", "challenger", "america" })
            Assert.Contains(M, MissionCatalog.Search(text));
    }
}
