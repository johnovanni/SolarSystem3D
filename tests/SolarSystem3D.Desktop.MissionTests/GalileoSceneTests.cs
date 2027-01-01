using System.Windows;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>Galileo and its probe with the app's own scene and camera: what the user would see, frame by frame.</summary>
public class GalileoSceneTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;
    private static readonly Mission Galileo = MissionCatalog.All.Single(m => m.Id == "galileo");
    private static readonly MissionCraft Orbiter = Galileo.CraftFor("galileo"), Probe = Galileo.CraftFor("galileo-probe");
    private const string RidesOnGalileo = "The probe rides on Galileo until July 13, 1995.";

    private static DateTime Utc(int year, int month = 1, int day = 1, int hour = 0, int minute = 0) => new(year, month, day, hour, minute, 0, DateTimeKind.Utc);
    private static MissionEvent Named(string name) => Galileo.Events.Single(e => e.Name == name);

    private static double FromMiddle(TestScene s, Vector3d position)
    {
        var origin = s.Controller.Center!.Position;
        var to = new Point3D(position.X - origin.X, position.Y - origin.Y, position.Z - origin.Z) - s.Camera.Position;
        return Vector3D.AngleBetween(to, s.Camera.LookDirection);
    }

    /// <summary>Riding along at an event, with the clock stopped there and the names on the view.</summary>
    private static TestScene At(string name)
    {
        var s = new TestScene(names: true);
        s.Missions.StartCommand.Execute(Galileo);
        s.Vm.Clock.IsRunning = false;
        s.Missions.GoToEventCommand.Execute(Named(name));
        s.Seconds(2);
        return s;
    }

    private static void Set(TestScene s, DateTime utc, double seconds = 2)
    {
        s.Vm.Clock.Utc = utc;
        s.Seconds(seconds);
    }

    // ------------------------------------------------------------------ the asteroids and the moons

    /// <summary>"Galileo path appears to drift until it passes through Callisto" (the owner, 2026-12-31): near a moon the line is as seen from the moon, and the panel says so.</summary>
    [Theory]
    [InlineData("Ganymede", -0.5)]
    [InlineData("Europa", 0.5)]
    [InlineData("Callisto", 3.8)]
    [InlineData("Io", 2)]
    [InlineData("Amalthea", 1)]
    public void NearAMoonThePathIsAsSeenFromTheMoon(string moon, double minutesLater) => TestApp.OnUiThread(() =>
    {
        var s = At(moon);
        Set(s, Named(moon).Utc.AddMinutes(minutesLater));
        Assert.Equal("Path shown as seen from " + moon, s.Missions.PathNote);
        var body = s.System.Body(Named(moon).LookAtBodyId!);
        double radius = body.RadiusKm;
        var center = body.Position - s.Controller.Center!.Position;
        double least = double.PositiveInfinity;
        foreach (var points in new[] { s.Controller.MissionLines.PastPoints, s.Controller.MissionLines.FuturePoints })
            for (int k = 0; k + 1 < points.Count; k += 2)
            {
                Vector3d a = new Vector3d(points[k].X, points[k].Y, points[k].Z) - center, along = new Vector3d(points[k + 1].X, points[k + 1].Y, points[k + 1].Z) - center - a;
                double part = along.LengthSquared > 0 ? Math.Clamp(-Vector3d.Dot(a, along) / along.LengthSquared, 0, 1) : 0;
                least = Math.Min(least, (a + along * part).Length * AuKm);
            }
        output.WriteLine($"{moon}: the line is at least {least:F0} km from its center; its radius is {radius:F0}");
        Assert.True(least > radius * 1.01);

        Set(s, Named(moon).Utc.AddDays(-1.5));
        Assert.Equal("Path shown as seen from Jupiter", s.Missions.PathNote);
    });

    /// <summary>On Auto the flight past each asteroid is slow enough for the camera to keep it in view from half an hour before until half an hour after, with its name.</summary>
    [Theory]
    [InlineData("Gaspra", "20000951", "951 Gaspra")]
    [InlineData("Ida", "20000243", "243 Ida")]
    public void TheAsteroidsStayInViewAllTheWayPast(string name, string id, string label) => TestApp.OnUiThread(() =>
    {
        var s = At(name);
        s.Vm.Display.ShowAsteroids = s.Vm.Display.LabelAsteroids = false;
        s.Seconds(1);
        var (e, asteroid) = (Named(name).Utc, s.System.Body(id));
        Assert.InRange(FromMiddle(s, asteroid.Position), 0.2, 10);
        Assert.Contains(label, s.Controller.Labels);
        var shown = s.Controller.AsteroidShown(asteroid);
        Assert.True(shown.Ball != shown.Dot);
        Assert.Equal(id, s.Controller.PathSeenFrom);

        Set(s, e.AddMinutes(-30));
        s.Vm.Clock.IsRunning = true;
        double farthest = 0, seconds = 0;
        for (; s.Vm.Clock.Utc < e.AddMinutes(30); seconds += 0.05)
        {
            s.Frame(0.05);
            farthest = Math.Max(farthest, FromMiddle(s, asteroid.Position));
        }
        output.WriteLine($"{name}: {seconds:F0} s, at most {farthest:F1} degrees from the middle");
        Assert.InRange(farthest, 0, 20); // the view is 22.5 degrees from the middle to its side
        Assert.InRange(seconds, 20, 40);
    });

    [Fact]
    public void EveryMoonEventHasItsMoonInView() => TestApp.OnUiThread(() =>
    {
        var s = At("Launch");
        var moons = Galileo.Events.Where(e => e.LookAtBodyId is "501" or "502" or "503" or "504" or "505").ToList();
        Assert.Equal(5, moons.Count);
        foreach (var e in moons)
        {
            s.Missions.GoToEventCommand.Execute(e);
            s.Seconds(2);
            var moon = s.System.Body(e.LookAtBodyId!);
            output.WriteLine($"{e.Name}: {FromMiddle(s, moon.Position):F1} degrees from the middle");
            Assert.Equal(e.Name, moon.Name);
            Assert.InRange(FromMiddle(s, moon.Position), 0.2, 15);
            Assert.Contains(moon.Name, s.Controller.Labels);
            Assert.NotNull(s.Controller.CraftMarker);
        }
    });

    // ------------------------------------------------------------------ the probe

    /// <summary>
    /// On the whole way down the probe's marker shows, also below Jupiter's cloud tops, where it is just inside the globe as drawn: there a note says so. No landing place is marked, the path
    /// turns with Jupiter, and the facts say how deep it is. With "Body size" 50 the probe is deep inside the enlarged Jupiter, and the usual note says that.
    /// </summary>
    [Fact]
    public void TheProbesMarkerShowsBelowTheCloudTops() => TestApp.OnUiThread(() =>
    {
        var s = At("Entering the atmosphere");
        Assert.Equal("Galileo probe", s.Missions.Craft!.Name);
        DateTime entry = Named("Entering the atmosphere").Utc, opens = Named("Parachute").Utc, last = Named("Last data").Utc;
        foreach (var (utc, below) in new[] { (entry, false), (opens, false), (opens.AddMinutes(3), false), (opens.AddMinutes(10), true), (opens.AddMinutes(30), true), (last, true) })
        {
            Set(s, utc);
            Assert.True(s.Controller.CraftMarker is not null, $"no marker at {utc:HH:mm:ss}");
            var (from, look) = (s.Camera.Position, s.Camera.LookDirection);
            for (double nearer = 0.9; nearer > 0.65; nearer -= 0.1) // also from nearer by, where the cloud tops straight above it are out of the view
            {
                (s.Camera.Position, s.Camera.LookDirection) = ((Point3D)((Vector3D)from * nearer), look * nearer);
                s.Controller.RefreshNow();
                Assert.True(s.Controller.CraftMarker is not null, $"no marker at {utc:HH:mm:ss}, from {nearer:F1} of the way");
            }
            s.Missions.RideAlongCommand.Execute(null);
            s.Seconds(2);
            Assert.Equal(below ? "The probe is below the cloud tops" : "", s.Missions.DepthNote);
            Assert.True(s.Missions.HasNotes);
            Assert.Null(s.Controller.LandingPlaceMarker);
            Assert.Equal(("599", "Path shown turning with Jupiter"), (s.Controller.PathSeenFrom, s.Missions.PathNote));
            Assert.Contains(s.Vm.InfoRows, r => r.Label == "Height" && r.Value.Contains(below ? " km below the cloud tops" : " km above the cloud tops", StringComparison.Ordinal));
            Assert.DoesNotContain(s.Vm.InfoRows, r => r.Label.Contains("landing", StringComparison.OrdinalIgnoreCase));
            Assert.True(FromMiddle(s, s.Missions.Craft.Position) < 1e-6);
        }

        s.Vm.Display.BodyScale = 50;
        s.Seconds(2);
        Assert.Equal("Planets and moons are drawn 50 times too large, so the spacecraft can look inside them", s.Missions.SizeNote);
        s.Vm.Display.BodyScale = 1;
        s.Seconds(2);
        Assert.NotNull(s.Controller.CraftMarker);

        // From the other side of Jupiter it is hidden.
        s.Vm.GoToCommand.Execute("Jupiter");
        s.Settle();
        var away = s.ScenePoint(s.System.Find("Jupiter")!) - s.ScenePoint(s.Missions.Craft);
        away *= 5;
        (s.Camera.Position, s.Camera.LookDirection) = ((Point3D)away, -away);
        s.Controller.RefreshNow();
        Assert.Null(s.Controller.CraftMarker);
    });

    /// <summary>
    /// Without ground nothing stops: on Auto the clock runs on from the probe's last data. Its marker goes there, the panel says what became of it, Jupiter stays in view, and the view
    /// goes to Galileo as the clock comes near its burn into orbit. In every frame the view turns at most 40 degrees a second.
    /// </summary>
    [Fact]
    public void NoStopAndNoPinWithoutGround() => TestApp.OnUiThread(() =>
    {
        var s = At("Last data");
        var jupiter = s.System.Find("Jupiter")!;
        s.Vm.Clock.IsRunning = true;
        var look = s.Camera.LookDirection;
        double seconds = 0, fastest = 0;
        bool ended = false;
        while (s.Vm.Clock.Utc < Named("Arrival at Jupiter").Utc.AddMinutes(1) && seconds < 120)
        {
            s.Frame();
            seconds += 1 / 30.0;
            Assert.True(s.Vm.Clock.IsRunning, $"stopped at {s.Vm.Clock.Utc:u}");
            Assert.Null(s.Controller.LandingPlaceMarker);
            fastest = Math.Max(fastest, Vector3D.AngleBetween(look, s.Camera.LookDirection) * 30);
            look = s.Camera.LookDirection;
            if (s.Missions.Craft!.Name != "Galileo probe" || s.Vm.Clock.Utc <= Probe.EndUtc) continue;
            ended = true;
            Assert.Equal((MissionState.AfterEnd, Named("Last data").Message), (s.Missions.State, s.Missions.Message!.Text)); // it stays, to be read
            Assert.Null(s.Controller.CraftMarker);
            Assert.Equal("", s.Missions.DepthNote);
            Assert.True(FromMiddle(s, jupiter.Position) < 90, $"Jupiter is behind the camera at {s.Vm.Clock.Utc:u}");
        }
        output.WriteLine($"{seconds:F1} s from the last data to the burn; the view turns at most {fastest:F1} degrees a second");
        Assert.True(ended);
        Assert.True(fastest < 40.01);
        Assert.Equal(("Galileo", MissionState.Flying, "Arrival at Jupiter"), (s.Missions.Craft!.Name, s.Missions.State, s.Missions.Message!.Title));
    });

    /// <summary>
    /// The two buttons in every state: Galileo followed in 1994, when the probe is greyed and the panel says why, and before the launch, when it is greyed with no reason; the coast, the fall,
    /// and years after the last data, when the probe can still be chosen, the panel says what became of it, and Jupiter is in view.
    /// </summary>
    [Fact]
    public void TheGalileoButtonsInEveryState() => TestApp.OnUiThread(() =>
    {
        var s = At("Earth");
        var choices = s.Missions.CraftChoices;
        Assert.Equal(["✓ Galileo", "Galileo probe"], choices.Select(c => c.Text));
        Assert.Equal(["Probe: Release", "Probe: Entering the atmosphere", "Probe: Parachute", "Probe: Last data"], // short, so that the bar keeps its height
            s.Missions.Timeline.Where(r => r.Event.CraftId == "galileo-probe").Select(r => r.Name));
        foreach (var (utc, note, spoken) in new[] { (Utc(1960), "", "Galileo probe"), (Utc(1994, 6), RidesOnGalileo, "Galileo probe, rides on Galileo until July 13, 1995") })
        {
            Set(s, utc);
            s.Missions.FollowCraftCommand.Execute(Probe); // a press does nothing
            Assert.Equal((Orbiter, false, note, spoken), (s.Missions.Session.Following, choices[1].CanFollow, s.Missions.CraftNote, choices[1].SpokenName));
        }
        foreach (var (utc, state) in new[] { (Utc(1995, 10), MissionState.Flying), (Utc(1995, 12, 7, 22, 30), MissionState.Flying), (Utc(1999, 3), MissionState.AfterEnd) })
        {
            Set(s, utc);
            s.Missions.FollowCraftCommand.Execute(Probe);
            s.Seconds(6);
            Assert.Equal((Probe, state, ""), (s.Missions.Session.Following, s.Missions.State, s.Missions.CraftNote));
            Assert.Equal(["Galileo", "✓ Galileo probe"], choices.Select(c => c.Text));
            Assert.Equal(state == MissionState.Flying, s.Controller.CraftMarker is not null);
            if (utc.Year == 1999)
            {
                Assert.Equal(Probe.EndNote, s.Missions.Message!.Text);
                var jupiter = s.System.Find("Jupiter")!;
                double km = (s.Camera.Position - s.ScenePoint(jupiter)).Length * AuKm;
                output.WriteLine($"Years later the camera is {km:N0} km from Jupiter, {FromMiddle(s, jupiter.Position):F1} degrees from the middle");
                Assert.InRange(km, 71_492 * 1.5, 71_492 * 12);
                Assert.InRange(FromMiddle(s, jupiter.Position), 0, 20);
            }
            s.Missions.FollowCraftCommand.Execute(Orbiter);
            s.Seconds(2);
            Assert.Equal((Orbiter, MissionState.Flying), (s.Missions.Session.Following, s.Missions.State));
        }
    });

    /// <summary>
    /// Backwards over the entry and over the release: the marker is never gone while the probe flies, the view turns at most 40 degrees a second, and at the release the view goes to Galileo,
    /// which the probe goes back into.
    /// </summary>
    [Fact]
    public void RunningBackwardsOverTheEntryAndTheRelease() => TestApp.OnUiThread(() =>
    {
        foreach (var (name, minutes) in new[] { ("Entering the atmosphere", 4), ("Release", 30) })
        {
            var s = At(name);
            var at = Named(name).Utc;
            s.Vm.Clock.IsRunning = true;
            while (s.Vm.Clock.Utc < at.AddMinutes(minutes)) s.Frame();
            s.Vm.Clock.IsReversed = true;
            s.Seconds(0.5);
            var look = s.Camera.LookDirection;
            double fastest = 0, seconds = 0;
            while (s.Vm.Clock.Utc > at.AddMinutes(-minutes) && seconds < 60)
            {
                s.Frame();
                seconds += 1 / 30.0;
                fastest = Math.Max(fastest, Vector3D.AngleBetween(look, s.Camera.LookDirection) * 30);
                look = s.Camera.LookDirection;
                Assert.True(s.Controller.CraftMarker is not null || s.Controller.OtherCraftMarkers.Count > 0, $"no craft in view at {s.Vm.Clock.Utc:HH:mm:ss}");
            }
            output.WriteLine($"{name}: {seconds:F0} s, the view turns at most {fastest:F1} degrees a second");
            Assert.True(fastest < 40.01, $"{name}: {fastest:F1} degrees a second");
            Assert.Equal(name == "Release" ? "Galileo" : "Galileo probe", s.Missions.Craft!.Name);
        }
    });

    /// <summary>
    /// With the clock stopped the camera comes to rest at every event, and on the dates at which a snapshot once waited for it in vain. It comes ever closer to its place, by less and less, and on some
    /// dates the last digits go on changing for good, as each view is worked out from the one before. But nothing moves that could be seen: within 20 seconds it is less than a billionth of the view in each of
    /// ten frames, which a snapshot counts as standing still, and then at most 20 billionths, under a 20,000th of a pixel, in the next two seconds.
    /// </summary>
    [Fact]
    public void WithTheClockStoppedTheCameraComesToRest() => TestApp.OnUiThread(() =>
    {
        var s = At("Launch");
        double longest = 0, drift = 0;
        int moving = 0, dates = 0;
        void Rests(string what)
        {
            (Point3D Position, Vector3D Look, Vector3D Up) View() => (s.Camera.Position, s.Camera.LookDirection, s.Camera.UpDirection);
            double Off((Point3D Position, Vector3D Look, Vector3D Up) a, (Point3D Position, Vector3D Look, Vector3D Up) b) =>
                Math.Max((a.Position - b.Position).Length / a.Look.Length, Math.Max((a.Look - b.Look).Length / a.Look.Length, (a.Up - b.Up).Length));
            double Step()
            {
                var before = View();
                s.Frame();
                return Off(View(), before);
            }
            int frames = 0;
            for (int still = 0; still < 10 && frames < 600; frames++) still = Step() < 1e-9 && !s.Controller.Missions.IsFlying ? still + 1 : 0;
            var rest = View();
            double most = Enumerable.Range(0, 60).Max(_ => Step()), off = Off(rest, View());
            (longest, drift) = (Math.Max(longest, frames / 30.0), Math.Max(drift, off));
            dates++;
            if (most > 0) moving++;
            if (most > 0) output.WriteLine($"{what}: at rest after {frames / 30.0:F1} s, then {most:E1} of the view in a frame, {off:E1} in 60");
            Assert.True(frames < 600 && most < 1e-9 && off < 2e-8, $"{what}: after {frames / 30.0:F1} s the camera moves by {most:E1} of the view in a frame, and {off:E1} in 60");
        }
        foreach (var m in MissionCatalog.All)
        {
            s.Missions.StartCommand.Execute(m);
            s.Vm.Clock.IsRunning = false;
            foreach (var e in m.Events)
            {
                s.Missions.GoToEventCommand.Execute(e);
                Rests($"{m.Name}, {e.Name}");
            }
        }
        s.Missions.StartCommand.Execute(Galileo);
        s.Vm.Clock.IsRunning = false;
        foreach (var (utc, craft) in new[] { (Utc(1995, 10), Probe), (Utc(1999, 3), Probe), (Utc(2001, 5, 25, 11, 24), Orbiter) })
        {
            s.Vm.Clock.Utc = utc;
            s.Missions.FollowCraftCommand.Execute(craft);
            s.Missions.RideAlongCommand.Execute(null);
            Rests($"{craft.Name}, {utc:u}");
        }
        output.WriteLine($"{moving} of {dates} dates where the last digits change; at rest after at most {longest:F1} s, then at most {drift:E1} of the view in 60 frames");
    });

    // ------------------------------------------------------------------ the last days, and the speed

    /// <summary>In its last eight days Galileo's line is dashed, with its own sentence in the facts. At the end its marker goes, and Jupiter stays in view.</summary>
    [Fact]
    public void TheLastEightDaysAreDashed() => TestApp.OnUiThread(() =>
    {
        var s = At("Amalthea");
        Set(s, Utc(2003, 9, 15));
        int dashes = Gaps(s.Controller.MissionLines.FuturePoints);
        output.WriteLine($"{dashes} gaps ahead on September 15, 2003");
        Assert.True(dashes > 3);
        Assert.Contains(s.Vm.InfoRows, r => r.Label == "Path" && r.Value == "Predicted");
        Assert.Contains(s.Vm.InfoRows, r => r.Label == "Accuracy" && r.Value.StartsWith("The navigation team's forecast", StringComparison.Ordinal));

        s.Missions.GoToEventCommand.Execute(Named("The end"));
        s.Vm.Clock.IsRunning = true;
        for (int k = 0; k < 900 && s.Vm.Clock.IsRunning; k++) s.Frame();
        Assert.Equal(Orbiter.EndUtc, s.Vm.Clock.Utc);
        s.Seconds(3);
        Assert.Null(s.Controller.CraftMarker);
        Assert.Equal(Orbiter.EndNote, s.Missions.Message!.Text);
        Assert.InRange(FromMiddle(s, s.System.Find("Jupiter")!.Position), 0, 20);
    });

    private static int Gaps(Point3DCollection points)
    {
        int gaps = 0;
        for (int k = 1; k + 1 < points.Count; k += 2)
            if ((points[k + 1] - points[k]).Length > 1e-3 * (points[k] - points[k - 1]).Length) gaps++;
        return gaps;
    }

    /// <summary>
    /// Riding along between the planets, with eight years at Jupiter ahead in the line: the app's own work for a frame is at most 1.5 times Voyager 2's cruise in the same scene, as for Cassini, or a millisecond more.
    /// And once the years in orbit are ready, none of the first frames at a new date takes over a tenth of a second.
    /// </summary>
    [Fact]
    public void GalileosCruiseIsAsQuickAsVoyagers() => TestApp.OnUiThread(() =>
    {
        foreach (var at in new[] { Utc(1990, 6), Utc(1991, 4), Utc(1992, 7), Utc(1994, 2), Utc(1995, 3) })
        {
            var r = BesideVoyager.Of(Galileo, at);
            output.WriteLine($"{at:yyyy-MM}: {r.Ms:F2} ms, Voyager 2 {r.VoyagerMs:F2} ms, {r.Times:F2} times; the slowest of the first frames {r.Slowest:F1} ms");
            Assert.True(r.Slowest < 100, $"{at:yyyy-MM}: one of the first frames took {r.Slowest:F0} ms");
            Assert.True(r.IsAsQuick, $"{at:yyyy-MM}: {r.Ms:F2} ms against {r.VoyagerMs:F2} ms for Voyager 2");
        }
    });
}
