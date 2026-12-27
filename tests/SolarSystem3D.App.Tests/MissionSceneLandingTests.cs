using System.Reflection;
using System.Windows;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

internal static class TestWindowCamera
{
    public static PerspectiveCamera Camera(this TestWindow w) => (PerspectiveCamera)w.Viewport.Camera!;
}

/// <summary>The landings on Mars and Venus with the app's own scene and camera: what the user would see, frame by frame.</summary>
public class MissionSceneLandingTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7, MarsKm = 3389.5;
    private static readonly IReadOnlyList<Mission> Landings = MissionCatalog.All.Where(m => m.Landing is { BodyFixedKm: null }).ToArray();
    private static readonly Mission Curiosity = Landings.Single(m => m.Id == "curiosity"), Tianwen = Landings.Single(m => m.Id == "tianwen-1");

    public static TheoryData<string> Ids
    {
        get
        {
            var ids = new TheoryData<string>();
            foreach (var m in Landings) ids.Add(m.Id);
            return ids;
        }
    }

    private static Mission Find(string id) => Landings.Single(m => m.Id == id);
    private static MissionEvent Entry(Mission m) => m.Events.Single(e => e.Name == "Entering the atmosphere");
    private static DateTime Touchdown(Mission m) => m.Landing!.TouchdownUtc;

    private static TestScene Starting(Mission m)
    {
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        return s;
    }

    /// <summary>The clock stopped at a date, and the camera come to rest.</summary>
    private static TestScene At(Mission m, DateTime utc)
    {
        var s = Starting(m);
        GoTo(s, utc);
        return s;
    }

    private static void GoTo(TestScene s, DateTime utc)
    {
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = utc;
        s.Seconds(2);
    }

    /// <summary>The planet that the mission lands on: Mars, or Venus for a Venera.</summary>
    private static CelestialBody Mars(TestScene s) => s.System.Find(PlanetOf(s.Missions.Current!))!;
    private static string PlanetOf(Mission m) => m.Landing!.BodyId == "299" ? "Venus" : "Mars";
    private static Vector3d V(Point3D p) => new(p.X, p.Y, p.Z);
    private static Vector3d V(Vector3D p) => new(p.X, p.Y, p.Z);

    /// <summary>The camera from the center of Mars, in km.</summary>
    private static Vector3d Eye(TestScene s) => (V(s.Camera.Position) - V(s.ScenePoint(Mars(s)))) * AuKm;

    /// <summary>The date that the scene was drawn for: up to a frame behind the clock.</summary>
    private static double DrawnJd(TestScene s) => s.System.JulianDateTT;

    /// <summary>The landing place in the scene.</summary>
    private static Point3D Site(TestScene s, double scale = 1)
    {
        var (mars, site) = (s.ScenePoint(Mars(s)), s.Missions.Craft!.Landing!.FromCenterAt(DrawnJd(s), scale));
        return new Point3D(mars.X + site.X, mars.Y + site.Y, mars.Z + site.Z);
    }

    private static Point OnScreen(TestScene s, Point3D p, double width = 1150, double height = 760)
    {
        Assert.True(new Projector(s.Camera, width, height).TryProject(p, out var at));
        return at;
    }

    /// <summary>How far the ground is below the camera, in km.</summary>
    private static double AboveGround(TestScene s)
    {
        var (mars, eye) = (Mars(s), Eye(s));
        return SurfaceHeight.Km(mars, mars.Position + eye * (1 / AuKm), s.Vm.Clock.Utc);
    }

    /// <summary>What a user's drag does: presses, turns the view about the middle, and lets go.</summary>
    private static void Drag(TestScene s, double degrees = 20)
    {
        s.Controller.Missions.Press();
        s.Controller.Missions.Drag();
        var m = new Matrix3D();
        m.Rotate(new Quaternion(s.Camera.UpDirection, degrees));
        (s.Camera.Position, s.Camera.LookDirection) = (m.Transform(s.Camera.Position), m.Transform(s.Camera.LookDirection));
        s.Frame();
        s.Controller.Missions.Release();
    }

    private static void SameView(TestScene expected, TestScene actual, string what)
    {
        double turned = Vector3D.AngleBetween(expected.Camera.LookDirection, actual.Camera.LookDirection), rolled = Vector3D.AngleBetween(expected.Camera.UpDirection, actual.Camera.UpDirection);
        double distance = actual.Camera.LookDirection.Length / expected.Camera.LookDirection.Length;
        Assert.True(turned < 0.2 && rolled < 0.5 && Math.Abs(distance - 1) < 0.01, $"{what}: {turned:F2} degrees turned, {rolled:F2} rolled, {distance:F3} of the distance");
        Assert.Equal(expected.Controller.Center!.Name, actual.Controller.Center!.Name);
    }

    // ------------------------------------------------------------------ the view from the side

    /// <summary>
    /// The craft is in the middle, its landing place is in the view and not above it, and straight down on the screen is down to Mars. Also in the smallest
    /// window. The camera is well above the ground.
    /// </summary>
    [Theory, MemberData(nameof(Ids))]
    public void TheCraftAndItsLandingPlaceAreInTheView(string id) => TestApp.OnUiThread(() =>
    {
        var m = Find(id);
        var s = Starting(m);
        DateTime entry = Entry(m).Utc, touchdown = Touchdown(m);
        foreach (var (name, utc) in new[] { ("10 min before", entry.AddMinutes(-10)), ("5 min before", entry.AddMinutes(-5)), ("entry", entry), ("2 min later", entry.AddMinutes(2)),
                     ("halfway", entry + (touchdown - entry) / 2), ("touchdown", touchdown) })
        {
            GoTo(s, utc);
            Assert.Same(s.Missions.Craft, s.Controller.Center);
            var (craft, site) = (OnScreen(s, new Point3D()), OnScreen(s, Site(s)));
            var down = OnScreen(s, (Point3D)(0.01 * (Vector3D)s.ScenePoint(Mars(s)))) - craft;
            double away = ((Vector3D)s.Camera.Position).Length * AuKm, above = AboveGround(s);
            double sun = 90 - Vector3D.AngleBetween((Vector3D)s.ScenePoint(s.System.Sun), Site(s) - s.ScenePoint(Mars(s)));
            output.WriteLine($"{m.Name}, {name}: {away:N0} km away, {above:N0} km above the ground, the landing place is at {site.X - craft.X:F0},{site.Y - craft.Y:F0} from the middle, the Sun {sun:F0} degrees high there");
            Assert.True((craft - new Point(575, 380)).Length < 0.01);
            Assert.True(down.Y > 0 && Math.Abs(down.X) < 0.05 * down.Y, $"down is {down} at {name}");
            Assert.True(site.Y >= craft.Y - 0.5);
            Assert.InRange(away, 499, 25_000);
            if (name == "touchdown") Assert.Equal(500, away, 0.1);
            Assert.True(above >= 250, $"{above:F0} km above the ground at {name}");
            foreach (var (width, height) in new[] { (1150.0, 760.0), (926.0, 583.0), (376.0, 392.0) })
            {
                var at = OnScreen(s, Site(s), width, height);
                Assert.True(at.X > 0.04 * width && at.X < 0.96 * width && at.Y > 0 && at.Y < 0.97 * height, $"{name}, {width} wide: the landing place is at {at}");
            }
        }
    });

    /// <summary>From before the view from the side to half an hour after the touchdown, and back again: the craft stays in the middle, and nothing turns fast or jumps.</summary>
    [Theory, MemberData(nameof(Ids))]
    public void TheViewOfALandingTurnsGentlyBothWays(string id) => TestApp.OnUiThread(() =>
    {
        var m = Find(id);
        DateTime first = Entry(m).Utc.AddMinutes(-12), last = Touchdown(m).AddMinutes(30);
        var s = At(m, first);
        const double frame = 1 / 15.0; // the bodies move in each of these
        foreach (bool back in new[] { false, true })
        {
            s.Vm.Clock.IsReversed = back;
            s.Vm.Clock.IsRunning = true;
            double turn = 0, roll = 0, zoom = 1, lowest = double.PositiveInfinity, seconds = 0;
            var before = (s.Camera.LookDirection, s.Camera.UpDirection);
            while (back ? s.Vm.Clock.Utc > first : s.Vm.Clock.Utc < last)
            {
                s.Frame(frame);
                seconds += frame;
                var now = (s.Camera.LookDirection, s.Camera.UpDirection);
                turn = Math.Max(turn, Vector3D.AngleBetween(before.LookDirection, now.LookDirection) / frame);
                var carried = RideCamera.Carry(V(before.UpDirection), V(before.LookDirection).Normalized(), V(now.LookDirection).Normalized());
                roll = Math.Max(roll, RideCamera.AngleDegrees(carried, V(now.UpDirection)) / frame);
                zoom = Math.Max(zoom, Math.Max(now.LookDirection.Length / before.LookDirection.Length, before.LookDirection.Length / now.LookDirection.Length));
                if (Eye(s).Length - (m.Landing!.BodyId == "299" ? 6_051 : 3_376) < Math.Min(lowest, 300) + 25) lowest = Math.Min(lowest, AboveGround(s)); // worked out only where it can count
                before = now;
                Assert.Same(s.Missions.Craft, s.Controller.Center);
                Assert.True((s.Camera.Position + s.Camera.LookDirection - new Point3D()).Length < 1e-6 * s.Camera.LookDirection.Length);
                Assert.Equal(m.Landing!.BodyId, s.Controller.PathSeenFrom);
                Assert.True(seconds < 240);
            }
            output.WriteLine($"{m.Name}, {(back ? "backward" : "forward")}: {seconds:F0} s, at most {turn:F1} degrees turned and {roll:F1} rolled a second, {zoom:F3} zoomed a frame, {lowest:N0} km above the ground at the lowest");
            Assert.InRange(lowest, 250, 300);
            Assert.True(turn < 40.01, $"{turn:F1} degrees a second");
            Assert.True(roll < 25, $"{roll:F1} degrees a second");
            Assert.True(zoom < 1.11);
        }
    });

    /// <summary>A typed date, "Next event", and running there forward or backward all give the same view at the same date.</summary>
    [Theory]
    [InlineData("curiosity")]
    [InlineData("pathfinder")]
    [InlineData("phoenix")]
    [InlineData("tianwen-1")]
    public void OneDateHasOneView(string id) => TestApp.OnUiThread(() =>
    {
        var m = Find(id);
        DateTime entry = Entry(m).Utc, touchdown = Touchdown(m);
        TestScene typed = Starting(m), ran = Starting(m), next = Starting(m);
        foreach (var utc in new[] { entry.AddMinutes(-6), entry, entry.AddMinutes(3), touchdown, touchdown.AddSeconds(60), touchdown.AddHours(6) })
        {
            GoTo(typed, utc);
            foreach (bool back in new[] { false, true })
            {
                GoTo(ran, back ? utc.AddMinutes(utc > touchdown.AddHours(1) ? 60 : 6) : utc.AddMinutes(-6));
                ran.Vm.Clock.IsReversed = back;
                ran.Vm.Clock.IsRunning = true;
                int frames = 0;
                while (back ? ran.Vm.Clock.Utc > utc : ran.Vm.Clock.Utc < utc) // the last step ends exactly there
                {
                    double left = (utc - ran.Vm.Clock.Utc).Duration().TotalSeconds;
                    ran.Frame(Math.Max(1e-5, Math.Min(0.1, left / ran.Vm.Clock.AutoSecondsPerSecond!.Value)));
                    Assert.True(++frames < 5_000);
                }
                ran.Vm.Clock.IsRunning = false;
                for (int k = 0; k < 120; k++) ran.Frame(0.1); // the view was following, and now arrives
                Assert.True((ran.Vm.Clock.Utc - utc).Duration() < TimeSpan.FromSeconds(2), $"{ran.Vm.Clock.Utc:O}");
                SameView(typed, ran, $"{m.Name}, {utc:u}, running {(back ? "backward" : "forward")}");
            }
            if (m.Events.FirstOrDefault(e => e.Utc == utc) is not { } named) continue;
            GoTo(next, utc.AddMinutes(-3));
            next.Missions.NextEventCommand.Execute(null);
            Assert.Equal(named.Utc, next.Vm.Clock.Utc);
            next.Seconds(2);
            SameView(typed, next, $"{m.Name}, next event {named.Name}");
        }
    });

    /// <summary>With the clock stopped the camera comes to rest to the last bit, or every line would be made again in every frame.</summary>
    [Fact]
    public void WithTheClockStoppedTheCameraStandsStill() => TestApp.OnUiThread(() =>
    {
        foreach (var m in Landings)
        {
            var s = Starting(m);
            foreach (var utc in new[] { Entry(m).Utc.AddMinutes(-9), Entry(m).Utc, Touchdown(m), Touchdown(m).AddSeconds(70), Touchdown(m).AddHours(5) })
            {
                GoTo(s, utc);
                s.Seconds(1);
                var left = (s.Camera.Position, s.Camera.LookDirection, s.Camera.UpDirection);
                for (int k = 0; k < 30; k++)
                {
                    s.Frame();
                    Assert.Equal(left, (s.Camera.Position, s.Camera.LookDirection, s.Camera.UpDirection));
                }
            }
        }
    });

    /// <summary>The camera is on one side of the path from ten minutes before the entry to the touchdown: the side that looks north rather than south.
    /// On Venus the wind bends the path to the west after the entry, so the side turns by some degrees, a little at a time.</summary>
    [Theory, MemberData(nameof(Ids))]
    public void TheCameraStaysOnOneSideLookingNorth(string id) => TestApp.OnUiThread(() =>
    {
        var m = Find(id);
        var s = Starting(m);
        var site = m.Landing!;
        Vector3d Turning(Vector3d v) => site.ToBodyFixedKm(v, DrawnJd(s));
        Vector3d? first = null;
        Vector3d? last = null;
        double most = 0, step = 0;
        for (var utc = Entry(m).Utc.AddMinutes(-10); utc < Touchdown(m); utc = utc.AddSeconds(45))
        {
            GoTo(s, utc);
            var up = Turning(s.Missions.Craft!.Position - Mars(s).Position).Normalized();
            var eye = Turning(V(s.Camera.Position));
            var side = (eye - up * Vector3d.Dot(eye, up)).Normalized();
            first ??= side;
            most = Math.Max(most, RideCamera.AngleDegrees(first.Value, side));
            step = Math.Max(step, RideCamera.AngleDegrees(last ?? side, side));
            last = side;
            if (utc > Entry(m).Utc) Assert.True(side.Z < 0.1, $"It looks south at {utc:u}"); // Tianwen-1 comes from the north, so there it looks west or east
        }
        output.WriteLine($"{m.Name}: the side turns by {most:F2} degrees, at most {step:F2} in 45 seconds");
        Assert.True(most < (site.BodyId == GroundFacts.VenusId ? 10 : 3), $"{most:F1} degrees round");
        Assert.True(step < 3, $"{step:F1} degrees in 45 seconds");
    });

    // ------------------------------------------------------------------ on the ground

    /// <summary>
    /// For one Mars day at the automatic speed all of Mars is in view with the landing place on its near side, standing still, while day and night pass
    /// over it.
    /// </summary>
    [Theory]
    [InlineData("curiosity")]
    [InlineData("pathfinder")]
    [InlineData("phoenix")]
    public void TheGroundStaysInFrontForOneMarsDay(string id) => TestApp.OnUiThread(() =>
    {
        var m = Find(id);
        var s = At(m, Touchdown(m));
        s.Vm.Clock.IsRunning = true;
        var stop = MissionPace.StopAfter(m, m.Main, Touchdown(m))!.Value;
        double radius = MarsKm / AuKm, seconds = 0, step = 0, fastest = 0;
        Point? place = null;
        var heights = new List<double>();
        while (s.Vm.Clock.Utc < stop)
        {
            var (utc, look) = (s.Vm.Clock.Utc, s.Camera.LookDirection);
            s.Frame();
            seconds += 1 / 30.0;
            fastest = Math.Max(fastest, (s.Vm.Clock.Utc - utc).TotalSeconds * 30);
            Assert.True(Vector3D.AngleBetween(look, s.Camera.LookDirection) * 30 < 40.01);
            Assert.NotNull(s.Controller.CraftMarker); // never behind Mars, and never gone for a frame
            Assert.Null(s.Controller.LandingPlaceMarker);
            heights.Add(90 - Vector3D.AngleBetween(s.ScenePoint(s.System.Sun) - s.ScenePoint(Mars(s)), Site(s) - s.ScenePoint(Mars(s))));
            if (seconds < 16) continue;
            var proj = new Projector(s.Camera, 926, 583);
            var center = s.ScenePoint(Mars(s));
            var at = OnScreen(s, center, 926, 583);
            double px = proj.PixelSize(radius, center);
            Assert.True(at.X - px > 0 && at.X + px < 926 && at.Y - px > 0 && at.Y + px < 583, $"Mars is at {at}, {px:F0} in radius");
            if (place is { } before) step = Math.Max(step, (at - before).Length);
            place = at;
        }
        output.WriteLine($"{m.Name}: {seconds:F0} s, the Sun {heights.Min():F0} to {heights.Max():F0} degrees high, Mars moves at most {step:F3} pixels in a frame, {fastest:N0} times real time");
        Assert.True(step < 0.05, $"{step:F3} pixels");
        Assert.True(fastest < 3_601);
        if (id != "phoenix") Assert.True(heights.Min() < -20 && heights.Max() > 20); // near the pole in summer the Sun does not set
        Assert.True(s.Missions.IsRideAlong);
    });

    /// <summary>The view is the user's after a drag, but still turns with the ground: otherwise Mars would turn into the camera within the hour.</summary>
    [Fact]
    public void TheUsersViewOnTheGroundTurnsWithMars() => TestApp.OnUiThread(() =>
    {
        var s = At(Curiosity, Touchdown(Curiosity).AddMinutes(30));
        Drag(s);
        for (int k = 0; k < 200; k++) s.Controller.Wheel(120);
        s.Seconds(1);
        s.Settle();
        Assert.Equal(300, ((Vector3D)s.Camera.Position).Length * AuKm, 1.0);
        Vector3d Place() => Curiosity.Landing!.ToBodyFixedKm(V(s.Camera.Position), DrawnJd(s));
        var left = Place();
        s.Vm.Clock.IsRunning = true;
        for (int k = 0; k < 30 * 20; k++)
        {
            if (k is 100 or 103 or 106) s.Controller.Wheel(-120); // also while the clock runs, and quickly
            s.Frame();
            Assert.True(RideCamera.AngleDegrees(left, Place()) < 0.1, $"{RideCamera.AngleDegrees(left, Place()):F2} degrees after {k} frames");
            Assert.True(AboveGround(s) > 100);
        }
        Assert.InRange(((Vector3D)s.Camera.Position).Length * AuKm, 400, 500);
        Assert.True(s.Vm.Clock.Utc > Touchdown(Curiosity).AddHours(4));
    });

    /// <summary>
    /// The arrow keys, a touch or the view cube move the camera without a word to us. On the ground the camera is also turned with Mars in every frame, and
    /// that must not hide the user's move: the view stays where the user put it over the ground.
    /// </summary>
    [Fact]
    public void AnyOtherMoveOnTheRunningGroundHandsTheCameraOver() => TestApp.OnUiThread(() =>
    {
        var s = At(Curiosity, Touchdown(Curiosity).AddHours(2));
        s.Vm.Clock.IsRunning = true;
        s.Seconds(1);
        Vector3d Place() => Curiosity.Landing!.ToBodyFixedKm(V(s.Camera.Position), DrawnJd(s));
        var m = new Matrix3D();
        m.Rotate(new Quaternion(s.Camera.UpDirection, 5));
        (s.Camera.Position, s.Camera.LookDirection) = (m.Transform(s.Camera.Position), m.Transform(s.Camera.LookDirection));
        var put = Place();
        for (int k = 0; k < 90; k++)
        {
            s.Frame();
            Assert.True(RideCamera.AngleDegrees(put, Place()) < 0.01, $"{RideCamera.AngleDegrees(put, Place()):F2} degrees after {k + 1} frames");
        }
    });

    [Fact]
    public void TheWheelComesTo300KmNearTheGroundAnd2000KmElsewhere() => TestApp.OnUiThread(() =>
    {
        DateTime entry = Entry(Curiosity).Utc, touchdown = Touchdown(Curiosity);
        foreach (var (utc, closest) in new[] { (entry.AddDays(-1), 2_000.0), (entry.AddMinutes(-9), 2_000), (entry.AddMinutes(-3), 300), (entry, 300), (touchdown, 300), (touchdown.AddHours(5), 300) })
        {
            var s = At(Curiosity, utc);
            for (int k = 0; k < 200; k++) s.Controller.Wheel(120);
            s.Seconds(1);
            s.Settle();
            Assert.True(Math.Abs(((Vector3D)s.Camera.Position).Length * AuKm - closest) < 1, $"{((Vector3D)s.Camera.Position).Length * AuKm:N0} km at {utc:u}");
        }
    });

    // ------------------------------------------------------------------ the user's camera stays above the ground

#if NEW_APP
    private static void HelixDrag(TestWindow w, double right, double down) => w.Controller.App.Turn(right, down);

    /// <summary>The new app's own frame has turned the view on already.</summary>
    private static void HelixFrame(TestWindow w, double seconds) => w.Controller.Missions.KeepAboveGround();
#else
    /// <summary>HelixToolkit's own way to turn the view, as its mouse handler does for each move of the mouse: about the point looked at, half a degree a pixel.</summary>
    private static void HelixDrag(TestWindow w, double right, double down)
    {
        var controller = w.Viewport.CameraController!;
        var handler = controller.GetType().GetField("rotateHandler", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(controller)!;
        handler.GetType().GetMethod("RotateTurntable")!.Invoke(handler, [new Vector(right, down), w.Camera().Position + w.Camera().LookDirection]);
    }

    /// <summary>What HelixToolkit does in a frame of its own, after ours: the view spins on after a drag or an arrow key.</summary>
    private static void HelixFrame(TestWindow w, double seconds)
    {
        var controller = w.Viewport.CameraController!;
        controller.GetType().GetMethod("OnTimeStep", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(controller, [seconds]);
        w.Controller.Missions.KeepAboveGround(); // as after every frame of HelixToolkit's
    }
#endif

    internal static TestWindow Landing(Mission m, DateTime utc, double bodyScale = 1)
    {
        var w = new TestWindow().Load();
        w.Vm.Missions.StartCommand.Execute(m);
        w.Vm.Clock.IsRunning = false;
        w.Vm.Display.BodyScale = bodyScale;
        w.Vm.Clock.Utc = utc;
        w.Seconds(bodyScale == 1 ? 2 : 8);
        return w;
    }

    /// <summary>How high the camera is above the drawn ground, in km, and how far from looking at the craft, in degrees.</summary>
    private static (double Height, double Aside) Seen(TestWindow w, double bodyScale = 1)
    {
        var (cam, craft) = (w.Camera(), w.Vm.Missions.Craft!);
        var eye = (V(cam.Position) + craft.Position - w.Vm.System!.Find("Mars")!.Position) * AuKm;
        double ground = craft.Landing!.FromCenterAt(w.Vm.System.JulianDateTT).Length * AuKm * bodyScale;
        return (eye.Length - ground, RideCamera.AngleDegrees(V(cam.LookDirection), V(cam.Position) * -1));
    }

    /// <summary>
    /// Dragging the view down below the horizon stops at about 50 km above the ground, as on a floor: the craft stays in the middle, the view never jumps, a drag
    /// to the side goes on along the floor, and a drag back leaves it at once.
    /// </summary>
    [Theory]
    [InlineData(0, 60, 1)]
    [InlineData(0, 80, 1)]
    [InlineData(0, 200, 1)]
    [InlineData(-2, 80, 1)]
    [InlineData(-2, 200, 1)]
    [InlineData(300, 200, 1)]
    [InlineData(300, 400, 3)] // close to the enlarged Mars
    public void ADragStopsAboveTheGround(double minutes, int pixels, double bodyScale) => TestWindow.Run(() =>
    {
        using var w = Landing(Curiosity, Touchdown(Curiosity).AddMinutes(minutes), bodyScale);
        var missions = w.Controller.Missions;
        if (bodyScale > 1)
        {
            for (int k = 0; k < 100; k++) w.Controller.Wheel(120);
            w.Seconds(1);
            Assert.InRange(Seen(w, bodyScale).Height, 200, 400);
        }
        missions.Press();
        double lowest = double.PositiveInfinity, most = 0;
        void Move(double right, double down)
        {
            var before = w.Camera().LookDirection;
            missions.Drag();
            HelixDrag(w, right, down);
            w.Controller.Frame(w.Now(1 / 60.0));
            var (height, aside) = Seen(w, bodyScale);
            lowest = Math.Min(lowest, height);
            most = Math.Max(most, Vector3D.AngleBetween(before, w.Camera().LookDirection));
            Assert.True(aside < 0.01, $"{aside:F2} degrees beside the craft");
            Assert.True(height > 45, $"{height:F0} km above the ground");
        }
        for (int k = 0; k < pixels / 4; k++) Move(0, -4);
        output.WriteLine($"{minutes} min, {pixels} pixels, size {bodyScale}: {Seen(w, bodyScale).Height:F0} km above the ground, {lowest:F0} at the lowest, at most {most:F2} degrees in a move of 2");
        if (bodyScale > 1) Assert.InRange(lowest, 45, 110);
        if (pixels >= 80 && minutes < 100) Assert.InRange(Seen(w, bodyScale).Height, 45, 75);
        Assert.True(most < 2.2);

        // Along the floor, and off it.
        var start = (w.Camera().LookDirection, w.Camera().UpDirection);
        for (int k = 0; k < 20; k++) Move(4, 0);
        // HelixToolkit turns about the north of the ecliptic, so a view to the north rolls more than it turns.
        Assert.True(Math.Max(Vector3D.AngleBetween(start.LookDirection, w.Camera().LookDirection), Vector3D.AngleBetween(start.UpDirection, w.Camera().UpDirection)) > 15);
        Assert.True(most < 5, $"{most:F1} degrees in a move of 2");
        double floor = Seen(w, bodyScale).Height;
        for (int k = 0; k < 3; k++) Move(0, 4);
        if (floor < 75) Assert.True(Seen(w, bodyScale).Height > floor + 10);
        missions.Release();

        // With the clock running the view stays the user's, above the ground.
        w.Vm.Clock.IsRunning = true;
        for (int k = 0; k < 90; k++)
        {
            w.Controller.Frame(w.Now(1 / 30.0));
            Assert.True(Seen(w, bodyScale).Height > 45);
        }
    });

    /// <summary>The view spins on after a quick drag, and the arrow keys push it the same way. It comes to rest on the floor, without trembling.</summary>
    [Fact]
    public void TheViewThatSpinsOnStopsAboveTheGroundToo() => TestWindow.Run(() =>
    {
        using var w = Landing(Curiosity, Touchdown(Curiosity));
        for (int k = 0; k < 120; k++)
        {
            if (k < 40) w.Viewport.CameraController!.AddRotateForce(0.3, -1); // an arrow key held down
            w.Controller.Frame(w.Now(1 / 60.0));
            var before = w.Camera().LookDirection;
            HelixFrame(w, 1 / 60.0);
            var (height, aside) = Seen(w);
            Assert.True(height > 45 && aside < 0.01, $"{height:F0} km above the ground, {aside:F2} degrees beside the craft");
            Assert.True(Vector3D.AngleBetween(before, w.Camera().LookDirection) < 6);
        }
        Assert.InRange(Seen(w).Height, 45, 75);
        for (int k = 0; k < 120; k++)
        {
            w.Controller.Frame(w.Now(1 / 60.0));
            HelixFrame(w, 1 / 60.0);
        }
        var rest = (w.Camera().Position, w.Camera().LookDirection, w.Camera().UpDirection);
        w.Controller.Frame(w.Now(1 / 60.0));
        HelixFrame(w, 1 / 60.0);
        Assert.Equal(rest, (w.Camera().Position, w.Camera().LookDirection, w.Camera().UpDirection));
    });

    /// <summary>A side of the view cube can be a view from under the ground. The camera goes toward it and stops above the ground. The wheel comes closer along the floor.</summary>
    [Theory]
    [InlineData(0.0)]
    [InlineData(-6.0)]
    public void TheViewCubeAndTheWheelStayAboveTheGround(double minutes) => TestWindow.Run(() =>
    {
        using var w = Landing(Curiosity, Touchdown(Curiosity).AddMinutes(minutes));
        var up = (V(w.Camera().Position) * 0 + w.Vm.Missions.Craft!.Position - w.Vm.System!.Find("Mars")!.Position).Normalized();
        var cube = new[] { new Vector3D(1, 0, 0), new Vector3D(-1, 0, 0), new Vector3D(0, 1, 0), new Vector3D(0, -1, 0), new Vector3D(0, 0, 1), new Vector3D(0, 0, -1) };
        foreach (var look in cube)
        {
            w.Controller.Missions.Press();
            w.Viewport.CameraController!.ChangeDirection(look, Math.Abs(look.Z) > 0.5 ? new Vector3D(0, 1, 0) : new Vector3D(0, 0, 1), 500);
            w.Controller.Missions.Release();
            var last = w.Camera().LookDirection;
            for (int k = 0; k < 60; k++)
            {
                w.Controller.Frame(w.Now(1 / 30.0));
                Assert.True(Seen(w).Height > 45, $"{look}: {Seen(w).Height:F0} km above the ground");
            }
            w.StopAnimations(); // the views that are above the ground are WPF's own, which do not move here
            w.Seconds(0.5);
            Assert.True(Seen(w).Height > 45, $"{look}: {Seen(w).Height:F0} km above the ground");
            if (Vector3d.Dot(V(look), up) < -0.1) Assert.True(Vector3D.AngleBetween(look, w.Camera().LookDirection) < 1); // it got there
        }
        for (int k = 0; k < 20; k++) HelixDrag(w, 0, -4);
        for (int k = 0; k < 40; k++)
        {
            w.Controller.Wheel(k < 25 ? 120 : -120);
            w.Controller.Frame(w.Now(1 / 30.0));
            w.Controller.Frame(w.Now(1 / 30.0));
            Assert.True(Seen(w).Height > 45, $"wheel {k}: {Seen(w).Height:F0} km above the ground");
        }
        w.StopAnimations();
        w.Seconds(1);
        Assert.True(Seen(w).Height > 45);
    });

    // ------------------------------------------------------------------ the marker

    /// <summary>
    /// Mars turns under a camera that stands still. The marker goes once behind the edge of Mars and comes back once in a day, without a flicker, exactly
    /// where the landing place goes out of sight.
    /// </summary>
    [Fact]
    public void MarkerIsHiddenBehindMars() => TestApp.OnUiThread(() =>
    {
        var s = At(Curiosity, Touchdown(Curiosity));
        s.Vm.GoToCommand.Execute("Mars");
        s.Settle();
        s.Frames(2);
        double far = 17_000 / AuKm;
        (s.Camera.Position, s.Camera.LookDirection, s.Camera.UpDirection) = (new Point3D(-far, 0, 0), new Vector3D(far, 0, 0), new Vector3D(0, 0, 1));
        int changes = 0, shown = 0, steps = 0;
        bool? last = null;
        for (double minutes = 0; minutes < 24 * 60 + 37; minutes += 0.5, steps++)
        {
            s.Vm.Clock.Utc = Touchdown(Curiosity).AddMinutes(minutes);
            s.Controller.RefreshNow();
            var eye = Eye(s);
            var site = (V(Site(s)) - V(s.ScenePoint(Mars(s)))) * AuKm;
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

    /// <summary>
    /// Also in the last minutes before the touchdown, when the craft is within a few km of the ground, it is hidden behind Mars, from straight behind and from
    /// just round the edge. A click there does not pick it.
    /// </summary>
    [Fact]
    public void MarkerIsHiddenBehindMarsOnTheWayDownToo() => TestApp.OnUiThread(() =>
    {
        foreach (var m in Landings)
        {
            var s = Starting(m);
            s.Vm.Clock.IsRunning = false;
            s.Vm.GoToCommand.Execute(PlanetOf(m));
            s.Settle();
            foreach (double minutes in new[] { -5.0, -3, -1, 0 })
            {
                s.Vm.Clock.Utc = Touchdown(m).AddMinutes(minutes);
                s.Frames(3);
                var craft = s.Missions.Craft!.Position - Mars(s).Position;
                var across = RideCamera.Level(craft.Normalized(), new Vector3d(0, 0, 1), 180);
                double ground = m.Landing!.FromCenterAt(DrawnJd(s)).Length * AuKm, far = 5.9 * ground, edge = Math.Acos(ground / far) + Math.Acos(Math.Min(1, ground / (craft.Length * AuKm)));
                foreach (double round in new[] { Math.PI, edge + 0.06, edge - 0.06 }) // from over the craft to over the camera
                {
                    var eye = (craft.Normalized() * Math.Cos(round) + across * Math.Sin(round)) * (far / AuKm);
                    (s.Camera.Position, s.Camera.LookDirection) = (new Point3D(eye.X, eye.Y, eye.Z), new Vector3D(-eye.X, -eye.Y, -eye.Z));
                    s.Controller.RefreshNow();
                    var at = OnScreen(s, s.ScenePoint(s.Missions.Craft));
                    bool behind = round > edge;
                    Assert.True(behind == s.Controller.CraftMarker is null, $"{m.Name}, {minutes} minutes, {round - edge:F2} past the edge: shown at {s.Controller.CraftMarker}");
                    Assert.Equal(behind, s.Controller.BodyAt(at) != s.Missions.Craft);
                    if (round == Math.PI) Assert.Null(s.Controller.LandingPlaceMarker);
                }
            }
        }
    });

    /// <summary>With "Body size" above 1 the marker stays on the ground of the Mars that is drawn, also behind its edge, and the camera stays outside.</summary>
    [Theory]
    [InlineData(1.5)]
    [InlineData(4)]
    [InlineData(40)]
    public void MarkerIsOnTheEnlargedMars(double scale) => TestApp.OnUiThread(() =>
    {
        var s = At(Curiosity, Touchdown(Curiosity).AddHours(3));
        s.Vm.Display.BodyScale = scale;
        s.Seconds(10); // the view goes back far enough to see all of it
        Assert.NotNull(s.Controller.CraftMarker);
        Assert.True((s.Controller.CraftMarker.Value - OnScreen(s, Site(s, scale))).Length < 0.1);
        Assert.True(Eye(s).Length > 1.5 * scale * MarsKm);
        for (int k = 0; k < 200; k++) s.Controller.Wheel(120);
        s.Seconds(1);
        s.Settle();
        Assert.InRange(Eye(s).Length, scale * MarsKm + 200, scale * MarsKm + 400);

        // From the other side of Mars it is hidden.
        s.Vm.GoToCommand.Execute("Mars");
        s.Settle();
        var away = s.ScenePoint(Mars(s)) - Site(s, scale);
        away *= 5;
        (s.Camera.Position, s.Camera.LookDirection) = ((Point3D)away, -away);
        s.Controller.RefreshNow();
        Assert.Null(s.Controller.CraftMarker);
    });

    /// <summary>While the craft comes in, the place where it will land is marked. Afterwards the craft's own marker is there.</summary>
    [Fact]
    public void TheLandingPlaceIsMarkedBeforeTheLanding() => TestApp.OnUiThread(() =>
    {
        foreach (var m in Landings)
        {
            var s = Starting(m);
            Assert.Null(s.Controller.LandingPlaceMarker);
            GoTo(s, Entry(m).Utc.AddMinutes(-11));
            Assert.Null(s.Controller.LandingPlaceMarker);
            foreach (double minutes in new[] { -9.0, -2, 0, 2, 5 })
            {
                GoTo(s, Entry(m).Utc.AddMinutes(minutes));
                Assert.NotNull(s.Controller.LandingPlaceMarker);
                Assert.True((s.Controller.LandingPlaceMarker.Value - OnScreen(s, Site(s))).Length < 0.1);
                Assert.NotNull(s.Controller.CraftMarker);
            }
            GoTo(s, Touchdown(m));
            Assert.Null(s.Controller.LandingPlaceMarker);
            Assert.True((s.Controller.CraftMarker!.Value - OnScreen(s, Site(s))).Length < 0.1);
            GoTo(s, Entry(m).Utc);
            s.Missions.WholePathCommand.Execute(null); // Mars is a dot there
            s.Seconds(2);
            Assert.Null(s.Controller.LandingPlaceMarker);
        }
    });

    /// <summary>
    /// While the landing place is marked, the craft's name is on the other side of the craft, and the two names and the pin keep clear of each other, whatever
    /// the size that Mars is drawn at. They do not change sides back and forth. The landing place's name is beyond the pin, as seen from the craft, where
    /// there is room for it.
    /// </summary>
    [Theory]
    [InlineData("curiosity", 1)]
    [InlineData("curiosity", 3)]
    [InlineData("perseverance", 1)]
    [InlineData("perseverance", 3)]
    [InlineData("tianwen-1", 1)]
    public void TheNamesKeepClearOfTheWayAhead(string id, double scale) => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        var m = Find(id);
        w.Vm.Missions.StartCommand.Execute(m);
        w.Vm.Clock.IsRunning = false;
        w.Vm.Display.BodyScale = scale;
#if NEW_APP
        Rect Label(string text) => w.Controller.PlaceOfName(text);
#else
        var overlay = w.Named<System.Windows.Controls.Canvas>("Overlay");
        Rect Label(string text)
        {
            var box = TestWindow.Visible<System.Windows.Controls.Border>(overlay).Single(b => b.Child is System.Windows.Controls.TextBlock t && t.Text == text);
            return new Rect(System.Windows.Controls.Canvas.GetLeft(box), System.Windows.Controls.Canvas.GetTop(box), box.ActualWidth, box.ActualHeight);
        }
#endif
        var sides = new List<bool>();
        for (double minutes = -8; minutes < (Touchdown(m) - Entry(m).Utc).TotalMinutes - 0.2; minutes += 1)
        {
            w.Vm.Clock.Utc = Entry(m).Utc.AddMinutes(minutes);
            w.Seconds(4);
            Point craft = w.Controller.CraftMarker!.Value, pin = w.Controller.LandingPlaceMarker!.Value;
            Rect name = Label(m.Name), place = Label("Landing place");
            output.WriteLine($"{minutes} min: craft {craft}, pin {pin}, name {name}, landing place {place}");
            bool left = name.Right < craft.X;
            if (sides.Count == 0 || sides[^1] != left) sides.Add(left);
            if (Math.Abs(pin.X - craft.X) > 10) Assert.Equal(pin.X > craft.X, left);
            Assert.False(name.IntersectsWith(place));
            if (!left && pin.X > 130) Assert.True(place.Right < pin.X, $"{minutes} min: the pin is at {pin}, its name at {place}");
            if (left && pin.X < w.Viewport.ActualWidth - 130) Assert.True(place.Left > pin.X);
            if (Math.Abs(pin.X - craft.X) > 20) Assert.Equal(pin.Y, place.Top + place.Height / 2, 2.0); // beside the pin, and not pushed below the craft's name
            if (Math.Abs(pin.X - craft.X) > 10) Assert.False(name.IntersectsWith(new Rect(pin.X - 2, pin.Y - 26, 4, 28)));
        }
        Assert.True(sides.Count <= 2);
    });

    // ------------------------------------------------------------------ dates across a landing

    /// <summary>Back from the ground the craft goes up the path that it came down, at each date where it was then, and its marker never goes.</summary>
    [Fact]
    public void RunningBackwardsFromTheGroundFollowsTheSamePath() => TestApp.OnUiThread(() =>
    {
        var s = At(Curiosity, Touchdown(Curiosity).AddMinutes(20));
        s.Vm.PlayBackwardCommand.Execute(null);
        var states = new List<MissionState>();
        var craft = s.Missions.Craft!;
        double last = 0;
        while (s.Vm.Clock.Utc > Entry(Curiosity).Utc.AddMinutes(-8))
        {
            s.Frame();
            double jd = DrawnJd(s);
            if (states.Count == 0 || states[^1] != s.Missions.State) states.Add(s.Missions.State);
            var expected = craft.IsLandedAt(jd) ? craft.Landing!.FromCenterAt(jd) : craft.Track.RelativeAt(jd);
            var at = craft.Position - Mars(s).Position;
            Assert.True((at - expected).Length * AuKm < 0.1);
            Assert.True(at.Length * AuKm > last - 3, $"It goes up, and not from {last:F0} to {at.Length * AuKm:F0} km"); // but for the few km that it rose on the way down
            last = at.Length * AuKm;
            Assert.NotNull(s.Controller.CraftMarker);
        }
        Assert.Equal([MissionState.Landed, MissionState.Flying], states);
    });

    [Fact]
    public void ChangingFromGroundToADateBeforeLaunchShowsEarth() => TestApp.OnUiThread(() =>
    {
        var s = At(Curiosity, Touchdown(Curiosity).AddDays(2_000));
        Assert.Same(s.Missions.Craft, s.Controller.Center);
        GoTo(s, new DateTime(1950, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        Assert.Equal("Earth", s.Controller.Center!.Name);
        Assert.Null(s.Controller.CraftMarker);
        Assert.Null(s.Controller.PathSeenFrom);
        Assert.InRange(((Vector3D)s.Camera.Position).Length * AuKm, 25_000, 40_000);
        GoTo(s, Touchdown(Curiosity).AddDays(2_000));
        SameView(At(Curiosity, Touchdown(Curiosity).AddDays(2_000)), s, "back on the ground");
    });

    // ------------------------------------------------------------------ in orbit

    /// <summary>Tianwen-1's three months in orbit: Mars in the middle, from its sunlit side, with no marker.</summary>
    [Fact]
    public void InOrbitRideAlongShowsMarsWithoutAMarker() => TestApp.OnUiThread(() =>
    {
        var s = At(Tianwen, new DateTime(2021, 3, 20, 0, 0, 0, DateTimeKind.Utc));
        Assert.Equal(MissionState.InOrbit, s.Missions.State);
        void ShowsMars()
        {
            Assert.Equal("Mars", s.Controller.Center!.Name);
            Assert.Equal("Mars", s.Vm.FocusName);
            Assert.Null(s.Controller.CraftMarker);
            Assert.Equal("499", s.Controller.PathSeenFrom);
            Assert.Equal(5 * MarsKm, ((Vector3D)s.Camera.Position).Length * AuKm, 20.0);
            Assert.InRange(Vector3D.AngleBetween(s.Camera.LookDirection, s.ScenePoint(Mars(s)) - s.ScenePoint(s.System.Sun)), 0, 10);
            Assert.True(s.Missions.IsRideAlong);
        }
        ShowsMars();
        Drag(s, 70);
        s.Missions.RideAlongCommand.Execute(null);
        s.Seconds(2);
        ShowsMars();
        s.Controller.Wheel(120); // not to where no craft is shown
        s.Seconds(1);
        s.Settle();
        Assert.Equal("Mars", s.Controller.Center!.Name);

        // And the same by running there.
        var ran = At(Tianwen, new DateTime(2021, 2, 10, 11, 0, 0, DateTimeKind.Utc));
        ran.Vm.Clock.IsRunning = true;
        while (ran.Vm.Clock.Utc < new DateTime(2021, 4, 20, 0, 0, 0, DateTimeKind.Utc)) ran.Frame();
        ran.Vm.Clock.IsRunning = false;
        ran.Seconds(8);
        SameView(At(Tianwen, ran.Vm.Clock.Utc), ran, "in orbit");
    });

    /// <summary>Running into the orbit, through it, out of it to the ground, and all the way back: no error, and beside Mars the camera never jumps.</summary>
    [Fact]
    public void RunningThroughTheOrbitAndBack() => TestApp.OnUiThread(() =>
    {
        DateTime start = new(2021, 2, 9, 12, 0, 0, DateTimeKind.Utc);
        var s = At(Tianwen, start);
        var kinds = new List<(MissionState, string)>();
        s.Vm.Clock.IsRunning = true;
        var last = Eye(s);
        foreach (bool back in new[] { false, true })
        {
            s.Vm.Clock.IsReversed = back;
            while (back ? s.Vm.Clock.Utc > start : s.Vm.Clock.Utc < Touchdown(Tianwen).AddMinutes(10))
            {
                var (drawn, was) = (DrawnJd(s), s.Missions.State);
                s.Frame(1 / 15.0);
                var now = Eye(s);
                // No more than the craft itself can move in the frame, at most 6 km/s beside Mars, and a fair turn or zoom.
                double craft = MissionState.Flying == s.Missions.State || MissionState.Flying == was ? 6 * 86400 * Math.Abs(DrawnJd(s) - drawn) : 0;
                Assert.True((now - last).Length < 0.15 * last.Length + craft + 10, $"The camera jumped {(now - last).Length:N0} km at {s.Vm.Clock.Utc:u}, {last.Length:N0} km from Mars");
                last = now;
                var kind = (s.Missions.State, s.Controller.Center!.Name);
                if (kinds.Count == 0 || kinds[^1] != kind) kinds.Add(kind);
                Assert.True(now.Length > 1.05 * MarsKm);
            }
        }
        Assert.Equal([(MissionState.Flying, "Tianwen-1"), (MissionState.InOrbit, "Mars"), (MissionState.Flying, "Tianwen-1"), (MissionState.Landed, "Tianwen-1"),
            (MissionState.Flying, "Tianwen-1"), (MissionState.InOrbit, "Mars"), (MissionState.Flying, "Tianwen-1")], kinds);
    });

    // ------------------------------------------------------------------ the path

    /// <summary>During the last five days (two at Venus) the path is drawn around the planet, and it stays drawn after the landing. In the whole path it stays too.</summary>
    [Theory, MemberData(nameof(Ids))]
    public void ThePathIsDrawnAroundMarsAndStays(string id) => TestApp.OnUiThread(() =>
    {
        var m = Find(id);
        var s = Starting(m);
        double days = id == "tianwen-1" ? 0.04 : m.Landing!.BodyId == "299" ? 1.9 : 4.9; // a Venera's path is told from Venus for its last two days
        foreach (var utc in new[] { Touchdown(m).AddDays(-days), Touchdown(m).AddMinutes(-30), Entry(m).Utc, Touchdown(m), Touchdown(m).AddHours(9), Touchdown(m).AddDays(3_000) })
        {
            GoTo(s, utc);
            Assert.True(s.Controller.PathSeenFrom == m.Landing!.BodyId, $"Drawn around {s.Controller.PathSeenFrom} at {utc:u}");
        }
        s.Missions.WholePathCommand.Execute(null);
        foreach (var utc in new[] { Touchdown(m).AddMinutes(-30), Touchdown(m), Touchdown(m).AddDays(3_000) })
        {
            s.Vm.Clock.Utc = utc;
            s.Seconds(2);
            Assert.Equal("10", s.Controller.PathSeenFrom);
        }
    });

    /// <summary>The note under the view says how the path is drawn: as seen from Mars, and from ten minutes before the entry over its turning ground.</summary>
    [Fact]
    public void TheNoteSaysWhenThePathTurnsWithTheGround() => TestApp.OnUiThread(() =>
    {
        const string seen = "Path shown as seen from Mars", over = "Path shown over the ground of Mars, turning with it";
        foreach (var m in new[] { Curiosity, Tianwen })
        {
            var s = Starting(m);
            foreach (var (utc, note) in new[] { (Entry(m).Utc.AddMinutes(-25), seen), (Entry(m).Utc.AddMinutes(-9), over), (Touchdown(m), over), (Touchdown(m).AddDays(50), over) })
            {
                GoTo(s, utc);
                Assert.Equal(note, s.Missions.PathNote);
                s.Vm.GoToCommand.Execute("Mars"); // with Mars in the middle too
                s.Settle();
                s.Frames(2);
                Assert.Equal(note, s.Missions.PathNote);
                s.Missions.WholePathCommand.Execute(null);
                s.Seconds(2);
                Assert.Equal("", s.Missions.PathNote);
                s.Missions.RideAlongCommand.Execute(null);
            }
        }
        var orbit = At(Tianwen, new DateTime(2021, 3, 20, 0, 0, 0, DateTimeKind.Utc));
        Assert.Equal(seen, orbit.Missions.PathNote);
    });

    // ------------------------------------------------------------------ the Voyagers

    /// <summary>The camera at six Voyager events, at rest and after running on for three seconds, as it was before the landings (commit b56f3e6).</summary>
    [Theory]
    [InlineData(0, "Launch", false, 4.220656343213071E-05, 0.00027411323533979814, -2.921833672983928E-05, -4.220656343213071E-05, -0.00027411323533979814, 2.921833672983928E-05, 0.015944190185749062, 0.10355056657755697, 0.9944963866001664)]
    [InlineData(0, "Launch", true, 3.136749902366913E-05, 7.882784442217838E-05, 7.175116938749771E-06, -3.136749902366913E-05, -7.882784442217838E-05, -7.175116938749771E-06, -0.02804555281305565, -0.07953832377517644, 0.9964372042524534)]
    [InlineData(0, "Jupiter", false, 0.00023687167853144567, 0.0005315912246368216, -3.5364320272259684E-05, -0.00023687167853144567, -0.0005315912246368216, 3.5364320272259684E-05, 0.024686881087496188, 0.055402694957571816, 0.9981588547388688)]
    [InlineData(0, "Jupiter", true, 0.0001705249678897871, 0.000559154744742578, -3.293845070393314E-05, -0.0001705249678897871, -0.000559154744742578, 3.293845070393314E-05, 0.017387745947202545, 0.053511530166235305, 0.9984158364279604)]
    [InlineData(0, "Titan", false, -2.642040038481157E-05, 3.097411233044386E-05, -1.2325739971180765E-05, 2.642040038481157E-05, -3.097411233044386E-05, 1.2325739971180765E-05, -0.18804952515088086, 0.22046097072239937, 0.9570968271176463)]
    [InlineData(0, "Titan", true, -4.70519464303902E-05, -2.5936247256193314E-05, 6.519590846198708E-06, 4.70519464303902E-05, 2.5936247256193314E-05, -6.519590846198708E-06, 0.1078346617991532, 0.0539093827224771, 0.9927061318281176)]
    [InlineData(0, "Pale Blue Dot photo", false, -2.6530940371010687, -8.092752972026952, 5.411128168611585, 2.6530940371010687, 8.092752972026952, -5.411128168611585, 0.16706203187335217, 0.5095905897226319, 0.8440424801942656)]
    [InlineData(0, "Pale Blue Dot photo", true, -2.653057895795674, -8.096448214519917, 5.413717302685278, 2.653057895795674, 8.096448214519917, -5.413717302685278, 0.16701152618280393, 0.5096342690346622, 0.8440261026458815)]
    [InlineData(1, "Neptune", false, 0.00036724422490782996, -5.211755878433204E-05, 0.000506071472672109, -0.00036724422490782996, 5.211755878433204E-05, -0.000506071472672109, -0.798551981964175, 0.11332671023705838, 0.5911613898487738)]
    [InlineData(1, "Neptune", true, 0.0001963801402920357, -0.0003528032006480335, -6.095466460574352E-05, -0.0001963801402920357, 0.0003528032006480335, 6.095466460574352E-05, 0.07207475739503544, -0.13071790116266643, 0.988796268025964)]
    [InlineData(1, "Triton", false, 1.5120522654090223E-05, -4.820305227662758E-05, 4.309313838715304E-05, -1.5120522654090223E-05, 4.820305227662758E-05, -4.309313838715304E-05, -0.19424128201014207, 0.6192261263192026, 0.7608083391017553)]
    [InlineData(1, "Triton", true, 2.832782579318022E-05, -8.276664014728692E-05, 9.502756834591042E-07, -2.832782579318022E-05, 8.276664014728692E-05, -9.502756834591042E-07, -0.0030624293868369507, 0.010432555252558462, 0.9999408899115754)]
    public void VoyagerViewsAreUnchanged(int mission, string name, bool ran, double px, double py, double pz, double lx, double ly, double lz, double ux, double uy, double uz) => TestApp.OnUiThread(() =>
    {
        var s = Starting(NumberedMissions.Numbered(mission));
        s.Vm.Clock.IsRunning = false;
        s.Missions.GoToEventCommand.Execute(s.Missions.Current!.Events.Single(e => e.Name == name));
        s.Seconds(2);
        if (ran)
        {
            s.Vm.Clock.IsRunning = true;
            s.Seconds(3);
        }
        double far = new Vector3D(lx, ly, lz).Length;
        Assert.True((s.Camera.Position - new Point3D(px, py, pz)).Length < 1e-9 * far);
        Assert.True((s.Camera.LookDirection - new Vector3D(lx, ly, lz)).Length < 1e-9 * far);
        Assert.True((s.Camera.UpDirection - new Vector3D(ux, uy, uz)).Length < 1e-9);
    });
}
