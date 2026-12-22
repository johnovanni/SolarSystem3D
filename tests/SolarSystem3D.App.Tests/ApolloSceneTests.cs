using AstroCore.Astronomy;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// Apollo 11's docking in lunar orbit, with the app's own scene and camera (plan of stage 3D, Task 7): Eagle's ascent stage meets Columbia, and the view that followed the
/// ascent stage goes on with Columbia without a jump. Following Columbia, nothing changes.
/// </summary>
public class ApolloSceneTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "apollo11");
    private static DateTime Docking => M.Events.Single(e => e.Name == "Docking").Utc;

    /// <summary>Where the camera looks, from the Sun, in AU: the point it turns about, as the scene's center is the craft followed.</summary>
    private static Vector3d Aim(TestScene s)
    {
        var target = s.Camera.Position + s.Camera.LookDirection;
        return s.Controller.Center!.Position + new Vector3d(target.X, target.Y, target.Z);
    }

    /// <summary>
    /// Runs the clock over the docking at a minute a second, at a number of pictures a second, following one craft, and gives the camera's aim from Columbia at
    /// each picture, in km, with who is followed.
    /// </summary>
    private static List<(DateTime Utc, Vector3d FromColumbia, MissionCraft Followed)> OverTheDocking(string followed, int perSecond)
    {
        var s = new TestScene();
        s.Missions.StartCommand.Execute(M);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = Docking.AddMinutes(-3);
        s.Seconds(1);
        s.Missions.FollowCraftCommand.Execute(M.CraftFor(followed));
        s.Seconds(4);
        s.Settle();
        s.Vm.Clock.Rate = TimeRate.All.Single(r => r.Name == "1 minute / s");
        s.Vm.Clock.IsRunning = true;
        var columbia = Spacecraft.For(M.CraftFor("csm"), s.System);
        var seen = new List<(DateTime, Vector3d, MissionCraft)>();
        while (s.Vm.Clock.Utc < Docking.AddMinutes(2))
        {
            s.Frame(1.0 / perSecond);
            var jd = AstroTime.ToJulianDayTT(s.Vm.Clock.Utc);
            seen.Add((s.Vm.Clock.Utc, (Aim(s) - columbia.PositionAt(jd)) * AuKm, s.Missions.Session.Following!));
        }
        return seen;
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    public void FollowingTheAscentStageTheViewPassesToColumbiaAtTheDockingWithoutAJump(int perSecond) => TestApp.OnUiThread(() =>
    {
        var seen = OverTheDocking("ascent", perSecond);
        Assert.Equal("ascent", seen[0].Followed.Id);
        Assert.Equal("csm", seen[^1].Followed.Id);
        double largest = 0;
        for (int k = 1; k < seen.Count; k++)
        {
            double step = (seen[k].FromColumbia - seen[k - 1].FromColumbia).Length;
            largest = Math.Max(largest, step);
            Assert.True(step < 1, $"the aim jumps {step:F2} km at {seen[k].Utc:HH:mm:ss.fff}, following {seen[k].Followed.Name}");
        }
        output.WriteLine($"{seen.Count} pictures; the aim moves at most {largest * 1000:F0} m from one to the next, against Columbia");
    });

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    public void FollowingColumbiaNothingChangesAtTheDocking(int perSecond) => TestApp.OnUiThread(() =>
    {
        var seen = OverTheDocking("csm", perSecond);
        Assert.All(seen, p => Assert.Equal("csm", p.Followed.Id));
        double largest = 0;
        for (int k = 1; k < seen.Count; k++) largest = Math.Max(largest, (seen[k].FromColumbia - seen[k - 1].FromColumbia).Length);
        output.WriteLine($"the aim moves at most {largest * 1000:F0} m from one picture to the next, against Columbia");
        Assert.InRange(largest, 0, 1);
    });

    /// <summary>After the docking the ascent stage's button cannot be pressed, and says why.</summary>
    [Fact]
    public void DockedTheAscentStageButtonSaysWhy() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        s.Missions.StartCommand.Execute(M);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = Docking.AddMinutes(30);
        s.Seconds(1);
        var ascent = s.Missions.CraftChoices.Single(c => c.Craft.Id == "ascent");
        Assert.False(ascent.CanFollow);
        Assert.Equal("Eagle's ascent stage is docked with Columbia until 23:41 UTC on July 21, 1969.", ascent.Reason);
        Assert.Equal("Eagle's ascent stage is docked with Columbia until 23:41 UTC on July 21, 1969.", s.Missions.CraftNote);
    });
}
