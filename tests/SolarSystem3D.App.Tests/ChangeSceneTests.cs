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
}
