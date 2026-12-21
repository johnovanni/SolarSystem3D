using AstroCore.Bodies;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>MESSENGER: past Earth, Venus twice and Mercury three times, four years around Mercury, and into it on April 30, 2015.</summary>
public class MessengerTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "messenger");
    private static Spacecraft Craft => Spacecraft.For(M.Main, Sky);

    [Fact]
    public void MessengerMatchesItsSource() => PathsMatch("messenger", output);

    /// <summary>NASA's catalog of spacecraft (NSSDC, 2004-030A): 2,347 km at Earth, 2,990 and about 337 km at Venus, about 200 and 228 km at Mercury; Horizons' notes, 200.6 km at the first.</summary>
    [Theory]
    [InlineData("Earth", 2_347, 6_378.1)]
    [InlineData("Venus", 2_990, 6_051.8)]
    [InlineData("Venus again", 337, 6_051.8)]
    [InlineData("Mercury", 200.6, 2_439.7)]
    [InlineData("Mercury again", 200, 2_439.7)]
    [InlineData("Mercury, the third time", 228, 2_439.7)]
    public void FlybysAreAsPublished(string name, double km, double radius) =>
        output.WriteLine($"{name}: {ClosestApproach(M, name, km, true, radius):F1} km");

    /// <summary>NASA: the impact at 54.4° N, 210.1° E (149.9° W), at 19:26 UTC. The path ends there, under a ball of Mercury's mean radius by about a kilometer.</summary>
    [Fact]
    public void ItEndsInMercuryWhereNasaSaid()
    {
        var end = M.Main.EndUtc;
        Assert.Equal(new DateTime(2015, 4, 30, 19, 26, 1, DateTimeKind.Utc), end.AddMilliseconds(-end.Millisecond));
        var track = Craft.Track;
        double jd = AstroCore.Astronomy.AstroTime.ToJulianDayTT(end);
        var at = BodyRotations.Mercury.ToBodyFixed(track.RelativeAt(Math.Min(jd, track.EndJd)), end);
        output.WriteLine($"{at.LatitudeDeg:F2} N, {at.LongitudeDeg:F2} E, {track.RelativeAt(track.EndJd).Length * AuKm - 2_439.7:F2} km from the ball");
        Assert.Equal("199", track.CenterIdAt(track.EndJd));
        Assert.InRange(at.LatitudeDeg, 54.2, 54.6);
        Assert.InRange((at.LongitudeDeg + 360) % 360, 209.8, 210.4);
        Assert.InRange(track.RelativeAt(track.EndJd).Length * AuKm - 2_439.7, -3, 1);
    }

    /// <summary>Solid to the last tracking, 19:24 UTC; dashed for the two minutes after it, to the impact the team worked out.</summary>
    [Fact]
    public void OnlyTheLastTwoMinutesAreDashed()
    {
        PathLabel At(string utc) => Craft.Track.LabelAt(Jd(utc));
        Assert.Equal(PathLabel.Tracked, At("2004-08-04"));
        Assert.Equal(PathLabel.Tracked, At("2013-01-01"));
        Assert.Equal(PathLabel.Tracked, At("2015-04-30 19:23"));
        Assert.Equal(PathLabel.Predicted, At("2015-04-30 19:25:30"));
    }

    /// <summary>Four years of orbits of 12 hours, then 8: too many to draw at once, so the note says which are drawn.</summary>
    [Fact]
    public void ThousandsOfOrbitsAreThinned()
    {
        var frame = new PathExtent(Craft.Track, (id, jd) => Sky.Body(id).PositionAt(jd)).OrbitsAt(Jd("2013-01-01"))!;
        output.WriteLine($"{frame.OrbitCount} orbits; {frame.Note}");
        Assert.InRange(frame.OrbitCount, 3_000, 4_500);
        Assert.Matches(@"^Every \d+(st|nd|rd|th) of [\d,]+ orbits is drawn$", frame.Note);
    }

    [Fact]
    public void ItIsInTheGroupMercuryAndVenus()
    {
        Assert.Equal("Mercury and Venus", M.Group);
        Assert.Equal(-236, M.NaifId);
        Assert.Equal(new DateTime(2004, 8, 3, 6, 15, 56, DateTimeKind.Utc), M.LaunchUtc);
        Assert.Contains(M.Events, e => e.Name == "Into orbit" && e.Utc == new DateTime(2011, 3, 18, 0, 45, 0, DateTimeKind.Utc));
    }
}
