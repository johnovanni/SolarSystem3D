using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.Core.Globes;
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
            var craft = s.Missions.Craft;
            s.Missions.GoToEventCommand.Execute(e);
            s.Seconds(s.Missions.Craft == craft ? 3 : 8); // to another craft the view turns in two parts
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
            Vector3d now = s.Missions.Craft.Position - body.Position, face = (s.Controller.ShapeAxes(body) ?? Matrix3d.Identity) * new Vector3d(1, 0, 0); // Apophis has no shape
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

    /// <summary>Dawn's lowest orbits took 4.4 and 5.4 hours, at 5 days a second 27 and 22 of them in a second. That is what the time lapse was made for.</summary>
    [Theory]
    [InlineData("2012-02-01", "20000004", "Vesta")]
    [InlineData("2016-03-01", "20000001", "Ceres")]
    public void NothingFlickersInTheLowestOrbit(string utc, string id, string name) => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("dawn"));
        Set(s, utc);
        Assert.True(s.Controller.IsDrawnAsShape(s.System.Body(id)));
        s.Vm.Clock.IsRunning = true;
        var (marker, world) = Fastest(s, id, 300);
        output.WriteLine($"to {s.Vm.Clock.Utc:u}: the marker {marker:F0} degrees in four seconds at most, {name} {world:F0}; {s.Missions.LapseNote}");
        Assert.InRange(marker, 0, 375);
        Assert.InRange(world, 0, 375);
        Assert.StartsWith($"Dawn circles {name} about every ", s.Missions.LapseNote);
    });

    /// <summary>
    /// A screen shows 60 pictures a second, and the world must move in each of them. If the bodies moved only in every other one while the camera moved in all, Vesta would stand still and then jump,
    /// and sometimes jump back: at the speed of Dawn's lowest orbit, by 5 to 16 pixels, which looks like shaking.
    /// </summary>
    [Theory]
    [InlineData("Low over Vesta", "2011-12-12 13:12:24", "20000004")]
    [InlineData("Low over Ceres", "2015-12-13 13:58:34", "20000001")]
    public void AtSixtyPicturesASecondTheWorldMovesInEach(string eventName, string utc, string id) => TestApp.OnUiThread(() =>
    {
        var m = Get("dawn");
        var s = Started(m);
        s.Missions.GoToEventCommand.Execute(m.Events.Single(e => e.Name == eventName));
        s.Seconds(8);
        Set(s, utc);
        s.Vm.Clock.IsRunning = true;
        var world = s.System.Body(id);
        System.Windows.Point? last = null;
        System.Windows.Vector? lastStep = null;
        int still = 0, back = 0;
        for (int k = 0; k < 120; k++)
        {
            s.Frame(1 / 60.0);
            new Projector(s.Camera, 1150, 760).TryProject(s.ScenePoint(world), out var at);
            if (last is { } was)
            {
                var step = at - was;
                if (step.Length < 0.05) still++;
                else if (lastStep is { } before && step * before < 0) back++;
                if (step.Length >= 0.05) lastStep = step;
            }
            last = at;
        }
        output.WriteLine($"{s.Vm.Clock.Utc:u}: the world stands still in {still} of 119 pictures and turns back in {back}");
        Assert.Equal((0, 0), (still, back));
    });

    /// <summary>
    /// While the time lapse rests the marker, the view does not shake. Each new orbit has the resting place a few km from where the last one had it, this way or that, and the camera follows the marker:
    /// so the world in the view would jump to and fro by some pixels in every picture.
    /// </summary>
    [Theory]
    [InlineData("dawn", "2012-02-01", "20000004", "auto")]
    [InlineData("dawn", "2012-02-01", "20000004", "1 day / s")]
    [InlineData("dawn", "2016-03-01", "20000001", "auto")]
    [InlineData("near", "2000-07-25", "20000433", "1 day / s")]
    public void TheViewDoesNotShakeInATimeLapse(string mission, string utc, string id, string speed) => TestApp.OnUiThread(() =>
    {
        var s = Started(Get(mission));
        Set(s, utc);
        if (speed != "auto") s.Vm.Clock.Rate = TimeRate.All.Single(r => r.Name == speed);
        s.Vm.Clock.IsRunning = true;
        s.Seconds(2);
        Assert.True(s.Missions.Craft!.Lapse.HoldsCraft);
        var world = s.System.Body(id);
        System.Windows.Point? last = null;
        System.Windows.Vector? lastStep = null;
        int back = 0;
        var steps = new List<double>();
        for (int k = 0; k < 200; k++)
        {
            s.Frame();
            new Projector(s.Camera, 1150, 760).TryProject(s.ScenePoint(world), out var at);
            if (last is { } was)
            {
                var step = at - was;
                steps.Add(step.Length);
                if (step.Length > 0.3 && lastStep is { } before && step * before < 0) back++;
                if (step.Length > 0.3) lastStep = step;
            }
            last = at;
        }
        steps.Sort();
        output.WriteLine($"{s.Missions.LapseNote}: the world moves {steps[steps.Count / 2]:F2} pixels in the middle picture, {steps[^1]:F2} at most, and turns back {back} times in 200 pictures");
        Assert.InRange(back, 0, 4);
        Assert.InRange(steps[steps.Count / 2], 0, 0.5);
    });

    /// <summary>The other stays, on Auto and at a month a second: also round Apophis, whose turning is not known, and Dawn's last weeks, which are less than a month.</summary>
    [Theory]
    [InlineData("osiris-rex", "2019-07-05", "20101955", "OSIRIS-REx circles Bennu about every ")]
    [InlineData("osiris-rex", "2029-09-10", "20099942", "OSIRIS-REx circles Apophis about every ")]
    [InlineData("dawn", "2043-10-05", "20000001", "Dawn circles Ceres about every ")]
    public void NothingFlickersInTheOtherStays(string mission, string utc, string id, string note) => TestApp.OnUiThread(() =>
    {
        var s = Started(Get(mission));
        foreach (bool auto in new[] { true, false })
        {
            s.Vm.Clock.Rate = TimeRate.All[7]; // this switches Auto off
            s.Missions.IsAuto = auto;
            s.Vm.Clock.IsRunning = false;
            Set(s, utc);
            s.Vm.Clock.IsRunning = true;
            string said = "";
            var (marker, world) = Fastest(s, id, auto ? 230 : 200, _ => said = s.Missions.LapseNote != "" ? s.Missions.LapseNote : said);
            output.WriteLine($"{(auto ? "Auto" : s.Vm.Clock.Rate.Name)}, to {s.Vm.Clock.Utc:u}: the marker {marker:F0} degrees in four seconds at most, the world {world:F0}; {said}");
            Assert.InRange(marker, 0, 375);
            Assert.InRange(world, 0, 375);
            Assert.StartsWith(note, said);
        }
    });

    /// <summary>Backward from Philae at rest over its bounces to the release, and then forward again by the step button, an hour at a time: the marker is there, the comet stays in view, and nothing jumps round.</summary>
    [Fact]
    public void PhilaesBouncesBackwardAndByTheHour() => TestApp.OnUiThread(() =>
    {
        const string comet = "1000012";
        var s = Started(Get("rosetta"));
        s.Missions.GoToEventCommand.Execute(Get("rosetta").Events.Single(e => e.Name == "Philae comes to rest"));
        s.Seconds(8);
        s.Vm.Clock.Utc = Utc("2014-11-12 17:40");
        s.Vm.Clock.IsReversed = true;
        s.Vm.Clock.IsRunning = true;
        int hidden = 0, frames = 0;
        var (marker, world) = Fastest(s, comet, 30 * 300, _ =>
        {
            if (s.Vm.Clock.Utc < Utc("2014-11-12 08:40")) s.Vm.Clock.IsRunning = false;
            else if (frames++ > 0 && s.Controller.CraftMarker is null) hidden++;
        });
        output.WriteLine($"back to {s.Vm.Clock.Utc:u} in {frames / 30.0:F0} s: the marker {marker:F0} degrees in four seconds at most, the comet {world:F0}; hidden in {hidden} frames");
        Assert.True(s.Vm.Clock.Utc < Utc("2014-11-12 08:41"));
        Assert.InRange(marker, 1, 375);
        Assert.InRange(world, 1, 375);
        Assert.True(hidden < 30, $"hidden in {hidden} of {frames} frames");
        s.Vm.Clock.IsReversed = false;
        for (var utc = Utc("2014-11-12 08:40"); utc < Utc("2014-11-12 20:00"); utc = utc.AddHours(1))
        {
            s.Vm.Clock.Utc = utc;
            s.Seconds(4);
            Assert.True(s.Controller.CraftMarker is not null, $"no marker at {utc:u}");
            Assert.True(s.Controller.IsDrawnAsShape(s.System.Body(comet)), $"no comet at {utc:u}");
        }
    });

    /// <summary>MASCOT lies on Ryugu for good. Years after Hayabusa2 has left, Ryugu in the middle is held by a time lapse, and MASCOT's marker stays where it lies on it.</summary>
    [Fact]
    public void MascotStaysOnRyuguAfterHayabusa2HasLeft() => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("hayabusa2"));
        Set(s, "2022-03-01");
        var ryugu = s.System.Body("20162173");
        s.Vm.SelectedBody = ryugu;
        s.Vm.CenterOnSelectedCommand.Execute(null);
        s.Settle();
        s.Vm.Clock.IsRunning = true;
        s.Seconds(1);
        Assert.StartsWith("Ryugu turns once in ", s.Missions.LapseNote);
        var mascot = s.System.OtherCraft.Single();
        Vector3d OnTheGround() => s.Controller.ShapeAxes(ryugu)!.Value.Transpose() * (mascot.Position - ryugu.Position) * AuKm;
        var site = mascot.Landing!.BodyFixedKm!.Value;
        var seen = new List<System.Windows.Point>();
        for (int k = 0; k < 60; k++)
        {
            s.Frame();
            Assert.InRange((OnTheGround() - site).Length, 0, 0.005);
            seen.AddRange(s.Controller.OtherCraftMarkers);
        }
        output.WriteLine($"in view in {seen.Count} of 60 frames");
        Assert.True(seen.Count is 0 or 60 && seen.All(p => (p - seen[0]).Length < 1), $"in {seen.Count} of 60 frames");
    });

    /// <summary>The note about a world is there only while that world can be seen to hold still, and not for a dot.</summary>
    [Theory]
    [InlineData("galileo", "1991-10-29 21:30", "20000951")]
    [InlineData("rosetta", "2008-09-05 17:00", "20002867")]
    [InlineData("near", "1997-06-27 11:00", "20000253")]
    public void ADotHasNoTimeLapse(string mission, string utc, string id) => TestApp.OnUiThread(() =>
    {
        var s = Started(Get(mission));
        Set(s, utc);
        var world = s.System.Body(id);
        s.Missions.IsAuto = false;
        s.Vm.Clock.Rate = TimeRate.All.First(r => r.SecondsPerSecond >= 86_400);
        s.Vm.Clock.IsRunning = true;
        int dots = 0;
        for (int k = 0; k < 120; k++)
        {
            s.Frame();
            if (s.Controller.IsDrawnAsShape(world)) continue;
            dots++;
            Assert.DoesNotContain("turns once", s.Missions.LapseNote);
        }
        Assert.True(dots > 30);
    });

    /// <summary>With "Dwarf planets" switched off Ceres goes, and the names of its places go with it.</summary>
    [Fact]
    public void NoNamesWithoutTheirWorld() => TestApp.OnUiThread(() =>
    {
        SmallWorldCatalog.PrepareShapes().Wait(); // until then Ceres is a ball, and has no names
        var s = new TestScene(names: true);
        s.Vm.Clock.IsRunning = false;
        s.Vm.SelectedBody = s.System.Body("20000001");
        s.Vm.CenterOnSelectedCommand.Execute(null);
        s.Settle();
        s.Vm.Display.LabelFeatures = true;
        s.Seconds(0.3);
        var names = FeatureNames.Load("ceres.tsv").Select(f => f.Name).ToList();
        Assert.NotEmpty(s.Controller.Labels.Intersect(names));
        s.Vm.Display.ShowDwarfPlanets = false;
        s.Seconds(0.3);
        Assert.Empty(s.Controller.Labels.Intersect(names));
    });

#if !NEW_APP // MissionPanelsTests and SmallWorldsTests have it for the new app.
    /// <summary>The north of Vesta's map and the south of that of Ceres are black, as it was dark there. During a mission a note says so when that is in view, as for the planets.</summary>
    [Theory]
    [InlineData("2012-02-01", "20000004", 1, "Vesta")]
    [InlineData("2016-03-01", "20000001", -1, "Ceres")]
    public void TheBlackPartsOfTheMapsAreExplained(string utc, string id, int pole, string name) => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        w.Vm.Missions.StartCommand.Execute(Get("dawn"));
        w.Vm.Clock.IsRunning = false;
        w.Vm.Clock.Utc = Utc(utc);
        var world = w.Vm.System!.Body(id);
        w.Vm.SelectedBody = world;
        w.Vm.CenterOnSelectedCommand.Execute(null);
        w.StopAnimations();
        w.Seconds(0.5);
        Assert.True(SpinWait.SpinUntil(() => { TestWindow.Pump(System.Windows.Threading.DispatcherPriority.Background); return w.Controller.WhenGlobesIdle().IsCompleted; }, TimeSpan.FromSeconds(30)));
        string Seen(Vector3d from)
        {
            var at = w.Controller.ShapeAxes(world)!.Value * from;
            var way = new Vector3D(at.X, at.Y, at.Z) * (1_500 / AuKm);
            (w.Camera().Position, w.Camera().LookDirection, w.Camera().UpDirection) = ((Point3D)way, -way, new Vector3D(0.1, 1, 0.1));
            w.Seconds(0.3);
            return w.Vm.Missions.MapNote;
        }
        Assert.Equal($"Parts of {name} are missing from the map and show as black", Seen(new(0, 0, pole)));
        Assert.Equal("", Seen(new(1, 0, 0))); // over the equator
    });
#endif

#if !NEW_APP // SmallWorldsTests has it for the new app.
    /// <summary>The map lies on its world where the names are: the bright spots of Ceres in the crater Occator. Seen from right above, the middle of the picture is much brighter than around it.</summary>
    [Fact]
    public void TheBrightSpotsAreInOccator() => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        w.Vm.Clock.IsRunning = false;
        w.Vm.Clock.Utc = Utc("2016-03-01");
        var ceres = w.Vm.System!.Body("20000001");
        w.Vm.SelectedBody = ceres;
        w.Vm.CenterOnSelectedCommand.Execute(null);
        w.StopAnimations();
        w.Vm.Display.ShowEclipticGrid = w.Vm.Display.ShowSelectedOrbit = w.Vm.Display.LabelDwarfPlanets = false;
        SmallWorldCatalog.TryGet("20000001", out var world);
        // At the hour when the Sun stands highest over Occator, from right above it.
        double latitude = 19.82 * Math.PI / 180, longitude = -120.67 * Math.PI / 180;
        var place = new Vector3d(Math.Cos(latitude) * Math.Cos(longitude), Math.Cos(latitude) * Math.Sin(longitude), Math.Sin(latitude));
        var noon = Enumerable.Range(0, 110).Select(k => Utc("2016-03-01").AddMinutes(5 * k)).MaxBy(t => Vector3d.Dot(world!.Spin!.BodyFixedToEcliptic(t) * place, -ceres.PositionAt(AstroTime.ToJulianDayTT(t)).Normalized()));
        w.Vm.Clock.Utc = noon;
        w.Seconds(0.5);
        Assert.True(SpinWait.SpinUntil(() => { TestWindow.Pump(System.Windows.Threading.DispatcherPriority.Background); return w.Controller.WhenGlobesIdle().IsCompleted; }, TimeSpan.FromSeconds(30)));
        var up = w.Controller.ShapeAxes(ceres)!.Value * place;
        var way = new Vector3D(up.X, up.Y, up.Z) * (1_200 / AuKm);
        (w.Camera().Position, w.Camera().LookDirection, w.Camera().UpDirection) = ((Point3D)way, -way, new Vector3D(0, 0, 1));
        w.Seconds(0.2);
        double middle = w.Brightness(0, 0, 10), around = new[] { (120, 0), (-120, 0), (0, 120), (0, -120) }.Average(p => w.Brightness(p.Item1, p.Item2, 10));
        output.WriteLine($"{middle:F0} in the middle, {around:F0} around it");
        Assert.True(middle > 1.2 * around);
        w.Vm.Display.LabelFeatures = true;
        w.Seconds(0.2);
        var names = FeatureNames.Load("ceres.tsv").Select(f => f.Name).Intersect(TestWindow.Texts(w.Root)).ToList();
        output.WriteLine(string.Join(", ", names));
        Assert.True(names.Count > 5); // not Occator itself: the name of Ceres stands there, as it is selected
        Assert.Contains(TestWindow.Texts(w.Root), t => t.Contains("Occator are salt") || t.Contains("pictures by Dawn"));
    });
#endif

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
        Assert.StartsWith("NEAR Shoemaker circles Eros about every ", s.Missions.LapseNote);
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

    private static double Angle(Vector3d a, Vector3d b) => Math.Atan2(Vector3d.Cross(a, b).Length, Vector3d.Dot(a, b)) * 180 / Math.PI;

    /// <summary>The way the camera looks, in the axes that turn with a world as it is drawn.</summary>
    private static Vector3d LookOver(TestScene s, string id) =>
        s.Controller.ShapeAxes(s.System.Body(id))!.Value.Transpose() * new Vector3d(s.Camera.LookDirection.X, s.Camera.LookDirection.Y, s.Camera.LookDirection.Z).Normalized();

    /// <summary>On the ground while Eros is held by a time lapse, a notch of the wheel comes closer and does not turn the view over the ground.</summary>
    [Theory]
    [InlineData("6 hours / s")]
    [InlineData("1 day / s")]
    public void TheWheelDoesNotTurnTheViewInATimeLapse(string speed) => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("near"));
        Set(s, "2001-02-16");
        s.Missions.IsAuto = false;
        s.Vm.Clock.Rate = TimeRate.All.Single(r => r.Name == speed);
        s.Vm.Clock.IsRunning = true;
        s.Seconds(2);
        for (int notch = 0; notch < 8; notch++)
        {
            Assert.StartsWith("Eros turns once in", s.Missions.LapseNote);
            var look = LookOver(s, "20000433");
            s.Controller.Wheel(notch < 4 ? 120 : -120);
            for (int k = 0; k < 14; k++)
            {
                s.Frame();
                Assert.True(Angle(look, LookOver(s, "20000433")) < 3, $"notch {notch}, frame {k}: turned by {Angle(look, LookOver(s, "20000433")):F0} degrees");
            }
        }
    });

    /// <summary>Reverse is pressed while NEAR's orbits are a time lapse: Eros and the marker stay where they are on the screen.</summary>
    [Fact]
    public void TurningTheClockRoundMovesNothing() => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("near"));
        Set(s, "2000-07-25 12:00");
        s.Vm.Clock.IsRunning = true;
        s.Seconds(2);
        var eros = s.System.Body("20000433");
        for (int k = 0; k < 4; k++)
        {
            var (place, face) = (s.Missions.Craft!.Position - eros.Position, s.Controller.ShapeAxes(eros)!.Value * new Vector3d(1, 0, 0));
            s.Vm.Clock.IsReversed = !s.Vm.Clock.IsReversed;
            s.Frame();
            output.WriteLine($"the marker {Angle(place, s.Missions.Craft.Position - eros.Position):F1} degrees, Eros {Angle(face, s.Controller.ShapeAxes(eros)!.Value * new Vector3d(1, 0, 0)):F1}");
            Assert.InRange(Angle(place, s.Missions.Craft.Position - eros.Position), 0, 12); // its orbit changes a little in 4 hours
            Assert.InRange(Angle(face, s.Controller.ShapeAxes(eros)!.Value * new Vector3d(1, 0, 0)), 0, 4);
            for (int n = 0; n < 7 + 5 * k; n++) s.Frame();
        }
    });

    /// <summary>A step of an hour out of a time lapse: the view is the usual one for that date at once, with Eros in it.</summary>
    [Fact]
    public void AStepOutOfATimeLapseKeepsTheWorldInView() => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("near"));
        Set(s, "2000-07-25 12:00");
        for (int k = 0; k < 6; k++)
        {
            s.Vm.Clock.IsRunning = true;
            for (int n = 0; n < 40 + k; n++) s.Frame();
            Assert.NotEqual("", s.Missions.LapseNote);
            s.Vm.Clock.IsRunning = k % 2 == 0;
            s.Vm.StepCommand.Execute(k % 3 == 0 ? "-1h" : "+1h");
            s.Frame();
            s.Frame();
            double off = FromMiddle(s, s.System.Body("20000433").Position);
            output.WriteLine($"step {k}: Eros is {off:F1} degrees from the middle");
            Assert.InRange(off, 0, 22);
        }
    });

    /// <summary>With the clock stopped, in whichever frame, the time lapse ends: the note goes, and everything comes to its true place.</summary>
    [Fact]
    public void AStoppedClockEndsTheTimeLapse() => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("near"));
        var eros = s.System.Body("20000433");
        Set(s, "2000-07-25 12:00");
        for (int k = 0; k < 12; k++)
        {
            s.Vm.Clock.IsRunning = true;
            for (int n = 0; n < 30 + k; n++) s.Frame(1 / 50.0);
            if (k % 2 == 0) s.Frame(0.12); // slow enough for everything to be drawn in this frame, with nothing left for the next
            s.Vm.Clock.IsRunning = false;
            Vector3d? face = null;
            for (int n = 0; n < 300; n++)
            {
                s.Frame(1 / 50.0);
                if (n == 60) s.Vm.SelectedBody = n % 2 == 0 ? eros : s.Missions.Craft;
                var now = s.Controller.ShapeAxes(eros)!.Value * new Vector3d(1, 0, 0);
                if (face is { } was) Assert.True(Angle(was, now) < 90 * 0.25, $"stop {k}, frame {n}: Eros snapped round by {Angle(was, now):F0} degrees");
                face = now;
            }
            Assert.Equal("", s.Missions.LapseNote);
            Assert.Equal(s.Missions.Craft!.PositionAt(s.System.JulianDateTT), s.Missions.Craft.Position);
        }
    });

    /// <summary>During NEAR's orbits the user goes to look at Bennu: that is held too, and the note is about Bennu.</summary>
    [Fact]
    public void AnotherSmallWorldInTheMiddleIsHeldToo() => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("near"));
        Set(s, "2000-07-25 12:00");
        s.Vm.Clock.IsRunning = true;
        s.Seconds(2);
        var bennu = s.System.Body("20101955");
        s.Vm.SelectedBody = bennu;
        s.Vm.CenterOnSelectedCommand.Execute(null);
        s.Settle();
        s.Seconds(1);
        Assert.Equal("Bennu turns once in 4.3 hours: too fast to show", s.Missions.LapseNote);
        var face = s.Controller.ShapeAxes(bennu)!.Value * new Vector3d(1, 0, 0);
        s.Seconds(1);
        Assert.InRange(Angle(face, s.Controller.ShapeAxes(bennu)!.Value * new Vector3d(1, 0, 0)), 0, 1);
        s.Vm.SelectedBody = s.System.Body("599");
        s.Vm.CenterOnSelectedCommand.Execute(null);
        s.Settle();
        s.Seconds(1);
        Assert.Equal("", s.Missions.LapseNote); // nothing of that is in view
    });

#if !NEW_APP // LandingsHereTests has it for the new app.
    /// <summary>The sides of the view cube, on the ground of Eros: the camera goes to each, over the ground where that is in the way, and stays there.</summary>
    [Fact]
    public void TheViewCubeWorksOnASmallWorld() => TestWindow.Run(() =>
    {
        using var w = MissionSceneLandingTests.Landing(Get("near"), LandingSites.Near.TouchdownUtc.AddHours(30));
        var eros = w.Vm.System!.Find("433 Eros")!;
        Assert.True(SmallWorldCatalog.TryGet("20000433", out var world));
        double Height(Point3D? point = null)
        {
            var p = point ?? w.Camera().Position;
            var at = new Vector3d(p.X, p.Y, p.Z) + w.Vm.Missions.Craft!.Position - eros.Position;
            return world!.Shape!.HeightKm(w.Controller.ShapeAxes(eros)!.Value.Transpose() * at * AuKm);
        }
        int blocked = 0;
        foreach (var look in new[] { new Vector3D(1, 0, 0), new Vector3D(-1, 0, 0), new Vector3D(0, 1, 0), new Vector3D(0, -1, 0), new Vector3D(0, 0, 1), new Vector3D(0, 0, -1) })
        {
            var from = w.Camera().Position;
            w.Controller.Missions.Press();
            w.Viewport.CameraController!.ChangeDirection(look, Math.Abs(look.Z) > 0.5 ? new Vector3D(0, 1, 0) : new Vector3D(0, 0, 1), 500);
            w.Controller.Missions.Release();
            // HelixToolkit's own move goes straight there, and here that stands still. If Eros is in the way, the app's own flight takes its place, around it.
            var to = w.Camera().Position;
            var clock = new System.Windows.Media.Animation.Point3DAnimation(from, to, TimeSpan.FromSeconds(0.5), System.Windows.Media.Animation.FillBehavior.Stop).CreateClock();
            w.Camera().ApplyAnimationClock(ProjectionCamera.PositionProperty, clock); // at its start, as in the first frame
            clock.Controller!.SeekAlignedToLastTick(TimeSpan.Zero, System.Windows.Media.Animation.TimeSeekOrigin.BeginTime);
            Assert.True((w.Camera().Position - from).Length < 1e-12);
            bool through = Enumerable.Range(1, 40).Any(k => Height(from + k / 40.0 * (to - from)) < 0.02);
            output.WriteLine($"{look}: from {Height(from):F1} km up to {Height(to):F1}, {w.Camera().LookDirection.Length * AuKm:F1} km from the craft, at the lowest {Enumerable.Range(0, 41).Min(k => Height(from + k / 40.0 * (to - from))):F1}; {Vector3D.AngleBetween(w.Camera().LookDirection, look):F0} degrees");
            w.Controller.Frame(w.Now(1 / 30.0));
            Assert.Equal(through, !w.Camera().HasAnimatedProperties);
            blocked += through ? 1 : 0;
            bool under = Height(to) < 0.03;
            for (int k = 0; k < 60; k++)
            {
                w.Controller.Frame(w.Now(1 / 30.0));
                Assert.True(Height() > 0.02, $"{look}: {Height():F3} km above the ground");
            }
            w.StopAnimations();
            w.Seconds(0.5);
            var there = w.Camera().LookDirection;
            w.Seconds(3);
            double off = Vector3D.AngleBetween(look, w.Camera().LookDirection);
            output.WriteLine($"{look}: {off:F0} degrees off, {Height():F2} km up");
            Assert.True(Vector3D.AngleBetween(there, w.Camera().LookDirection) < 1, $"{look}: the view is taken back");
            Assert.True(under || off < 1, $"{look}: {off:F0} degrees off"); // it got there, unless that is under the ground
        }
        Assert.InRange(blocked, 1, 5);
    });
#endif

    /// <summary>The first height above a shape takes a tenth of a second and more, so every shape is made ready off the drawing thread, soon after the start.</summary>
    [Fact]
    public void TheShapesAreMadeReadyInTheBackground() => TestApp.OnUiThread(() =>
    {
        _ = new TestScene();
        var shapes = SmallWorldCatalog.All.Where(w => w.Shape is not null).ToList();
        Assert.Equal(15, shapes.Count); // 14 measured ones, and the smooth one of Ceres
        Assert.True(SmallWorldCatalog.PrepareShapes().Wait(TimeSpan.FromSeconds(30)));
        Assert.All(shapes, w => Assert.True(w.Shape!.IsPrepared));
    });

    /// <summary>On the ground of Eros the status line counts in meters.</summary>
    [Fact]
    public void TheStatusLineSaysHowNearTheCameraIs() => TestApp.OnUiThread(() =>
    {
        var s = Started(Get("near"));
        Set(s, "2001-02-12 19:44:10");
        Assert.Matches(@"camera distance \d{3} m", s.Vm.StatusText);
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
