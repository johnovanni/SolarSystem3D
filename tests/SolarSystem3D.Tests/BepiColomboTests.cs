using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// BepiColombo: ESA's MPO carried Japan's Mio past Earth, Venus twice and Mercury six times, into orbit around Mercury in November 2026, where Mio separated on
/// December 9, 2026. MPO's path is ESA's, tracked to December 14, 2026 and then forecast; Mio's is ESA's forecast of May 2026. Both are dashed now.
/// </summary>
public class BepiColomboTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "bepicolombo");
    private static MissionCraft Mpo => M.Craft.Single(c => c.Id == "mpo");
    private static MissionCraft Mio => M.Craft.Single(c => c.Id == "mio");

    [Fact]
    public void BepiColomboMatchesItsSource() => PathsMatch("bepicolombo", output);

    /// <summary>Wikipedia's table of the mission, quoting ESA: the heights of the nine flybys above the surface.</summary>
    [Theory]
    [InlineData("Earth", 12_700, 6_378.1)]
    [InlineData("Venus", 10_720, 6_051.8)]
    [InlineData("Venus again", 552, 6_051.8)]
    [InlineData("Mercury", 199, 2_439.7)]
    [InlineData("Mercury again", 200, 2_439.7)]
    [InlineData("Mercury, the third time", 236, 2_439.7)]
    [InlineData("Mercury, the fourth time", 165, 2_439.7)]
    [InlineData("Mercury, the fifth time", 37_626, 2_439.7)]
    [InlineData("Mercury, the sixth time", 295, 2_439.7)]
    public void FlybysAreAsPublished(string name, double km, double radius) =>
        output.WriteLine($"{name}: {ClosestApproach(M, name, km, true, radius):F1} km");

    /// <summary>Mio rides on MPO until 22:48:51 UTC, where ESA's forecast of it begins, and its path starts at MPO's place.</summary>
    [Fact]
    public void MioStartsAtMpo()
    {
        var mio = PathData.Default.Track(Mio.NaifId);
        var mpo = PathData.Default.Track(Mpo.NaifId);
        double start = mio.StartJd;
        double apart = (mio.RelativeAt(start) - mpo.RelativeAt(start)).Length * AuKm;
        output.WriteLine($"Mio starts {apart * 1000:F0} m from MPO, at {start:F5}");
        Assert.Equal("199", mio.CenterIdAt(start));
        Assert.Equal("199", mpo.CenterIdAt(start));
        Assert.True(apart < 1, $"{apart:F3} km");
        var separation = M.Events.Single(e => e.Name == "Mio separates");
        Assert.Equal(new DateTime(2026, 12, 9, 22, 47, 0, DateTimeKind.Utc), separation.Utc);
        Assert.Equal(MissionState.Carried, StateOf(Mio, separation.Utc.AddMinutes(-1)));
        Assert.Equal(MissionState.Flying, StateOf(Mio, separation.Utc.AddMinutes(3)));
    }

    /// <summary>Today, in December 2026, MPO is past its last tracking (December 14) and Mio has only ESA's forecast: both are dashed.</summary>
    [Fact]
    public void NowBothAreDashed()
    {
        double now = Jd("2026-12-21");
        Assert.Equal(PathLabel.Tracked, PathData.Default.Track(Mpo.NaifId).LabelAt(Jd("2026-12-01")));
        Assert.Equal(PathLabel.Predicted, PathData.Default.Track(Mpo.NaifId).LabelAt(now));
        Assert.Equal(PathLabel.Predicted, PathData.Default.Track(Mio.NaifId).LabelAt(now));
    }

    /// <summary>After each forecast ends the panel says why the craft is not shown.</summary>
    [Fact]
    public void AfterEachForecastsEndThePanelSaysWhy()
    {
        Assert.Equal(MissionState.AfterEnd, StateOf(Mpo, new DateTime(2027, 5, 1, 0, 0, 0, DateTimeKind.Utc)));
        Assert.Equal(MissionState.AfterEnd, StateOf(Mio, new DateTime(2028, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        Assert.Contains("forecast", MissionMessages.Hidden(M, Mpo, MissionState.AfterEnd).Text);
        Assert.Contains("forecast", MissionMessages.Hidden(M, Mio, MissionState.AfterEnd).Text);
    }

    [Fact]
    public void ItIsInTheGroupMercuryAndVenus()
    {
        Assert.Equal("Mercury and Venus", M.Group);
        Assert.Equal(-121, M.NaifId);
        Assert.Equal(new DateTime(2018, 10, 20, 1, 45, 0, DateTimeKind.Utc), M.LaunchUtc);
        Assert.Equal([-121, -68], M.Craft.Select(c => c.NaifId));
        Assert.Equal("mpo", Mio.CarriedById);
    }

    [Theory]
    [InlineData("bepicolombo")]
    [InlineData("mio")]
    [InlineData("mpo")]
    [InlineData("esa")]
    [InlineData("japan")]
    public void SearchFindsIt(string text) => Assert.Contains(MissionCatalog.Search(text), m => m.Id == "bepicolombo");

    private static MissionState StateOf(MissionCraft craft, DateTime utc)
    {
        var session = new MissionSession();
        session.Start(M, () => new BeforeMission(utc, false, false, "", null, null));
        return session.StateAt(craft, utc);
    }
}
