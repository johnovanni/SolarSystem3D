using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>Missions with the app's own scene and camera: what the user would see, frame by frame.</summary>
public class MissionSceneTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;
    private static readonly Mission Voyager1 = MissionCatalog.All[0], Voyager2 = MissionCatalog.All[1];

    private static DateTime Utc(int year, int month = 1, int day = 1) => new(year, month, day, 0, 0, 0, DateTimeKind.Utc);
    private static MissionEvent Named(Mission m, string name) => m.Events.Single(e => e.Name == name);

    private static (Point3D, Vector3D, Vector3D) View(TestScene s) => (s.Camera.Position, s.Camera.LookDirection, s.Camera.UpDirection);

    /// <summary>The angle on screen between the middle of the view and a body.</summary>
    private static double FromMiddle(TestScene s, Vector3d position)
    {
        var origin = s.Controller.Center!.Position;
        var to = new Point3D(position.X - origin.X, position.Y - origin.Y, position.Z - origin.Z) - s.Camera.Position;
        return Vector3D.AngleBetween(to, s.Camera.LookDirection);
    }

    private static double DistanceKm(TestScene s) => ((Vector3D)s.Camera.Position).Length * AuKm;

    /// <summary>What a user's drag does: presses, turns the view, and lets go.</summary>
    private static void Drag(TestScene s, double degrees = 20)
    {
        s.Controller.Missions.Press();
        s.Controller.Missions.Drag();
        var m = new Matrix3D();
        m.Rotate(new Quaternion(new Vector3D(0, 0, 1), degrees));
        (s.Camera.Position, s.Camera.LookDirection, s.Camera.UpDirection) =
            (m.Transform(s.Camera.Position), m.Transform(s.Camera.LookDirection), m.Transform(s.Camera.UpDirection));
        s.Frame();
        s.Controller.Missions.Release();
    }

    private static TestScene Riding(Mission m, string? at = null)
    {
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        if (at is not null) s.Missions.GoToEventCommand.Execute(Named(m, at));
        s.Seconds(2);
        return s;
    }

    // ------------------------------------------------------------------ riding along

    [Fact]
    public void StartingFliesToTheCraftWithEarthBehindItAndTheClockWaits() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        s.Missions.StartCommand.Execute(Voyager1);
        s.Vm.Clock.IsRunning = true;
        var earth = s.System.Find("Earth")!;
        double waited = 0, toEarth = 0;
        for (; waited < 5 && s.Vm.Clock.Utc == Voyager1.Events[0].Utc; waited += 1 / 30.0)
        {
            toEarth = FromMiddle(s, earth.Position); // at the last frame before the clock starts
            s.Frame();
        }
        Assert.InRange(waited, 1.4, 1.7);
        Assert.True(s.Vm.Clock.IsRunning);
        Assert.InRange(toEarth, 1, 10);
        Assert.Same(s.Missions.Craft, s.Controller.Center);
        Assert.Equal("Voyager 1", s.Vm.FocusName);
        Assert.True(FromMiddle(s, s.Missions.Craft!.Position) < 1e-6);
        Assert.InRange(DistanceKm(s), 20_000, 30_000);
    });

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void EveryEventIsShownWithItsBodyInView(int mission) => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All[mission];
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        s.Vm.Clock.IsRunning = false;
        foreach (var e in m.Events)
        {
            s.Missions.GoToEventCommand.Execute(e);
            s.Seconds(2);
            var body = s.System.MajorBodies.Prepend(s.System.Sun).Single(b => b.Id == (e.LookAtBodyId ?? "10"));
            output.WriteLine($"{e.Name}: {DistanceKm(s):N0} km from the craft, {body.Name} {FromMiddle(s, body.Position):F1} degrees from the middle");
            Assert.Equal(e.Utc, s.Vm.Clock.Utc);
            Assert.True(FromMiddle(s, s.Missions.Craft!.Position) < 1e-6);
            Assert.InRange(FromMiddle(s, body.Position), 0.2, 10);
        }
    });

    /// <summary>From the launch past Triton at the automatic speed: the craft stays in the middle and the view turns at most 40 degrees a second.</summary>
    [Fact]
    public void RunningAMissionNeverJumps() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager2);
        var frames = new HashSet<string>();
        var last = View(s);
        double fastest = 0;
        while (s.Vm.Clock.Utc < Utc(1990))
        {
            s.Frame(0.1);
            var now = View(s);
            double turned = Vector3D.AngleBetween(last.Item2, now.Item2) * 10;
            fastest = Math.Max(fastest, turned);
            Assert.True(turned < 40.01, $"{turned:F1} degrees a second at {s.Vm.Clock.Utc:u}");
            Assert.InRange(now.Item2.Length / last.Item2.Length, 0.86, 1.17);
            Assert.True(FromMiddle(s, s.Missions.Craft!.Position) < 1e-6);
            Assert.Same(s.Missions.Craft, s.Controller.Center);
            frames.Add(s.Controller.PathSeenFrom ?? "");
            last = now;
        }
        Assert.True(frames.IsSupersetOf(["10", "599", "699", "799", "899"])); // it did change between the Sun and the planets
        Assert.InRange(fastest, 5, 40.01);
    });

    [Fact]
    public void ADragHandsTheCameraOverUntilTheNextEvent() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1);
        s.Vm.Clock.Utc = Named(Voyager1, "Jupiter").Utc.AddDays(-1);
        s.Frames(3);
        Drag(s);
        var left = View(s);
        while (s.Vm.Clock.Utc < Named(Voyager1, "Jupiter").Utc)
        {
            Assert.Equal(left, View(s));
            s.Frame();
        }
        s.Seconds(8); // the event is reached, so the planet comes back behind the craft
        Assert.NotEqual(left, View(s));
        Assert.InRange(FromMiddle(s, s.System.MajorBodies.Single(b => b.Id == s.Missions.Session.BodyToWatch(s.Vm.Clock.Utc)).Position), 0, 15);
    });

    /// <summary>The view cube, the arrow keys or a touch: whatever moves the camera, the turn does not fight it.</summary>
    [Fact]
    public void AnyOtherMoveHandsTheCameraOverToo() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1);
        s.Vm.Clock.Utc = Named(Voyager1, "Jupiter").Utc.AddDays(-1);
        s.Frames(3);
        s.Camera.Position += new Vector3D(1e-6, 0, 0);
        var left = View(s);
        s.Seconds(1);
        Assert.Equal(left, View(s));
    });

    [Fact]
    public void RideAlongTakesTheCameraBack() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1, "Jupiter");
        s.Vm.Clock.IsRunning = false;
        Drag(s, 120);
        s.Seconds(2);
        Assert.True(FromMiddle(s, s.System.Find("Jupiter")!.Position) > 30);
        s.Missions.RideAlongCommand.Execute(null);
        s.Seconds(2);
        Assert.InRange(FromMiddle(s, s.System.Find("Jupiter")!.Position), 1, 10);
    });

    [Fact]
    public void ADragStopsAFlightAtOnce() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        s.Missions.StartCommand.Execute(Voyager1);
        s.Seconds(0.5);
        Drag(s);
        var left = View(s);
        s.Seconds(1);
        Assert.Equal(left, View(s));
        Assert.True(s.Vm.Clock.Utc > Voyager1.Events[0].Utc); // the clock no longer waits
    });

    /// <summary>A click to select something is not a drag, even if the mouse turned the view by a hair.</summary>
    [Fact]
    public void AClickDoesNotHandTheCameraOver() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1);
        s.Vm.Clock.Utc = Named(Voyager1, "Jupiter").Utc.AddDays(-1);
        s.Seconds(0.2);
        s.Controller.Missions.Press();
        s.Camera.LookDirection += new Vector3D(1e-9, 0, 0);
        s.Controller.Missions.Release();
        var before = View(s);
        s.Seconds(1);
        Assert.NotEqual(before, View(s));
    });

    [Fact]
    public void TheWheelStopsTheTurnAndGoesNoCloserThan2000Km() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1);
        s.Vm.Clock.Utc = Named(Voyager1, "Jupiter").Utc.AddDays(-1);
        s.Frames(3);
        for (int k = 0; k < 200; k++) s.Controller.Wheel(120);
        s.Settle();
        Assert.Same(s.Missions.Craft, s.Controller.Center);
        Assert.Equal(2000, DistanceKm(s), 1.0);
        var left = View(s);
        s.Seconds(1);
        Assert.Equal(left, View(s));
        Assert.True(s.Missions.IsRideAlong);
    });

    [Fact]
    public void TheWheelDuringAFlightChangesWhereItEnds() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        s.Missions.StartCommand.Execute(Voyager1);
        s.Vm.Clock.IsRunning = false;
        s.Seconds(0.5);
        var before = DistanceKm(s);
        s.Controller.Wheel(-240);
        s.Frame();
        Assert.InRange(DistanceKm(s) / before, 0.5, 1.01);
        s.Seconds(2);
        Assert.Equal(24_224 / 0.88 / 0.88, DistanceKm(s), 20.0);
        Assert.True(FromMiddle(s, s.Missions.Craft!.Position) < 1e-6);
    });

    // ------------------------------------------------------------------ the clock edited by hand

    [Fact]
    public void BeforeThePathRideAlongShowsEarthAndComesBack() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1, "Saturn");
        s.Vm.Clock.IsRunning = false;
        foreach (var utc in new[] { Voyager1.LaunchUtc.AddMinutes(20), Utc(1960), Utc(1200) })
        {
            s.Vm.Clock.Utc = utc;
            s.Seconds(2);
            Assert.Equal("Earth", s.Controller.Center!.Name);
            Assert.Equal("Earth", s.Vm.FocusName);
            Assert.True(FromMiddle(s, s.System.Find("Earth")!.Position) < 1e-6);
            Assert.InRange(DistanceKm(s), 25_000, 40_000);
            Assert.True(s.Missions.IsRideAlong);
            Assert.Null(s.Controller.PathSeenFrom);

            // Neither the wheel nor "Center on it" goes to where the hidden craft is not.
            s.Controller.Wheel(120);
            s.Settle();
            s.Vm.CenterOnSelectedCommand.Execute(null);
            s.Seconds(2);
            Assert.Equal("Earth", s.Controller.Center!.Name);
        }
        s.Vm.Clock.Utc = Named(Voyager1, "Saturn").Utc;
        s.Seconds(2);
        Assert.Same(s.Missions.Craft, s.Controller.Center);
        Assert.Equal("Voyager 1", s.Vm.FocusName);
        Assert.InRange(FromMiddle(s, s.System.Find("Saturn")!.Position), 1, 10);
    });

    [Fact]
    public void RunningBackPastTheLaunchAndForwardAgain() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1);
        s.Vm.Clock.Utc = Voyager1.Events[0].Utc.AddMinutes(2);
        s.Missions.RideAlongCommand.Execute(null);
        s.Vm.Clock.IsRunning = false;
        s.Seconds(2);
        s.Vm.Clock.Rate = SolarSystem3D.App.Simulation.TimeRate.All[1];
        s.Vm.PlayBackwardCommand.Execute(null);
        var earth = s.System.Find("Earth")!;
        var kinds = new List<string>();
        Vector3d Eye()
        {
            var c = s.Controller.Center!.Position;
            return new Vector3d(s.Camera.Position.X + c.X - earth.Position.X, s.Camera.Position.Y + c.Y - earth.Position.Y, s.Camera.Position.Z + c.Z - earth.Position.Z) * AuKm;
        }
        var last = Eye();
        for (int k = 0; k < 600; k++)
        {
            if (k == 200) s.Vm.PlayForwardCommand.Execute(null);
            s.Frame();
            var now = Eye();
            Assert.True((now - last).Length < 6_000, $"The camera jumped {(now - last).Length:N0} km at {s.Vm.Clock.Utc:u}");
            last = now;
            if (kinds.Count == 0 || kinds[^1] != s.Controller.Center!.Name) kinds.Add(s.Controller.Center!.Name);
        }
        Assert.Equal(["Voyager 1", "Earth", "Voyager 1"], kinds);
    });

    [Fact]
    public void AfterTheEndItShowsTheLastPlaceWithTheSunInView() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1, "Titan");
        s.Vm.Clock.Utc = Utc(2100);
        s.Seconds(2);
        Assert.Same(s.Missions.Craft, s.Controller.Center);
        Assert.InRange(FromMiddle(s, s.System.Sun.Position), 1, 10);
        s.Vm.Clock.Utc = Utc(2024);
        s.Seconds(2);
        Assert.True(FromMiddle(s, s.Missions.Craft!.Position) < 1e-6);
        Assert.Equal("10", s.Controller.PathSeenFrom);

        // Reaching the end by running does the same, and the clock stops there.
        s.Vm.Clock.Utc = Utc(2048, 6, 1);
        s.Vm.Clock.IsRunning = true;
        s.Frames(3);
        Drag(s, 150);
        s.Seconds(4);
        Assert.Equal((MissionPace.PathEnd, false), (s.Vm.Clock.Utc, s.Vm.Clock.IsRunning));
        Assert.Same(s.Missions.Craft, s.Controller.Center);
        Assert.InRange(FromMiddle(s, s.System.Sun.Position), 1, 10);
    });

    /// <summary>Any date at any time, in every view: the camera always has a place, and is centered on something that exists then.</summary>
    [Fact]
    public void AnyDateInAnyViewIsSafe() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager2);
        var random = new Random(5);
        var dates = new[] { DateTime.MinValue, Utc(1800), Voyager2.LaunchUtc, Voyager2.Events[0].Utc, Utc(1979, 7, 9), Utc(1989, 8, 25), DateTime.UtcNow, MissionPace.PathEnd, DateTime.MaxValue };
        for (int k = 0; k < 150; k++)
        {
            switch (random.Next(7))
            {
                case 0: s.Missions.RideAlongCommand.Execute(null); break;
                case 1: s.Missions.WholePathCommand.Execute(null); break;
                case 2: s.Vm.GoToCommand.Execute("Saturn"); s.Settle(); break;
                case 3: s.Missions.NextEventCommand.Execute(null); break;
                case 4: s.Vm.PlayBackwardCommand.Execute(null); break;
                case 5: s.Controller.Wheel(random.Next(2) * 240 - 120); s.Settle(); break;
                case 6: s.Vm.Clock.Utc = dates[random.Next(dates.Length)]; break;
            }
            s.Frames(random.Next(1, 20));
            var (position, look, up) = View(s);
            Assert.True(double.IsFinite(position.X + position.Y + position.Z + look.X + look.Y + look.Z + up.X + up.Y + up.Z) && look.Length > 0 && up.Length > 0);
            if (s.Missions.State == MissionState.BeforeLaunch) Assert.IsNotType<Spacecraft>(s.Controller.Center);
            Assert.Equal(s.Controller.Center!.Name, s.Vm.FocusName);
        }
    });

    // ------------------------------------------------------------------ the whole path, and other bodies

    [Fact]
    public void TheWholePathKeepsTheSunInTheMiddleAndTheCraftInView() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1, "Saturn");
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(2);
        Assert.Same(s.System.Sun, s.Controller.Center);
        Assert.Equal("Sun", s.Vm.FocusName);
        var direction = s.Camera.LookDirection;
        while (s.Vm.Clock.IsRunning)
        {
            s.Frame(0.2);
            Assert.Equal("10", s.Controller.PathSeenFrom ?? "10");
            Assert.True(FromMiddle(s, s.System.Sun.Position) < 1e-6);
            var at = s.Missions.Craft!.Position;
            Assert.True(new Projector(s.Camera, 1150, 760).TryProject(new Point3D(at.X, at.Y, at.Z), out var screen));
            Assert.True(screen.X is > 40 and < 1110 && screen.Y is > 30 and < 730, $"({screen}) at {s.Vm.Clock.Utc:u}");
            Assert.True(Vector3D.AngleBetween(direction, s.Camera.LookDirection) < 1e-4);
        }
        Assert.Equal(MissionPace.PathEnd, s.Vm.Clock.Utc);
        Assert.True(s.Missions.IsWholePath);
        Drag(s);
        var left = View(s);
        s.Vm.Clock.Utc = Utc(1978);
        s.Seconds(1);
        Assert.Equal(left, View(s));
    });

    [Fact]
    public void CenteringOnAPlanetKeepsTheMissionAndRideAlongComesBack() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1, "Titan");
        s.Vm.GoToCommand.Execute("Saturn");
        s.Settle();
        Assert.Equal((true, false, false), (s.Missions.IsOn, s.Missions.IsRideAlong, s.Missions.IsWholePath));
        Assert.Equal("Saturn", s.Vm.SelectedBody!.Name);
        var left = View(s);
        while (s.Vm.Clock.Utc < Named(Voyager1, "Saturn").Utc.AddDays(1)) s.Frame(0.1); // passing an event does not take the camera
        Assert.Equal(left, View(s));
        Assert.Equal("699", s.Controller.PathSeenFrom);

        s.Vm.SelectedBody = s.Missions.Craft;
        s.Vm.CenterOnSelectedCommand.Execute(null); // the same as Ride along
        Assert.True(s.Missions.IsRideAlong);
        s.Seconds(2);
        Assert.Same(s.Missions.Craft, s.Controller.Center);

        // Selecting a planet and turning the wheel goes to the planet. Doing the same with the craft rides along.
        s.Vm.SelectedBody = s.System.Find("Saturn");
        s.Controller.Wheel(120);
        s.Settle();
        Assert.Equal(("Saturn", false), (s.Vm.FocusName, s.Missions.IsRideAlong));
        s.Vm.SelectedBody = s.Missions.Craft;
        s.Controller.Wheel(120);
        s.Settle();
        Assert.Equal(("Voyager 1", true), (s.Vm.FocusName, s.Missions.IsRideAlong));
    });

    // ------------------------------------------------------------------ switching and leaving

    [Fact]
    public void SwitchingKeepsNothingOfTheOldCraft() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1, "Saturn");
        var old = s.Missions.Craft;
        s.Vm.SelectedBody = old;
        s.Missions.StartCommand.Execute(Voyager2);
        s.Controller.Wheel(120);
        s.Seconds(2);
        Assert.Same(s.Missions.Craft, s.Controller.Center);
        Assert.Same(s.Missions.Craft, s.System.Craft);
        Assert.Same(s.Missions.Craft, s.Vm.SelectedBody);
        Assert.Equal("Voyager 2", s.Vm.FocusName);
        Assert.NotSame(old, s.Missions.Craft);
    });

    [Fact]
    public void LeavingRestoresTheExactViewFromBeforeTheFirstMission() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        s.Vm.GoToCommand.Execute("Jupiter");
        s.Settle();
        // Turned, tipped, and moved aside, so that Jupiter is not in the middle.
        s.Camera.Position = new Point3D(0.0123456789, -0.0345678912, 0.00567891234);
        s.Camera.LookDirection = new Vector3D(-0.011, 0.0312, -0.0041);
        s.Camera.UpDirection = new Vector3D(0.1, 0.2, 0.97);
        s.Vm.SelectedBody = s.System.Find("Io");
        s.Frames(2);
        var (before, utc) = (View(s), s.Vm.Clock.Utc);

        s.Missions.StartCommand.Execute(Voyager1);
        s.Seconds(5);
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(0.4);
        s.Missions.StartCommand.Execute(Voyager2);
        s.Seconds(1);
        s.Vm.ResetViewCommand.Execute(null);
        s.Vm.Clock.Utc = Utc(2100);
        s.Seconds(1);
        s.Missions.LeaveCommand.Execute(null);
        s.Seconds(2);

        Assert.Equal(before, View(s)); // to the last bit
        Assert.Equal(utc, s.Vm.Clock.Utc);
        Assert.Equal(("Jupiter", "Io"), (s.Vm.FocusName, s.Vm.SelectedBody!.Name));
        Assert.Null(s.System.Craft);
        Assert.Null(s.Controller.PathSeenFrom);

        // The wheel goes toward Io, as it would have before. No spacecraft is left to go to.
        s.Controller.Wheel(120);
        Assert.Equal("Io", s.Controller.Center!.Name);
    });

    /// <summary>A move that was still running when the mission started ends where it was going.</summary>
    [Fact]
    public void LeavingRestoresTheViewThatWasBeingFlownTo() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        s.Vm.GoToCommand.Execute("Saturn");
        var end = ((Point3D)s.Camera.GetAnimationBaseValue(ProjectionCamera.PositionProperty), (Vector3D)s.Camera.GetAnimationBaseValue(ProjectionCamera.LookDirectionProperty));
        s.Missions.StartCommand.Execute(Voyager1);
        s.Seconds(1);
        s.Missions.LeaveCommand.Execute(null);
        s.Frames(5);
        s.Missions.StartCommand.Execute(Voyager2); // before the flight back is over
        s.Seconds(1);
        s.Missions.LeaveCommand.Execute(null);
        s.Seconds(2);
        Assert.Equal(end, (s.Camera.Position, s.Camera.LookDirection));
        Assert.Equal("Saturn", s.Vm.FocusName);
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LeavingAfterAReloadReplacedTheAsteroid(bool stillInTheCatalog) => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        var asteroid = s.System.Asteroids.First();
        s.Vm.SelectedBody = asteroid;
        s.Vm.CenterOnSelectedCommand.Execute(null);
        s.Settle();
        var before = View(s);
        s.Missions.StartCommand.Execute(Voyager1);
        s.Seconds(2);
        TestApp.ViewModel(out var fresh);
        s.System.ReplaceSmallBodies(fresh.SmallBodies.Where(b => stillInTheCatalog || b.Id != asteroid.Id).ToList());
        s.Missions.LeaveCommand.Execute(null);
        s.Seconds(2);

        Assert.Null(s.Vm.SelectedBody);
        if (stillInTheCatalog)
        {
            Assert.Equal(before, View(s));
            Assert.Equal(asteroid.Name, s.Vm.FocusName);
            Assert.NotSame(asteroid, s.Controller.Center);
        }
        else
        {
            s.Settle();
            Assert.Equal("Sun", s.Vm.FocusName); // the app's opening view
            Assert.Equal(new Point3D(0, -11, 7.5), s.Camera.Position);
        }
        Assert.Null(s.System.Craft);
    });

    /// <summary>With the clock stopped, the facts on the right follow a date set by hand.</summary>
    [Fact]
    public void TheFactsFollowADateSetByHand() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1, "Saturn");
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = Utc(1960);
        s.Frames(3);
        Assert.Equal([new InfoRow("Position", "None on this date")], s.Vm.InfoRows);
        s.Vm.Clock.Utc = Utc(1985);
        s.Frames(3);
        Assert.Contains(s.Vm.InfoRows, r => r.Label == "Distance from Sun");
    });
}
