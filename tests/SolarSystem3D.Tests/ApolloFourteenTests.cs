using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.ApolloChecks;

namespace SolarSystem3D.Tests;

/// <summary>
/// Apollo 14: Kitty Hawk, and Antares down to Fra Mauro; its ascent stage back to Kitty Hawk, and later sent into the Moon. Worked out from the mission report's table in the
/// Apollo Lunar Surface Journal's web edition (tools/missions/build_apollo_paths.py, apollo/apollo14.json), dashed, within the limits the owner approved on 2026-12-21. Four of
/// its rows are not used (APOLLO14-CREDITS.md); the heights at the Moon count from 1,736.3 km, where the report's own coasts in orbit agree.
/// </summary>
public class ApolloFourteenTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "apollo14");
    private static readonly DateTime RangeZero = new(1971, 1, 31, 21, 3, 2, DateTimeKind.Utc);

    [Fact]
    public void NoCraftGoesUnderTheMoon() => ApolloChecks.StaysAboveTheMoon(M, output);

    [Fact]
    public void PassesThroughEveryRowOfItsTable() => PassesThroughEveryRow(M, output, 30);

    [Fact]
    public void EveryCoastIsWithinTheApprovedLimits() => CoastsAreWithinTheApprovedLimits(M, output);

    [Fact]
    public void AntaresLandsAndLiftsOffAtLrosPlace()
    {
        LandsAtItsSite(M, M.CraftFor("lm"), LandingSites.Antares, output);
        LiftsOffFromTheSite(M.CraftFor("ascent"), LandingSites.Antares, Get(RangeZero, "141:45:40.0"), output);
    }

    /// <summary>SP-4029: "34 lunar orbits lasting 66 hours 35 minutes 39.99 seconds", from lunar orbit insertion to transearth injection.</summary>
    [Fact]
    public void KittyHawkGoes34TimesRoundTheMoon()
    {
        double turns = Turns(M.CraftFor("csm"), Get(RangeZero, "81:56:40.7"), Get(RangeZero, "148:38:31.5"));
        output.WriteLine($"{turns:F2} turns");
        Assert.InRange(turns, 33.5, 34.6);
    }

    [Fact]
    public void ItsEventsAreAsTheReportGives()
    {
        Assert.Equal(["Launch", "Toward the Moon", "Into orbit", "A lower orbit", "Antares separates", "The way down", "Landing", "Lift-off", "Docking", "Impact on the Moon", "Toward home", "Into the air", "Home"],
            M.Events.Select(e => e.Name));
        Assert.Equal(LandingSites.Antares.TouchdownUtc, M.Events.Single(e => e.Name == "Landing").Utc);
        foreach (string text in new[] { "apollo 14", "shepard", "roosa", "mitchell", "fra mauro", "antares", "kitty hawk" })
            Assert.Contains(M, MissionCatalog.Search(text));
    }
}
