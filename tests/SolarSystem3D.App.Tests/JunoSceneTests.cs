using System.Diagnostics;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>Juno with the app's own scene and camera: what the user would see, frame by frame.</summary>
public class JunoSceneTests(ITestOutputHelper output)
{
    private static readonly Mission Juno = MissionCatalog.All.Single(m => m.Id == "juno");

    private static DateTime Utc(int year, int month = 1, int day = 1) => new(year, month, day, 0, 0, 0, DateTimeKind.Utc);
    private static MissionEvent Named(string name) => Juno.Events.Single(e => e.Name == name);
    private static Vector3d V(Point3D p) => new(p.X, p.Y, p.Z);

    private static double FromMiddle(TestScene s, Vector3d position)
    {
        var origin = s.Controller.Center!.Position;
        return Vector3D.AngleBetween(new Point3D(position.X - origin.X, position.Y - origin.Y, position.Z - origin.Z) - s.Camera.Position, s.Camera.LookDirection);
    }

    private static TestScene Started(Mission mission)
    {
        var s = new TestScene(names: true);
        s.Missions.StartCommand.Execute(mission);
        s.Vm.Clock.IsRunning = false;
        Assert.True(SpinWait.SpinUntil(() => s.Controller.Missions.OrbitsFound.IsCompleted, TimeSpan.FromSeconds(60)), "the background work did not finish");
        return s;
    }

    private static void Set(TestScene s, DateTime utc)
    {
        s.Vm.Clock.Utc = utc;
        s.Seconds(2);
    }

    [Fact]
    public void EveryEventHasItsBodyInView() => TestApp.OnUiThread(() =>
    {
        var s = Started(Juno);
        foreach (var e in Juno.Events.Skip(1))
        {
            s.Missions.GoToEventCommand.Execute(e);
            s.Seconds(2);
            var body = s.System.Body(e.LookAtBodyId!);
            output.WriteLine($"{e.Name}: {body.Name} {FromMiddle(s, body.Position):F1} degrees from the middle");
            Assert.InRange(FromMiddle(s, body.Position), 0, 20);
            Assert.NotNull(s.Controller.CraftMarker);
            Assert.Equal(e.Message, s.Missions.Message!.Text);
        }
    });

    /// <summary>
    /// Juno still flies, so the button Now is for it: the marker shows, with Jupiter in view, the orbits around it in dashes, and the facts say that it is JPL's forecast.
    /// </summary>
    [Fact]
    public void PressingNowShowsJunoInItsOrbit() => TestApp.OnUiThread(() =>
    {
        var s = Started(Juno);
        Set(s, Utc(2016));
        s.Vm.NowCommand.Execute(null); // the computer's own clock
        s.Vm.Clock.IsRunning = false;
        if (s.Vm.Clock.Utc < Utc(2026, 12, 1) || s.Vm.Clock.Utc >= Juno.EndUtc) s.Vm.Clock.Utc = Utc(2026, 12, 18); // whenever the test runs
        s.Seconds(2);
        Assert.NotNull(s.Controller.CraftMarker);
        Assert.InRange(FromMiddle(s, s.System.Find("Jupiter")!.Position), 0, 20);
        Assert.Equal("599", s.Controller.PathSeenFrom);
        Assert.Contains(s.Vm.InfoRows, r => r.Label == "Path" && r.Value == "Predicted");
        var ahead = s.Controller.MissionLines.FuturePoints;
        Assert.Contains(Enumerable.Range(0, ahead.Count / 2 - 1), k => ahead[2 * k + 1] != ahead[2 * k + 2]);
    });

    /// <summary>The clock stops where JPL's plan ends. The marker goes and the message says why; so it is on a later date typed in.</summary>
    [Fact]
    public void AtTheEndOfThePlanTheMessageSaysWhy() => TestApp.OnUiThread(() =>
    {
        var s = Started(Juno);
        Set(s, Juno.EndUtc.AddDays(-2));
        Assert.NotNull(s.Controller.CraftMarker);
        s.Vm.Clock.IsRunning = true;
        for (int k = 0; k < 900 && s.Vm.Clock.IsRunning; k++) s.Frame();
        Assert.Equal(Juno.EndUtc, s.Vm.Clock.Utc);
        foreach (var utc in new[] { Juno.EndUtc, Utc(2031, 5) })
        {
            Set(s, utc);
            Assert.Null(s.Controller.CraftMarker);
            Assert.Equal(Juno.Main.EndNote, s.Missions.Message!.Text);
        }
    });

    /// <summary>
    /// The whole path at Jupiter: all of some 110 orbits, the tracked ones solid and those of the forecast dashed. The dashes have gaps of 4 pixels and more, and everything is in view.
    /// </summary>
    [Fact]
    public void WholePathAtJupiterHasEveryOrbit() => TestApp.OnUiThread(() =>
    {
        var s = Started(Juno);
        Set(s, Utc(2026, 12, 18));
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(3);
        Assert.Equal("Jupiter", s.Vm.FocusName);
        var lines = s.Controller.MissionLines;
        Assert.False(lines.HasMoreToDraw);
        var track = s.Missions.MainCraft!.Track;
        var stay = track.Stretches.Where(t => t.CenterId == "599").ToList();
        double forecast = stay[^1].Start;
        var apoapses = track.ApoapsesIn((stay[0].Start, stay[^1].End));
        var (solid, dashes) = (lines.OrbitPoints.Select(V).ToList(), lines.OrbitDashPoints);
        output.WriteLine($"{apoapses.Count} farthest points; {solid.Count / 2:N0} solid pieces, {dashes.Count / 2:N0} of dashes");
        Assert.Equal(109, apoapses.Count);
        Assert.Equal(19, apoapses.Count(a => a > forecast));
        foreach (double jd in apoapses)
        {
            var at = track.RelativeAt(jd);
            double nearest = jd < forecast ? solid.Min(p => (p - at).Length) : dashes.Min(p => (V(p) - at).Length);
            Assert.True(nearest < 0.05 * at.Length, $"no line near the farthest point of {jd:F1}: {nearest / at.Length:P0}");
        }
        Assert.True((solid[^1] - track.RelativeAt(forecast)).Length < 1e-8, "the solid lines do not end where the forecast starts");

        var proj = new Projector(s.Camera, 1150, 760);
        int gaps = 0;
        for (int k = 0; k + 1 < dashes.Count; k += 2)
        {
            Assert.True(proj.TryProject(dashes[k], out var a) && a.X is > 0 and < 1150 && a.Y is > 0 and < 760);
            if (k == 0 || dashes[k - 1] == dashes[k]) continue;
            Assert.True(proj.TryProject(dashes[k - 1], out var before));
            Assert.True((a - before).Length >= 4, $"a gap of {(a - before).Length:F1} pixels");
            gaps++;
        }
        output.WriteLine($"{gaps} gaps");
        Assert.True(gaps > 300);
    });

    /// <summary>
    /// The way into the years at Jupiter in the view of the whole path, the button for it there, and a zoom among the dashed orbits: no frame of the app's own work takes over a tenth of a second.
    /// </summary>
    [Fact]
    public void WholePathAtJupiterDoesNotStall() => TestApp.OnUiThread(() =>
    {
        var s = Started(Juno);
        double Worst(string what, IEnumerable<Action> steps)
        {
            double worst = 0;
            foreach (var step in steps)
            {
                var watch = Stopwatch.StartNew();
                step();
                worst = Math.Max(worst, watch.Elapsed.TotalMilliseconds);
            }
            output.WriteLine($"{what}: at most {worst:F0} ms");
            return worst;
        }
        IEnumerable<Action> RunUntil(DateTime end)
        {
            while (s.Vm.Clock.Utc < end) yield return () => s.Frame();
        }

        Set(s, Named("Arrival at Jupiter").Utc.AddDays(-40));
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(2);
        s.Vm.Clock.IsRunning = true;
        double into = Worst("Running into the orbits", RunUntil(Named("Arrival at Jupiter").Utc.AddDays(60)));
        s.Vm.Clock.IsRunning = false;
        Assert.Equal("Jupiter", s.Vm.FocusName);
        // The view has turned to the side of the orbits by itself, as it would be from the button.
        var look = s.Camera.LookDirection;
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(3);
        output.WriteLine($"{Vector3D.AngleBetween(look, s.Camera.LookDirection):F2} degrees between the two views");
        Assert.True(Vector3D.AngleBetween(look, s.Camera.LookDirection) < 0.5);

        s.Missions.RideAlongCommand.Execute(null);
        Set(s, Utc(2027, 11, 7));
        double button = Worst("Whole path", Enumerable.Repeat<Action>(() => s.Frame(), 90).Prepend(() => s.Missions.WholePathCommand.Execute(null)));
        double zoom = Worst("Zooming in", Enumerable.Repeat<Action>(() =>
        {
            (s.Camera.Position, s.Camera.LookDirection) = ((Point3D)((Vector3D)s.Camera.Position * 0.95), s.Camera.LookDirection * 0.95);
            s.Controller.RefreshNow();
            s.Frame();
        }, 60));
        Assert.True(Math.Max(into, Math.Max(button, zoom)) < 100, $"{into:F0}, {button:F0}, {zoom:F0} ms");
    });

    /// <summary>
    /// Riding along between the planets, with twelve years at Jupiter ahead in the line, and in orbit, tracked and dashed: the app's own work for a frame is at most 1.5 times
    /// Voyager 2's cruise in the same scene.
    /// </summary>
    [Fact]
    public void JunosCruiseIsAsQuickAsVoyagers() => TestApp.OnUiThread(() =>
    {
        double Median(Mission m, DateTime at)
        {
            var s = Started(m);
            Set(s, at);
            s.Vm.Clock.IsRunning = true;
            s.Frames(20);
            var times = new List<double>();
            for (int k = 0; k < 150; k++)
            {
                var watch = Stopwatch.StartNew();
                s.Frame();
                times.Add(watch.Elapsed.TotalMilliseconds);
            }
            times.Sort();
            return times[times.Count / 2];
        }
        var voyager2 = MissionCatalog.All.Single(m => m.Id == "voyager-2");
        double usual = new[] { 0, 1, 2 }.Min(_ => Median(voyager2, Utc(1983, 6))); // the least of three: whatever else the computer does only adds to it
        foreach (var at in new[] { Utc(2012, 3), Utc(2014, 6), Utc(2016, 2), Utc(2019, 6), Utc(2025, 5), Utc(2026, 12, 18), Utc(2028, 3) })
        {
            double ms = new[] { 0, 1, 2 }.Min(_ => Median(Juno, at));
            output.WriteLine($"{at:yyyy-MM}: {ms:F2} ms, Voyager 2 {usual:F2} ms");
            Assert.True(ms <= 1.5 * usual + 1, $"{at:yyyy-MM}: {ms:F2} ms against {usual:F2} ms for Voyager 2");
        }
    });
}
