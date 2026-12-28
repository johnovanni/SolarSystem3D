using System.Windows;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using AstroCore.Orbits;
using HelixToolkit.Wpf;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>Missions with the app's own scene and camera: what the user would see, frame by frame.</summary>
public class MissionSceneTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;
    private static readonly Mission Voyager1 = NumberedMissions.Numbered(0), Voyager2 = NumberedMissions.Numbered(1);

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
        Assert.InRange(toEarth, 1, 12); // Earth and the craft are side by side
        Assert.Same(s.Missions.Craft, s.Controller.Center);
        Assert.Equal("Voyager 1", s.Vm.FocusName);
        Assert.True(FromMiddle(s, s.Missions.Craft!.Position) < 1e-6);
        Assert.InRange(DistanceKm(s), 35_000, 45_000);
    });

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void EveryEventIsShownWithItsBodyInView(int mission) => TestApp.OnUiThread(() =>
    {
        var m = NumberedMissions.Numbered(mission);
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
            Assert.InRange(FromMiddle(s, body.Position), 0.2, e == m.Events[0] ? 12 : 10);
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
        s.Seconds(2);
        s.Camera.Position += new Vector3D(1e-6, 0, 0);
        var left = View(s);
        s.Seconds(1);
        Assert.Equal(left, View(s));
    });

    /// <summary>The view cube and a right double-click start an animation while the button is down. It must run to its end.</summary>
    [Theory]
    [InlineData("riding")]
    [InlineData("whole path")]
    [InlineData("flying")]
    public void AClickThatTurnsTheViewIsNotCancelled(string when) => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1, "Jupiter");
        s.Vm.Clock.IsRunning = false;
        if (when == "whole path") s.Missions.WholePathCommand.Execute(null);
        if (when == "flying") s.Missions.RideAlongCommand.Execute(null);
        s.Seconds(when == "flying" ? 0.5 : 2);

        double distance = s.Camera.LookDirection.Length;
        var (position, look, up) = (new Point3D(-distance, 0, 0), new Vector3D(distance, 0, 0), new Vector3D(0, 0, 1));
        s.Controller.Missions.Press();
        CameraHelper.AnimateTo(s.Camera, position, look, up, 500);
        s.Frame();
        s.Controller.Missions.Release();
        s.Frame();
        Assert.True(s.Camera.HasAnimatedProperties, "The animation was stopped.");
        s.Seconds(2);
        Assert.True(s.Camera.HasAnimatedProperties, "The animation was stopped.");
        s.Settle(); // the animation is over
        Assert.Equal((position, look, up), View(s));
        s.Seconds(1);
        Assert.Equal((position, look, up), View(s));
    });

    /// <summary>A middle double-click and the mouse's "back" button move the camera at once, with no animation.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AClickThatMovesTheCameraAtOnceIsNotUndone(bool flying) => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1, "Jupiter");
        s.Vm.Clock.IsRunning = false;
        if (flying) s.Missions.RideAlongCommand.Execute(null);
        s.Seconds(0.5);
        s.Controller.Missions.Press();
        s.Camera.Position = new Point3D(-0.001, 0, 0);
        s.Camera.LookDirection = new Vector3D(0.001, 0, 0);
        s.Controller.Missions.Release();
        var moved = View(s);
        s.Seconds(2);
        Assert.Equal(moved, View(s));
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
        s.Seconds(2);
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
        var without = new TestScene();
        without.Missions.StartCommand.Execute(Voyager1);
        without.Vm.Clock.IsRunning = false;
        without.Seconds(2);
        s.Controller.Wheel(-240);
        s.Frame();
        Assert.InRange(DistanceKm(s) / before, 0.5, 1.01);
        s.Seconds(2);
        Assert.Equal(DistanceKm(without) / 0.88 / 0.88, DistanceKm(s), 20.0);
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

    /// <summary>
    /// A close-up shows the side of the moon that the craft sees, large and in the middle, and stays there while the clock runs. If more than half of that
    /// side is in the dark, as at Triton, the camera goes round toward the Sun, no farther than needed, and a note says so.
    /// </summary>
    [Theory]
    [InlineData(0, "Io", 0, true)]
    [InlineData(0, "Titan", 0, true)]
    [InlineData(1, "Ganymede", 0, true)]
    [InlineData(1, "Ganymede", -6, false)]
    [InlineData(1, "Triton", 0, true)]
    [InlineData(1, "Triton", -5, false)]
    [InlineData(1, "Triton", -2, false)] // 71% of it is lit
    [InlineData(1, "Triton", -1, false)] // 62%
    public void ACloseUpShowsTheSideThatTheCraftSees(int mission, string name, int hours, bool dark) => TestApp.OnUiThread(() =>
    {
        var s = Riding(NumberedMissions.Numbered(mission), name);
        var moon = s.System.Find(name)!;
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = s.Vm.Clock.Utc.AddHours(hours);
        s.Seconds(2);
        Assert.Equal(name, s.Missions.CloseUpBody!.Name);
        var (seen, sun) = ((moon.Position - s.Missions.Craft!.Position).Normalized(), (moon.Position - s.System.Sun.Position).Normalized());
        double phase = RideCamera.AngleDegrees(seen, sun);
        output.WriteLine($"{name} {hours} h: the craft sees it with the Sun {phase:F0} degrees to the side");
        Assert.Equal(dark, phase > 90);
        s.Missions.CloseUpCommand.Execute(null);
        s.Seconds(2);
        Assert.Same(moon, s.Controller.Center);
        Assert.True(FromMiddle(s, moon.Position) < 1e-6);
        var cam = s.Camera;
        Assert.Equal(5, cam.LookDirection.Length * 149_597_870.7 / moon.RadiusKm, 0.01);
        var look = new Vector3d(cam.LookDirection.X, cam.LookDirection.Y, cam.LookDirection.Z);
        Assert.Equal(dark ? 60 : phase, RideCamera.AngleDegrees(look, sun), 0.1);
        Assert.Equal(dark ? phase - 60 : 0, RideCamera.AngleDegrees(look, seen), 0.1);
        Assert.Equal(dark ? $"{name} is shown from its sunlit side. The side toward {NumberedMissions.Numbered(mission).Name} is mostly dark" : "", s.Missions.CloseUpNote);
        Assert.Equal(dark, s.Missions.HasNotes && s.Missions.CloseUpNote != "");

        s.Vm.Clock.IsRunning = true;
        s.Seconds(3);
        Assert.Same(moon, s.Controller.Center);
        Assert.True(FromMiddle(s, moon.Position) < 1e-6);
        s.Missions.BackToCraftCommand.Execute(null);
        Assert.Equal("", s.Missions.CloseUpNote);
        s.Seconds(2);
        Assert.Same(s.Missions.Craft, s.Controller.Center);
        Assert.True(s.Missions.IsRideAlong);
    });

    /// <summary>The note about a close-up is only there while it is true: the craft's side is mostly dark, and the side that shows is mostly lit.</summary>
    [Theory]
    [InlineData("date")]
    [InlineData("future")]
    [InlineData("run")]
    [InlineData("drag")]
    [InlineData("other body")]
    [InlineData("craft selected, then leave")]
    [InlineData("leave")]
    [InlineData("moons off")]
    public void TheNoteAboutACloseUpGoesWhenItIsNoLongerTrue(string what) => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager2, "Triton");
        s.Missions.CloseUpCommand.Execute(null);
        s.Seconds(2);
        Assert.NotEqual("", s.Missions.CloseUpNote);
        switch (what)
        {
            case "date": s.Vm.Clock.Utc = s.Vm.Clock.Utc.AddHours(-5); break; // Voyager 2 saw it well lit then
            case "future": s.Vm.Clock.Utc = Utc(2045); break;
            case "run":
                s.Vm.Clock.IsRunning = true;
                for (int k = 0; k < 4000 && s.Missions.CloseUpNote != ""; k++) s.Frame(0.05);
                break;
            case "drag":
                var cam = s.Camera; // all the way round to the night side
                (cam.Position, cam.LookDirection) = (new Point3D(-cam.Position.X, -cam.Position.Y, -cam.Position.Z), -cam.LookDirection);
                break;
            case "other body": s.Vm.GoToCommand.Execute("Neptune"); break;
            case "craft selected, then leave":
                s.Vm.SelectedBody = s.Missions.Craft;
                s.Missions.LeaveCommand.Execute(null);
                break;
            case "leave": s.Missions.LeaveCommand.Execute(null); break;
            case "moons off": s.Vm.Display.ShowMoons = false; break;
        }
        s.Seconds(0.2);
        Assert.Equal("", s.Missions.CloseUpNote);
        if (what == "moons off") Assert.False(s.Missions.HasCloseUp); // there would be nothing to see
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
        s.Seconds(12); // the view turns back slowly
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
    public void TheWholePathKeepsTheSunInItsPlaceAndTheCraftInView() => TestApp.OnUiThread(() =>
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
            Assert.True(new Projector(s.Camera, 1150, 760).TryProject(new Point3D(), out var sun));
            Assert.True((sun - new Point(575, (760 + RideCamera.MessageHeight(1150)) / 2)).Length < 1e-3, $"The Sun is at {sun}"); // the middle of what is left under a message
            var at = s.Missions.Craft!.Position;
            Assert.True(new Projector(s.Camera, 1150, 760).TryProject(new Point3D(at.X, at.Y, at.Z), out var screen));
            Assert.True(screen.X is > 40 and < 1110 && screen.Y > RideCamera.MessageHeight(1150) + 12 && screen.Y < 730, $"({screen}) at {s.Vm.Clock.Utc:u}");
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

    /// <summary>The camera looks over the Sun, but the wheel still goes to the Sun and not past it, also after the view was turned.</summary>
    [Fact]
    public void TheWheelKeepsTheSunInItsPlaceInTheWholePath() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1, "Saturn");
        s.Vm.Clock.IsRunning = false;
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(2);
        Point Sun()
        {
            Assert.True(new Projector(s.Camera, 1150, 760).TryProject(new Point3D(), out var sun));
            return sun;
        }
        foreach (bool turned in new[] { false, true })
        {
            if (turned)
            {
                var about = s.Camera.Position + s.Camera.LookDirection; // as HelixToolkit turns it: about the point it looks at
                var m = new Matrix3D();
                m.RotateAt(new Quaternion(new Vector3D(0, 0, 1), 50), about);
                (s.Camera.Position, s.Camera.LookDirection, s.Camera.UpDirection) =
                    (m.Transform(s.Camera.Position), m.Transform(s.Camera.LookDirection), m.Transform(s.Camera.UpDirection));
            }
            var before = Sun();
            double far = s.Camera.LookDirection.Length;
            for (int k = 0; k < 20; k++) s.Controller.Wheel(120);
            s.Settle();
            Assert.InRange(s.Camera.LookDirection.Length / far, 0.05, 0.1);
            Assert.True((Sun() - before).Length < 0.01, $"The Sun went from {before} to {Sun()}");
            for (int k = 0; k < 20; k++) s.Controller.Wheel(-120);
            s.Settle();
            Assert.True((Sun() - before).Length < 0.01);
        }

#if !NEW_APP // There everything keeps its place in the picture, wherever one looks.
        // Moved to look at something else, it zooms toward that, as everywhere.
        s.Camera.Position += new Vector3D(3, 0, 0);
        var target = s.Camera.Position + s.Camera.LookDirection;
        s.Controller.Wheel(120);
        s.Settle();
        Assert.True((s.Camera.Position + s.Camera.LookDirection - target).Length < 1e-9);
#endif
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

    /// <summary>Away from the planet being passed, the whole path shows all the time, also after Ride along.</summary>
    [Fact]
    public void OverviewShowsTheWholePathDuringAFlyby() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1);
        s.Vm.ResetViewCommand.Execute(null);
        s.Settle();
        s.Vm.Clock.Utc = Utc(1979, 1, 20);
        s.Frames(2);
        while (s.Vm.Clock.Utc < Utc(1979, 4, 1))
        {
            s.Frame(0.1);
            Assert.True(s.Controller.PathSeenFrom == "10", $"Drawn around {s.Controller.PathSeenFrom} at {s.Vm.Clock.Utc:u}");
        }
    });

    /// <summary>What the path is drawn around depends on the body in the middle, not on the view before it.</summary>
    [Theory]
    [InlineData("Saturn", "699")]
    [InlineData("Titan", "699")]
    [InlineData("Mars", "10")]
    [InlineData("Jupiter", "10")]
    [InlineData("Sun", "10")]
    public void ThePathFollowsTheBodyInTheMiddle(string center, string drawnAround) => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1, "Saturn");
        s.Vm.Clock.IsRunning = false;
        foreach (var view in new[] { s.Missions.RideAlongCommand, s.Missions.WholePathCommand })
        {
            view.Execute(null);
            s.Seconds(2);
            s.Vm.GoToCommand.Execute(center);
            s.Settle();
            s.Frames(2);
            Assert.Equal(drawnAround, s.Controller.PathSeenFrom);
        }
        // The window begins and ends while the same body stays in the middle.
        s.Vm.Clock.Utc = Utc(1980, 6, 1);
        s.Frames(3);
        Assert.Equal("10", s.Controller.PathSeenFrom);
        s.Vm.Clock.Utc = Utc(1980, 11, 1);
        s.Frames(3);
        Assert.Equal(drawnAround, s.Controller.PathSeenFrom);

        // The wheel, turned toward the craft, rides along again.
        s.Vm.SelectedBody = s.Missions.Craft;
        s.Controller.Wheel(120);
        s.Settle();
        s.Frames(2);
        Assert.Equal("699", s.Controller.PathSeenFrom);
    });

    // ------------------------------------------------------------------ New Horizons

    private static Mission NewHorizons => MissionCatalog.All.Single(m => m.Id == "new-horizons");

    /// <summary>New Horizons at one of its events, with the clock stopped there and the names on the view.</summary>
    private static TestScene NewHorizonsAt(string name)
    {
        var s = new TestScene(names: true);
        s.Missions.StartCommand.Execute(NewHorizons);
        s.Vm.Clock.IsRunning = false;
        s.Missions.GoToEventCommand.Execute(Named(NewHorizons, name));
        s.Seconds(2);
        return s;
    }

    /// <summary>The first view of Pluto has Pluto behind the craft, and 14 minutes later Charon. On Auto the view turns from one to the other without a jump.</summary>
    [Fact]
    public void TheCameraSeesPlutoAndThenCharon() => TestApp.OnUiThread(() =>
    {
        var s = NewHorizonsAt("Pluto");
        var (pluto, charon) = (s.System.Find("Pluto")!, s.System.Find("Charon")!);
        output.WriteLine($"Pluto {FromMiddle(s, pluto.Position):F1} degrees from the middle, {DistanceKm(s):N0} km from the craft");
        Assert.InRange(FromMiddle(s, pluto.Position), 0.2, 10);
        Assert.Contains("Pluto", s.Controller.Labels);
        Assert.Equal("999", s.Controller.PathSeenFrom);

        s.Vm.Clock.IsRunning = true;
        var last = View(s);
        double fastest = 0;
        while (s.Vm.Clock.Utc < Named(NewHorizons, "Charon").Utc)
        {
            s.Frame(0.1);
            var now = View(s);
            fastest = Math.Max(fastest, Vector3D.AngleBetween(last.Item2, now.Item2) * 10);
            Assert.True(FromMiddle(s, s.Missions.Craft!.Position) < 1e-6);
            last = now;
        }
        s.Vm.Clock.IsRunning = false;
        s.Seconds(5);
        output.WriteLine($"Charon {FromMiddle(s, charon.Position):F1} degrees from the middle; fastest turn {fastest:F0} degrees a second");
        Assert.True(fastest < 40.01);
        Assert.InRange(FromMiddle(s, charon.Position), 0.2, 10);
        Assert.Contains("Charon", s.Controller.Labels);

        s.Missions.GoToEventCommand.Execute(Named(NewHorizons, "Charon")); // the same when it is chosen
        s.Seconds(2);
        Assert.InRange(FromMiddle(s, charon.Position), 0.2, 10);
    });

    /// <summary>Arrokoth is behind the craft at its event, with its name. It is a ball of about 5 pixels there, so it has no dot, which would stick out from behind it.</summary>
    [Fact]
    public void ArrokothIsInViewAtItsEvent() => TestApp.OnUiThread(() =>
    {
        var s = NewHorizonsAt("Arrokoth");
        var arrokoth = s.System.Body("20486958");
        double km = (s.Camera.Position - s.ScenePoint(arrokoth)).Length * AuKm;
        output.WriteLine($"Arrokoth {FromMiddle(s, arrokoth.Position):F1} degrees from the middle, {km:N0} km from the camera, {DistanceKm(s):N0} km from the craft");
        Assert.InRange(FromMiddle(s, arrokoth.Position), 0.2, 10);
        Assert.Equal((true, false), s.Controller.AsteroidShown(arrokoth));
        s.Vm.Display.MarkerSize = 2; // the dot is then larger than the ball, and takes its place
        s.Frames(3);
        Assert.Equal((false, true), s.Controller.AsteroidShown(arrokoth));
        Assert.Contains("486958 Arrokoth", s.Controller.Labels);
        Assert.Equal("20486958", s.Controller.PathSeenFrom);
        Assert.Equal("Path shown as seen from 486958 Arrokoth", s.Missions.PathNote);
    });

    /// <summary>
    /// With "Asteroids" switched off, Arrokoth shows with its name around its event while New Horizons is on, and can be clicked: as a ball when that is large enough to see, and
    /// otherwise as a dot. It shows for as long as the path is seen from it. Not before, not after, not at another event, not after leaving, and not for another mission on that date.
    /// </summary>
    [Fact]
    public void ArrokothShowsWithAsteroidsSwitchedOff() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene(names: true);
        s.Vm.Display.ShowAsteroids = s.Vm.Display.LabelAsteroids = false;
        s.Missions.StartCommand.Execute(NewHorizons);
        s.Vm.Clock.IsRunning = false;
        var e = Named(NewHorizons, "Arrokoth");
        var arrokoth = s.System.Body("20486958");
        (bool Ball, bool Dot) At(DateTime utc)
        {
            s.Vm.Clock.Utc = utc;
            s.Seconds(6); // long enough to turn to it from anywhere
            var shown = s.Controller.AsteroidShown(arrokoth);
            Assert.Equal(shown.Ball || shown.Dot, s.Controller.Labels.Contains("486958 Arrokoth"));
            if (s.Controller.PathSeenFrom == "20486958") Assert.True(shown.Ball || shown.Dot);
            return shown;
        }
        Assert.Equal((false, false), At(Named(NewHorizons, "Pluto").Utc));
        Assert.Equal((false, false), At(e.Utc.AddDays(-8)));
        Assert.Equal((false, true), At(e.Utc.AddDays(-6)));
        Assert.Equal((false, true), At(e.Utc.AddHours(-23)));
        Assert.Equal((true, false), At(e.Utc));
        Assert.True(new Projector(s.Camera, 1150, 760).TryProject(s.ScenePoint(arrokoth), out var at));
        Assert.Same(arrokoth, s.Controller.BodyAt(at));

        // A new catalog has another Arrokoth in place of this one, and the view goes on with it.
        TestApp.ViewModel(out var fresh);
        s.Controller.ReplaceSmallBodies(fresh.SmallBodies.Where(b => MissionSmallBodies.Find(b.Id) is not null).ToList());
        Assert.NotSame(arrokoth, s.System.Body("20486958"));
        arrokoth = s.System.Body("20486958");
        Assert.Equal((true, false), At(e.Utc.AddMinutes(1)));

        Assert.Equal((false, true), At(e.Utc.AddDays(6)));
        Assert.Equal((false, false), At(e.Utc.AddDays(8)));
        Assert.Equal((true, false), At(e.Utc));
        s.Missions.StartCommand.Execute(Voyager1);
        Assert.Equal((false, false), At(e.Utc));
        s.Missions.StartCommand.Execute(NewHorizons);
        Assert.NotEqual((false, false), At(e.Utc)); // the camera is still coming closer, from the view of the launch
        s.Missions.LeaveCommand.Execute(null);
        Assert.Equal((false, false), At(e.Utc));
    });

    /// <summary>On Auto the flight past Arrokoth is slow enough for the camera to keep it in view from half an hour before until half an hour after.</summary>
    [Fact]
    public void ArrokothStaysInViewAllTheWayPast() => TestApp.OnUiThread(() =>
    {
        var s = NewHorizonsAt("Arrokoth");
        var e = Named(NewHorizons, "Arrokoth").Utc;
        var arrokoth = s.System.Body("20486958");
        s.Vm.Clock.Utc = e.AddMinutes(-30);
        s.Missions.RideAlongCommand.Execute(null);
        s.Seconds(2);
        s.Vm.Clock.IsRunning = true;
        double farthest = 0, seconds = 0;
        for (; s.Vm.Clock.Utc < e.AddMinutes(30); seconds += 0.05)
        {
            s.Frame(0.05);
            farthest = Math.Max(farthest, FromMiddle(s, arrokoth.Position));
        }
        output.WriteLine($"{seconds:F0} s; at most {farthest:F1} degrees from the middle");
        Assert.InRange(farthest, 0, 20); // the view is 22.5 degrees from the middle to its side
        Assert.InRange(seconds, 20, 40);
    });

    /// <summary>
    /// After a download the view stays centered on the same asteroid, now the new one in its place, and goes on with it as the clock runs. If the new catalog does not have it, the
    /// view goes to the Sun, as it was when the app opened. A planet in the middle stays there.
    /// </summary>
    [Theory]
    [InlineData("486958 Arrokoth", true, "486958 Arrokoth")]
    [InlineData("486958 Arrokoth", false, "Sun")]
    [InlineData("Saturn", false, "Saturn")]
    public void AReloadKeepsTheViewOnItsAsteroid(string name, bool stillThere, string then) => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        s.Vm.GoToCommand.Execute(name);
        s.Settle();
        s.Frames(2);
        var (old, view) = (s.Controller.Center!, View(s));
        Assert.Equal(name, old.Name);
        TestApp.ViewModel(out var fresh);
        s.Controller.ReplaceSmallBodies(fresh.SmallBodies.Where(b => MissionSmallBodies.Find(b.Id) is not null && (stillThere || b.Name != name)).ToList());
        s.Settle();
        s.Frames(2);
        Assert.Equal((then, then), (s.Controller.Center!.Name, s.Vm.FocusName));
        if (then == name) Assert.Equal(view, View(s));

        s.Vm.Clock.Utc = s.Vm.Clock.Utc.AddYears(1);
        s.Frames(3);
        Assert.Same(s.System.Find(then), s.Controller.Center);
        Assert.Equal(s.System.PositionAt(s.Controller.Center!.Id, s.System.JulianDateTT), s.Controller.Center.Position); // it moves with the clock
        Assert.True(s.Controller.ZoomToward is null || s.System.Current(s.Controller.ZoomToward) == s.Controller.ZoomToward);
    });

    /// <summary>JPL gives an asteroid a name long after its number. A catalog that is loaded again with a new name for the asteroid in the middle shows that one everywhere.</summary>
    [Fact]
    public void AReloadThatRenamesTheAsteroidInTheMiddleShowsItsNewName() => TestApp.OnUiThread(() =>
    {
        const string renamed = "486958 Another name";
        var s = new TestScene();
        s.Vm.GoToCommand.Execute("486958 Arrokoth");
        s.Settle();
        s.Frames(2);
        Assert.Equal("486958 Arrokoth", s.Vm.FocusName);
        TestApp.ViewModel(out var fresh);
        s.Controller.ReplaceSmallBodies(fresh.SmallBodies.Where(b => MissionSmallBodies.Find(b.Id) is not null)
            .Select(b => b is Asteroid a && a.Id == "20486958" ? new Asteroid(a.Id, renamed, a.RadiusKm, a.Orbit!, a.AbsoluteMagnitude, a.OrbitClass, a.RadiusIsEstimate) : b).ToList());
        s.Frames(2);
        Assert.Equal((renamed, renamed), (s.Controller.Center!.Name, s.Vm.FocusName));
        Assert.StartsWith($"Centered on {renamed}", s.Vm.StatusText);
    });

    /// <summary>With "Asteroids" and their names on as well, the name shows once.</summary>
    [Fact]
    public void ArrokothsNameShowsOnce() => TestApp.OnUiThread(() =>
    {
        var s = NewHorizonsAt("Arrokoth");
        s.Vm.Display.ShowAsteroids = s.Vm.Display.LabelAsteroids = true;
        s.Seconds(1);
        Assert.Single(s.Controller.Labels, t => t == "486958 Arrokoth");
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

        if (stillInTheCatalog)
        {
            var replacement = s.System.Asteroids.Single(a => a.Id == asteroid.Id);
            Assert.NotSame(asteroid, replacement);
            Assert.Same(replacement, s.Vm.SelectedBody);
            Assert.Equal(before, View(s));
            Assert.Equal(asteroid.Name, s.Vm.FocusName);
            Assert.Same(replacement, s.Controller.Center);
        }
        else
        {
            s.Settle();
            Assert.Null(s.Vm.SelectedBody);
            Assert.Equal("Sun", s.Vm.FocusName); // the app's opening view
            Assert.Equal(new Point3D(0, -11, 7.5), s.Camera.Position);
        }
        Assert.Null(s.System.Craft);
    });

    /// <summary>A comet was selected and something else was in the middle, so the wheel would have gone to the comet. It goes to the new one.</summary>
    [Fact]
    public void AfterAReloadTheWheelGoesToTheReplacement() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        TestApp.ViewModel(out var fresh);
        s.System.ReplaceSmallBodies(fresh.SmallBodies.ToList());
        var comet = s.System.Comets.First();
        s.Vm.SelectedBody = comet;
        s.Missions.StartCommand.Execute(Voyager1);
        s.Seconds(0.5);
        TestApp.ViewModel(out fresh);
        s.System.ReplaceSmallBodies(fresh.SmallBodies.ToList());
        s.Missions.LeaveCommand.Execute(null);
        s.Seconds(2);
        s.Controller.Wheel(120);
        var replacement = s.System.Comets.Single(c => c.Id == comet.Id);
        Assert.Same(replacement, s.Vm.SelectedBody);
        Assert.Same(replacement, s.Controller.Center);
    });

    // ------------------------------------------------------------------ moves that nobody asked for

    /// <summary>When the clock runs out of the path by itself, or an event brings the camera back, the view turns no faster than in a flyby.</summary>
    [Theory]
    [InlineData("end")]
    [InlineData("launch")]
    [InlineData("event")]
    public void TheViewTurnsSlowlyByItself(string at) => TestApp.OnUiThread(() =>
    {
        double fastest = 0;
        foreach (double degrees in new[] { 60.0, 120, 180, 240 })
        {
            var s = Riding(Voyager1);
            s.Vm.Clock.IsRunning = false;
            s.Vm.Clock.Utc = at switch { "end" => Utc(2048, 6, 1), "launch" => Voyager1.Events[0].Utc.AddHours(1), _ => Named(Voyager1, "Jupiter").Utc.AddHours(-3) };
            s.Frames(3);
            Drag(s, degrees);
            if (at == "event") s.Camera.Position += s.Camera.LookDirection * 0.3 + new Vector3D(0, 0, s.Camera.LookDirection.Length * 0.3); // and moved aside
            s.Vm.Clock.IsReversed = at == "launch";
            s.Vm.Clock.IsRunning = true;
            var last = View(s);
            for (int k = 0; k < 30 * 16; k++)
            {
                s.Frame();
                var now = View(s);
                fastest = Math.Max(fastest, Vector3D.AngleBetween(last.Item2, now.Item2) * 30);
                last = now;
            }
            var (body, farthest) = at switch
            {
                "end" => (s.System.Sun, 10),
                "launch" => (s.System.Find("Earth")!, 0.001),
                _ => ((CelestialBody)s.Missions.Craft!, 0.001),
            };
            Assert.InRange(FromMiddle(s, body.Position), 0, farthest);
        }
        output.WriteLine($"{at}: at most {fastest:F1} degrees a second");
        Assert.InRange(fastest, 10, 41);
    });

    /// <summary>At the launch Earth falls away behind the craft slowly enough to watch.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void EarthFallsAwaySlowlyAfterLaunch(int mission) => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        var m = NumberedMissions.Numbered(mission);
        s.Missions.StartCommand.Execute(m);
        while (s.Vm.Clock.Utc == m.Events[0].Utc) s.Frame();
        var earth = s.System.Find("Earth")!;
        var sizes = new List<double>();
        for (int second = 0; second <= 21; second++)
        {
            if (second % 3 == 0 || second == 20)
            {
                var craft = s.Missions.Craft!.Position;
                var eye = new Vector3d(craft.X + s.Camera.Position.X, craft.Y + s.Camera.Position.Y, craft.Z + s.Camera.Position.Z);
                double away = (earth.Position - eye).Length * AuKm, size = 2 * Math.Asin(6378.137 / away) * 180 / Math.PI;
                sizes.Add(size);
                output.WriteLine($"{m.Name}, {second,2} s: {(s.Vm.Clock.Utc - m.Events[0].Utc).TotalHours,6:F1} h after the start, craft {(earth.Position - craft).Length * AuKm,10:N0} km away, " +
                                 $"Earth {size,5:F2} degrees wide ({2 * Math.Tan(size * Math.PI / 360) * 575 / Math.Tan(22.5 * Math.PI / 180),4:F0} of 1,150 pixels), {FromMiddle(s, earth.Position),5:F1} from the middle");
            }
            s.Seconds(1);
        }
        Assert.True(sizes[1] > 5, $"{sizes[1]:F2} degrees after 3 s");  // ten times as wide as the Moon looks from Earth
        Assert.True(sizes[5] > 1, $"{sizes[5]:F2} degrees after 15 s");
        Assert.Equal(sizes.OrderDescending(), sizes);
    });

    /// <summary>With the clock stopped, the facts on the right follow a date set by hand.</summary>
    [Fact]
    public void TheFactsFollowADateSetByHand() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1, "Saturn");
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = Utc(1960);
        s.Frames(3);
        Assert.Equal([("Position", "None on this date")], TestApp.Rows(s.Vm));
        s.Vm.Clock.Utc = Utc(1985);
        s.Frames(3);
        Assert.Contains(s.Vm.InfoRows, r => r.Label == "Distance from the Sun");
    });

    // ------------------------------------------------------------------ a date set by hand while riding along

    /// <summary>
    /// BepiColombo on the day this was built, December 21, 2026 (plan, Review Focus 3): both buttons work, and each craft is followed on a dashed line. After MPO's
    /// forecast ends, in April 2027, and Mio's, in December 2027, the message says why the craft is not shown.
    /// </summary>
    [Fact]
    public void BepiColomboTodayBothButtonsWork() => TestApp.OnUiThread(() =>
    {
        var m = MissionCatalog.All.Single(x => x.Id == "bepicolombo");
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = new DateTime(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);
        s.Seconds(2);
        foreach (var craft in m.Craft)
        {
            s.Missions.FollowCraftCommand.Execute(craft);
            s.Seconds(2);
            Assert.Same(craft, s.Missions.Session.Following);
            Assert.Equal(MissionState.Flying, s.Missions.State);
            Assert.Same(s.Missions.Craft, s.Controller.Center);
            Assert.Equal("Predicted", s.Vm.InfoRows.Single(r => r.Label == "Path").Value);
        }
        foreach (var (utc, craft, ended) in new[] { (new DateTime(2027, 6, 1, 0, 0, 0, DateTimeKind.Utc), m.Craft[0], true), (new DateTime(2027, 6, 1, 0, 0, 0, DateTimeKind.Utc), m.Craft[1], false),
                                                   (new DateTime(2028, 1, 1, 0, 0, 0, DateTimeKind.Utc), m.Craft[1], true) })
        {
            s.Vm.Clock.Utc = utc;
            s.Seconds(1);
            s.Missions.FollowCraftCommand.Execute(craft);
            s.Seconds(1);
            output.WriteLine($"{utc:u} {craft.Name}: following {s.Missions.Session.Following?.Name}, {s.Missions.State}, {s.Missions.Message?.Text}");
            if (ended) Assert.Contains("forecast", s.Missions.Message?.Text ?? "");
            else Assert.Equal(MissionState.Flying, s.Missions.State);
        }
    });

    /// <summary>
    /// Magellan's holes, stepped across with the step buttons, forward and back: the five days of the aerobraking where a forecast had drifted, by the hour, and the
    /// two years between the first cycle of mapping and the aerobraking, by the day. In a hole the message says "In orbit" and the facts "In orbit around Venus
    /// (orbit not drawn)", and the
    /// camera stays by Venus with Venus in view (plan, Review Focus 5).
    /// </summary>
    [Theory]
    [InlineData("1993-07-29 06:00", "1993-08-03 16:00", "1h", false)]
    [InlineData("1991-05-10 00:00", "1993-06-01 00:00", "1d", false)]
    [InlineData("1993-07-29 06:00", "1993-08-03 16:00", "1h", true)]
    [InlineData("1991-05-10 00:00", "1993-06-01 00:00", "1d", true)]
    [InlineData("1994-10-11 17:00", "1994-10-12 11:00", "1h", true)]
    public void MagellansHolesSayInOrbit(string from, string to, string step, bool whole) => TestApp.OnUiThread(() =>
    {
        var magellan = MissionCatalog.All.Single(m => m.Id == "magellan");
        var track = PathData.Default.Track(magellan.NaifId);
        DateTime a = DateTime.Parse(from, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal),
                 b = DateTime.Parse(to, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal);
        var s = Riding(magellan);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = a;
        if (whole) s.Missions.WholePathCommand.Execute(null);
        s.Seconds(2);
        var venus = s.System.Find("Venus")!;
        double last = double.NaN;
        double Eye()
        {
            var c = s.Controller.Center!.Position;
            return new Vector3d(s.Camera.Position.X + c.X - venus.Position.X, s.Camera.Position.Y + c.Y - venus.Position.Y, s.Camera.Position.Z + c.Z - venus.Position.Z).Length * AuKm;
        }
        int holes = 0, steps = 0;
        double farthest = 0, widest = 0;
        foreach (var sign in new[] { "+", "-" })
        {
            while (sign == "+" ? s.Vm.Clock.Utc < b : s.Vm.Clock.Utc > a)
            {
                s.Vm.StepCommand.Execute(sign + step);
                s.Frames(3);
                steps++;
                bool hole = track.IsInGap(AstroTime.ToJulianDayTT(s.Vm.Clock.Utc));
                Assert.Equal(hole ? MissionState.InOrbit : MissionState.Flying, s.Missions.State);
                if (hole)
                {
                    holes++;
                    Assert.Equal("In orbit", s.Missions.Message?.Title);
                    Assert.Equal(("Where", "In orbit around Venus (orbit not drawn)"), (s.Vm.InfoRows[0].Label, s.Vm.InfoRows[0].Value));
                }
                farthest = Math.Max(farthest, Eye());
                widest = Math.Max(widest, FromMiddle(s, venus.Position));
                // The whole path stays framed at Venus (final review: it swung out to the Sun's frame in each hole).
                if (whole) Assert.True(s.Controller.Center == venus, $"centered on {s.Controller.Center?.Name} at {s.Vm.Clock.Utc:u}");
                if (whole && !double.IsNaN(last)) Assert.InRange(Eye() / last, 0.5, 2.0);
                last = Eye();
                Assert.True(Eye() < (whole ? 400_000 : 200_000), $"The camera is {Eye():N0} km from Venus at {s.Vm.Clock.Utc:u}");
                Assert.True(FromMiddle(s, venus.Position) < 22.5, $"Venus is {FromMiddle(s, venus.Position):F1} degrees from the middle at {s.Vm.Clock.Utc:u}");
            }
        }
        output.WriteLine($"{steps} steps, {holes} in a hole; the camera at most {farthest:N0} km from Venus, Venus at most {widest:F1} degrees from the middle");
        Assert.True(holes > 0, "no step fell in a hole");
    });

    /// <summary>
    /// With the clock running over holes in a path that are close together, the view and the message stay calm (SS-068: in August 1993 the view went to and fro between Magellan and Venus five times
    /// in 3.4 seconds, and the message came and went): no middle of the view, and no message, lasts less than four seconds. In a hole the message says why no marker shows, and not what comes next.
    /// </summary>
    [Theory]
    [InlineData("magellan", null, "1993-05-28", "1993-10-05", null, false)]
    [InlineData("magellan", null, "1993-10-05", "1993-06-10", null, true)]
    [InlineData("magellan", null, "1990-08-12", "1990-12-01", null, false)]
    [InlineData("magellan", null, "1990-12-01", "1990-08-12", null, true)]
    [InlineData("magellan", null, "1994-10-10", "1994-10-12 23:00", null, false)]
    [InlineData("magellan", null, "1993-07-22 18:00", "1993-07-23 14:00", "1 hour / s", false)]
    [InlineData("magellan", null, "1993-07-10", "1993-10-01", "1 week / s", false)]
    [InlineData("chandrayaan3", "module", "2023-08-25", "2023-10-12", null, false)]
    [InlineData("chandrayaan3", "module", "2023-08-25", "2023-10-12", "1 day / s", false)]
    [InlineData("chandrayaan3", "module", "2023-10-12", "2023-08-25", "1 day / s", true)]
    public void HolesCloseTogetherLeaveTheViewCalm(string id, string? craft, string from, string to, string? speed, bool backward) => TestApp.OnUiThread(() =>
    {
        const double Step = 1 / 30.0;
        DateTime At(string date) => DateTime.Parse(date, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal);
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var s = Riding(m);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = At(from);
        if (craft is not null) s.Missions.FollowCraftCommand.Execute(m.Craft.Single(c => c.Id == craft));
        s.Seconds(3);
        if (speed is not null) s.Vm.Clock.Rate = TimeRate.All.Single(r => r.Name == speed);
        s.Vm.Clock.IsReversed = backward;
        s.Vm.Clock.IsRunning = true;
        var track = PathData.Default.Track(s.Missions.Session.Following!.NaifId);
        var seen = new List<(double At, DateTime Utc, string What)>[] { [], [] };
        var wrong = new List<string>();
        int holes = 0;
        for (double t = 0; (backward ? s.Vm.Clock.Utc > At(to) : s.Vm.Clock.Utc < At(to)) && s.Vm.Clock.IsRunning; t += Step)
        {
            Assert.True(t < 300, $"still at {s.Vm.Clock.Utc:u}");
            s.Frame(Step);
            string[] now = [s.Controller.Center!.Name, s.Missions.Message?.Text ?? ""];
            for (int k = 0; k < 2; k++) if (seen[k].Count == 0 || seen[k][^1].What != now[k]) seen[k].Add((t, s.Vm.Clock.Utc, now[k]));
            if (!track.IsInGap(AstroTime.ToJulianDayTT(s.Vm.Clock.Utc))) continue;
            holes++;
            if (s.Missions.Message?.Title.StartsWith("Next") == true) wrong.Add($"{s.Vm.Clock.Utc:u}: {s.Missions.Message.Title}");
        }
        foreach (var x in seen[0].Concat(seen[1])) output.WriteLine($"{x.At,6:F1} s, {x.Utc:u}: {x.What}");
        Assert.True(holes > 0 || speed is null, "no picture fell in a hole");
        Assert.True(wrong.Count == 0, $"{wrong.Count} pictures in a hole say what comes next: {wrong.FirstOrDefault()}");
        foreach (var list in seen)
            for (int k = 1; k + 1 < list.Count; k++)
                Assert.True(list[k + 1].At - list[k].At >= 4 || list[k].What == "" && list == seen[1], $"for {list[k + 1].At - list[k].At:F1} s, from {list[k].Utc:u}: {list[k].What}");
        Assert.True(seen[1].Count(x => x.What == "") <= 1 + (seen[1][0].What == "" ? 1 : 0), "the message comes and goes");
    });

    /// <summary>Between two holes the view stays at Venus (SS-068), but not for a user who asks for the craft.</summary>
    [Fact]
    public void BetweenTwoHolesRideAlongGoesToTheCraftAtOnce() => TestApp.OnUiThread(() =>
    {
        var s = Riding(MissionCatalog.All.Single(m => m.Id == "magellan"));
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = new DateTime(1993, 8, 2, 0, 0, 0, DateTimeKind.Utc); // in a hole of five days
        s.Seconds(1);
        s.Vm.Clock.IsRunning = true;
        while (s.Vm.Clock.Utc < new DateTime(1993, 8, 4, 0, 0, 0, DateTimeKind.Utc)) s.Frame(1 / 30.0);
        Assert.Equal(MissionState.Flying, s.Missions.State);
        Assert.Equal("Venus", s.Controller.Center!.Name);
        s.Missions.RideAlongCommand.Execute(null);
        for (int k = 0; k < 6; k++)
        {
            s.Frame(1 / 30.0);
            Assert.Equal("Magellan", s.Controller.Center!.Name);
        }
        Assert.Equal(MissionState.Flying, s.Missions.State);
    });

    private static double TurnedBetween((Point3D, Vector3D, Vector3D) a, (Point3D, Vector3D, Vector3D) b) => Vector3D.AngleBetween(a.Item2, b.Item2);

    /// <summary>Now, the step buttons and a typed date or time all aim the view again, as Ride along does at that date, also after the user has turned it.</summary>
    [Theory]
    [InlineData("now", false)]
    [InlineData("now", true)]
    [InlineData("+1y", false)]
    [InlineData("-1y", true)]
    [InlineData("-1h", false)]
    [InlineData("date", false)]
    [InlineData("time", true)]
    public void ADateSetByHandAimsTheViewAgain(string how, bool turned) => TestApp.OnUiThread(() =>
    {
        foreach (bool running in new[] { false, true })
        {
            var s = Riding(Voyager1, "Jupiter");
            s.Vm.Clock.Rate = SolarSystem3D.App.Simulation.TimeRate.All[0]; // real time, so that the date hardly moves
            s.Vm.Clock.IsRunning = running;
            if (turned) Drag(s, 120);
            switch (how)
            {
                case "now": s.Vm.NowCommand.Execute(null); break;
                case "date": s.Vm.SelectedDate = Utc(1985, 6, 1); break;
                case "time": s.Vm.TimeText = "03:00"; break;
                default: s.Vm.StepCommand.Execute(how); break;
            }
            s.Seconds(2);
            var after = View(s);
            s.Missions.RideAlongCommand.Execute(null);
            s.Seconds(2);
            var ride = View(s);
            Assert.True(TurnedBetween(after, ride) < 0.1 && Math.Abs(after.Item2.Length / ride.Item2.Length - 1) < 0.01,
                $"running {running}: {TurnedBetween(after, ride):F1} degrees off, {after.Item2.Length / ride.Item2.Length:E1} of the distance");
            Assert.True(FromMiddle(s, s.Missions.Craft!.Position) < 1e-6);
        }
    });

    /// <summary>Running is never taken for a date set by hand, even when a frame covers years: a view that the user has turned stays.</summary>
    [Fact]
    public void RunningAtAnySpeedLeavesTheUsersView() => TestApp.OnUiThread(() =>
    {
        foreach (var rate in SolarSystem3D.App.Simulation.TimeRate.All)
        {
            var s = Riding(Voyager1, "Saturn");
            s.Vm.Clock.Utc = Utc(1981, 6, 1); // on the way to the photo, years off
            s.Seconds(2);
            s.Vm.Clock.Rate = rate;
            s.Vm.Clock.IsRunning = true;
            Drag(s, 120);
            var left = View(s);
            for (int k = 0; k < 60 && s.Missions.EventIndex == 4; k++)
            {
                s.Frame(0.25);
                if (s.Missions.EventIndex == 4) Assert.Equal(left, View(s));
            }
        }
    });

    /// <summary>Selecting is not undone, and the wheel still goes to what was selected.</summary>
    [Fact]
    public void ADateSetByHandKeepsTheSelection() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1, "Saturn");
        s.Vm.Clock.IsRunning = false;
        s.Vm.SelectedBody = s.System.Find("Titan");
        s.Vm.StepCommand.Execute("-1h");
        s.Seconds(2);
        Assert.Equal("Titan", s.Vm.SelectedBody!.Name);
        s.Controller.Wheel(120);
        Assert.Equal("Titan", s.Controller.Center!.Name);
    });

    /// <summary>When a planet drops out behind, the view eases to the Sun behind the craft, and it is the one that Ride along gives.</summary>
    [Theory]
    [InlineData("Launch", 1978, false)]
    [InlineData("Saturn", 1984, false)]
    [InlineData("Saturn", 1984, true)]
    public void BetweenPlanetsTheSunIsBehindTheCraft(string from, int year, bool taken) => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1, from);
        s.Vm.Clock.IsRunning = true;
        if (taken)
        {
            s.Seconds(1);
            Drag(s, 70);
        }
        var last = View(s);
        while (s.Vm.Clock.Utc < Utc(year, 3, 1))
        {
            s.Frame();
            var now = View(s);
            Assert.True(TurnedBetween(last, now) * 30 < 40.01, $"{TurnedBetween(last, now) * 30:F1} degrees a second at {s.Vm.Clock.Utc:u}");
            if (taken) Assert.Equal(last, now);
            last = now;
        }
        if (taken) return;
        Assert.InRange(FromMiddle(s, s.System.Sun.Position), 4, 12);
        s.Vm.Clock.IsRunning = false;
        s.Seconds(1);
        last = View(s);
        s.Missions.RideAlongCommand.Execute(null);
        s.Seconds(2);
        Assert.True(TurnedBetween(last, View(s)) < 1 && Math.Abs(last.Item2.Length / View(s).Item2.Length - 1) < 0.05);
    });

    /// <summary>How long the view is empty on the way from one body to the next in a flyby, in real seconds at the automatic speed.</summary>
    [Theory]
    [InlineData(0, "Jupiter", "Io")]
    [InlineData(0, "Titan", "Saturn")]
    [InlineData(1, "Neptune", "Triton")]
    public void TheViewIsEmptyForLessThanThreeSecondsBetweenTwoBodies(int mission, string from, string to) => TestApp.OnUiThread(() =>
    {
        var m = NumberedMissions.Numbered(mission);
        var s = Riding(m, from);
        s.Vm.Clock.IsRunning = true;
        var bodies = new[] { s.System.Find(from)!, s.System.Find(to)! };
        double empty = 0;
        while (s.Vm.Clock.Utc < Named(m, to).Utc)
        {
            s.Frame();
            var proj = new Projector(s.Camera, 1150, 760);
            if (!bodies.Any(b => s.ScenePoint(b) is var p && proj.TryProject(p, out var at) && proj.IsOnScreen(at, proj.PixelSize(b.RadiusKm / AuKm, p)))) empty += 1 / 30.0;
        }
        output.WriteLine($"{from} to {to}: {empty:F2} s");
        Assert.InRange(empty, 0, 3);
    });

    // ------------------------------------------------------------------ the first view

    /// <summary>
    /// From the first frame about half of Earth is in sunlight. All of it is in view, also in the smallest window; the craft is in front of it or
    /// beside it, and the path can be seen leaving.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void AtTheLaunchHalfOfEarthIsInSunlight(int mission) => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        var m = NumberedMissions.Numbered(mission);
        s.Missions.StartCommand.Execute(m);
        var earth = s.System.Find("Earth")!;
        double radius = 6378.137 / AuKm;
        int frame = 0;
        while (s.Vm.Clock.Utc == m.Events[0].Utc) s.Frame();
        for (; frame <= 30 * 12; frame++)
        {
            var center = s.ScenePoint(earth);
            double phase = Vector3D.AngleBetween(s.ScenePoint(s.System.Sun) - center, s.Camera.Position - center);
            foreach (var (width, height) in new[] { (926.0, 583.0), (376.0, 392.0) })
            {
                var proj = new Projector(s.Camera, width, height);
                Assert.True(proj.TryProject(center, out var at));
                double px = proj.PixelSize(radius, center);
                if (frame % 30 == 0 && width > 900)
                    output.WriteLine($"{m.Name} {frame / 30} s: {phase:F0} degrees from full, Earth at {at.X:F0},{at.Y:F0}, {2 * px:F0} pixels wide, {DistanceKm(s):N0} km");
                Assert.InRange(phase, 70, 112);
                Assert.True(at.X - px > 0 && at.X + px < width && at.Y - px > 0 && at.Y + px < height, $"{frame / 30.0:F1} s, {width} wide: Earth at {at}, radius {px:F0}");
            }
            if (frame == 0)
            {
                Assert.InRange(phase, 78, 102);
                var eye = new Vector3d(s.Camera.Position.X, s.Camera.Position.Y, s.Camera.Position.Z);
                var ball = new SolarSystem3D.Core.Viewing.Sphere(new Vector3d(center.X, center.Y, center.Z), radius);
                var proj = new Projector(s.Camera, 926, 583);
                // The path of the next hour and a half: in view, at least 100 pixels long, and not behind Earth.
                var track = s.Missions.Craft!.Track;
                var points = new List<Point>();
                for (double hours = 0; hours <= 1.5; hours += 0.05)
                {
                    var p = track.RelativeAt(s.Vm.Clock.JulianDateTT + hours / 24);
                    var at = new Point3D(center.X + p.X, center.Y + p.Y, center.Z + p.Z);
                    if (!proj.TryProject(at, out var screen) || !proj.IsOnScreen(screen)) break;
                    Assert.False(SolarSystem3D.Core.Viewing.Occlusion.IsHidden(eye, new Vector3d(at.X, at.Y, at.Z), [ball]), $"behind Earth after {hours:F2} h");
                    points.Add(screen);
                }
                double length = points.Zip(points.Skip(1), (a, b) => (b - a).Length).Sum();
                output.WriteLine($"{m.Name}: the path is {length:F0} pixels long, to {points[^1].X:F0},{points[^1].Y:F0}");
                Assert.InRange(length, 100, 2000);
            }
            s.Frame();
        }
    });

    /// <summary>Every craft can be seen at its launch, with the clock stopped there and in the first seconds of running, and Earth is about half in sunlight at first.</summary>
    [Fact]
    public void NoCraftStartsBehindEarth() => TestApp.OnUiThread(() =>
    {
        foreach (var m in MissionCatalog.All)
        {
            var s = new TestScene();
            s.Missions.StartCommand.Execute(m);
            s.Vm.Clock.IsRunning = false;
            s.Seconds(2);
            var center = s.ScenePoint(s.System.Find("Earth")!);
            double phase = Vector3D.AngleBetween(s.ScenePoint(s.System.Sun) - center, s.Camera.Position - center);
            output.WriteLine($"{m.Name}: {phase:F0} degrees from full, marker at {s.Controller.CraftMarker}");
            Assert.True(s.Controller.CraftMarker is not null, $"{m.Name} is hidden at its launch.");
            // OSIRIS-REx's path starts eight hours after the liftoff, 167,000 km away on the sunlit side: Earth is nearly full there. Akatsuki's starts three
            // hours after it, 58,843 km out over the night side, 132 degrees from the Sun: Earth is a crescent there. Artemis II's starts 3.4 hours after it, at Orion's
            // separation from its upper stage, 118 degrees from full.
            Assert.InRange(phase, (s.Camera.Position - center).Length * 149_597_870.7 > 100_000 ? 0 : 65, m.Id == "akatsuki" ? 140 : m.Id == "artemis2" ? 125 : 115);
            s.Vm.Clock.IsRunning = true;
            for (int k = 0; k < 150; k++)
            {
                s.Frame();
                Assert.True(s.Controller.CraftMarker is not null, $"{m.Name} is hidden {k / 30.0:F1} s after the launch.");
            }
        }
    });

    // ------------------------------------------------------------------ how often the whole path moves

    /// <summary>
    /// The camera stands still until it is off by enough to see, and then goes all the way, gently: a tenth of a pixel in a frame, at the edge of the
    /// view. Where the path grows so fast that it shows, between two events at the automatic speed, it keeps
    /// moving, as evenly as before.
    /// </summary>
    [Theory]
    [InlineData("1 week / s")]
    [InlineData("Auto")]
    public void TheWholePathMovesOnlyWhenItShowsAndNeverInSteps(string speed) => TestApp.OnUiThread(() =>
    {
        bool auto = speed == "Auto";
        var s = Riding(Voyager1);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = Utc(auto ? 2032 : 2026, 12, 15);
        s.Missions.SpeedChoice = s.Missions.SpeedChoices.Single(r => r.Name == speed);
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(3);
        s.Vm.Clock.IsRunning = true;
        s.Seconds(1);
        int moved = 0;
        double biggest = 0;
        const int frames = 400;
        for (int k = 0; k < frames; k++)
        {
            var before = s.Camera.Position;
            s.Frame();
            double part = ((Vector3D)s.Camera.Position).Length / ((Vector3D)before).Length - 1;
            if (part != 0) moved++;
            biggest = Math.Max(biggest, Math.Abs(part) * 575);
        }
        output.WriteLine($"{speed}: moved in {moved} of {frames} frames, at most {biggest:F3} pixels at the edge");
        if (auto) Assert.InRange(moved, 0.99 * frames, frames);
        else Assert.InRange(moved, 1, frames / 3);
        Assert.True(biggest < (auto ? 0.5 : 0.1));
    });

    /// <summary>
    /// The bodies move in every picture, up to a hundred a second, and every change of the camera has all the lines made again. So while the view turns slowly the camera
    /// moves together with the bodies. A fast turn, and the last of a turn with the clock stopped, go on in every frame.
    /// </summary>
    [Fact]
    public void TheCameraMovesTogetherWithTheBodiesWhileItTurnsSlowly() => TestApp.OnUiThread(() =>
    {
        const double frame = 1 / 75.0;
        var s = Riding(Voyager1, "Jupiter");
        int alone = 0, together = 0;
        void Run(double seconds)
        {
            (alone, together) = (0, 0);
            for (int k = 0; k < seconds / frame; k++)
            {
                var (craft, view) = (s.Missions.Craft!.Position, View(s));
                s.Frame(frame);
                if (view == View(s)) continue;
                if (craft == s.Missions.Craft!.Position) alone++;
                else together++;
            }
        }
        s.Vm.Clock.IsRunning = true;
        Run(3);
        output.WriteLine($"slowly: {together} times with the bodies, {alone} times alone");
        Assert.Equal(0, alone);
        Assert.InRange(together, 200, 225); // in every one of the 225 pictures

        while (s.Vm.Clock.Utc < Named(Voyager1, "Io").Utc.AddMinutes(-90)) s.Frame(frame);
        Run(1); // turning to Io
        output.WriteLine($"fast: {together} with, {alone} alone");
        Assert.InRange(together + alone, 70, 75);
        s.Vm.Clock.IsRunning = false;
        Run(3);
        Assert.True(alone > 10);
        Assert.InRange(FromMiddle(s, s.System.Find("Io")!.Position), 1, 10);
    });

    /// <summary>
    /// At its closest the craft goes round a planet so fast that the view turns by up to 37 degrees a second to follow. The planet must not shudder: if the
    /// camera went on turning between two moves of the bodies, the planet would slip away a little and then jump back, 25 times a second.
    /// </summary>
    [Theory]
    [InlineData(1, "Jupiter")]
    [InlineData(0, "Saturn")]
    [InlineData(1, "Neptune")]
    public void APlanetThatIsPassedDoesNotShudder(int mission, string name) => TestApp.OnUiThread(() =>
    {
        const double frame = 1 / 75.0;
        var s = Riding(NumberedMissions.Numbered(mission), name); // half a second past it
        var body = s.System.Find(name)!;
        Point Place()
        {
            Assert.True(new Projector(s.Camera, 926, 583).TryProject(s.ScenePoint(body), out var at));
            return at;
        }
        var steps = new List<double>();
        double turned = 0;
        for (int k = 0; k < 75; k++)
        {
            var (before, craft, look) = (Place(), s.Missions.Craft!.Position, s.Camera.LookDirection);
            s.Frame(frame);
            turned += Vector3D.AngleBetween(look, s.Camera.LookDirection);
            double step = (Place() - before).Length;
            if (craft == s.Missions.Craft!.Position) Assert.Equal(0, step, 1e-6);
            else steps.Add(step);
        }
        output.WriteLine($"{name}: the view turns {turned:F0} degrees in a second, the planet moves at most {steps.Max():F1} pixels at a time");
        Assert.InRange(turned, 5, 41);
        Assert.True(steps.Max() < 8);
    });

    /// <summary>The same where the distance changes fastest for long: the whole path in 1981 (Voyager 1) and 1985 (Voyager 2), and riding along away from the Sun in 1992.</summary>
    [Theory]
    [InlineData(0, 1981, 10, true)]
    [InlineData(1, 1985, 3, true)]
    [InlineData(1, 1992, 12, true)]
    [InlineData(0, 1982, 6, false)]
    [InlineData(1, 1992, 12, false)]
    public void ASteadyZoomMovesTogetherWithTheBodies(int mission, int year, int month, bool whole) => TestApp.OnUiThread(() =>
    {
        const double frame = 1 / 75.0;
        var s = Riding(NumberedMissions.Numbered(mission));
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = Utc(year, month);
        if (whole) s.Missions.WholePathCommand.Execute(null);
        s.Seconds(2);
        s.Vm.Clock.IsRunning = true;
        for (int k = 0; k < 75; k++) s.Frame(frame); // up to its speed
        int alone = 0, together = 0;
        double start = s.Camera.LookDirection.Length, biggest = 0;
        for (int k = 0; k < 60; k++)
        {
            var (craft, view) = (s.Missions.Craft!.Position, View(s));
            s.Frame(frame);
            if (view == View(s)) continue;
            if (craft == s.Missions.Craft!.Position) alone++;
            else together++;
            biggest = Math.Max(biggest, Math.Abs(View(s).Item2.Length / view.Item2.Length - 1) * 463); // half of the view on the owner's screen
        }
        double zoom = Math.Log(s.Camera.LookDirection.Length / start) / 0.8;
        output.WriteLine($"{zoom:P1} a second: {together} with the bodies, {alone} alone, at most {biggest:F1} pixels at the edge");
        Assert.InRange(zoom, 0.05, 0.25);
        Assert.Equal(0, alone);
        Assert.InRange(together, 55, 60); // the bodies move in every picture, up to a hundred a second (until 2026-12-20 about 33 times a second, which made Vesta shake)
        Assert.True(biggest < 4);
    });

    [Fact]
    public void AnotherSizeOfTheViewFramesTheWholePathAtOnce() => TestApp.OnUiThread(() =>
    {
        var s = Riding(Voyager1);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = Utc(2026, 12, 15);
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(2);
        foreach (var size in new[] { new Size(376, 391), new Size(926, 583), new Size(926, 590), new Size(1150, 760) })
        {
            double before = s.Camera.LookDirection.Length;
            s.Viewport.Measure(size);
            s.Viewport.Arrange(new Rect(size));
            s.Frames(3);
            Assert.NotEqual(before, s.Camera.LookDirection.Length);
            s.Seconds(2);
            var now = View(s);
            s.Missions.WholePathCommand.Execute(null);
            s.Seconds(2);
            Assert.Equal(View(s).Item2.Length, now.Item2.Length, View(s).Item2.Length * 0.001);
        }
    });

    // ------------------------------------------------------------------ Cassini and Huygens

    private static readonly Mission CassiniHuygens = MissionCatalog.All.Single(m => m.Id == "cassini-huygens");
    private const double TitanKm = 2575.5;
    private static DateTime Touchdown => LandingSites.Huygens.TouchdownUtc;

    private static Vector3d V(Point3D p) => new(p.X, p.Y, p.Z);

    private static bool InView(TestScene s, Point3D p, double width = 1150, double height = 760)
    {
        var proj = new Projector(s.Camera, width, height);
        return proj.TryProject(p, out var at) && proj.IsOnScreen(at);
    }

    /// <summary>The landing place in the scene, on Titan as it is drawn.</summary>
    private static Point3D HuygensSite(TestScene s, double scale = 1)
    {
        var (titan, site) = (s.ScenePoint(s.System.Find("Titan")!), LandingSites.Huygens.FromCenterAt(s.System.JulianDateTT, scale));
        return new Point3D(titan.X + site.X, titan.Y + site.Y, titan.Z + site.Z);
    }

    /// <summary>The camera from Titan's center, in km.</summary>
    private static Vector3d FromTitan(TestScene s) => (V(s.Camera.Position) - V(s.ScenePoint(s.System.Find("Titan")!))) * AuKm;

    private static double AboveTitan(TestScene s)
    {
        var titan = s.System.Find("Titan")!;
        return SurfaceHeight.Km(titan, titan.Position + FromTitan(s) * (1 / AuKm), s.Vm.Clock.Utc);
    }

    /// <summary>Riding with the craft of an event, the clock stopped and the camera come to rest.</summary>
    private static TestScene Following(string eventName, DateTime? then = null)
    {
        var s = Riding(CassiniHuygens, eventName);
        s.Vm.Clock.IsRunning = false;
        if (then is { } utc)
        {
            s.Vm.Clock.Utc = utc;
            s.Seconds(2);
        }
        return s;
    }

    /// <summary>At the entry, the parachute, an hour later and the touchdown, Huygens and its landing place are in view, and the camera is well above Titan's ground.</summary>
    [Fact]
    public void HuygensAndItsLandingPlaceAreInViewOnTheWayDown() => TestApp.OnUiThread(() =>
    {
        var s = Following("Separation");
        Assert.Equal("Huygens", s.Missions.Craft!.Name);
        DateTime entry = Named(CassiniHuygens, "Entering the atmosphere").Utc, parachute = Named(CassiniHuygens, "Parachute").Utc;
        foreach (var (name, utc) in new[] { ("entry", entry), ("parachute", parachute), ("60 minutes later", parachute.AddMinutes(60)), ("touchdown", Touchdown) })
        {
            s.Vm.Clock.Utc = utc;
            s.Seconds(2);
            double away = DistanceKm(s), above = AboveTitan(s);
            output.WriteLine($"{name}: {away:N0} km from Huygens, {above:N0} km above Titan's ground, the path seen from {s.Controller.PathSeenFrom}");
            Assert.Same(s.Missions.Craft, s.Controller.Center);
            Assert.Equal("Huygens", s.Missions.Craft!.Name);
            Assert.NotNull(s.Controller.CraftMarker);
            Assert.True(InView(s, HuygensSite(s)), $"the landing place is out of view at {name}");
            Assert.True(above >= 50, $"{above:F0} km above the ground at {name}");
            Assert.Equal("606", s.Controller.PathSeenFrom);
        }
        Assert.Equal("Path shown over the ground of Titan, turning with it", s.Missions.PathNote);
        s.Vm.Clock.Utc = Named(CassiniHuygens, "Separation").Utc.AddDays(10); // on the way
        s.Seconds(2);
        Assert.Equal("Path shown as seen from Titan", s.Missions.PathNote);
        Assert.True(InView(s, s.ScenePoint(s.System.Find("Titan")!)));
    });

    /// <summary>For one Titan day at the automatic speed all of Titan is in view with the landing place on its near side, standing still, while day and night pass.</summary>
    [Fact]
    public void TheGroundStaysInFrontForOneTitanDay() => TestApp.OnUiThread(() =>
    {
        var s = Riding(CassiniHuygens, "Landing");
        var huygens = CassiniHuygens.CraftFor("huygens");
        var stop = MissionPace.StopAfter(CassiniHuygens, huygens, Touchdown)!.Value;
        s.Vm.Clock.IsRunning = true;
        double radius = TitanKm / AuKm, seconds = 0, step = 0, fastest = 0;
        Point? place = null;
        while (s.Vm.Clock.Utc < stop)
        {
            var (utc, look) = (s.Vm.Clock.Utc, s.Camera.LookDirection);
            s.Frame();
            seconds += 1 / 30.0;
            Assert.True(seconds < 300, $"the clock did not stop: {s.Vm.Clock.Utc:O}, running {s.Vm.Clock.IsRunning}, stop {stop:O}, pause {s.Vm.Clock.PauseAt:O}, rate {s.Vm.Clock.AutoSecondsPerSecond}");
            fastest = Math.Max(fastest, (s.Vm.Clock.Utc - utc).TotalSeconds * 30);
            Assert.True(Vector3D.AngleBetween(look, s.Camera.LookDirection) * 30 < 40.01);
            Assert.Equal("Huygens", s.Missions.Craft!.Name);
            Assert.NotNull(s.Controller.CraftMarker); // never behind Titan, and never gone for a frame
            Assert.Null(s.Controller.LandingPlaceMarker);
            if (seconds < 16) continue;
            var proj = new Projector(s.Camera, 926, 583);
            var center = s.ScenePoint(s.System.Find("Titan")!);
            Assert.True(proj.TryProject(center, out var at));
            double px = proj.PixelSize(radius, center);
            Assert.True(at.X - px > 0 && at.X + px < 926 && at.Y - px > 0 && at.Y + px < 583, $"Titan is at {at}, {px:F0} in radius");
            if (place is { } before) step = Math.Max(step, (at - before).Length);
            place = at;
        }
        output.WriteLine($"{seconds:F0} s, Titan moves at most {step:F3} pixels in a frame, {fastest:N0} times real time");
        Assert.True(step < 0.05, $"{step:F3} pixels");
        Assert.True(fastest < GroundFacts.For("606").GroundRate + 1);
        Assert.True(s.Missions.IsRideAlong);
    });

    /// <summary>Titan turns under a camera that stands still. The marker goes once behind the edge of Titan and comes back once in a Titan day, where the place goes out of sight.</summary>
    [Fact]
    public void MarkerIsHiddenBehindTitan() => TestApp.OnUiThread(() =>
    {
        var s = Following("Landing");
        s.Vm.GoToCommand.Execute("Titan");
        s.Settle();
        s.Frames(2);
        double far = 13_000 / AuKm;
        (s.Camera.Position, s.Camera.LookDirection, s.Camera.UpDirection) = (new Point3D(-far, 0, 0), new Vector3D(far, 0, 0), new Vector3D(0, 0, 1));
        int changes = 0, shown = 0, steps = 0;
        bool? last = null;
        for (double minutes = 1; minutes < 16.1 * 1440; minutes += 30, steps++)
        {
            s.Vm.Clock.Utc = Touchdown.AddMinutes(minutes);
            s.Controller.RefreshNow();
            var eye = FromTitan(s);
            var site = (V(HuygensSite(s)) - V(s.ScenePoint(s.System.Find("Titan")!))) * AuKm;
            double above = Vector3d.Dot(eye - site, site) / (eye - site).Length / site.Length; // how high the camera stands in the sky there
            bool visible = s.Controller.CraftMarker is not null;
            if (Math.Abs(above) > 0.005) Assert.True(visible == above > 0, $"{minutes} minutes: {above:F3}, {visible}");
            if (last is not null && visible != last) changes++;
            if (visible) shown++;
            last = visible;
        }
        output.WriteLine($"shown {shown} of {steps}, {changes} changes");
        Assert.Equal(2, changes);
        Assert.InRange(shown, 0.3 * steps, 0.5 * steps);
    });

    /// <summary>With "Body size" 50 the marker stays on the ground of the Titan that is drawn (inside Saturn, which is drawn 50 times too large as well), and the camera stays outside.</summary>
    [Fact]
    public void MarkerIsOnTheEnlargedTitan() => TestApp.OnUiThread(() =>
    {
        const double scale = 50;
        var s = Following("Landing", Touchdown.AddHours(3));
        s.Vm.Display.BodyScale = scale;
        s.Seconds(10); // the view goes back far enough to see all of it
        Assert.NotNull(s.Controller.CraftMarker);
        Assert.True(new Projector(s.Camera, 1150, 760).TryProject(HuygensSite(s, scale), out var site));
        Assert.True((s.Controller.CraftMarker.Value - site).Length < 0.1, $"{s.Controller.CraftMarker} against {site}");
        Assert.True(FromTitan(s).Length > 1.5 * scale * TitanKm);
        for (int k = 0; k < 200; k++) s.Controller.Wheel(120);
        s.Seconds(1);
        s.Settle();
        Assert.InRange(FromTitan(s).Length, scale * TitanKm + 200, scale * TitanKm + 400);

        // From the other side of Titan it is hidden.
        s.Vm.GoToCommand.Execute("Titan");
        s.Settle();
        var away = s.ScenePoint(s.System.Find("Titan")!) - HuygensSite(s, scale);
        away *= 5;
        (s.Camera.Position, s.Camera.LookDirection) = ((Point3D)away, -away);
        s.Controller.RefreshNow();
        Assert.Null(s.Controller.CraftMarker);
    });

    /// <summary>
    /// Following Huygens backwards over its separation: it goes back into Cassini, and the view moves to Cassini. In every frame one of them is in view, the
    /// view turns at most 40 degrees a second, and no marker jumps.
    /// </summary>
    [Fact]
    public void RunningBackwardsOverTheSeparation() => TestApp.OnUiThread(() =>
    {
        var s = Riding(CassiniHuygens, "Separation");
        var separation = Named(CassiniHuygens, "Separation").Utc;
        s.Vm.Clock.IsRunning = true;
        s.Seconds(3);
        Assert.Equal("Huygens", s.Missions.Craft!.Name);
        Assert.True(s.Vm.Clock.Utc > separation.AddMinutes(5));
        s.Vm.Clock.IsReversed = true;
        Point? before = null;
        var look = s.Camera.LookDirection;
        double seconds = 0, moved = 0;
        while (s.Vm.Clock.Utc > separation.AddMinutes(-20) && seconds < 30)
        {
            s.Frame();
            seconds += 1 / 30.0;
            var markers = s.Controller.OtherCraftMarkers.Select(m => (Point?)m).Append(s.Controller.CraftMarker).OfType<Point>().ToList();
            Assert.True(markers.Count > 0, $"neither craft is in view at {s.Vm.Clock.Utc:u}");
            Assert.True(Vector3D.AngleBetween(look, s.Camera.LookDirection) * 30 < 40.01, $"{Vector3D.AngleBetween(look, s.Camera.LookDirection) * 30:F1} degrees a second");
            if (before is { } b) moved = Math.Max(moved, markers.Min(m => (m - b).Length));
            before = s.Controller.CraftMarker ?? markers[0];
            look = s.Camera.LookDirection;
            if (s.Vm.Clock.Utc < separation) Assert.Empty(s.Controller.OtherCraftMarkers); // nothing is drawn for a carried craft
        }
        output.WriteLine($"{seconds:F1} s; a marker moved at most {moved:F1} pixels in a frame");
        Assert.Equal("Cassini", s.Missions.Craft!.Name);
        Assert.Equal("cassini", s.Missions.Session.Following!.Id);
        Assert.Same(s.Missions.Craft, s.Controller.Center);
        Assert.True(moved < 20);
        s.Seconds(2);
        Assert.True(FromMiddle(s, s.Missions.Craft.Position) < 1e-6);
    });

    /// <summary>
    /// A date typed in the middle of the 13 years: Cassini and Saturn are in view on the first frame, with the line of the orbit that Cassini is on and the one before,
    /// built in under 50 ms.
    /// </summary>
    [Fact]
    public void ADateIn2012() => TestApp.OnUiThread(() =>
    {
        var s = Following("Equinox");
        var saturn = s.System.Find("Saturn")!;
        var date = Utc(2012, 3, 15);
        s.Vm.SelectedDate = date;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        s.Frame();
        double ms = watch.Elapsed.TotalMilliseconds;
        Assert.Equal(date, s.Vm.Clock.Utc.Date); // the time of day is kept
        Assert.NotNull(s.Controller.CraftMarker);
        Assert.True(InView(s, s.ScenePoint(saturn)), "Saturn is out of view");
        Assert.Equal("699", s.Controller.PathSeenFrom);
        var past = s.Controller.MissionLines.PastPoints;
        Assert.True(past.Count > 0);
        Assert.True((past[^1] - new Point3D()).Length < 1e-12, "the line does not end at Cassini");

        // The line alone, from nothing.
        var craft = s.Missions.Craft!;
        double jd = s.System.JulianDateTT;
        watch.Restart();
        var line = new MissionLine(craft, null);
        line.Update(jd, PathFrame.Flyby, craft.Position, new PathView(V(s.Camera.Position) + craft.Position, 1150 / 2 / Math.Tan(22.5 * Math.PI / 180)));
        double build = watch.Elapsed.TotalMilliseconds;
        output.WriteLine($"the first frame took {ms:F0} ms; building the line {build:F1} ms, {line.Past.Count + line.Future.Count} points");
        Assert.True(build < 50, $"{build:F0} ms");
        s.Seconds(2);
        Assert.True(InView(s, s.ScenePoint(saturn)));
        Assert.True(FromMiddle(s, craft.Position) < 1e-6);
    });

    /// <summary>
    /// The whole path at Saturn: seen from Saturn, every orbit in view, drawn thin once and kept, with the one Cassini is on bright. Only the bright part changes,
    /// from one orbit to the next. Before Saturn it is the whole trip from the Sun, as for the Voyagers.
    /// </summary>
    [Fact]
    public void WholePathAtSaturnHasEveryOrbit() => TestApp.OnUiThread(() =>
    {
        var s = Following("Jupiter");
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(2);
        Assert.Same(s.System.Sun, s.Controller.Center);
        Assert.Empty(s.Controller.MissionLines.OrbitPoints);

        s.Missions.GoToEventCommand.Execute(Named(CassiniHuygens, "Equinox"));
        s.Missions.WholePathCommand.Execute(null);
        s.Seconds(2);
        var saturn = s.System.Find("Saturn")!;
        Assert.Same(saturn, s.Controller.Center);
        Assert.Equal("Saturn", s.Vm.FocusName);
        var lines = s.Controller.MissionLines;
        var orbits = lines.OrbitPoints;
        var bright = lines.PastPoints;
        output.WriteLine($"{orbits.Count / 2:N0} thin pieces, {bright.Count / 2:N0} bright");
        Assert.True(orbits.Count > 20_000);
        Assert.True(bright.Count > 0);
        Assert.Empty(lines.FuturePoints);

        // Every orbit is in view, with Saturn in the middle of what is left under a message.
        var proj = new Projector(s.Camera, 1150, 760);
        Assert.True(proj.TryProject(new Point3D(), out var middle));
        Assert.True((middle - new Point(575, (760 + RideCamera.MessageHeight(1150)) / 2)).Length < 1, $"Saturn is at {middle}");
        double fills = 0; // how far out the farthest orbit reaches, as a part of the room from Saturn to the edge
        foreach (var p in orbits)
        {
            Assert.True(proj.TryProject(p, out var at) && at.X > 0 && at.X < 1150 && at.Y > RideCamera.MessageHeight(1150) && at.Y < 760, $"{p} is at {at}");
            fills = Math.Max(fills, Math.Max(Math.Abs(at.X - middle.X) / middle.X, Math.Abs(at.Y - middle.Y) / (760 - middle.Y)));
        }
        output.WriteLine($"the orbits reach {fills:P0} of the way to the edge, {DistanceKm(s):N0} km away");
        Assert.InRange(fills, 0.75, 1);

        // The bright part is the orbit Cassini is on: it ends at the apoapses on either side of it.
        var track = s.Missions.Craft!.Track;
        var orbit = PathLines.OrbitAt(track, "699", s.System.JulianDateTT)!.Value;
        Assert.True((V(bright[0]) - track.RelativeAt(orbit.From)).Length * AuKm < 1);
        Assert.True((V(bright[^1]) - track.RelativeAt(orbit.To)).Length * AuKm < 1);

        // Running on, the thin lines are the same ones and the bright part changes with the orbit.
        s.Vm.Clock.IsRunning = true;
        var first = bright;
        while (AstroTime.ToJulianDayTT(s.Vm.Clock.Utc) < orbit.To + 1) s.Frame(0.1);
        Assert.Same(orbits, s.Controller.MissionLines.OrbitPoints);
        Assert.NotSame(first, s.Controller.MissionLines.PastPoints);
        Assert.Same(saturn, s.Controller.Center);
    });

    /// <summary>
    /// The first Whole path at Saturn does not stall: the orbits that frame it and the lines of all of them are worked out in the background when the mission
    /// starts, so the command only shows them (it took 0.13 to 0.43 s, Task 6).
    /// </summary>
    [Fact]
    public void TheFirstWholePathAtSaturnDoesNotStall() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        s.Missions.StartCommand.Execute(CassiniHuygens);
        s.Vm.Clock.IsRunning = false;
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(30)), "the background work did not finish");
        var cassini = s.Missions.MainCraft!;
        Assert.True(PathExtent.HasOrbitsReady(cassini.Track));
        // What the background made: any extent of the track gives the same frame and the same lines, without making them again.
        var extent = new PathExtent(cassini.Track, cassini.BodyPositionAt);
        var frame = extent.OrbitsAt(AstroTime.ToJulianDayTT(Utc(2012, 3, 15)))!;
        var lines = extent.OrbitLines(frame);
        s.Vm.Clock.Utc = Utc(2012, 3, 15);
        s.Seconds(1);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        s.Missions.WholePathCommand.Execute(null);
        double ms = watch.Elapsed.TotalMilliseconds;
        s.Frame();
        output.WriteLine($"Whole path took {ms:F0} ms, with its first frame {watch.Elapsed.TotalMilliseconds:F0} ms; {lines.Count / 2:N0} pieces");
        Assert.Same(s.System.Find("Saturn"), s.Controller.Center);
        Assert.Same(lines, s.Controller.MissionLines.OrbitLines); // not made again on this thread
        Assert.Equal(lines.Count, s.Controller.MissionLines.OrbitPoints.Count);
        Assert.True(ms < 50, $"{ms:F0} ms");
    });

    /// <summary>
    /// MESSENGER's 4,106 orbits of Mercury, every 20th drawn: when the background work is done, the whole path and its first picture take under half a second, and the
    /// note says which orbits are drawn (plan, Task 3). Timed in Release, alone.
    /// </summary>
    [Fact]
    public void TheWholePathAtMercuryDoesNotStall() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        s.Missions.StartCommand.Execute(MissionCatalog.All.Single(m => m.Id == "messenger"));
        s.Vm.Clock.IsRunning = false;
        Assert.True(s.Controller.Missions.OrbitsFound.Wait(TimeSpan.FromSeconds(60)), "the background work did not finish");
        s.Vm.Clock.Utc = Utc(2013, 1, 1);
        s.Seconds(1);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        s.Missions.WholePathCommand.Execute(null);
        s.Frame();
        double ms = watch.Elapsed.TotalMilliseconds;
        output.WriteLine($"Whole path with its first picture: {ms:F0} ms; {s.Missions.OrbitsNote}");
        Assert.Same(s.System.Find("Mercury"), s.Controller.Center);
        Assert.Equal("Every 20th of 4,106 orbits is drawn", s.Missions.OrbitsNote);
        Assert.True(ms < 500, $"{ms:F0} ms");
    });

    /// <summary>Saturn's own orbit, which any thread but the one that made this waits for until it may go on.</summary>
    private sealed class HeldOrbit(IOrbitModel own) : IOrbitModel, IDisposable
    {
        private readonly int _here = Environment.CurrentManagedThreadId;
        private readonly ManualResetEventSlim _mayGoOn = new();

        /// <summary>Puts it in the place of Saturn's orbit in a scene.</summary>
        public static HeldOrbit In(TestScene s)
        {
            var saturn = s.System.Find("Saturn")!;
            var held = new HeldOrbit(saturn.Orbit!);
            typeof(CelestialBody).GetField("<Orbit>k__BackingField", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(saturn, held);
            return held;
        }

        public void GoOn() => _mayGoOn.Set();

        /// <summary>How often the thread that made this has asked where Saturn is.</summary>
        public int AskedHere { get; private set; }

        public Vector3d PositionAt(double jdTT)
        {
            if (Environment.CurrentManagedThreadId == _here) AskedHere++;
            else _mayGoOn.Wait();
            return own.PositionAt(jdTT);
        }

        public double? PeriodDays => own.PeriodDays;
        public IReadOnlyList<Vector3d> SamplePath(double jdTT, int segments, double maxRadiusAu) => own.SamplePath(jdTT, segments, maxRadiusAu);
        public OrbitSummary Describe(double jdTT) => own.Describe(jdTT);
        public void Dispose() => _mayGoOn.Set(); // whatever happened, the other thread ends
    }

    /// <summary>The points of the path ahead that are near Saturn's orbit, farther from the Sun than Jupiter ever is: the years in orbit, and the last of the way there.</summary>
    private static int PointsAtSaturn(TestScene s)
    {
        var sun = s.ScenePoint(s.System.Sun);
        return s.Controller.MissionLines.FuturePoints.Count(p => (p - sun).Length > 8.9);
    }

    private static void UntilFound(TestScene s) =>
        Assert.True(SpinWait.SpinUntil(() => s.Controller.Missions.OrbitsFound.IsCompleted, TimeSpan.FromSeconds(60)), "the background work did not finish");

    /// <summary>
    /// When the mission starts, and from three days after launch, the line is seen from the Sun, with the 13 years at Saturn in it. They are worked out in the
    /// background, so the window does not stall (it did for 0.3 to 1.4 s, to ask some 150,000 times where Saturn is).
    /// </summary>
    [Fact]
    public void TheFirstLineSeenFromTheSunDoesNotStall() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        using var saturn = HeldOrbit.In(s);
        saturn.GoOn();
        s.Missions.StartCommand.Execute(CassiniHuygens);
        s.Vm.Clock.IsRunning = false;
        s.Seconds(2);
        Assert.Equal("399", s.Controller.PathSeenFrom);
        UntilFound(s);
        s.Vm.Clock.Utc = CassiniHuygens.Events[0].Utc.AddDays(5);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        s.Frame();
        double ms = watch.Elapsed.TotalMilliseconds;
        output.WriteLine($"the frame took {ms:F0} ms; {PointsAtSaturn(s):N0} points at Saturn; asked {saturn.AskedHere} times where Saturn is since the start");
        Assert.True(saturn.AskedHere < 3_000, $"{saturn.AskedHere}");
        Assert.Equal(PathLines.SunId, s.Controller.PathSeenFrom);
        Assert.True(PointsAtSaturn(s) > 1_000);
        Assert.True(ms < 100, $"{ms:F0} ms");
    });

    /// <summary>
    /// A date typed at once, before the years at Saturn are ready: the line is drawn without them, no frame waits, and they come by themselves as soon as they
    /// are ready, with the clock stopped and the camera still.
    /// </summary>
    [Fact]
    public void YearsInOrbitThatAreNotReadyComeByThemselves() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        using var saturn = HeldOrbit.In(s);
        s.Missions.StartCommand.Execute(CassiniHuygens);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = Utc(1998, 10, 1);
        s.Seconds(8); // the camera has arrived
        Assert.Equal(PathLines.SunId, s.Controller.PathSeenFrom);
        Assert.False(s.Controller.Missions.OrbitsFound.IsCompleted);
        int before = PointsAtSaturn(s);
        var (ahead, camera) = (s.Controller.MissionLines.FuturePoints, s.Camera.Position);
        Assert.True(ahead.Count > 0);
        s.Frames(3);
        Assert.Same(ahead, s.Controller.MissionLines.FuturePoints); // nothing is drawn again for nothing

        saturn.GoOn();
        UntilFound(s);
        s.Frame();
        output.WriteLine($"{before:N0} points at Saturn before, {PointsAtSaturn(s):N0} after");
        Assert.Equal(camera, s.Camera.Position);
        Assert.True(before < 200 && PointsAtSaturn(s) > 1_000);
        ahead = s.Controller.MissionLines.FuturePoints;
        s.Frames(3);
        Assert.Same(ahead, s.Controller.MissionLines.FuturePoints);
    });

    /// <summary>
    /// Leaving the mission while the years at Saturn are being worked out, for another one or for none, and coming back: what is ready late for the mission that was
    /// left draws nothing. Following Huygens and then Cassini again keeps what was started.
    /// </summary>
    [Fact]
    public void LeavingWhileTheYearsInOrbitAreWorkedOut() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        using var saturn = HeldOrbit.In(s);
        s.Missions.StartCommand.Execute(CassiniHuygens);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = Utc(1998, 10, 1);
        s.Frames(3);
        var left = s.Controller.Missions.OrbitsFound;
        s.Missions.LeaveCommand.Execute(null);
        s.Frames(3);
        Assert.Empty(s.Controller.MissionLines.FuturePoints);
        s.Missions.StartCommand.Execute(CassiniHuygens);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = Utc(2005, 1, 10); // Huygens flies by itself
        s.Frames(3);
        var started = s.Controller.Missions.OrbitsFound;
        Assert.NotSame(left, started);
        s.Missions.FollowCraftCommand.Execute(CassiniHuygens.Craft[1]);
        s.Frames(3);
        s.Missions.FollowCraftCommand.Execute(CassiniHuygens.Craft[0]);
        s.Vm.Clock.Utc = Utc(1998, 10, 1);
        s.Seconds(3);
        Assert.Same(started, s.Controller.Missions.OrbitsFound);
        Assert.False(started.IsCompleted || left.IsCompleted);

        saturn.GoOn();
        UntilFound(s);
        s.Frame();
        Assert.True(PointsAtSaturn(s) > 1_000);
        s.Missions.LeaveCommand.Execute(null);
        Assert.True(SpinWait.SpinUntil(() => left.IsCompletedSuccessfully, TimeSpan.FromSeconds(60)));
        s.Seconds(1);
        Assert.Empty(s.Controller.MissionLines.PastPoints);
        Assert.Empty(s.Controller.MissionLines.FuturePoints);
    });

    /// <summary>At 10:32 UTC Cassini's marker goes, and Saturn stays in view, also on a later date.</summary>
    [Fact]
    public void TheEndLeavesSaturnInView() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        s.Missions.StartCommand.Execute(CassiniHuygens);
        s.Vm.Clock.IsRunning = false;
        s.Missions.GoToEventCommand.Execute(Named(CassiniHuygens, "The end"));
        s.Seconds(2);
        var saturn = s.System.Find("Saturn")!;
        var end = new DateTime(2017, 9, 15, 10, 32, 0, DateTimeKind.Utc);
        s.Vm.Clock.IsRunning = true;
        for (int k = 0; k < 900 && s.Vm.Clock.IsRunning; k++) s.Frame();
        Assert.Equal(end, s.Vm.Clock.Utc);
        s.Seconds(3);
        Assert.Null(s.Controller.CraftMarker);
        Assert.True(InView(s, s.ScenePoint(saturn)));
        Assert.InRange(FromMiddle(s, saturn.Position), 0.1, 15);
        s.Vm.Clock.Utc = Utc(2020);
        s.Seconds(2);
        Assert.Null(s.Controller.CraftMarker);
        Assert.True(InView(s, s.ScenePoint(saturn)));
    });

    /// <summary>
    /// The craft not followed has its marker and its name, and its path thin and plain, as seen from where the followed one's is. Nothing is drawn for Huygens
    /// before it separates.
    /// </summary>
    [Fact]
    public void TheOtherCraftIsShownWithAThinPath() => TestApp.OnUiThread(() =>
    {
        var s = Following("Titan", Named(CassiniHuygens, "Separation").Utc.AddHours(-1));
        Assert.Equal("Cassini", s.Missions.Craft!.Name);
        Assert.Empty(s.Controller.OtherCraftMarkers);
        Assert.Empty(s.Controller.MissionLines.OtherPoints);

        s.Vm.Clock.Utc = Named(CassiniHuygens, "Separation").Utc.AddDays(2);
        s.Seconds(2);
        Assert.Equal("Cassini", s.Missions.Craft!.Name);
        Assert.Single(s.Controller.OtherCraftMarkers);
        Assert.Contains(s.Controller.Labels, l => l == "Huygens");
        Assert.True(s.Controller.MissionLines.OtherPoints.Count > 0);

        s.Missions.GoToEventCommand.Execute(Named(CassiniHuygens, "Entering the atmosphere"));
        s.Seconds(2);
        Assert.Equal("Huygens", s.Missions.Craft!.Name);
        Assert.True(s.Controller.MissionLines.OtherPoints.Count > 0);
        Assert.Contains(s.Controller.Labels, l => l == "Huygens");
    });

    /// <summary>
    /// Following Huygens over Titan's turning ground, Cassini's thin path is drawn over the same ground, as Huygens' own line is: it stays where it is over
    /// Titan while Titan turns, and the two lines meet where Huygens separated. Drawn among the stars, it swept across the view once a Titan day, and its
    /// separation was far from Huygens' (seen in the Task 6 pictures).
    /// </summary>
    [Fact]
    public void TheOtherCraftsPathTurnsWithTheGroundToo() => TestApp.OnUiThread(() =>
    {
        var s = Following("Landing", Touchdown.AddHours(5));
        var titan = s.System.Find("Titan")!;
        // The other craft's line in Titan's own axes, in km from its center.
        List<Vector3d> OverTheGround()
        {
            var (center, axes) = (V(s.ScenePoint(titan)), LandingSites.Huygens.AxesAt(s.System.JulianDateTT).Transpose());
            return s.Controller.MissionLines.OtherPoints.Select(p => axes * (V(p) - center) * AuKm).ToList();
        }
        // How far the start of Huygens' line, its separation, is from the other line, as a part of its distance from Titan.
        double SeparationOffTheOtherLine()
        {
            var start = V(s.Controller.MissionLines.PastPoints[0]);
            var others = s.Controller.MissionLines.OtherPoints.Select(V).ToList();
            double nearest = double.PositiveInfinity;
            for (int k = 0; k + 1 < others.Count; k += 2)
            {
                var (a, b) = (others[k], others[k + 1]);
                double t = Math.Clamp(Vector3d.Dot(start - a, b - a) / Math.Max(1e-30, (b - a).LengthSquared), 0, 1);
                nearest = Math.Min(nearest, (a + (b - a) * t - start).Length);
            }
            return nearest / (start - V(s.ScenePoint(titan))).Length;
        }

        Assert.Equal("Huygens", s.Missions.Craft!.Name);
        var first = OverTheGround();
        Assert.NotEmpty(first);
        double offFirst = SeparationOffTheOtherLine();
        s.Vm.Clock.Utc = Touchdown.AddDays(6);
        s.Seconds(2);
        var later = OverTheGround();
        double offLater = SeparationOffTheOtherLine();
        double moved = Math.Max((later[0] - first[0]).Length, (later[^1] - first[^1]).Length);
        output.WriteLine($"{first.Count} and {later.Count} points; the ends moved {moved:N0} km over the ground in 6 days; " +
                         $"the separation is {offFirst:P3} and {offLater:P3} of its distance off the other line");
        Assert.True(moved < 1, $"Cassini's line moved {moved:N0} km over Titan's ground");
        Assert.True(Math.Max(offFirst, offLater) < 1e-3, $"{offFirst:P3}, {offLater:P3}");
    });

    /// <summary>
    /// When the clock reaches an event of the other craft, the view goes to it: the craft is in the middle within 1.5 real seconds, and the view turns at most 40
    /// degrees a second, here from Huygens on Titan to Cassini at Enceladus.
    /// </summary>
    [Fact]
    public void SwitchingCraftMovesTheCameraGently() => TestApp.OnUiThread(() =>
    {
        var enceladus = Named(CassiniHuygens, "Enceladus");
        var s = Following("Last data", enceladus.Utc.AddMinutes(-2));
        Assert.Equal("Huygens", s.Missions.Craft!.Name);
        s.Vm.Clock.IsRunning = true;
        var look = s.Camera.LookDirection;
        double seconds = 0, arrived = double.NaN, fastest = 0;
        while (seconds < 12)
        {
            s.Frame();
            fastest = Math.Max(fastest, Vector3D.AngleBetween(look, s.Camera.LookDirection) * 30);
            look = s.Camera.LookDirection;
            if (s.Missions.Craft!.Name == "Cassini")
            {
                seconds += 1 / 30.0;
                if (double.IsNaN(arrived) && FromMiddle(s, s.Missions.Craft.Position) < 1e-6) arrived = seconds;
                Assert.Same(s.Missions.Craft, s.Controller.Center);
            }
            else Assert.True(s.Vm.Clock.Utc < enceladus.Utc.AddSeconds(1));
        }
        output.WriteLine($"at Cassini after {arrived:F2} s, at most {fastest:F1} degrees a second");
        Assert.InRange(arrived, 0, 1.55);
        Assert.True(fastest < 40.01);
        Assert.InRange(FromMiddle(s, s.System.Find("Enceladus")!.Position), 0, 15);
    });

    /// <summary>
    /// From the stop a Titan day after the landing, Play runs on with Huygens on Titan's ground until Cassini's next event, Enceladus. The view goes to Cassini as
    /// the clock enters that event's slow window, gently (in 1.5 s, at most 40 degrees a second), so that at the closest approach Cassini is in the middle and
    /// Enceladus is in view. It used to change only at the closest approach, and the camera arrived with Enceladus thousands of km behind it, off the screen.
    /// </summary>
    [Fact]
    public void FromHuygensOnTheGroundPlayShowsCassiniAtEnceladus() => TestApp.OnUiThread(() =>
    {
        var enceladus = Named(CassiniHuygens, "Enceladus");
        var s = Riding(CassiniHuygens, "Landing");
        var stop = MissionPace.StopAfter(CassiniHuygens, CassiniHuygens.CraftFor("huygens"), Touchdown)!.Value;
        s.Vm.Clock.IsRunning = true;
        for (int k = 0; k < 3000 && s.Vm.Clock.IsRunning; k++) s.Frame();
        Assert.Equal((stop, false), (s.Vm.Clock.Utc, s.Vm.Clock.IsRunning));
        Assert.Equal(("Huygens", MissionState.Landed), (s.Missions.Craft!.Name, s.Missions.State));

        s.Vm.Clock.IsRunning = true; // Play
        var window = enceladus.Utc - enceladus.SlowHalfWidth;
        var look = s.Camera.LookDirection;
        double seconds = 0, switched = double.NaN, arrived = double.NaN, fastest = 0, rate = s.Vm.Clock.AutoSecondsPerSecond!.Value, steepest = 0;
        while (s.Vm.Clock.Utc < enceladus.Utc)
        {
            Assert.True(seconds < 600 && s.Vm.Clock.IsRunning, $"{s.Vm.Clock.Utc:O}, running {s.Vm.Clock.IsRunning}");
            // Months on the ground go quickly in long frames; the day before the window, and all of it, frame by frame.
            double frame = s.Vm.Clock.Utc < window.AddDays(-1) ? 0.25 : 1 / 30.0;
            s.Frame(frame);
            seconds += frame;
            if (frame > 0.1)
            {
                (look, rate) = (s.Camera.LookDirection, s.Vm.Clock.AutoSecondsPerSecond!.Value);
                continue;
            }
            fastest = Math.Max(fastest, Vector3D.AngleBetween(look, s.Camera.LookDirection) / frame);
            look = s.Camera.LookDirection;
            steepest = Math.Max(steepest, s.Vm.Clock.AutoSecondsPerSecond!.Value / rate);
            rate = s.Vm.Clock.AutoSecondsPerSecond!.Value;
            if (double.IsNaN(switched) && s.Missions.Craft!.Name == "Cassini") switched = seconds;
            if (!double.IsNaN(switched) && double.IsNaN(arrived) && FromMiddle(s, s.Missions.Craft!.Position) < 1e-6) arrived = seconds;
        }
        var moon = s.System.Find("Enceladus")!;
        output.WriteLine($"Cassini followed {seconds - switched:F1} real s before the closest approach, in the middle {arrived - switched:F2} s after the switch; " +
                         $"at most {fastest:F1} degrees a second, speed up at most {steepest:F2}x a frame; at the closest approach Enceladus is " +
                         $"{FromMiddle(s, moon.Position):F1} degrees from the middle, the camera {DistanceKm(s):N0} km from Cassini");
        Assert.Equal("Cassini", s.Missions.Craft!.Name);
        Assert.Equal("cassini", s.Missions.Session.Following!.Id);
        Assert.Same(s.Missions.Craft, s.Controller.Center);
        Assert.True(FromMiddle(s, s.Missions.Craft.Position) < 1e-6, "Cassini is not in the middle");
        Assert.True(InView(s, s.ScenePoint(moon)), "Enceladus is out of view");
        Assert.InRange(arrived - switched, 0, 1.55);
        Assert.True(fastest < 40.01, $"{fastest:F1} degrees a second");
        Assert.True(steepest <= 3, $"{steepest:F2}x in a frame");
        Assert.True(s.Vm.Clock.Utc - enceladus.Utc < TimeSpan.FromSeconds(60)); // the frame that reached it
    });

    /// <summary>
    /// Any date, event and view with two craft: the camera always has a place, it is centered on something that exists then, and the craft followed is never
    /// one that is carried.
    /// </summary>
    [Fact]
    public void AnyDateInAnyViewIsSafeWithTwoCraft() => TestApp.OnUiThread(() =>
    {
        var s = Riding(CassiniHuygens);
        var random = new Random(7);
        var dates = new[] { DateTime.MinValue, Utc(1990), CassiniHuygens.LaunchUtc, Utc(2004, 12, 25), Named(CassiniHuygens, "Separation").Utc.AddMinutes(-1),
            Touchdown.AddMinutes(-30), Touchdown.AddDays(3), Utc(2012, 3, 15), new DateTime(2017, 9, 15, 10, 32, 0, DateTimeKind.Utc), Utc(2040), DateTime.MaxValue };
        for (int k = 0; k < 150; k++)
        {
            switch (random.Next(8))
            {
                case 0: s.Missions.RideAlongCommand.Execute(null); break;
                case 1: s.Missions.WholePathCommand.Execute(null); break;
                case 2: s.Vm.GoToCommand.Execute("Titan"); s.Settle(); break;
                case 3: s.Missions.GoToEventCommand.Execute(CassiniHuygens.Events[random.Next(CassiniHuygens.Events.Count)]); break;
                case 4: s.Vm.PlayBackwardCommand.Execute(null); break;
                case 5: s.Controller.Wheel(random.Next(2) * 240 - 120); s.Settle(); break;
                case 6: s.Vm.Clock.Utc = dates[random.Next(dates.Length)]; break;
                case 7: s.Missions.NextEventCommand.Execute(null); break;
            }
            s.Frames(random.Next(1, 20));
            var (position, look, up) = View(s);
            Assert.True(double.IsFinite(position.X + position.Y + position.Z + look.X + look.Y + look.Z + up.X + up.Y + up.Z) && look.Length > 0 && up.Length > 0);
            if (s.Missions.State == MissionState.BeforeLaunch) Assert.IsNotType<Spacecraft>(s.Controller.Center);
            Assert.Equal(s.Controller.Center!.Name, s.Vm.FocusName);
            Assert.NotEqual(MissionState.Carried, s.Missions.State);
            Assert.Same(s.Missions.Craft, s.System.Craft);
            Assert.DoesNotContain(s.Missions.Craft, s.System.OtherCraft);
        }
    });

    /// <summary>The craft followed changes only at an event, where both craft's automatic speed is the same: it does not step.</summary>
    [Fact]
    public void SwitchingAtAnEventKeepsThePace() => TestApp.OnUiThread(() =>
    {
        foreach (var e in CassiniHuygens.Events)
            foreach (var craft in CassiniHuygens.Craft)
                foreach (double off in new[] { -0.2, 0, 0.2 }) // real seconds at the event's pace
                {
                    var utc = e.Utc.AddSeconds(off * MissionPace.At(CassiniHuygens, CassiniHuygens.CraftFor(e.CraftId), e.Utc).Rate);
                    double from = MissionPace.At(CassiniHuygens, craft, utc).Rate, to = MissionPace.At(CassiniHuygens, CassiniHuygens.CraftFor(e.CraftId), utc).Rate;
                    Assert.True(Math.Max(from / to, to / from) <= 3, $"{e.Name}, from {craft.Name}: {from:N0} to {to:N0}");
                }
    });

    /// <summary>The camera at six Voyager events and at the entry and touchdown of every Mars landing, at rest and after running for three seconds, as on main at cac4e1d.</summary>
    [Fact]
    public void VoyagerAndMarsViewsAreUnchanged() => TestApp.OnUiThread(() =>
    {
        using var file = System.IO.File.OpenRead(System.IO.Path.Combine(AppContext.BaseDirectory, "Data", "views-cac4e1d.json"));
        using var json = System.Text.Json.JsonDocument.Parse(file);
        int count = 0;
        foreach (var row in json.RootElement.EnumerateArray())
        {
            var m = MissionCatalog.All.Single(m => m.Id == row.GetProperty("mission").GetString());
            string name = row.GetProperty("event").GetString()!;
            bool ran = row.GetProperty("ran").GetBoolean();
            var e = name == "Landing" ? m.Events.Single(x => x.Utc == m.Landing!.TouchdownUtc) : m.Events.Single(x => x.Name == name);
            var s = new TestScene();
            s.Missions.StartCommand.Execute(m);
            s.Vm.Clock.IsRunning = false;
            s.Missions.GoToEventCommand.Execute(e);
            s.Seconds(2);
            if (ran)
            {
                s.Vm.Clock.IsRunning = true;
                s.Seconds(3);
            }
            double[] Read(string key) => row.GetProperty(key).EnumerateArray().Select(x => x.GetDouble()).ToArray();
            var (p, l, u) = (Read("position"), Read("look"), Read("up"));
            double far = new Vector3D(l[0], l[1], l[2]).Length;
            string what = $"{m.Name}, {name}{(ran ? ", ran" : "")}";
            Assert.Equal(row.GetProperty("center").GetString(), s.Controller.Center!.Name);
            Assert.Equal(DateTime.Parse(row.GetProperty("utc").GetString()!, null, System.Globalization.DateTimeStyles.RoundtripKind), s.Vm.Clock.Utc);
            Assert.True((s.Camera.Position - new Point3D(p[0], p[1], p[2])).Length < 1e-9 * far, $"{what}: position");
            Assert.True((s.Camera.LookDirection - new Vector3D(l[0], l[1], l[2])).Length < 1e-9 * far, $"{what}: look");
            Assert.True((s.Camera.UpDirection - new Vector3D(u[0], u[1], u[2])).Length < 1e-9, $"{what}: up");
            count++;
        }
        Assert.Equal(2 * (6 + 2 * 8), count);
    });
}
