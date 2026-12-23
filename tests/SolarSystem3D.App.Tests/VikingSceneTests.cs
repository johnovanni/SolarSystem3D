using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>Viking 1 and 2 on the screen, where a rule for every mission does not reach.</summary>
public class VikingSceneTests(ITestOutputHelper output)
{
    /// <summary>
    /// From the first minute after it is let go, the way down of the lander is drawn, and the orbiter's orbit beside it.
    /// </summary>
    [Theory]
    [InlineData("viking-1")]
    [InlineData("viking-2")]
    public void TheWayDownIsDrawnFromTheSeparation(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.IsRunning = false;
        var parts = m.Events.Single(e => e.Name == "The lander separates");
        s.Missions.GoToEventCommand.Execute(parts);
        s.Seconds(3);
        var wrong = new List<string>();
        foreach (double seconds in new[] { 0.0, 2, 45, 300, 5000 })
        {
            s.Vm.Clock.Utc = parts.Utc.AddSeconds(seconds);
            s.Seconds(2);
            var lines = s.Controller.MissionLines;
            string at = $"{id} {seconds} s after, {s.Missions.Craft!.Name}, {s.Missions.State}, from {s.Controller.PathSeenFrom ?? "-"}: {lines.PastPoints.Count} points behind, {lines.FuturePoints.Count} ahead, {lines.OtherPoints.Count} of the other";
            output.WriteLine(at);
            if (lines.FuturePoints.Count < 20 || lines.OtherPoints.Count < 20) wrong.Add(at);
        }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    });

    /// <summary>The same when the lander's button is pressed in the first minute, with the clock stopped: the orbiter that was followed until then is in the same place.</summary>
    [Theory]
    [InlineData("viking-1", 45)]
    [InlineData("viking-1", 5000)]
    [InlineData("viking-2", 45)]
    public void TheWayDownIsDrawnWhenTheLanderIsChosen(string id, int seconds) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = m.Events.Single(e => e.Name == "The lander separates").Utc.AddSeconds(seconds);
        s.Missions.FollowCraftCommand.Execute(m.CraftFor("lander"));
        s.Missions.RideAlongCommand.Execute(null);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Seconds(4);
        var lines = s.Controller.MissionLines;
        string at = $"{id} {seconds} s after, {s.Missions.Craft!.Name}, {s.Missions.State}, from {s.Controller.PathSeenFrom ?? "-"}: {lines.PastPoints.Count} points behind, {lines.FuturePoints.Count} ahead, {lines.OtherPoints.Count} of the other";
        output.WriteLine(at);
        Assert.True(lines.FuturePoints.Count >= 20 && lines.OtherPoints.Count >= 20, at);
    });
}
