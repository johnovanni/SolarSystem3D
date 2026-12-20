using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>Mariner 2, the first craft to reach another planet: past Venus in December 1962.</summary>
public class MarinerTwoTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "mariner-2");
    private static Spacecraft Craft => Spacecraft.For(M.Main, Sky);

    [Fact]
    public void MarinerTwoMatchesItsSource() => PathsMatch("mariner2", output);

    /// <summary>NASA's catalog has 34,773 km, its mission page 34,854; JPL's fit, 34,897.</summary>
    [Fact]
    public void VenusIsPassedAsPublished() => output.WriteLine($"{ClosestApproach(M, "Venus", 34_773, true, 6_051.8):F1} km");

    /// <summary>Only the eight days of the flyby are fitted to tracking: the tracking before the course correction is lost, and the rest is worked out from the fit.</summary>
    [Fact]
    public void SolidOnlyAtVenus()
    {
        PathLabel At(string utc) => Craft.Track.LabelAt(Jd(utc));
        Assert.Equal(PathLabel.Calculated, At("1962-08-28"));
        Assert.Equal(PathLabel.Calculated, At("1962-10-15"));
        Assert.Equal(PathLabel.Tracked, At("1962-12-14 19:55"));
        Assert.Equal(PathLabel.Calculated, At("1962-12-25"));
        Assert.Equal("299", Craft.Track.CenterIdAt(Jd("1962-12-14 19:55")));
    }

    [Fact]
    public void ItIsInTheGroupMercuryAndVenus()
    {
        Assert.Equal("Mercury and Venus", M.Group);
        Assert.Equal(-2, M.NaifId);
        Assert.Equal(new DateTime(1962, 8, 27, 6, 53, 14, DateTimeKind.Utc), M.LaunchUtc);
    }
}
