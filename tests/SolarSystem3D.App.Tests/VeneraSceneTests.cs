using System.Windows.Media.Media3D;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>Venera 9 and 10 on the screen: two craft each, an orbiter and a lander, where a rule for every mission does not reach.</summary>
public class VeneraSceneTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;

    /// <summary>
    /// Each craft's button at every stage: before the lander is let go, at Venus, a day after its last signal and after the orbiter's end, riding along and with the whole path on. There is always
    /// something in the middle: the craft, or the world or the craft that it is with, and a sentence says why where the craft is not drawn. Then day by day, both ways, nothing jumps.
    /// </summary>
    [Theory]
    [InlineData("venera-9", false)]
    [InlineData("venera-9", true)]
    [InlineData("venera-10", false)]
    [InlineData("venera-10", true)]
    public void EachButtonShowsSomethingAtEveryStage(string id, bool whole) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var lander = m.CraftFor("lander")!;
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.IsRunning = false;
        var venus = s.System.Find("Venus")!;
        DateTime parts = m.Events.Single(e => e.Name == "The lander separates").Utc, last = m.Events.Single(e => e.Name == "Last signal").Utc, ends = m.Main.EndUtc;
        var wrong = new List<string>();
        void Look(MissionState expected, string? words)
        {
            string at = $"{s.Vm.Clock.Utc:u}, {s.Missions.Craft!.Name}, {(whole ? "whole path" : "ride along")}: {s.Missions.State}, {s.Controller.Center?.Name} in the middle, " +
                $"{s.Camera.LookDirection.Length * AuKm:N0} km away, marker {s.Controller.CraftMarker}, \"{s.Missions.Message?.Title}: {s.Missions.Message?.Text}\"";
            output.WriteLine(at);
            bool shown = s.Missions.State is MissionState.Flying or MissionState.Landed;
            if (s.Missions.State != expected || words is not null && s.Missions.Message?.Text.Contains(words) != true || !shown && s.Controller.CraftMarker is not null
                || !double.IsFinite(s.Camera.Position.X) || !whole && shown && s.Controller.Center != s.Missions.Craft) wrong.Add(at);
        }

        foreach (var (craft, utc, state, words) in new (MissionCraft, DateTime, MissionState, string?)[]
        {
            (lander, parts.AddDays(-1), MissionState.Flying, null), (m.Main, parts.AddDays(-1), MissionState.Flying, null),
            (lander, parts.AddDays(1), MissionState.Flying, null), (m.Main, parts.AddDays(1), MissionState.Flying, null),
            (lander, last.AddDays(1), MissionState.Landed, null), (m.Main, last.AddDays(1), MissionState.Flying, null),
            (lander, ends.AddDays(2), MissionState.Landed, null), (m.Main, ends.AddDays(2), MissionState.AfterEnd, "last contact was not found"),
        })
        {
            s.Vm.Clock.Utc = utc;
            s.Missions.FollowCraftCommand.Execute(craft);
            if (whole) s.Missions.WholePathCommand.Execute(null); else s.Missions.RideAlongCommand.Execute(null);
            s.Seconds(4);
            Look(state, words);
            Assert.Same(utc < parts ? m.Main : craft, m.CraftFor(s.Missions.Craft!.Name == lander.Name ? "lander" : id)); // still aboard: the view stays with the orbiter
        }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));

        // Day by day through the orbiter's end and back.
        foreach (string step in new[] { "+1d", "-1d" })
        {
            s.Vm.Clock.Utc = ends.AddDays(step[0] == '+' ? -3 : 3);
            s.Seconds(4);
            for (int k = 0; k < 6; k++)
            {
                double before = Eye();
                s.Vm.StepCommand.Execute(step);
                s.Seconds(1);
                output.WriteLine($"{s.Vm.Clock.Utc:u} {s.Missions.State}: Venus {before:N0} km away, then {Eye():N0}, {Aside():F1} degrees from the middle");
                Assert.True(Aside() < 22.5 && Eye() > 6_100, $"{s.Vm.Clock.Utc:u}: Venus is {Aside():F1} degrees from the middle, {Eye():N0} km away");
                if (whole) Assert.InRange(Eye() / before, 0.5, 2.0);
            }
        }
        double Eye() => (s.ScenePoint(venus) - s.Camera.Position).Length * AuKm;
        double Aside() => Vector3D.AngleBetween(s.ScenePoint(venus) - s.Camera.Position, s.Camera.LookDirection);
    });

    /// <summary>After its last event Auto stops, with words, and with Play Venus goes on turning slowly. It had whirled, five times round in a second.</summary>
    [Theory]
    [InlineData("venera-9")]
    [InlineData("venera-10")]
    public void AfterTheEndTheClockStopsAndVenusDoesNotWhirl(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        s.Missions.GoToEventCommand.Execute(s.Missions.Events[^1]);
        s.Vm.Clock.IsRunning = true;
        for (int k = 0; k < 900 && s.Vm.Clock.IsRunning; k++) s.Frame();
        Assert.Equal((m.Main.EndUtc, false), (s.Vm.Clock.Utc, s.Vm.Clock.IsRunning));
        Assert.Equal(m.Main.EndNote, s.Missions.Message!.Text);
        s.Vm.Clock.IsRunning = true;
        s.Seconds(60); // it had whirled after some 20
        double days = s.Vm.Clock.AutoSecondsPerSecond!.Value / 86_400;
        output.WriteLine($"{days:F2} days a second on {s.Vm.Clock.Utc:u}");
        Assert.InRange(days, 0.01, 5.001); // Venus turns once in 243 days
    });
}
