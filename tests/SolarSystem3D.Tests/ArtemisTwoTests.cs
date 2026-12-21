using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// Artemis II: four astronauts around the far side of the Moon and home, in April 2026. Fifteen of NASA's and JPL's navigation solutions, chained in JPL Horizons; where
/// they meet more than a km apart the hour before is dashed, and the forecast made without a burn on April 3 and 4 is dashed too.
/// </summary>
public class ArtemisTwoTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "artemis2");
    private static Spacecraft Craft => Spacecraft.For(M.Main, Sky);
    private const double AuKm = 149_597_870.7;

    [Fact]
    public void ArtemisTwoMatchesItsSource() => PathsMatch("artemis2", output);

    /// <summary>Horizons' notes: "Closest approach to Moon center (8282 km)" at 23:01 UTC on April 6.</summary>
    [Fact]
    public void GoesRoundTheFarSideAsPublished() => output.WriteLine($"{ClosestApproach(M, "Around the far side", 8_282, false):F1} km");

    /// <summary>Horizons' notes: "Maximum distance Earth center (413146.2 km)" at 23:05 UTC, four minutes after the far side.</summary>
    [Fact]
    public void FarthestFromEarthAsPublished()
    {
        var e = M.Events.Single(x => x.Name == "Around the far side");
        double jd = AstroTime.ToJulianDayTT(e.Utc), most = 0, at = 0;
        for (double d = -30; d <= 30; d += 0.25)
        {
            double km = (Craft.PositionAt(jd + d / 1440) - Sky.Body("399").PositionAt(jd + d / 1440)).Length * AuKm;
            if (km > most) (most, at) = (km, d);
        }
        output.WriteLine($"{most:N1} km, {at:F2} minutes after the far side");
        Assert.InRange(most / 413_146.2, 0.999, 1.001);
        Assert.InRange(at, 2, 6);
        Assert.Contains("413,000 km", e.Message);
    }

    /// <summary>The forecast made without a burn is dashed (Predicted), from 17:36 TDB on April 3 to 11:58 on April 4.</summary>
    [Fact]
    public void TheForecastWithoutABurnIsDashed()
    {
        Assert.Equal(PathLabel.Predicted, Craft.Track.LabelAt(Jd("2026-04-04 00:00")));
        Assert.Equal(PathLabel.Tracked, Craft.Track.LabelAt(Jd("2026-04-03 12:00")));
        Assert.Equal(PathLabel.Tracked, Craft.Track.LabelAt(Jd("2026-04-04 18:00")));
    }

    [Fact]
    public void ItIsInTheGroupTheMoonWithItsCrew()
    {
        Assert.Equal("The Moon", M.Group);
        Assert.Equal(-1024, M.NaifId);
        Assert.Equal(new DateTime(2026, 4, 1, 22, 35, 12, DateTimeKind.Utc), M.LaunchUtc);
        Assert.Equal(["Launch", "Toward the Moon", "Around the far side", "Home"], M.Events.Select(e => e.Name));
        foreach (string name in new[] { "Reid Wiseman", "Victor Glover", "Christina Koch", "Jeremy Hansen" }) Assert.Contains(name, M.Events[0].Message);
        Assert.Equal("399", Craft.Track.WholeFrameId);
        // In the catalog's order of launch: Artemis I, Chandrayaan-3, Artemis II.
        var moon = MissionCatalog.All.Where(m => m.Group == "The Moon").ToList();
        Assert.Equal(moon.OrderBy(m => m.LaunchUtc), moon);
    }

    [Theory]
    [InlineData("artemis")]
    [InlineData("integrity")]
    [InlineData("crew")]
    [InlineData("hansen")]
    public void SearchFindsIt(string text) => Assert.Contains(MissionCatalog.Search(text), m => m.Id == "artemis2");
}
