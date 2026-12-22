using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>What the panel says of the Chang'e missions: when it counts a craft as coming down, and what of it was published.</summary>
public class ChangePanelTests(ITestOutputHelper output)
{
    private static Mission M(string id) => MissionCatalog.All.Single(m => m.Id == id);

    /// <summary>Chang'e 5 and 6 lift off from Earth and land on it. Going up they are not coming down, however low.</summary>
    [Theory]
    [InlineData("change5")]
    [InlineData("change6")]
    public void ClimbingFromThePadIsNotComingDown(string id)
    {
        var craft = Spacecraft.For(M(id).Main, Sky);
        foreach (int minutes in (int[])[1, 5, 20, 35])
            Assert.Equal(MissionFactsKind.Flying, MissionFacts.At(craft, Sky, M(id).LaunchUtc.AddMinutes(minutes))!.Kind);
        Assert.Equal(MissionFactsKind.Descending, MissionFacts.At(craft, Sky, M(id).Events.Single(e => e.Name == "Into the air").Utc)!.Kind);
    }

    /// <summary>For days their orbits dip to 15 km above the Moon. The panel goes over to the landing once, on the last turn, and not at every low point before.</summary>
    [Theory]
    [InlineData("change3", 0)]
    [InlineData("change4", 0)]
    [InlineData("change5", 1)]
    [InlineData("change6", 1)]
    public void ThePanelGoesOverToTheLandingOnce(string id, int which)
    {
        var landing = M(id).Craft[which];
        var craft = Spacecraft.For(landing, Sky);
        var down = landing.Landing!.TouchdownUtc;
        int times = 0;
        bool before = false;
        for (var utc = down.AddDays(-5); utc < down; utc = utc.AddMinutes(2))
        {
            bool now = MissionFacts.At(craft, Sky, utc)?.Kind == MissionFactsKind.Descending;
            if (now && !before) output.WriteLine($"{id}: from {utc:u}, {(down - utc).TotalMinutes:F0} minutes before the landing (time {++times})");
            before = now;
        }
        Assert.Equal(1, times);
        Assert.True(before);
        Assert.Equal(MissionFactsKind.Descending, MissionFacts.At(craft, Sky, M(id).Events.Single(e => e.Name == "The way down").Utc)!.Kind);
    }

    /// <summary>Where Chang'e 6's capsule came down was published only as the Banner. The place shown is Chang'e 5's, so its numbers are not given as Chang'e 6's.</summary>
    [Fact]
    public void ChangeSixsLandingPlaceIsNotGivenInNumbers()
    {
        string Place(string id) => MissionFacts.At(Spacecraft.For(M(id).Main, Sky), Sky, M(id).Main.Landing!.TouchdownUtc.AddHours(1))!.Rows.Single(r => r.Label == "Landing place").Value;
        Assert.Equal("Siziwang Banner, Inner Mongolia (the exact place was not published)", Place("change6"));
        Assert.Contains("111.44", Place("change5"));
    }

    [Fact]
    public void ChangeSixSaysHowMuchWasNotPublished() => Assert.All(M("change6").Craft, c =>
        Assert.EndsWith("Much of what Chang'e 6 did was not published, and is drawn as Chang'e 5 did it, or as fits what was.", c.AccuracyOf![PathLabel.Calculated]));

    /// <summary>A plan in the press had it wait about 20 days in the round orbit, 200 km up, before the lander parted from it on May 30.</summary>
    [Fact]
    public void ChangeSixWaitsInTheRoundOrbitForTwentyDays()
    {
        var parting = M("change6").Events.Single(e => e.Name == "The lander separates").Utc;
        foreach (double days in (double[])[19.5, 15, 10, 5, 1])
        {
            double jd = AstroTime.ToJulianDayTT(parting.AddDays(-days));
            var heights = Enumerable.Range(0, 128).Select(k => ApolloChecks.From(M("change6").Main, "301", jd + k / 1440.0).Length - 1737.4).ToList();
            output.WriteLine($"{days} days before: {heights.Min():F0} x {heights.Max():F0} km");
            Assert.InRange((heights.Min() + heights.Max()) / 2, 180, 220);
        }
    }

    /// <summary>The clock stops a day after the landing, to the second. Chang'e 3's end was once 17 seconds too early, and the clock ran past it.</summary>
    [Theory]
    [InlineData("change3")]
    [InlineData("change4")]
    [InlineData("change5")]
    [InlineData("change6")]
    public void TheMissionEndsADayAfterTheLanding(string id) => Assert.Equal(M(id).Main.Landing!.TouchdownUtc.AddDays(1), M(id).EndUtc);
}
