using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// The Chang'e missions in the app's own scene: at every event the craft is in the middle of the view, with the Moon or Earth behind it and near. Chang'e 5 is the first craft
/// that both lifts off from Earth and lands on it, and the landing's view once began with the launch.
/// </summary>
public class ChangeSceneTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("change3")]
    [InlineData("change4")]
    [InlineData("change5")]
    [InlineData("change6")]
    public void EveryEventHasItsBodyInViewAndNear(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        s.Vm.Clock.IsRunning = false;
        foreach (var e in m.Events)
        {
            s.Missions.GoToEventCommand.Execute(e);
            s.Seconds(3);
            s.Settle();
            string bodyId = e.LookAtBodyId ?? s.Missions.Session.Following!.Landing!.BodyId;
            var body = s.System.Body(bodyId);
            var look = s.Camera.LookDirection;
            double km = look.Length * 149_597_870.7;
            var at = body.Position - s.Missions.Craft!.Position - new AstroCore.Astronomy.Vector3d(s.Camera.Position.X, s.Camera.Position.Y, s.Camera.Position.Z);
            double off = System.Windows.Media.Media3D.Vector3D.AngleBetween(look, new(at.X, at.Y, at.Z));
            output.WriteLine($"{e.Name}, following {s.Missions.Session.Following!.Name}: {km:N0} km from the craft, {body.Name} {off:F1} degrees from the middle");
            Assert.InRange(km, 1, bodyId == "399" ? 80_000 : 12_000);
            Assert.InRange(off, 0, 89); // on the ground and just over it the view is from the side, and the body's center is far down
        }
    });

    /// <summary>While it circles the Moon for weeks, the whole path is its orbits there, near enough to see: the way home does not count among them.</summary>
    [Theory]
    [InlineData("change3", "2013-12-08")]
    [InlineData("change4", "2018-12-20")]
    [InlineData("change5", "2020-12-10")]
    [InlineData("change6", "2024-05-20")]
    public void TheWholePathAtTheMoonShowsTheOrbits(string id, string date) => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        s.Missions.StartCommand.Execute(MissionCatalog.All.Single(x => x.Id == id));
        s.Vm.Clock.IsRunning = false;
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.Utc = DateTime.SpecifyKind(DateTime.Parse(date, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc);
        s.Seconds(1);
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(4);
        double km = s.Camera.LookDirection.Length * 149_597_870.7;
        output.WriteLine($"{id}: {km:N0} km from {s.Controller.Center!.Name}. {s.Missions.OrbitsNote}");
        Assert.Equal("Moon", s.Controller.Center!.Name);
        Assert.InRange(km, 5_000, 80_000);
    });

    /// <summary>
    /// Found by the owner on Chang'e 5: after an ascent stage has struck the Moon, the view stays there until the next event. It once moved away from the Moon until the Moon and Earth
    /// were tiny, and then rushed back.
    /// </summary>
    [Theory]
    [InlineData("change5")]
    [InlineData("apollo12")]
    [InlineData("apollo14")]
    [InlineData("apollo15")]
    [InlineData("apollo17")]
    public void AfterTheImpactTheViewStaysAtTheMoon(string id) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        var impact = m.Events.Single(e => e.Name == "Impact on the Moon");
        var next = m.Events.First(e => e.Utc > impact.Utc);
        s.Missions.GoToEventCommand.Execute(impact);
        s.Seconds(3);
        s.Settle();
        s.Vm.Clock.IsRunning = true;
        double nearest = double.MaxValue, farthest = 0;
        int seconds = 0;
        for (; s.Vm.Clock.Utc < next.Utc.AddMinutes(5); seconds++)
        {
            Assert.True(seconds < 180, $"still at {s.Vm.Clock.Utc:u} after {seconds} seconds");
            s.Seconds(1);
            var eye = s.Controller.Center!.Position + new AstroCore.Astronomy.Vector3d(s.Camera.Position.X, s.Camera.Position.Y, s.Camera.Position.Z);
            double km = (eye - s.System.Body("301").Position).Length * 149_597_870.7;
            (nearest, farthest) = (Math.Min(nearest, km), Math.Max(farthest, km));
        }
        output.WriteLine($"{id}: {nearest:N0} to {farthest:N0} km from the Moon's center in {seconds} seconds, to {next.Name}, following {s.Missions.Session.Following!.Name}");
        Assert.InRange(nearest, 1_737, 20_000);
        Assert.InRange(farthest, 1_737, 20_000);
    });

    /// <summary>
    /// Found by the owner on Chang'e 5: every line went at the impact. The orbiter goes on, so its orbit stays, thin, with its marker on it; and the stage's last path stays until the clock
    /// goes on. Then only its mark is left, on the place that it struck, which turns with the Moon (the owner on MESSENGER and Apollo 8, 2026-12-28), and the orbiter's orbit.
    /// </summary>
    [Theory]
    [InlineData("change5", 0.1)]
    [InlineData("change5", 60)]
    [InlineData("change5", 1440)]
    [InlineData("change5", 6000)]
    [InlineData("apollo12", 10)]
    [InlineData("apollo14", 10)]
    [InlineData("apollo15", 1000)]
    [InlineData("apollo17", 1440)]
    public void AfterTheImpactThePathsStay(string id, double minutes) => TestApp.OnUiThread(() =>
    {
        const double km = 149_597_870.7;
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.IsRunning = false;
        var impact = m.Events.Single(e => e.Name == "Impact on the Moon");
        s.Missions.GoToEventCommand.Execute(impact);
        s.Seconds(3);
        AstroCore.Astronomy.Vector3d Moon() => s.System.Body("301").Position;
        List<AstroCore.Astronomy.Vector3d> FromMoon(System.Windows.Media.Media3D.Point3DCollection points) =>
            [.. points.Select(p => s.Controller.Center!.Position + new AstroCore.Astronomy.Vector3d(p.X, p.Y, p.Z) - Moon())];
        var ground = m.Craft.First(c => c.Landing?.BodyId == "301").Landing!;
        var struck = ground.ToBodyFixedKm(FromMoon(s.Controller.MissionLines.PastPoints)[^1], s.Vm.Clock.JulianDateTT);

        s.Vm.Clock.Utc = impact.Utc.AddMinutes(minutes);
        s.Seconds(2);
        Assert.Equal((MissionState.AfterEnd, "301"), (s.Missions.State, s.Controller.PathSeenFrom));
        var past = FromMoon(s.Controller.MissionLines.PastPoints);
        bool isGone = minutes > 5;
        Assert.InRange(past.Count, isGone ? 0 : 100, isGone ? 0 : 2_000);
        Assert.Empty(s.Controller.MissionLines.FuturePoints);
        double off = isGone ? 0 : (ground.ToBodyFixedKm(past[^1], s.Vm.Clock.JulianDateTT) - struck).Length;
        var mark = s.Missions.Craft!.StruckAt!.FromCenterAt(s.Vm.Clock.JulianDateTT);
        Assert.InRange((ground.ToBodyFixedKm(mark, s.Vm.Clock.JulianDateTT) - struck).Length, 0, 13); // the real ground is not the app's smooth ball
        var others = FromMoon(s.Controller.MissionLines.OtherPoints);
        Assert.InRange(others.Count, 100, 2_000);
        var orbiter = s.System.OtherCraft.Single(c => c.Id == m.Main.NaifId.ToString(System.Globalization.CultureInfo.InvariantCulture)).Position - Moon();
        double Beside(AstroCore.Astronomy.Vector3d from, AstroCore.Astronomy.Vector3d to)
        {
            var along = to - from;
            double part = along.Length == 0 ? 0 : Math.Clamp(AstroCore.Astronomy.Vector3d.Dot(orbiter - from, along) / AstroCore.Astronomy.Vector3d.Dot(along, along), 0, 1);
            return (orbiter - from - along * part).Length * km;
        }
        // On a dash, or in the gap from one dash to the next: straight across it is up to 30 km inside the orbit.
        double beside = others.Chunk(2).Min(p => Beside(p[0], p[1]));
        var gaps = others.Skip(1).SkipLast(1).Chunk(2).Where(p => (p[1] - p[0]).Length * km is > 0 and < 700).ToList();
        double inGap = gaps.Count == 0 ? double.PositiveInfinity : gaps.Min(p => Beside(p[0], p[1]));
        output.WriteLine($"{id} {minutes} minutes after: {past.Count} points of the stage's path, ending {off:F1} km from the place struck; {others.Count} of the others', {beside:F1} km from the orbiter, and the nearest gap {inGap:F1}");
        Assert.InRange(off, 0, 10);
        Assert.True(beside < 10 || inGap < 30, "the orbiter is not on its line");
    });

    /// <summary>The views after the end of the craft followed: the whole path, the Moon in the middle, and Galileo's probe after its loss in Jupiter, while Galileo flies on for years.</summary>
    [Theory]
    [InlineData("change5", "Impact on the Moon", "ride")]
    [InlineData("change5", "Impact on the Moon", "whole path")]
    [InlineData("change5", "Impact on the Moon", "Moon")]
    [InlineData("apollo17", "Impact on the Moon", "whole path")]
    [InlineData("galileo", "Last data", "ride")]
    public void AfterTheEndEveryViewHasItsPaths(string id, string name, string view) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.IsRunning = false;
        var last = m.Events.Single(e => e.Name == name);
        s.Missions.GoToEventCommand.Execute(last);
        s.Seconds(3);
        s.Vm.Clock.Utc = last.Utc.AddHours(20);
        s.Seconds(2);
        if (view == "whole path") s.Missions.WholePathCommand.Execute(null);
        if (view == "Moon") s.Vm.GoToCommand.Execute("Moon");
        s.Seconds(4);
        var lines = s.Controller.MissionLines;
        output.WriteLine($"{id}, {view}: from {s.Controller.PathSeenFrom}, center {s.Controller.Center!.Name}, {s.Camera.LookDirection.Length * 149_597_870.7:N0} km, {lines.PastPoints.Count} + {lines.FuturePoints.Count} points, {lines.OtherPoints.Count} of the others, \"{s.Missions.PathNote}\"");
        Assert.Equal(MissionState.AfterEnd, s.Missions.State);
        Assert.Equal(view == "whole path", lines.PastPoints.Count > 0); // riding along, its own path is gone, and those that fly on have theirs
        Assert.InRange(lines.OtherPoints.Count, 100, 12_000); // not every orbit that the ended craft ever made
        Assert.Equal(id == "galileo" ? "599" : "301", s.Controller.PathSeenFrom); // at the Moon the whole path is the orbits there, as before the impact
    });
}
