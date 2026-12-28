using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.ApolloChecks;

namespace SolarSystem3D.Tests;

/// <summary>
/// Apollo 16: Casper, Orion down to the Descartes highlands, and Orion's ascent stage back to Casper (cast off later, and not followed further by the report). Worked out from the
/// mission report's table (MSC-07230; tools/missions/build_apollo_paths.py, apollo/apollo16.json), dashed, within the limits the owner approved on 2026-12-21. Its headings at the
/// Moon count from the Moon's own north.
/// </summary>
public class ApolloSixteenTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "apollo16");
    private static readonly DateTime RangeZero = new(1972, 4, 16, 17, 54, 0, DateTimeKind.Utc);

    [Fact]
    public void NoCraftGoesUnderTheMoon() => ApolloChecks.StaysAboveTheMoon(M, output);

    [Fact]
    public void PassesThroughEveryRowOfItsTable() => PassesThroughEveryRow(M, output, 25);

    [Fact]
    public void EveryCoastIsWithinTheApprovedLimits() => CoastsAreWithinTheApprovedLimits(M, output);

    [Fact]
    public void OrionLandsAndLiftsOffAtLrosPlace()
    {
        LandsAtItsSite(M, M.CraftFor("lm"), LandingSites.Orion, output);
        LiftsOffFromTheSite(M.CraftFor("ascent"), LandingSites.Orion, Get(RangeZero, "175:31:48"), output);
    }

    /// <summary>SP-4029: "64 lunar orbits lasting 125 hours 49 minutes 32.59 seconds", from lunar orbit insertion to transearth injection.</summary>
    [Fact]
    public void CasperGoes64TimesRoundTheMoon()
    {
        double turns = Turns(M.CraftFor("csm"), Get(RangeZero, "74:28:28"), Get(RangeZero, "200:24:15"));
        output.WriteLine($"{turns:F2} turns");
        Assert.InRange(turns, 63.5, 64.6);
    }

    [Fact]
    public void ItsEventsAreAsTheReportGives()
    {
        Assert.Equal(["Launch", "Toward the Moon", "Into orbit", "A lower orbit", "Orion separates", "A late burn", "The way down", "Landing", "Lift-off", "Docking", "A small satellite", "Toward home", "Into the air", "Home"],
            M.Events.Select(e => e.Name));
        Assert.Equal(LandingSites.Orion.TouchdownUtc, M.Events.Single(e => e.Name == "Landing").Utc);
        foreach (string text in new[] { "apollo 16", "young", "mattingly", "duke", "descartes", "orion", "casper" })
            Assert.Contains(M, MissionCatalog.Search(text));
    }
}
