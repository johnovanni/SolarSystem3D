using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.ApolloChecks;

namespace SolarSystem3D.Tests;

/// <summary>
/// Apollo 13: Odyssey, round the far side of the Moon and home after an oxygen tank burst, with Aquarius as the lifeboat, let go an hour before the entry. Worked out from the
/// mission report's table (tools/missions/build_apollo_paths.py, apollo/apollo13.json), dashed, within the limits the owner approved on 2026-12-21.
/// </summary>
public class ApolloThirteenTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "apollo13");
    private static readonly DateTime RangeZero = new(1970, 4, 11, 19, 13, 0, DateTimeKind.Utc);

    [Fact]
    public void NoCraftGoesUnderTheMoon() => ApolloChecks.StaysAboveTheMoon(M, output);

    [Fact]
    public void PassesThroughEveryRowOfItsTable() => PassesThroughEveryRow(M, output, 20);

    [Fact]
    public void EveryCoastIsWithinTheApprovedLimits() => CoastsAreWithinTheApprovedLimits(M, output);

    /// <summary>
    /// The report's maneuver summary (Table 4-III): after the second midcourse correction, the pericynthion at 77:20:57, "136.?" miles above the landing site (about 252 km). The path,
    /// through both rows round the pass, comes nearest at 77:20:50, about 270 km above the Moon (scientific-inconsistencies.md, 102): within the approved 200 km.
    /// </summary>
    [Fact]
    public void SwingsRoundTheFarSide()
    {
        var odyssey = M.CraftFor("csm");
        var e = M.Events.Single(x => x.Name == "Around the Moon");
        double jd = AstroTime.ToJulianDayTT(e.Utc);
        double km(double minutes) => From(odyssey, "301", jd + minutes / 1440).Length - 1737.4;
        output.WriteLine($"{km(0):F1} km above the Moon at {e.Utc:HH:mm:ss}; a minute either side {km(-1):F1} and {km(1):F1}");
        Assert.True(km(0) <= km(-1) && km(0) <= km(1), "not the nearest");
        Assert.InRange(e.Utc - Get(RangeZero, "77:20:57"), TimeSpan.FromMinutes(-1), TimeSpan.FromMinutes(1));
        Assert.InRange(km(0), 252 - 30, 252 + 30);
        Assert.Contains("about 270 km", e.Message);
    }

    /// <summary>Aquarius, let go at 141:30:00.2, is followed under gravity until it meets Earth's air, 400,000 feet up, a few seconds before Odyssey.</summary>
    [Fact]
    public void AquariusIsFollowedToEarthsAir()
    {
        var aquarius = M.CraftFor("lm");
        var track = PathData.Default.Track(aquarius.NaifId);
        Assert.Equal(AstroTime.ToJulianDayTT(Get(RangeZero, "141:30:00.2")), track.StartJd, 1.0 / 86_400);
        double height = From(aquarius, "399", track.EndJd).Length - 6_371;
        output.WriteLine($"Aquarius ends {height:F1} km above Earth's mean radius, at {AstroTime.FromJulianDayUtc(track.EndJd):HH:mm:ss} TT");
        Assert.InRange(height, 100, 145);
        Assert.InRange((aquarius.EndUtc - AstroTime.FromJulianDayUtc(track.EndJd).AddSeconds(-AstroTime.TtMinusUtcSeconds(aquarius.EndUtc))).TotalSeconds, -1, 1);
    }

    [Fact]
    public void ItsEventsAreAsTheReportGives()
    {
        Assert.Equal(["Launch", "Toward the Moon", "An oxygen tank fails", "Back on course", "Around the Moon", "Toward home", "Service module cast off", "Aquarius cast off", "Into the air", "Home"],
            M.Events.Select(e => e.Name));
        Assert.Equal(Get(RangeZero, "55:54:53.555"), M.Events.Single(e => e.Name == "An oxygen tank fails").Utc, TimeSpan.FromSeconds(1));
        Assert.Equal(Get(RangeZero, "79:27:39.0"), M.Events.Single(e => e.Name == "Toward home").Utc, TimeSpan.FromSeconds(1));
        foreach (string text in new[] { "apollo 13", "lovell", "swigert", "haise", "aquarius", "odyssey", "oxygen" })
            Assert.Contains(M, MissionCatalog.Search(text));
    }
}
