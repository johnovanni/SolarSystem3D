using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>
/// Chang'e 4: the first landing on the Moon's far side, January 3, 2019. Worked out from published times, places and orbit sizes (tools/missions/build_change_paths.py,
/// change/change4.json), dashed, with the words the owner approved on 2026-12-21.
/// </summary>
public class ChangeFourTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "change4");

    [Fact]
    public void StaysAboveTheMoon() => ApolloChecks.StaysAboveTheMoon(M, output);

    [Fact]
    public void PassesThroughEveryPlaceItIsMadeOf() => ApolloChecks.PassesThroughEveryRow(M, output, 9);

    [Fact]
    public void StartsAtTheLaunchPad() => ChangeChecks.StartsAtThePad(M, 28.2455, 102.0267, output);

    [Fact]
    public void ItsOrbitsAreAsPublished() => ChangeChecks.OrbitsAreAsPublished(M, output, 3);

    [Fact]
    public void TheWayOutFitsWhatWasNotFedIn() => ChangeChecks.TheWayOutFitsWhatWasNotFedIn(M, output);

    [Fact]
    public void IsDashedAndSaysHowGoodItIs() => ChangeChecks.IsDashedAndSaysHowGoodItIs(M);

    [Fact]
    public void LandsAtLrosPlace() => ApolloChecks.LandsAtItsSite(M, M.Main, LandingSites.ChangeFour, output);

    [Fact]
    public void ItsEventsAreAsPublished()
    {
        Assert.Equal(["Launch", "Into orbit", "A lower orbit", "The way down", "Landing", "Yutu-2 drives off"], M.Events.Select(e => e.Name));
        Assert.Equal(LandingSites.ChangeFour.TouchdownUtc, M.Events.Single(e => e.Name == "Landing").Utc);
        foreach (string text in new[] { "chang'e", "change", "chang'e 4", "china", "yutu", "far side", "von karman", "queqiao" })
            Assert.Contains(M, MissionCatalog.Search(text));
    }
}
