using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>The whole path at a planet where some of the orbits are not tracked: they are dashed, beside the solid ones.</summary>
public class WholePathDashesTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;
    private static DateTime Utc(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Utc);
    private static Vector3d V(Point3D p) => new(p.X, p.Y, p.Z);

    /// <summary>A mission in the view of the whole path on a date, with the clock stopped.</summary>
    private static TestScene WholePath(string mission, DateTime utc)
    {
        var s = new TestScene();
        s.Missions.StartCommand.Execute(MissionCatalog.All.Single(m => m.Id == mission));
        s.Vm.Clock.IsRunning = false;
        Assert.True(SpinWait.SpinUntil(() => s.Controller.Missions.OrbitsFound.IsCompleted, TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.Utc = utc;
        s.Seconds(1);
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(2);
        return s;
    }

    /// <summary>Galileo's last eight days are the navigation team's forecast: in the whole path at Jupiter they are dashes, down to the end, thin and bright.</summary>
    [Fact]
    public void GalileosLastEightDaysAreDashed() => TestApp.OnUiThread(() =>
    {
        var s = WholePath("galileo", Utc(2003, 9, 17));
        Assert.Equal("Jupiter", s.Vm.FocusName);
        var lines = s.Controller.MissionLines;
        var track = s.Missions.MainCraft!.Track;
        var forecast = track.Stretches.Single(t => t.Label == PathLabel.Predicted);
        Vector3d start = track.RelativeAt(forecast.Start), end = track.RelativeAt(forecast.End);
        var dashes = lines.OrbitDashPoints;
        output.WriteLine($"{lines.OrbitPoints.Count / 2:N0} solid pieces, {dashes.Count / 2} of dashes, {lines.PastPoints.Count / 2} bright");
        Assert.True((V(lines.OrbitPoints[^1]) - start).Length * AuKm < 1, "the solid line does not end where the forecast starts");

        // Dashes on the path between there and the end, with gaps as wide as everywhere.
        Assert.True(dashes.Count >= 10);
        Assert.True((V(dashes[0]) - start).Length < 0.2 * (end - start).Length);
        Assert.True((V(dashes[^1]) - end).Length < 0.2 * (end - start).Length);
        var proj = new Projector(s.Camera, 1150, 760);
        int gaps = 0;
        for (int k = 1; k + 1 < dashes.Count; k += 2)
        {
            if (dashes[k] == dashes[k + 1]) continue;
            Assert.True(proj.TryProject(dashes[k], out var a) && proj.TryProject(dashes[k + 1], out var b) && (a - b).Length >= 4);
            gaps++;
        }
        Assert.True(gaps >= 3, $"{gaps} gaps");

        // The bright orbit is the last one: solid as far as it is tracked, then the same dashes.
        var orbit = PathLines.OrbitAt(track, "599", s.System.JulianDateTT)!.Value;
        Assert.True(orbit.From < forecast.Start);
        Assert.Equal([.. PathLines.Orbits(track, "599", orbit.From, orbit.To, s.System.PositionAt), .. dashes.Select(V)], lines.PastPoints.Select(V));

        // Zooming in makes the dashes again, and leaving the view takes them away.
        s.Camera.Position = (Point3D)((Vector3D)s.Camera.Position * 0.5);
        s.Frame();
        s.Controller.RefreshNow();
        Assert.True(lines.OrbitDashPoints.Count > dashes.Count);
        s.Missions.RideAlongCommand.Execute(null);
        s.Seconds(2);
        Assert.Empty(lines.OrbitDashPoints);
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(2);
        Assert.NotEmpty(lines.OrbitDashPoints);
        s.Missions.LeaveCommand.Execute(null);
        Assert.Empty(lines.OrbitDashPoints);
    });

    /// <summary>All of Cassini's orbits are tracked: its whole path is as it was, with no dash, and the bright orbit is made of the solid pieces alone.</summary>
    [Fact]
    public void CassinisWholePathHasNoDashes() => TestApp.OnUiThread(() =>
    {
        var s = WholePath("cassini-huygens", Utc(2012, 3, 15));
        var lines = s.Controller.MissionLines;
        var track = s.Missions.MainCraft!.Track;
        var frame = new PathExtent(track, s.System.PositionAt).OrbitsAt(s.System.JulianDateTT)!;
        Assert.Empty(lines.OrbitDashPoints);
        Assert.Equal(PathLines.Orbits(track, "699", frame.ArrivalJd, frame.EndJd, s.System.PositionAt), lines.OrbitPoints.Select(V));
        var orbit = PathLines.OrbitAt(track, "699", s.System.JulianDateTT)!.Value;
        Assert.Equal(PathLines.Orbits(track, "699", orbit.From, orbit.To, s.System.PositionAt), lines.PastPoints.Select(V));
        var bright = lines.PastPoints;
        s.Camera.Position = (Point3D)((Vector3D)s.Camera.Position * 0.5);
        s.Frame();
        s.Controller.RefreshNow();
        Assert.Same(bright, lines.PastPoints); // not made again for the camera
    });
}
