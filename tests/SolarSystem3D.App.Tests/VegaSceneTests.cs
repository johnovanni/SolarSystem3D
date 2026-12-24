using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>Vega 1 and 2 on the screen: three craft each, and a comet that is moved to where they pass it.</summary>
public class VegaSceneTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;
    private const string Halley = "1000036";

    private static TestScene Start(Mission m)
    {
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.IsRunning = false;
        return s;
    }

    /// <summary>
    /// Each craft's button at every stage: before the lander is let go, with the balloon still in the lander, at Venus, after the last signals, at the comet and after the last contact, riding along
    /// and with the whole path on. There is always something in the middle, and a sentence says why where the craft is not drawn.
    /// </summary>
    [Theory]
    [InlineData("vega-1", false)]
    [InlineData("vega-1", true)]
    [InlineData("vega-2", false)]
    [InlineData("vega-2", true)]
    public void EachButtonShowsSomethingAtEveryStage(string id, bool whole) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        MissionCraft lander = m.CraftFor("lander"), balloon = m.CraftFor("balloon");
        var s = Start(m);
        DateTime At(string name) => m.Events.Single(e => e.Name == name).Utc;
        DateTime parts = At("The lander separates"), down = At("Landing"), quiet = At("The balloon's last signal"), comet = At("Halley's Comet"), ends = m.Main.EndUtc;
        var wrong = new List<string>();
        foreach (var (craft, utc, state, words) in new (MissionCraft, DateTime, MissionState, string?)[]
        {
            (balloon, parts.AddDays(-1), MissionState.Flying, null), (lander, parts.AddDays(-1), MissionState.Flying, null), (m.Main, parts.AddDays(-1), MissionState.Flying, null),
            (balloon, parts.AddDays(1), MissionState.Flying, null), (lander, parts.AddDays(1), MissionState.Flying, null), (m.Main, parts.AddDays(1), MissionState.Flying, null),
            (balloon, down.AddHours(20), MissionState.Flying, null), (lander, down.AddHours(20), MissionState.Landed, null), (m.Main, down.AddHours(20), MissionState.Flying, null),
            (balloon, quiet.AddDays(5), MissionState.AfterEnd, "battery lasted 46 hours"), (lander, quiet.AddDays(5), MissionState.Landed, null), (m.Main, quiet.AddDays(5), MissionState.Flying, null),
            (m.Main, comet, MissionState.Flying, null), (lander, comet, MissionState.Landed, null), (balloon, comet, MissionState.AfterEnd, "battery lasted 46 hours"),
            (m.Main, ends.AddDays(2), MissionState.AfterEnd, "last contact"),
        })
        {
            s.Vm.Clock.Utc = utc;
            s.Missions.FollowCraftCommand.Execute(craft);
            if (whole) s.Missions.WholePathCommand.Execute(null); else s.Missions.RideAlongCommand.Execute(null);
            s.Seconds(4);
            string at = $"{s.Vm.Clock.Utc:u}, asked for {craft.Name}, has {s.Missions.Craft!.Name}, {(whole ? "whole path" : "ride along")}: {s.Missions.State}, {s.Controller.Center?.Name} in the middle, " +
                $"{s.Camera.LookDirection.Length * AuKm:N0} km away, marker {s.Controller.CraftMarker}, \"{s.Missions.Message?.Title}: {s.Missions.Message?.Text}\"";
            output.WriteLine(at);
            bool shown = s.Missions.State is MissionState.Flying or MissionState.Landed;
            // The one asked for. While it rides inside another its button is off, with a sentence, and the view stays with the craft that it was with.
            string? inside = craft == m.Main || utc > down ? null : craft == balloon ? "The balloon rides on the lander" : utc < parts ? $"The lander rides on {m.Name}" : null;
            var expected = inside is null ? craft : m.Main;
            var choice = s.Missions.CraftChoices.Single(c => c.Craft == craft);
            if (choice.CanFollow != (inside is null) || !choice.Reason.Contains(inside ?? "")) wrong.Add($"{at} button {choice.CanFollow}: {choice.Reason}");
            if (s.Missions.State != state || s.Missions.Craft.Name != expected.Name || words is not null && s.Missions.Message?.Text.Contains(words) != true || !shown && s.Controller.CraftMarker is not null
                || !double.IsFinite(s.Camera.Position.X) || !whole && shown && s.Controller.Center != s.Missions.Craft) wrong.Add(at);
        }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    });

    /// <summary>
    /// At the comet: it is in view beside the craft, where Vega passes it and with its name, and its orbit goes through it, also if the line was made before the mission. Back in Explore on the same date the
    /// comet and its line are the app's own again.
    /// </summary>
    [Theory]
    [InlineData("vega-1")]
    [InlineData("vega-2")]
    public void HalleysCometIsWhereVegaPassesIt(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var pass = m.Events.Single(e => e.Name == "Halley's Comet");
        double jd = AstroTime.ToJulianDayTT(pass.Utc);
        var s = new TestScene();
        var comet = s.System.Find("1P/Halley")!;
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = pass.Utc;
        s.Seconds(1);
        var (own, cache) = (comet.Position, new OrbitCache());
        var line = cache.GetPath(comet, jd, 360);
        s.Missions.StartCommand.Execute(m);
        s.Missions.GoToEventCommand.Execute(pass);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = pass.Utc;
        s.Seconds(4);
        double km = (s.Missions.Craft!.Position - comet.Position).Length * AuKm;
        double aside = Vector3D.AngleBetween(s.ScenePoint(comet) - s.Camera.Position, s.Camera.LookDirection);
        output.WriteLine($"{km:N0} km from the craft, {aside:F1} degrees from the middle; {(comet.Position - own).Length * AuKm:N0} km from its place in Explore");
        Assert.InRange(km, 7_900, 9_000);
        Assert.InRange(aside, 0, 40);
        Assert.NotSame(line, cache.GetPath(comet, jd, 360));
        s.Missions.LeaveCommand.Execute(null);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = pass.Utc;
        s.Seconds(1);
        Assert.Equal(own, comet.Position);
        Assert.Equal(line, cache.GetPath(comet, jd, 360));
    });

    /// <summary>After its last event Auto stops, with words, although the lander still stands on Venus.</summary>
    [Theory]
    [InlineData("vega-1")]
    [InlineData("vega-2")]
    public void AfterTheLastContactTheClockStops(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        s.Missions.GoToEventCommand.Execute(s.Missions.Events[^1]);
        s.Vm.Clock.IsRunning = true;
        for (int k = 0; k < 900 && s.Vm.Clock.IsRunning; k++) s.Frame();
        Assert.Equal((m.Main.EndUtc, false), (s.Vm.Clock.Utc, s.Vm.Clock.IsRunning));
        Assert.Equal(m.Main.EndNote, s.Missions.Message!.Text);
    });

    /// <summary>Two craft that are not followed can be side by side: the lander and the balloon, seen from the craft that flies on. Each name can still be read, also at the edges of the view.</summary>
    [Theory]
    [InlineData(100, 200, 500, 300, 512, 302)]   // the followed craft far off, as when Vega passes Venus
    [InlineData(500, 300, 505, 301, 512, 302)]   // all three together
    [InlineData(500, 300, 505, 322, 512, 324)]   // the second already just below the first
    [InlineData(100, 200, 500, 595, 512, 597)]   // at the bottom
    [InlineData(500, 598, 505, 597, 512, 596)]
    [InlineData(500, 2, 505, 3, 512, 1)]         // at the top
    public void NoCraftsNameCoversAnother(double x0, double y0, double x1, double y1, double x2, double y2) => TestApp.OnUiThread(() =>
    {
        var canvas = new Canvas();
        canvas.Measure(new Size(800, 600));
        canvas.Arrange(new Rect(0, 0, 800, 600));
        var labels = new LabelOverlay(canvas);
        labels.Begin();
        labels.ShowCraft("Vega 2", new Point(x0, y0));
        labels.ShowOtherCraft("Lander", new Point(x1, y1));
        labels.ShowOtherCraft("Balloon", new Point(x2, y2));
        var names = labels.CraftNames;
        output.WriteLine(string.Join("; ", names));
        Assert.Equal(3, names.Count);
        Assert.All(names, n => Assert.True(n.Top >= 0 && n.Bottom <= 600, $"{n} is cut off"));
        Assert.False(names[0].IntersectsWith(names[1]) || names[0].IntersectsWith(names[2]) || names[1].IntersectsWith(names[2]), "two names cover each other");
        Assert.All(names.Skip(1), n => Assert.True(Math.Abs(n.Top + n.Height / 2 - y1) < 50, $"{n} is far from its marker"));
    });
}
