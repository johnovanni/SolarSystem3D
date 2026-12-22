using static SolarSystem3D.Tests.SmallWorldReference;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>
/// Chang'e 6: the first samples from the far side of the Moon, May 3 to June 25, 2024. Worked out from published times, places and orbit sizes
/// (tools/missions/build_change_paths.py, change_sampler.py, change/change6.json), dashed, with the words the owner approved on 2026-12-21. What was not
/// published is Chang'e 5's, or set by us so that the published orbits come out: CHANGE6-CREDITS.md says which.
/// </summary>
public class ChangeSixTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "change6");
    private static MissionCraft Lander => M.Craft[1];
    private static MissionCraft Ascent => M.Craft[2];

    [Fact]
    public void StaysAboveTheMoon() => ApolloChecks.StaysAboveTheMoon(M, output);

    [Fact]
    public void PassesThroughEveryPlaceItIsMadeOf() => ApolloChecks.PassesThroughEveryRow(M, output, 30);

    [Fact]
    public void StartsAtTheLaunchPad() => ChangeChecks.StartsAtThePad(M, 19.6144, 110.9511, output);

    [Fact]
    public void TheLandingsViewBeginsAtTheEntry()
    {
        var view = new LandingView(M, Spacecraft.For(M.Main, Sky));
        double entry = AstroTime.ToJulianDayTT(M.Events.Single(e => e.Name == "Into the air").Utc);
        Assert.InRange((entry - view.FromJd) * 1440, 5, 15); // ten minutes before
        Assert.False(view.IsComingDown(AstroTime.ToJulianDayTT(M.Events.Single(e => e.Name == "Docking").Utc)));
    }

    [Fact]
    public void ItsOrbitsAreAsPublished() => ChangeChecks.OrbitsAreAsPublished(M, output, 6);

    [Fact]
    public void WhatWasNotFedInComesOutRight() => ChangeChecks.TheWayOutFitsWhatWasNotFedIn(M, output);

    [Fact]
    public void IsDashedAndSaysHowGoodItIs() => ChangeChecks.IsDashedAndSaysHowGoodItIs(M);

    [Fact]
    public void TheLanderLandsAtLrosPlaceOnTheFarSide()
    {
        ApolloChecks.LandsAtItsSite(M, Lander, LandingSites.ChangeSix, output);
        double jd = AstroTime.ToJulianDayTT(LandingSites.ChangeSix.TouchdownUtc);
        var fromMoon = ApolloChecks.From(Lander, "301", jd);
        var moonFromEarth = ApolloChecks.From(Lander, "399", jd) - fromMoon;
        Assert.True(Vector3d.Dot(fromMoon, moonFromEarth) > 0, "it is on the side that faces Earth");
    }

    [Fact]
    public void TheCapsuleLandsInInnerMongolia()
    {
        ChangeChecks.TheCapsuleLandsAt(M, LandingSites.ChangeSixCapsule, output);
        Assert.False(LandingSites.ChangeSixCapsule.IsPublished); // only the Banner is: Chang'e 5's place, in the same Banner, is drawn
    }

    /// <summary>
    /// The capsule is let go over the South Atlantic, as People's Daily has it: that was not fed in. The reports also have the entry over the Atlantic, which the published times do not
    /// allow (CHANGE6-CREDITS.md): it is near Oman here.
    /// </summary>
    [Theory]
    [InlineData("The capsule is let go", -45, 0, -50, 20)]
    [InlineData("Into the air", 10, 25, 50, 65)]
    public void TheCapsulesWayHomeIsOverTheRightPlaces(string name, double south, double north, double west, double east)
    {
        double jd = AstroTime.ToJulianDayTT(M.Events.Single(e => e.Name == name).Utc);
        var from = ApolloChecks.From(M.Main, "399", jd).Normalized();
        Vector3d Axis(double latitude, double longitude) => new LandingSite(GroundFacts.EarthId, latitude, longitude, M.LaunchUtc, "").FromCenterAt(jd).Normalized();
        double lat = Math.Asin(Vector3d.Dot(from, Axis(90, 0))) / Frames.Deg, lon = Math.Atan2(Vector3d.Dot(from, Axis(0, 90)), Vector3d.Dot(from, Axis(0, 0))) / Frames.Deg;
        output.WriteLine($"{name}: {lat:F1} N, {lon:F1} E");
        Assert.InRange(lat, south, north);
        Assert.InRange(lon, west, east);
    }

    /// <summary>Its end was published only as a plan, so its path ends at the docking, and the app says so.</summary>
    [Fact]
    public void TheAscentStagesPathEndsAtTheDocking()
    {
        double docking = ChangeChecks.Docks(M, Ascent, output);
        Assert.Equal(docking + 2.0 / 86_400, PathData.Default.Track(Ascent.NaifId).EndJd, 0.5 / 86_400);
        Assert.Equal(M.Events.Single(e => e.Name == "Docking").Utc.AddSeconds(1), Ascent.EndUtc);
        Assert.Contains("plan", Ascent.EndNote);
    }

    [Fact]
    public void ItsEventsAreAsPublished()
    {
        Assert.Equal(["Launch", "Into orbit", "The lander separates", "The way down", "Landing", "Lift-off", "Docking", "Toward home", "The capsule is let go", "Into the air", "Home"],
            M.Events.Select(e => e.Name));
        Assert.Equal(LandingSites.ChangeSix.TouchdownUtc, M.Events.Single(e => e.Name == "Landing").Utc);
        Assert.Equal(LandingSites.ChangeSixCapsule.TouchdownUtc, M.Events[^1].Utc);
        foreach (string text in new[] { "chang'e", "change 6", "chang'e 6", "china", "sample", "mongolia", "far side", "apollo basin" })
            Assert.Contains(M, MissionCatalog.Search(text));
    }
}
