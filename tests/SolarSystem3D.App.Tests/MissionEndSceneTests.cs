using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// Found by the owner on Apollo 8 (2026-12-22): its path went at the splashdown, where the clock stops, while Apollo 11's stayed. The path was kept only while another craft of the
/// mission still had a position: Eagle, on the Moon. The end of a mission is the one moment that everybody who plays it is left looking at.
/// </summary>
public class MissionEndSceneTests(ITestOutputHelper output)
{
    public static IEnumerable<object[]> Ids => MissionCatalog.All.Select(m => new object[] { m.Id });

    /// <summary>Riding along, the path drawn a minute before the mission's end is still drawn when the clock stops there, and a day later. Then it goes, with its note (the owner on MESSENGER, 2026-12-28), and only the whole path shows it.</summary>
    [Theory]
    [MemberData(nameof(Ids))]
    public void ThePathIsStillThereAtTheEnd(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.IsRunning = false;
        s.Missions.GoToEventCommand.Execute(m.Events.Last(e => e.CraftId is null || e.CraftId == m.Main.Id));
        s.Seconds(3);
        var said = new List<string>();
        int At(string name, DateTime utc)
        {
            s.Vm.Clock.Utc = utc;
            s.Seconds(2);
            int points = s.Controller.MissionLines.PastPoints.Count;
            said.Add($"{name} {s.Missions.State} {points} points from {s.Controller.PathSeenFrom ?? "-"}");
            return points;
        }
        int before = At("before:", m.EndUtc.AddMinutes(-1)), end = At("end:", m.EndUtc), after = At("a day later:", m.EndUtc.AddDays(1)), later = At("three years later:", m.EndUtc.AddYears(3));
        string note = s.Missions.PathNote;
        output.WriteLine($"{id,-14} {s.Missions.Craft!.Name,-20} {string.Join("; ", said)}");
        Assert.True(before == 0 || end > 0, string.Join("; ", said));
        // Past its end a craft that landed is gone, with its path; and seen from the Sun there is no planet to stay at.
        var track = s.Missions.Craft.Track;
        if (s.Missions.Craft.Lands || track.CenterIdAt(track.EndJd) == "10") return;
        // The Viking orbiters were switched off two years before the clock stops, when the landers fell silent.
        bool endedBefore = LandingSite.UtcOf(track.EndJd) < m.EndUtc.AddDays(-1);
        Assert.Equal(id is "viking-1" or "viking-2", endedBefore);
        Assert.True(after > 0 != endedBefore, string.Join("; ", said));
        Assert.True(later == 0, string.Join("; ", said));
        Assert.Equal(s.Controller.MissionLines.OtherPoints.Count == 0, note == "");
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(4);
        Assert.NotEmpty(s.Controller.MissionLines.PastPoints);
    });

    /// <summary>
    /// "Apollo 11 should only have one by splashdown" (the owner, 2026-12-22): riding along, a craft that comes down on Earth from the Moon has one path at the end, its way home. The launch, the
    /// orbits of Earth and the way out are not drawn, nor the paths of the craft left at the Moon. The whole path still has everything.
    /// </summary>
    [Theory]
    [InlineData("apollo8")]
    [InlineData("apollo10")]
    [InlineData("apollo11")]
    [InlineData("apollo12")]
    [InlineData("apollo13")]
    [InlineData("apollo14")]
    [InlineData("apollo15")]
    [InlineData("apollo16")]
    [InlineData("apollo17")]
    [InlineData("artemis1")]
    [InlineData("artemis2")]
    [InlineData("change5")]
    [InlineData("change6")]
    public void AtTheSplashdownOnlyTheWayHomeIsDrawn(string id) => TestApp.OnUiThread(() =>
    {
        const double km = 149_597_870.7;
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.IsRunning = false;
        var home = m.Events.Last(e => e.CraftId is null || e.CraftId == m.Main.Id);
        s.Missions.GoToEventCommand.Execute(home);
        s.Seconds(3);
        // Each time the line goes from far off to near Earth it is one more way in, and from near to far one more way out.
        (int In, int Out) Ways()
        {
            var earth = s.System.Body("399").Position;
            var far = s.Controller.MissionLines.PastPoints.Select(p => (s.Controller.Center!.Position + new AstroCore.Astronomy.Vector3d(p.X, p.Y, p.Z) - earth).Length * km > 60_000).ToList();
            return (far.Zip(far.Skip(1)).Count(p => p.First && !p.Second), far.Zip(far.Skip(1)).Count(p => !p.First && p.Second));
        }
        foreach (var (name, utc) in new[] { ("before the end", s.Missions.Craft!.Track.EndJd - 5.0 / 1440), ("at the end", s.Missions.Craft.Track.EndJd + 1.0 / 86_400) })
        {
            s.Vm.Clock.Utc = LandingSite.UtcOf(utc);
            s.Seconds(2);
            output.WriteLine($"{id} {name}: ways in and out {Ways()}, {s.Controller.MissionLines.PastPoints.Count} points, {s.Controller.MissionLines.OtherPoints.Count} of others, from {s.Controller.PathSeenFrom}");
            Assert.Equal((1, 0), Ways());
            var earth = s.System.Body("399").Position;
            var others = s.Controller.MissionLines.OtherPoints.Select(p => (s.Controller.Center!.Position + new AstroCore.Astronomy.Vector3d(p.X, p.Y, p.Z) - earth).Length * km).ToList();
            output.WriteLine($"    the others: {(others.Count == 0 ? "none" : $"{others.Count} points, {others.Min():N0} to {others.Max():N0} km from Earth, first {others[0]:N0}, last {others[^1]:N0}")}; flying {string.Join(", ", s.System.OtherCraft.Select(c => c.Name))}");
            // Two had another craft in flight just then: Aquarius on its own last stretch beside Odyssey, and Snoopy's ascent stage on its way out to go around the Sun:
            // 526,481 km from Earth when Charlie Brown set off for home, and 1,105,038 km where its path ends.
            if (id == "apollo13") Assert.All(others, away => Assert.InRange(away, 0, 40_000));
            else if (id == "apollo10") Assert.All(others, away => Assert.InRange(away, 500_000, 1_110_000));
            else Assert.Empty(others);
        }
        s.Vm.Clock.Utc = LandingSite.UtcOf(s.Missions.Craft.Track.EndJd - 5.0 / 1440);
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(4);
        output.WriteLine($"{id} whole path: {Ways()}");
        Assert.True(Ways().Out >= 1, "the whole path has no way out");
        s.Missions.RideAlongCommand.Execute(null);
        s.Seconds(4);
        Assert.Equal((1, 0), Ways());
    });
}
