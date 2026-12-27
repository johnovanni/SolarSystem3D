using System.Windows.Media.Media3D;
#if !NEW_APP
using System.Windows.Threading;
#endif
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>Near the ground the middle of a planet is far outside the picture, or behind the camera. Its map must come all the same.</summary>
public class MapNearTheGroundTests(ITestOutputHelper output)
{
    /// <summary>
    /// The owner's find (2026-12-24): on the way down to Venus, "Feature names" is turned on to see the ground as Magellan's radar mapped it, and the ground stayed plain until the next event.
    /// The view is not moved, and the clock stands still.
    /// </summary>
    [Theory]
    [InlineData("vega-1", "Venus", "Entering the atmosphere")]
    [InlineData("vega-2", "Venus", "Entering the atmosphere")]
    [InlineData("venera-7", "Venus", "Entering the atmosphere")]
    [InlineData("venera-9", "Venus", "Entering the atmosphere")]
    [InlineData("venera-13", "Venus", "Entering the atmosphere")]
    [InlineData("cassini-huygens", "Titan", "Parachute")] // its ground is under haze as that of Venus is under clouds
    public void FeatureNamesShowTheGroundOnTheWayDown(string id, string world, string name) => TestWindow.Run(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        using var w = new TestWindow().Load();
        w.Vm.Missions.StartCommand.Execute(m);
        w.Vm.Missions.GoToEventCommand.Execute(m.Events.Single(e => e.Name == name));
        w.Seconds(8);
        w.Vm.Clock.IsRunning = false;
        var body = w.Vm.System!.Find(world)!;
        Assert.Equal(0, w.Controller.MapWidthShown(body)); // its clouds or haze
        w.Vm.Display.LabelFeatures = true;
        Assert.Equal(4096, WidthAfterWaiting(w, body));
        w.Vm.Display.LabelFeatures = false;
        w.Seconds(0.2);
        Assert.Equal(0, w.Controller.MapWidthShown(body));
    });

    /// <summary>
    /// Vega 1 and 2 and Venera 7 land in the night. A radar brings its own light, so its map shows the night side too: much dimmer than the day, and just bright enough to see the ground.
    /// The day side is as bright as before. The other maps are pictures taken in sunlight, and stay dark at night.
    /// </summary>
    [Fact]
    public void TheRadarMapOfVenusCanBeSeenAtNight() => TestWindow.Run(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == "vega-1");
        using var w = new TestWindow().Load();
        w.Vm.Missions.StartCommand.Execute(m);
        w.Vm.Missions.GoToEventCommand.Execute(m.Events.Single(e => e.Name == "Entering the atmosphere"));
        w.Seconds(8);
        w.Vm.Clock.IsRunning = false;
        w.Vm.Display.LabelFeatures = true;
        var venus = w.Vm.System!.Find("Venus")!;
        WidthAfterWaiting(w, venus);
#if NEW_APP
        // White ground under a high Sun is 1 there, and the night has a little light of its own on every globe.
        double Night(Core.Bodies.CelestialBody body) => w.Controller.Shown.Globes.Single(g => g.Body == body).Globe.Night;
        double onVenus = Night(venus);
        w.Vm.Missions.LeaveCommand.Execute(null);
        w.Vm.GoToCommand.Execute("Mars");
        w.Seconds(3);
        double onMars = Night(w.Vm.System!.Find("Mars")!);
        output.WriteLine($"{onVenus:F2} on Venus, {onMars:F2} on Mars");
        Assert.InRange((onVenus - onMars) / (1 - onMars), 0.1, 0.2);
#else
        var parts = Assert.IsType<MaterialGroup>(w.Controller.MaterialShown(venus)).Children;
        double own = Assert.Single(parts.OfType<EmissiveMaterial>()).Color.R / 255.0, lit = Assert.Single(parts.OfType<DiffuseMaterial>()).Color.R / 255.0;
        Assert.InRange(own, 0.1, 0.2); // 0.5 was too light: the owner could hardly tell day from night (2026-12-24)
        Assert.Equal(1, own + lit, 0.01);
        w.Vm.Missions.LeaveCommand.Execute(null);
        w.Vm.GoToCommand.Execute("Mars");
        w.Seconds(3);
        var mars = w.Vm.System!.Find("Mars")!;
        WidthAfterWaiting(w, mars);
        Assert.IsType<DiffuseMaterial>(w.Controller.MaterialShown(mars));
#endif
    });

    /// <summary>Straight to the ground of every world with a landing, and just before it: the whole map, not a plain ball nor the small map of a globe far away.</summary>
    [Theory]
    [InlineData("curiosity", "Mars", "Landing")]
    [InlineData("viking-1", "Mars", "Entering the atmosphere")]
    [InlineData("apollo11", "Moon", "The way down")]
    [InlineData("chandrayaan3", "Moon", "The way down")]
    [InlineData("osiris-rex", "Earth", "Entering the atmosphere")]
    [InlineData("galileo", "Jupiter", "Entering the atmosphere")]
    public void TheWholeMapIsThereAtTheGround(string id, string world, string name) => TestWindow.Run(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        using var w = new TestWindow().Load();
        w.Vm.Missions.StartCommand.Execute(m);
        w.Vm.Missions.GoToEventCommand.Execute(m.Events.Single(e => e.Name == name));
        w.Seconds(8);
        w.Vm.Clock.IsRunning = false;
        Assert.Equal(4096, WidthAfterWaiting(w, w.Vm.System!.Find(world)!));
    });

    private int WidthAfterWaiting(TestWindow w, Core.Bodies.CelestialBody body)
    {
        for (int k = 0; k < 100 && w.Controller.MapWidthShown(body) < 4096; k++) // at most 5 seconds of frames, and as much time for the map to load
        {
            w.Seconds(0.05);
#if !NEW_APP
            Thread.Sleep(50);
            TestWindow.Pump(DispatcherPriority.Background);
#endif
        }
        var eye = w.Viewport.Camera!.Position;
        var center = w.Controller.Center!.Position;
        double km = (center + new AstroCore.Astronomy.Vector3d(eye.X, eye.Y, eye.Z) - body.Position).Length * 149_597_870.7;
        output.WriteLine($"{body.Name}: map {w.Controller.MapWidthShown(body)} wide, camera {km:N0} km from the middle, {km / body.RadiusKm:F2} radii");
        return w.Controller.MapWidthShown(body);
    }
}
