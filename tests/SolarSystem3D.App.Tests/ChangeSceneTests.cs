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
}
