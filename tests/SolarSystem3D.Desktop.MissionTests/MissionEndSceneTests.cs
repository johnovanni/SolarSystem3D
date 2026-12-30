using SolarSystem3D.Core;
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

    /// <summary>Riding along, the path drawn a minute before the mission's end is still drawn when the clock stops there. When the clock goes on it goes, with its note, and only the whole path shows it:
    /// beside a planet that turns, a path that stays turns too, or hangs beside it (the owner on MESSENGER, Apollo 8 and NEAR, 2026-12-28). A craft that lands has its path until the touchdown.</summary>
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
        var last = s.Missions.Craft!.Lands ? s.Missions.Craft.Landing!.TouchdownUtc : m.EndUtc;
        int before = At("before:", last.AddMinutes(-1)), end = At("end:", last), after = At("an hour later:", last.AddHours(1)), later = At("three years later:", last.AddYears(3));
        string note = s.Missions.PathNote;
        output.WriteLine($"{id,-14} {s.Missions.Craft!.Name,-20} {string.Join("; ", said)}");
        Assert.True(before == 0 || end > 0, string.Join("; ", said));
        // Seen from the Sun there is no planet that it ended at.
        var track = s.Missions.Craft.Track;
        if (track.CenterIdAt(track.EndJd) == "10") return;
        Assert.True(after == 0, string.Join("; ", said));
        Assert.True(later == 0, string.Join("; ", said));
        Assert.Equal(s.Controller.MissionLines.OtherPoints.Count == 0, note == "");
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(4);
        Assert.NotEmpty(s.Controller.MissionLines.PastPoints);
    });

    /// <summary>
    /// "Instead of showing the orbit and landing site for 24 hours, show a marker of the landing site" (the owner, 2026-12-28, on Apollo 8; the same on NEAR). Hours after the landing, or after the craft struck
    /// the ground, its path is gone and its mark is there with its name, in view, though the world has turned. The whole path is there, and stands still among the stars while the world turns.
    /// </summary>
    [Theory]
    [InlineData("apollo8"), InlineData("apollo11"), InlineData("apollo13"), InlineData("apollo17"), InlineData("change5"), InlineData("near"), InlineData("messenger"), InlineData("grail")]
    public void HoursLaterOnlyTheMarkIsLeft(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.IsRunning = false;
        s.Missions.GoToEventCommand.Execute(m.Events.Last(e => e.CraftId is null || e.CraftId == m.Main.Id));
        s.Seconds(3);
        var craft = s.Missions.Craft!;
        var down = craft.Landing?.TouchdownUtc ?? TerrestrialTime.ToUtc(craft.Track.EndJd);
        foreach (double hours in new[] { 0.01, 0.5, 3, 8, 16, 23 })
        {
            s.Vm.Clock.Utc = down.AddHours(hours);
            s.Seconds(3);
            var lines = s.Controller.MissionLines;
            output.WriteLine($"{id} + {hours} h: {lines.PastPoints.Count} + {lines.FuturePoints.Count} points, mark {s.Controller.CraftMarker}, camera {s.Camera.LookDirection.Length * 149_597_870.7:N0} km from {s.Controller.Center!.Name}");
            Assert.Equal(hours < 0.05, lines.PastPoints.Count > 0);
            Assert.NotNull(s.Controller.CraftMarker);
            Assert.True(s.Scene.Mission.Marks().IsLanded);
            Assert.Contains(craft.Name, s.Controller.Labels);
        }
        s.Missions.WholePathCommand.Execute(null);
        List<AstroCore.Astronomy.Vector3d> Among(double hours)
        {
            s.Vm.Clock.Utc = down.AddHours(hours);
            s.Seconds(4);
            var at = s.System.Body(s.Controller.PathSeenFrom!).Position - s.Controller.Center!.Position;
            return s.Controller.MissionLines.PastPoints.Select(p => new AstroCore.Astronomy.Vector3d(p.X, p.Y, p.Z) - at).ToList();
        }
        var first = Among(3);
        var later = Among(9);
        Assert.NotEmpty(first);
        double moved = Math.Max((first[0] - later[0]).Length, (first[^1] - later[^1]).Length) * 149_597_870.7;
        output.WriteLine($"{id}, whole path, from {s.Controller.PathSeenFrom}: {first.Count} and {later.Count} points, the ends moved {moved:F3} km in six hours");
        Assert.InRange(moved, 0, 1);
    });

    /// <summary>
    /// "I don't actually see many of the Apollo landings on Earth. They often happen on the far side of Earth's globe, from the camera's point of view" (the owner, 2026-12-28): it was so for eight of the
    /// nine. Played at the automatic speed, the craft is in view all the way from the air to the water, and on it until the clock stops, and there is time to see it.
    /// </summary>
    [Theory]
    [InlineData("apollo8"), InlineData("apollo10"), InlineData("apollo11"), InlineData("apollo12"), InlineData("apollo13"), InlineData("apollo14"), InlineData("apollo15"), InlineData("apollo16"), InlineData("apollo17")]
    public void ASplashdownIsSeenAllTheWay(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        var (air, home) = (m.Events.Single(e => e.Name == "Into the air").Utc, m.Events.Single(e => e.Name == "Home").Utc);
        s.Missions.GoToEventCommand.Execute(m.Events.Last(e => e.Name is not ("Into the air" or "Home")));
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = air.AddHours(-12);
        s.Seconds(3);
        s.Vm.Clock.IsRunning = true;
        double seconds = 0, falling = 0, after = 0, hidden = 0;
        while (s.Vm.Clock.IsRunning && seconds < 240)
        {
            s.Frame(1 / 15.0);
            seconds += 1 / 15.0;
            var utc = s.Vm.Clock.Utc;
            if (utc < air) continue;
            if (utc < home) falling += 1 / 15.0; else after += 1 / 15.0;
            if (s.Controller.CraftMarker is null) hidden += 1 / 15.0;
        }
        output.WriteLine($"{id}: {seconds:F0} s from 12 hours before; {falling:F1} s from the air to the water, {after:F1} s on it, hidden for {hidden:F1} s; stopped at {s.Vm.Clock.Utc:u}: {s.Missions.Message}");
        Assert.False(s.Vm.Clock.IsRunning, "the clock did not stop");
        Assert.InRange(falling, 5, 60);
        Assert.InRange(after, 5, 60);
        Assert.Equal(0, hidden);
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
            s.Vm.Clock.Utc = TerrestrialTime.ToUtc(utc);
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
        s.Vm.Clock.Utc = TerrestrialTime.ToUtc(s.Missions.Craft.Track.EndJd - 5.0 / 1440);
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(4);
        output.WriteLine($"{id} whole path: {Ways()}");
        Assert.True(Ways().Out >= 1, "the whole path has no way out");
        s.Missions.RideAlongCommand.Execute(null);
        s.Seconds(4);
        Assert.Equal((1, 0), Ways());
    });
}
