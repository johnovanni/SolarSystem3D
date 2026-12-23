using System.Windows.Media.Media3D;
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

    /// <summary>
    /// In June 1979 Viking 1's orbiter works on in an orbit that was not found. Its button, pressed while the lander is ridden with on the ground, shows Mars in the middle and says why the orbiter is not
    /// drawn. So it stays day by day, into the hole and out of it, both ways, along with the whole path too: no jump, no empty view.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheOrbiterThatIsNotDrawnLeavesMarsInTheMiddle(bool whole) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == "viking-1");
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.IsRunning = false;
        var mars = s.System.Find("Mars")!;
        (double Km, double Degrees) Eye()
        {
            var to = s.ScenePoint(mars) - s.Camera.Position;
            return (to.Length * 149_597_870.7, Vector3D.AngleBetween(to, s.Camera.LookDirection));
        }
        void Look(MissionState expected, double most)
        {
            string at = $"{s.Vm.Clock.Utc:u}, {s.Missions.Craft!.Name}, {(whole ? "whole path" : "ride along")}: Mars {Eye().Km:N0} km away, {Eye().Degrees:F1} degrees from the middle";
            Assert.True(s.Missions.State == expected, $"{at}: {s.Missions.State}");
            Assert.True(Eye().Km is > 3_500 && Eye().Km < most && Eye().Degrees < 22.5, at);
            if (expected != MissionState.InOrbit) return;
            Assert.Equal("In orbit around Mars", s.Missions.Message?.Title);
            Assert.Contains("No tracked orbit of the orbiter after December 25, 1978, was found", s.Missions.Message!.Text);
            Assert.Null(s.Controller.CraftMarker);
        }

        s.Vm.Clock.Utc = new DateTime(1979, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        s.Missions.FollowCraftCommand.Execute(m.CraftFor("lander"));
        if (whole) s.Missions.WholePathCommand.Execute(null); else s.Missions.RideAlongCommand.Execute(null);
        s.Seconds(4);
        Assert.Equal(MissionState.Landed, s.Missions.State);
        s.Missions.FollowCraftCommand.Execute(m.Main);
        s.Seconds(4);
        Look(MissionState.InOrbit, 500_000);

        foreach (var (from, sign) in new[] { (new DateTime(1978, 12, 22, 12, 0, 0, DateTimeKind.Utc), "+"), (new DateTime(1978, 12, 29, 12, 0, 0, DateTimeKind.Utc), "-") })
        {
            s.Vm.Clock.Utc = from;
            s.Seconds(4);
            double last = Eye().Km;
            for (int k = 0; k < 7; k++)
            {
                s.Vm.StepCommand.Execute(sign + "1d");
                s.Seconds(1);
                Look(s.Vm.Clock.Utc < new DateTime(1978, 12, 25, 23, 58, 0, DateTimeKind.Utc) ? MissionState.Flying : MissionState.InOrbit, 500_000);
                output.WriteLine($"{s.Vm.Clock.Utc:u} {s.Missions.State}: {last:N0} km, then {Eye().Km:N0}");
                if (whole) Assert.InRange(Eye().Km / last, 0.5, 2.0);
                last = Eye().Km;
            }
        }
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
