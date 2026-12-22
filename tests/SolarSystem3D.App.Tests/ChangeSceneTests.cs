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
}
