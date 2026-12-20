using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.SmallWorlds;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>The missions to asteroids and a comet with the app's own scene and camera: what the user would see, frame by frame.</summary>
public class SmallWorldSceneTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7, Frame = 1 / 30.0;

    private static Mission Get(string id) => MissionCatalog.All.Single(m => m.Id == id);

    /// <summary>The missions of this group, as they are added.</summary>
    public static IEnumerable<object[]> Ids => MissionCatalog.All.Where(m => m.Group == "Asteroids and comets").Select(m => new object[] { m.Id });

    private static DateTime Utc(string utc) => DateTime.Parse(utc, null, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal);

    private static TestScene Started(Mission mission)
    {
        var s = new TestScene(names: true);
        s.Missions.StartCommand.Execute(mission);
        s.Vm.Clock.IsRunning = false;
        Assert.True(SpinWait.SpinUntil(() => s.Controller.Missions.OrbitsFound.IsCompleted, TimeSpan.FromSeconds(60)), "the background work did not finish");
        return s;
    }

    private static void Set(TestScene s, string utc)
    {
        s.Vm.Clock.Utc = Utc(utc);
        s.Seconds(3);
    }

    private static double FromMiddle(TestScene s, Vector3d position)
    {
        var origin = s.Controller.Center!.Position;
        return Vector3D.AngleBetween(new Point3D(position.X - origin.X, position.Y - origin.Y, position.Z - origin.Z) - s.Camera.Position, s.Camera.LookDirection);
    }

    /// <summary>How wide a world is in the view, in pixels.</summary>
    private static double Pixels(TestScene s, string id)
    {
        SmallWorldCatalog.TryGet(id, out var world);
        return new Projector(s.Camera, 1150, 760).PixelSize(2 * (world!.Shape?.GreatestRadiusKm ?? world.MeanRadiusKm) / AuKm, s.ScenePoint(s.System.Body(id)));
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void EveryEventHasItsWorldInView(string id) => TestApp.OnUiThread(() =>
    {
        var m = Get(id);
        var s = Started(m);
        foreach (var e in m.Events.Skip(1))
        {
            s.Missions.GoToEventCommand.Execute(e);
            s.Seconds(3);
            Assert.NotNull(s.Controller.CraftMarker);
            Assert.Equal(e.Message, s.Missions.Message!.Text);
            if (e.LookAtBodyId is not { } look) continue;
            var body = s.System.Body(look);
            bool small = SmallWorldCatalog.TryGet(look, out _), down = s.Missions.Session.Following!.Landing is { } site && site.BodyId == look && (e.Utc - site.TouchdownUtc).Duration() < TimeSpan.FromHours(5);
            output.WriteLine($"{e.Name}: {body.Name} {FromMiddle(s, body.Position):F1} degrees from the middle{(small ? $", {Pixels(s, look):F0} pixels" : "")}");
            if (!down) Assert.InRange(FromMiddle(s, body.Position), 0, 22); // a landing is seen from the side, with the ground below
            if (small) Assert.True(s.Controller.IsDrawnAsShape(body) || s.Controller.AsteroidShown(body) is { Ball: true } or { Dot: true });
        }
    });

    /// <summary>At the size of today's limits Eros would be 8 pixels wide.</summary>
    [Fact]
    public void ErosIsLargeWhileNearGoesRoundIt() => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("near"));
        Set(s, "2000-07-25 12:00");
        var eros = s.System.Body("20000433");
        Assert.True(s.Controller.IsDrawnAsShape(eros));
        output.WriteLine($"{Pixels(s, "20000433"):F0} pixels, the camera {s.Camera.LookDirection.Length * AuKm:F0} km from the craft");
        Assert.InRange(Pixels(s, "20000433"), 200, 600);
        Assert.Equal("20000433", s.Controller.PathSeenFrom);
        Assert.Equal("433 Eros", s.Missions.PathSeenFrom);
        for (int k = 0; k < 60; k++) { s.Controller.Wheel(120); s.Settle(); }
        s.Frames(2);
        Assert.Equal(4 * 17.63, s.Camera.LookDirection.Length * AuKm, 1); // the wheel stops at four times the size of Eros
    });

    /// <summary>The most, in degrees, that the marker has gone round the world, and that the world has turned, as they are drawn, in any four seconds of real time.</summary>
    private static (double Marker, double World) Fastest(TestScene s, string id, int frames, Action<int>? each = null)
    {
        var body = s.System.Body(id);
        double most = 0, mostWorld = 0;
        var (marker, world) = (new Queue<double>(), new Queue<double>());
        Vector3d? last = null, lastFace = null;
        static double Angle(Vector3d a, Vector3d b) => Math.Atan2(Vector3d.Cross(a, b).Length, Vector3d.Dot(a, b)) * 180 / Math.PI;
        for (int k = 0; k < frames; k++)
        {
            each?.Invoke(k);
            s.Frame();
            if (!s.Missions.Craft!.HasPosition) continue;
            Vector3d now = s.Missions.Craft.Position - body.Position, face = s.Controller.ShapeAxes(body)!.Value * new Vector3d(1, 0, 0);
            if (last is { } was)
            {
                marker.Enqueue(Angle(was, now));
                world.Enqueue(Angle(lastFace!.Value, face));
                if (marker.Count > 120) { marker.Dequeue(); world.Dequeue(); }
                (most, mostWorld) = (Math.Max(most, marker.Sum()), Math.Max(mostWorld, world.Sum()));
            }
            (last, lastFace) = (now, face);
        }
        return (most, mostWorld);
    }

    /// <summary>
    /// From NEAR's orbits in December to the ground on Auto, and then again by hand at every speed up to a month a second, and backward: nothing goes round more than once in four seconds.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NothingFlickersAtEros(bool backward) => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("near"));
        Set(s, backward ? "2001-02-12 19:40" : "2000-12-20");
        s.Vm.Clock.IsReversed = backward;
        s.Vm.Clock.IsRunning = true;
        var (marker, world) = Fastest(s, "20000433", 1500);
        output.WriteLine($"on Auto, to {s.Vm.Clock.Utc:u}: the marker {marker:F0} degrees in four seconds at most, Eros {world:F0}");
        Assert.InRange(marker, 10, 375);
        Assert.InRange(world, 10, 375);

        Set(s, "2000-07-25");
        s.Missions.IsAuto = false;
        var rates = TimeRate.All.Take(8).Concat(TimeRate.All.Take(8).Reverse()).ToList();
        (marker, world) = Fastest(s, "20000433", 45 * rates.Count, k => { if (k % 45 == 0) s.Vm.Clock.Rate = rates[k / 45]; });
        output.WriteLine($"by hand, to {s.Vm.Clock.Utc:u}: the marker {marker:F0} degrees in four seconds at most, Eros {world:F0}");
        Assert.InRange(marker, 10, 375);
        Assert.InRange(world, 10, 375);
    });

    /// <summary>At a day a second Eros holds still, the orbit stands as a ring and the marker rests on it, the note says why, and the date goes on. With the clock stopped, all is at its true place soon.</summary>
    [Fact]
    public void ATimeLapseSaysSo() => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("near"));
        Set(s, "2000-07-25 12:00");
        Assert.Equal("", s.Missions.LapseNote);
        s.Missions.IsAuto = false;
        s.Vm.Clock.Rate = TimeRate.All.Single(r => r.Name == "1 day / s");
        s.Vm.Clock.IsRunning = true;
        s.Seconds(1);
        output.WriteLine(s.Missions.LapseNote);
        Assert.StartsWith("NEAR Shoemaker circles Eros every ", s.Missions.LapseNote);
        Assert.EndsWith("hours: too fast to show", s.Missions.LapseNote);
        Assert.True(s.Missions.HasNotes);
        var (eros, craft) = (s.System.Body("20000433"), s.Missions.Craft!);
        var place = (craft.Position - eros.Position).Normalized();
        var started = s.Vm.Clock.Utc;
        for (int k = 0; k < 90; k++)
        {
            s.Frame();
            Assert.InRange((craft.Position - eros.Position).Normalized() is var now ? (now - place).Length : 1, 0, 0.35); // the orbit itself changes a little
            // The bright line ends at the marker.
            var line = s.Controller.MissionLines.PastPoints;
            double off = (line[^1] - s.ScenePoint(craft)).Length * AuKm;
            Assert.True(off < 0.01, $"frame {k}: the line ends {off:F3} km from the marker, {(s.Controller.MissionLines.FuturePoints[0] - s.ScenePoint(craft)).Length * AuKm:F3} km where it goes on");
        }
        Assert.True(s.Vm.Clock.Utc - started > TimeSpan.FromDays(2.5));

        s.Vm.Clock.IsRunning = false;
        s.Seconds(5);
        Assert.Equal("", s.Missions.LapseNote);
        double jd = s.System.JulianDateTT;
        Assert.Equal(craft.PositionAt(jd), craft.Position);
        SmallWorldCatalog.TryGet("20000433", out var world);
        Assert.Equal(world!.Spin!.BodyFixedToEcliptic(s.Vm.Clock.Utc), s.Controller.ShapeAxes(eros)!.Value);
    });

    /// <summary>Without a mission too: Bennu turns in 4.3 hours, and the speed that the app starts with is a day a second.</summary>
    [Fact]
    public void InExploreTheWorldIsHeldToo() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        s.Vm.SelectedBody = s.System.Body("20101955");
        s.Vm.CenterOnSelectedCommand.Execute(null);
        s.Settle();
        s.Vm.Clock.IsRunning = true;
        s.Seconds(0.5);
        var axes = s.Controller.ShapeAxes(s.System.Body("20101955"))!.Value;
        s.Seconds(1);
        Assert.Equal("Bennu turns once in 4.3 hours: too fast to show", s.Missions.LapseNote);
        Assert.True(s.Missions.HasNotes);
        Assert.True((s.Controller.ShapeAxes(s.System.Body("20101955"))!.Value * new Vector3d(1, 0, 0) - axes * new Vector3d(1, 0, 0)).Length < 1e-3);
        s.Vm.ResetViewCommand.Execute(null);
        s.Settle();
        s.Seconds(0.5);
        Assert.Equal(("", false), (s.Missions.LapseNote, s.Missions.HasNotes));
    });

    /// <summary>With the craft inside the world as that is drawn, a note says so, and the camera is outside.</summary>
    [Fact]
    public void BodySize50SaysWhereTheCraftIs() => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("near"));
        Set(s, "2000-07-25 12:00");
        s.Vm.Display.BodyScale = 50;
        s.Seconds(5);
        Assert.Equal("433 Eros is drawn 50 times too large, so NEAR Shoemaker can look inside it", s.Missions.SizeNote);
        var fromEros = s.Camera.Position - s.ScenePoint(s.System.Body("20000433"));
        output.WriteLine($"the camera is {fromEros.Length * AuKm:F0} km from the middle of Eros, {50 * 17.63:F0} km its farthest end as drawn");
        Assert.True(fromEros.Length * AuKm > 50 * 17.63);
        s.Vm.Display.BodyScale = 1;
        s.Missions.GoToEventCommand.Execute(Get("near").Events.Single(e => e.Name == "Last signal"));
        s.Vm.Display.BodyScale = 50;
        s.Seconds(3);
        Assert.Equal("433 Eros is drawn 50 times too large. The marker is on the ground of the larger one", s.Missions.SizeNote);
        Assert.NotNull(s.Controller.CraftMarker);
    });

    /// <summary>
    /// The last twenty minutes on Auto: the marker comes down to the pin that marks the place, the ground is in the view, the camera comes within 300 m, and after the touchdown it rises until all of
    /// Eros is in view. A turn of Eros later the clock stops.
    /// </summary>
    [Fact]
    public void TheLandingIsSeenFromNearBy() => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("near"));
        Set(s, "2001-02-12 19:24");
        var down = LandingSites.Near.TouchdownUtc;
        s.Vm.Clock.IsRunning = true;
        double nearest = double.MaxValue, fastestTurn = 0;
        var look = s.Camera.LookDirection;
        int withPin = 0, frames = 0;
        while (s.Vm.Clock.Utc < down.AddMinutes(20) && frames++ < 6000)
        {
            s.Frame();
            fastestTurn = Math.Max(fastestTurn, Vector3D.AngleBetween(look, s.Camera.LookDirection));
            look = s.Camera.LookDirection;
            Assert.NotNull(s.Controller.CraftMarker);
            if (s.Vm.Clock.Utc < down && s.Controller.LandingPlaceMarker is { } pin)
            {
                withPin++;
                if (down - s.Vm.Clock.Utc < TimeSpan.FromMinutes(8)) Assert.True(pin.Y > s.Controller.CraftMarker!.Value.Y - 3, $"{s.Vm.Clock.Utc:T}: the pin is above the craft");
            }
            nearest = Math.Min(nearest, look.Length * AuKm);
        }
        output.WriteLine($"{frames} frames, {withPin} with the pin; the camera came within {1000 * nearest:F0} m and turned by {fastestTurn:F1} degrees in a frame at most");
        Assert.InRange(nearest, 0.29, 0.35);
        Assert.True(withPin > 300);
        Assert.InRange(fastestTurn, 0, 1.5);
        Assert.InRange(Pixels(s, "20000433"), 250, 900);
        for (int k = 0; k < 4000 && s.Vm.Clock.IsRunning; k++) s.Frame();
        Assert.False(s.Vm.Clock.IsRunning);
        Assert.Equal(("Clock stopped", "Stopped one turn of Eros (5.3 hours) after landing. Press Next event or Play (space bar) to go on."), (s.Missions.Message!.Title, s.Missions.Message.Text));
    });

    /// <summary>The user cannot get the camera into the ground, whichever way they turn it.</summary>
    [Fact]
    public void TheCameraStaysOutOfTheGround() => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("near"));
        Set(s, "2001-02-13 06:00");
        SmallWorldCatalog.TryGet("20000433", out var world);
        var eros = s.System.Body("20000433");
        double distance = s.Camera.LookDirection.Length, lowest = double.MaxValue;
        for (int k = 0; k < 200; k++)
        {
            double a = k * 2.4, z = Math.Cos(k * 0.7), r = Math.Sqrt(1 - z * z), far = distance * (0.02 + 0.5 * (k % 10) / 10.0);
            var way = new Vector3D(r * Math.Cos(a), r * Math.Sin(a), z);
            s.Controller.Missions.HandOver();
            (s.Camera.Position, s.Camera.LookDirection) = ((Point3D)(way * far), -way * far);
            s.Frame();
            var eye = s.Camera.Position - s.ScenePoint(eros);
            double height = world!.Shape!.HeightKm(s.Controller.ShapeAxes(eros)!.Value.Transpose() * new Vector3d(eye.X, eye.Y, eye.Z) * AuKm);
            lowest = Math.Min(lowest, height);
        }
        output.WriteLine($"the lowest is {1000 * lowest:F0} m above the ground");
        Assert.InRange(lowest, 0.0295, 1);
    });
}
