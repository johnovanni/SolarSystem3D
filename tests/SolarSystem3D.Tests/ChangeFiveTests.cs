using static SolarSystem3D.Tests.SmallWorldReference;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>
/// Chang'e 5: the first samples from the Moon since 1976, November 23 to December 16, 2020. Worked out from published times, places and orbit sizes
/// (tools/missions/build_change_paths.py, change_sampler.py, change/change5.json), dashed, with the words the owner approved on 2026-12-21.
/// </summary>
public class ChangeFiveTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "change5");
    private static MissionCraft Lander => M.Craft[1];
    private static MissionCraft Ascent => M.Craft[2];

    [Fact]
    public void TheAscentStagesNoteNamesTheLanderAsInASentence()
    {
        Assert.Equal("Chang'e 5's ascent stage rides on Chang'e 5's lander until December 3, 2020.",
            MissionMessages.Hidden(M, Ascent, MissionState.Carried, new DateTime(2020, 12, 2, 0, 0, 0, DateTimeKind.Utc)).Text);
    }

    [Fact]
    public void StaysAboveTheMoon() => ApolloChecks.StaysAboveTheMoon(M, output);

    [Fact]
    public void PassesThroughEveryPlaceItIsMadeOf() => ApolloChecks.PassesThroughEveryRow(M, output, 30);

    [Fact]
    public void StartsAtTheLaunchPad() => ChangeChecks.StartsAtThePad(M, 19.6144, 110.9511, output);

    /// <summary>It lifts off from Earth and lands on Earth: the landing begins at the entry, not at the launch, which is under the top of the air too.</summary>
    [Fact]
    public void TheLandingsViewBeginsAtTheEntry()
    {
        var view = new LandingView(M, Spacecraft.For(M.Main, Sky));
        double entry = AstroTime.ToJulianDayTT(M.Events.Single(e => e.Name == "Into the air").Utc);
        Assert.InRange((entry - view.FromJd) * 1440, 5, 15); // ten minutes before
        Assert.False(view.IsComingDown(AstroTime.ToJulianDayTT(M.Events.Single(e => e.Name == "Docking").Utc)));
    }

    [Fact]
    public void ItsOrbitsAreAsPublished() => ChangeChecks.OrbitsAreAsPublished(M, output, 7);

    [Fact]
    public void WhatWasNotFedInComesOutRight() => ChangeChecks.TheWayOutFitsWhatWasNotFedIn(M, output);

    [Fact]
    public void IsDashedAndSaysHowGoodItIs() => ChangeChecks.IsDashedAndSaysHowGoodItIs(M);

    [Fact]
    public void TheLanderLandsAtLrosPlace() => ApolloChecks.LandsAtItsSite(M, Lander, LandingSites.ChangeFive, output);

    [Fact]
    public void TheCapsuleLandsInInnerMongolia() => ChangeChecks.TheCapsuleLandsAt(M, LandingSites.ChangeFiveCapsule, output);

    [Fact]
    public void TheAscentStageDocksAndLeaves() => ChangeChecks.DocksAndLeaves(M, Ascent, output);

    [Fact]
    public void ItsEventsAreAsPublished()
    {
        Assert.Equal(["Launch", "Into orbit", "A lower orbit", "The lander separates", "The way down", "Landing", "Lift-off", "Docking", "Impact on the Moon", "Toward home",
                      "The capsule is let go", "Into the air", "Home"], M.Events.Select(e => e.Name));
        Assert.Equal(LandingSites.ChangeFive.TouchdownUtc, M.Events.Single(e => e.Name == "Landing").Utc);
        Assert.Equal(LandingSites.ChangeFiveCapsule.TouchdownUtc, M.Events[^1].Utc);
        foreach (string text in new[] { "chang'e", "change 5", "chang'e 5", "china", "sample", "mongolia", "ocean of storms", "rumker" })
            Assert.Contains(M, MissionCatalog.Search(text));
    }
}
