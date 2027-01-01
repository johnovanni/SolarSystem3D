using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.SmallWorlds;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.App.Missions;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.Desktop.Scene;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>Landings as the new app draws them: against its own globes and shapes, which the tests that both apps share know nothing of.</summary>
public class LandingsHereTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;
    private static Mission Find(string id) => MissionCatalog.All.Single(m => m.Id == id);
    private static SmallWorld World(string id) => SmallWorldCatalog.TryGet(id, out var world) ? world! : throw new ArgumentException(id);

    /// <summary>A mission with its lander followed, on a date, seen as the ride sees it. The clock stands still.</summary>
    private static TestScene On(Mission m, MissionCraft lander, DateTime utc, double scale = 1)
    {
        var s = new TestScene();
        s.Vm.Display.BodyScale = scale;
        s.Missions.StartCommand.Execute(m);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = utc;
        s.Frames(2);
        if (s.Missions.Session.Following != lander) s.Missions.FollowCraftCommand.Execute(lander); // it can be followed only from its separation on
        s.Seconds(6);
        s.Settle();
        s.Frames(2);
        return s;
    }

    /// <summary>Over the ground of Titan its middle is far below the picture, but it is in view: the status line does not say "0 moons in view".</summary>
    [Fact]
    public void TheMoonUnderTheCraftIsCountedAsInView() => TestApp.OnUiThread(() =>
    {
        var m = Find("cassini-huygens");
        var s = On(m, m.Craft.Single(c => c.Name == "Huygens"), new(2005, 1, 14, 11, 0, 0, DateTimeKind.Utc));
        Assert.Equal(1, NameLayer.MoonsInView(s.Scene));
    });

    /// <summary>Every craft with ground under it in the end.</summary>
    public static TheoryData<string, string> OnABall()
    {
        var all = new TheoryData<string, string>();
        foreach (var m in MissionCatalog.All)
            foreach (var c in m.Craft.Where(c => c.Landing is { HasGround: true, BodyFixedKm: null })) all.Add(m.Id, c.Name);
        return all;
    }

    /// <summary>Where the place of a landing is on the globe that is given to the painter, in the window.</summary>
    private static (double X, double Y) OnTheGlobe(TestScene s, LandingSite site)
    {
        var (_, spec, globe) = s.Scene.Globes.Single(g => g.Body.Id == site.BodyId);
        return s.Scene.Camera.Project(globe.Km + globe.Turn * GlobeGeometry.SurfacePoint(spec, site.LatitudeDeg, site.EastLongitudeDeg) * globe.RadiusKm)!.Value;
    }

    /// <summary>The pin's foot, and after the landing the craft's mark, are on the ground as it is drawn: within half a dot, also with the planet drawn three times too large.</summary>
    [Theory, MemberData(nameof(OnABall))]
    public void ThePinStandsOnTheGroundAsItIsDrawn(string id, string name) => TestApp.OnUiThread(() =>
    {
        var m = Find(id);
        var lander = m.Craft.Single(c => c.Name == name);
        var site = lander.Landing!;
        foreach (double scale in new[] { 1.0, 3 })
        {
            foreach (var (utc, landed) in new[] { (site.TouchdownUtc.AddMinutes(-2), false), (site.TouchdownUtc.AddMinutes(20), true) })
            {
                var s = On(m, lander, utc, scale);
                Assert.Equal(landed, s.System.Craft!.IsLanded);
                var pin = landed ? s.Controller.CraftMarker : s.Controller.LandingPlaceMarker;
                Assert.Equal(landed, s.Scene.Mission.Marks().IsLanded);
                if (scale > 1 && !landed && pin is null) continue; // the craft is inside the planet then, and the view may be from the other side
                var (x, y) = OnTheGlobe(s, site);
                output.WriteLine($"{(landed ? "landed" : "coming down")}, {scale} times: {pin} against {x:F2}, {y:F2}");
                Assert.True(pin is { } p && Math.Abs(p.X - x) < 0.5 && Math.Abs(p.Y - y) < 0.5, $"{(landed ? "landed" : "coming down")}, {scale} times: {pin} against {x:F2}, {y:F2}");
            }
        }
    });

    public static TheoryData<string> Ids { get { var ids = new TheoryData<string>(); foreach (var m in MissionCatalog.All) ids.Add(m.Id); return ids; } }

    /// <summary>
    /// At every event of a mission, as near as the wheel goes: however the view is dragged, the camera stays above the ground of the world that the craft is at. At its launch Chang'e 3 was followed
    /// 1,700 km below the ground of Earth, as only the world of a landing was looked at.
    /// </summary>
    [Theory, MemberData(nameof(MissionQuarters.Of), 0, MemberType = typeof(MissionQuarters))] public void NoDragTakesTheCameraUnderAnyGround1(string id) => DragAtEveryEvent(id, 1);
    [Theory, MemberData(nameof(MissionQuarters.Of), 1, MemberType = typeof(MissionQuarters))] public void NoDragTakesTheCameraUnderAnyGround2(string id) => DragAtEveryEvent(id, 1);
    [Theory, MemberData(nameof(MissionQuarters.Of), 2, MemberType = typeof(MissionQuarters))] public void NoDragTakesTheCameraUnderAnyGround3(string id) => DragAtEveryEvent(id, 1);
    [Theory, MemberData(nameof(MissionQuarters.Of), 3, MemberType = typeof(MissionQuarters))] public void NoDragTakesTheCameraUnderAnyGround4(string id) => DragAtEveryEvent(id, 1);

    /// <summary>The same with planets drawn too large, where the craft itself is inside them. The view then rests, without trembling.</summary>
    [Theory]
    [InlineData("magellan", 3), InlineData("grail", 3), InlineData("change3", 5), InlineData("galileo", 3), InlineData("apollo11", 20)]
    public void NorIntoAPlanetDrawnTooLarge(string id, double scale) => DragAtEveryEvent(id, scale);

    private static void DragAtEveryEvent(string id, double scale) => TestApp.OnUiThread(() =>
    {
        var m = Find(id);
        var s = new TestScene();
        s.Vm.Display.BodyScale = scale;
        s.Missions.StartCommand.Execute(m);
        s.Vm.Clock.IsRunning = false;
        var under = new List<string>();
        foreach (var e in m.Events)
        {
            s.Missions.GoToEventCommand.Execute(e);
            s.Vm.Clock.IsRunning = false;
            s.Frames(2);
            s.Settle();
            if (s.Missions.State is not (MissionState.Flying or MissionState.Landed)) continue;
            for (int k = 0; k < 40; k++) s.Controller.Wheel(120);
            s.Seconds(1);
            double lowest = double.PositiveInfinity;
            string at = "";
            foreach (var (right, down) in new[] { (0, -1), (1, 0), (0, 1), (-1, 0) })
                for (int k = 0; k < 40; k++)
                {
                    s.Controller.App.Turn(15 * right, 15 * down);
                    s.Frame();
                    foreach (var (body, ball) in s.Scene.Balls.Where(b => !ViewLimits.IsSmall(b.Body.Id, out _) && b.Body.Id != "10"))
                    {
                        var (sphere, pole, ratio) = s.Scene.FormOf(body, ball);
                        var from = s.Scene.Camera.EyeKm - sphere.Centre;
                        double height = (from + pole * (Vector3d.Dot(from, pole) * (1 / ratio - 1))).Length - sphere.Radius;
                        if (height < lowest) (lowest, at) = (height, body.Name);
                    }
                }
            s.Seconds(6);
            var rests = s.Scene.Camera.EyeKm;
            s.Seconds(1);
            double moved = (s.Scene.Camera.EyeKm - rests).Length;
            if (moved > 1) under.Add($"{e.Name}: it moves {moved:F0} km in a second");
            if (lowest < 40) under.Add($"{e.Name}: {lowest:F0} km over {at}");
        }
        Assert.True(under.Count == 0, string.Join("; ", under));
    });

    /// <summary>
    /// The path over the ground ends at the pin, and none of it is drawn below the ground. A tracked path, which is solid, ends exactly there. A dashed one can
    /// end in a gap: a dash with its gap is up to 64 pixels long, and at most five eighths of that is left open at its end (PathLines).
    /// </summary>
    [Theory, MemberData(nameof(OnABall))]
    public void ThePathEndsAtThePinAndStaysAboveTheGround(string id, string name) => TestApp.OnUiThread(() =>
    {
        var m = Find(id);
        var lander = m.Craft.Single(c => c.Name == name);
        var site = lander.Landing!;
        var s = On(m, lander, site.TouchdownUtc.AddMinutes(-2));
        Assert.True(s.Controller.Missions is not null && s.Scene.Mission.Paths.TurnsWithTheGround);
        var (_, spec, globe) = s.Scene.Globes.Single(g => g.Body.Id == site.BodyId);
        var line = s.Scene.Layers.Lines.Where(l => SceneContent.PartOf(l.Key) == Part.Mission && (l.Key & 0xFF) == (int)PathPart.Future).Select(l => l.Value.Km).Single();
        var foot = globe.Km + globe.Turn * GlobeGeometry.SurfacePoint(spec, site.LatitudeDeg, site.EastLongitudeDeg) * globe.RadiusKm;
        double Height(Vector3d p) { var own = globe.Turn.Transpose() * (p - globe.Km); return Math.Sqrt(own.X * own.X + own.Y * own.Y + own.Z * own.Z / (globe.PolarRatio * globe.PolarRatio)) - globe.RadiusKm; }
        double lowest = Enumerable.Range(0, line.Count / 2).SelectMany(k => Enumerable.Range(0, 11).Select(i => Height(line[2 * k] + (line[2 * k + 1] - line[2 * k]) * (i / 10.0)))).Min();
        bool solid = s.System.Craft!.Track.Stretches[^1].Label.IsSolid();
        var (at, end) = (s.Scene.Camera.Project(foot)!.Value, s.Scene.Camera.Project(line[^1])!.Value);
        double gap = Math.Sqrt((at.X - end.X) * (at.X - end.X) + (at.Y - end.Y) * (at.Y - end.Y));
        string said = $"solid {solid}: it ends {(line[^1] - foot).Length:F3} km, {gap:F1} dots, from the foot of the pin; at the lowest {lowest:F3} km";
        output.WriteLine(said);
        Assert.True((solid ? (line[^1] - foot).Length < 0.05 : gap <= 40) && lowest > -0.05, said);
    });

    /// <summary>
    /// On Eros, Bennu, Ryugu and 67P the craft stands on the ground of the measured shape as it is drawn, not in it and not above it. At a day a second the world holds still, and the craft stands on
    /// that.
    /// </summary>
    [Fact]
    public void OnASmallWorldItStandsOnTheHills() => TestApp.OnUiThread(() =>
    {
        int found = 0;
        foreach (var m in MissionCatalog.All)
            foreach (var lander in m.Craft.Where(c => c.Landing is { BodyFixedKm: not null }))
            {
                found++;
                var site = lander.Landing!;
                var s = On(m, lander, site.TouchdownUtc.AddMinutes(30));
                foreach (bool lapse in new[] { false, true })
                {
                    if (lapse)
                    {
                        s.Vm.Clock.Rate = TimeRate.All.MinBy(r => Math.Abs(r.SecondsPerSecond - 86_400))!;
                        s.Vm.Clock.IsRunning = true;
                        s.Frames(20);
                    }
                    if (s.System.Craft is not { IsLanded: true }) continue; // a touch of some seconds
                    var shape = s.Scene.Shapes.Single(x => x.Body.Id == site.BodyId).Shape;
                    var (x, y) = s.Scene.Camera.Project(shape.Km + shape.Turn * site.BodyFixedKm!.Value * shape.Scale)!.Value;
                    double height = World(site.BodyId).Shape!.HeightKm(site.BodyFixedKm.Value);
                    output.WriteLine($"{m.Name}, {lander.Name}, lapse {lapse} ({s.Scene.HeldWorlds.Count} held): {s.Controller.CraftMarker} against {x:F2}, {y:F2}; {height * 1000:F1} m above the shape");
                    Assert.InRange(height, -0.002, 0.02);
                    if (s.Controller.CraftMarker is { } mark) Assert.True(Math.Abs(mark.X - x) < 0.5 && Math.Abs(mark.Y - y) < 0.5, $"{m.Name}: {mark} against {x:F2}, {y:F2}");
                    else Assert.True(lapse, $"{m.Name}: no mark");
                }
            }
        Assert.True(found >= 3, $"{found} landers on small worlds");
    });

    /// <summary>From every side: a craft on the ground of Eros, 67P or Ryugu is marked where the way to it from the eye is clear, and not where a hill of the measured shape is in between. The way is
    /// walked along here in 600 steps. Where it only grazes the ground, less than 6 degrees above it, either is right.</summary>
    [Fact]
    public void ItIsHiddenByTheHillsOfTheRealShape() => TestApp.OnUiThread(() =>
    {
        foreach (var (id, name) in new[] { ("near", "NEAR Shoemaker"), ("rosetta", "Philae"), ("hayabusa2", "MASCOT") })
        {
            var m = Find(id);
            var lander = m.Craft.Single(c => c.Name == name);
            var site = lander.Landing!;
            var s = On(m, lander, site.TouchdownUtc.AddMinutes(30));
            var form = World(site.BodyId).Shape!;
            int seen = 0, hidden = 0;
            for (int k = 0; k < 80; k++)
            {
                double z = 1 - (2 * k + 1) / 80.0, around = k * 2.399963, flat = Math.Sqrt(1 - z * z); // evenly over a ball
                var from = new Vector3d(flat * Math.Cos(around), flat * Math.Sin(around), z);
                var up = Math.Abs(z) < 0.9 ? new Vector3d(0, 0, 1) : new Vector3d(1, 0, 0);
                up = (up - from * Vector3d.Dot(up, from)).Normalized();
                double far = 4 * form.GreatestRadiusKm / AuKm;
                s.Controller.Missions.Press();
                (s.Camera.Position, s.Camera.LookDirection, s.Camera.UpDirection) = (new(from.X * far, from.Y * far, from.Z * far), new(-from.X * far, -from.Y * far, -from.Z * far), new(up.X, up.Y, up.Z));
                s.Frame();
                var shape = s.Scene.Shapes.Single(x => x.Body.Id == site.BodyId).Shape;
                var eye = shape.Turn.Transpose() * (s.Scene.Camera.EyeKm - shape.Km);
                var craft = shape.Turn.Transpose() * ((s.System.Craft!.Position - s.Controller.Center!.Position) * AuKm - shape.Km);
                var way = Enumerable.Range(0, 600).Select(i => (Left: (craft - eye).Length * (1 - i / 600.0), Height: form.HeightKm(eye + (craft - eye) * (i / 600.0)))).ToList();
                bool clear = way.All(w => w.Height > 0.1 * w.Left), blocked = way.Any(w => w.Height < -0.005 * form.GreatestRadiusKm);
                s.Controller.Missions.Release();
                if (!clear && !blocked) continue;
                Assert.True(clear == s.Controller.CraftMarker is not null, $"{name} from {from}: the way is clear {clear}, mark {s.Controller.CraftMarker}");
                if (clear) seen++; else hidden++;
            }
            output.WriteLine($"{name}: seen from {seen} sides, hidden from {hidden}");
            Assert.True(seen > 5 && hidden > 20, $"{name}: seen from {seen} sides, hidden from {hidden}");
        }
    });

    /// <summary>The sides of the view cube, on the ground of Eros: the camera goes to each, over the ground where that is in the way, and stays there.</summary>
    [Fact]
    public void TheViewCubeWorksOnASmallWorld() => TestApp.OnUiThread(() =>
    {
        var m = Find("near");
        var s = On(m, m.Main, LandingSites.Near.TouchdownUtc.AddHours(30));
        var eros = s.System.Find("433 Eros")!;
        double Height()
        {
            var shape = s.Scene.Shapes.Single(x => x.Body == eros).Shape;
            return World("20000433").Shape!.HeightKm(shape.Turn.Transpose() * (s.Scene.Camera.EyeKm - shape.Km));
        }
        foreach (var side in new Vector3d[] { new(1, 0, 0), new(-1, 0, 0), new(0, 1, 0), new(0, -1, 0), new(0, 0, 1), new(0, 0, -1) })
        {
            s.Controller.Missions.Press();
            s.Controller.App.LookFrom(side);
            s.Controller.Missions.Release();
            double lowest = double.MaxValue;
            for (int k = 0; k < 60; k++)
            {
                s.Frame();
                lowest = Math.Min(lowest, Height());
            }
            var there = s.Camera.LookDirection;
            s.Seconds(3);
            double off = Vector3D.AngleBetween(new(-side.X, -side.Y, -side.Z), s.Camera.LookDirection);
            output.WriteLine($"{side}: {off:F0} degrees off, {Height():F2} km up, at the lowest {lowest:F3}");
            Assert.True(lowest > 0.02, $"{side}: {lowest:F3} km above the ground");
            Assert.True(Vector3D.AngleBetween(there, s.Camera.LookDirection) < 1, $"{side}: the view is taken back");
            Assert.True(off < 1, $"{side}: {off:F0} degrees off");
        }
    });

    /// <summary>The words about Halley's shape are there while it shows: at the flyby as it faced then, and in Explore without that. With the camera turned away they go.</summary>
    [Fact]
    public void TheNoteSaysHowWellHalleysShapeIsKnown() => TestApp.OnUiThread(() =>
    {
        const string near = "Halley's shape is known to about 1 km, and which way it faced to about 10°";
        var s = new TestScene();
        s.Missions.StartCommand.Execute(Find("vega-2"));
        s.Missions.GoToEventCommand.Execute(s.Missions.Events.Single(e => e.Name == "Halley's Comet"));
        s.Vm.Clock.IsRunning = false;
        s.Vm.SelectedBody = s.System.Find("1P/Halley");
        s.Vm.CenterOnSelectedCommand.Execute(null);
        s.Settle();
        for (int k = 0; k < 80 && !s.Controller.IsDrawnAsShape(s.Vm.SelectedBody!); k++) { s.Controller.Wheel(120); s.Settle(); s.Frames(1); }
        for (int k = 0; k < 5; k++) s.Controller.Wheel(120);
        s.Settle();
        s.Seconds(3);
        Assert.StartsWith(near, s.Missions.ShapeNote);
        s.Camera.LookDirection = -s.Camera.LookDirection;
        s.Seconds(3);
        Assert.DoesNotContain("shape is known", s.Missions.ShapeNote); // its haze may still be in view
    });

    /// <summary>With a message or the view cube over the Sun and all about it, its name is left out. It is not written far from it, where there is nothing.</summary>
    [Fact]
    public void ANameWithNoRoomBesideItsBodyIsLeftOut() => TestApp.OnUiThread(() =>
    {
        var m = Find("voyager-1");
        var s = On(m, m.Main, new(1978, 6, 1, 0, 0, 0, DateTimeKind.Utc));
        var camera = s.Scene.Camera;
        // The craft in the middle, and the Sun straight above it.
        var toSun = s.Scene.At(s.System.Sun);
        toSun *= 1 / toSun.Length;
        var side = Vector3d.Cross(toSun, new(0, 0, 1));
        var up = Vector3d.Cross(side * (1 / side.Length), toSun);
        var (sin, cos) = Math.SinCos(12 * Math.PI / 180);
        var look = toSun * cos - up * sin;
        camera.Place(look * -camera.EyeKm.Length, look, up * cos + toSun * sin);
        var (x, y) = camera.Project(s.Scene.At(s.System.Sun))!.Value;
        output.WriteLine($"the Sun at {x:F0}, {y:F0}");
        Assert.InRange(y, 80, 300);
        var name = s.Controller.PlaceOfName("Sun");
        Assert.True(Math.Abs(name.Left - x) < 60 && Math.Abs(name.Top - y) < 40, $"{name}");
        s.Scene.Covered = [new(x - 200, y - 60, 400, 120)];
        Assert.DoesNotContain("Sun", s.Names);
    });

    /// <summary>With the moons switched off Titan is not drawn, and so there is no pin in empty space.</summary>
    [Fact]
    public void WithoutTheMoonsThereIsNoPinOnTitan() => TestApp.OnUiThread(() =>
    {
        var m = Find("cassini-huygens");
        var huygens = m.Craft.Single(c => c.Name == "Huygens");
        var s = On(m, huygens, huygens.Landing!.TouchdownUtc.AddMinutes(-2));
        Assert.NotNull(s.Controller.LandingPlaceMarker);
        s.Vm.Display.ShowMoons = false;
        s.Frames(3);
        Assert.Null(s.Controller.LandingPlaceMarker);
        Assert.DoesNotContain("Landing place", s.Names);
    });

    /// <summary>The names of the craft of a mission that has let some go: none covers another, whichever is followed, and all are inside the window.</summary>
    [Theory]
    [InlineData("vega-1"), InlineData("vega-2"), InlineData("cassini-huygens"), InlineData("galileo"), InlineData("rosetta"), InlineData("hayabusa2"), InlineData("osiris-rex"), InlineData("venera-9"), InlineData("dart")]
    public void NoCraftsNameCoversAnother(string id) => TestApp.OnUiThread(() =>
    {
        var m = Find(id);
        var s = new TestScene();
        s.Missions.StartCommand.Execute(m);
        s.Vm.Clock.IsRunning = false;
        int several = 0;
        foreach (var parting in m.Craft.Skip(1).Select(c => Spacecraft.For(c, s.System).Track.StartJd).Distinct())
            foreach (double days in new[] { 0.001, 0.02, 0.5, 2 })
            {
                s.Vm.Clock.Utc = TerrestrialTime.ToUtc(parting + days);
                s.Seconds(3);
                s.Settle();
                s.Frames(2);
                var names = s.Controller.PlacesOfCraftNames;
                if (names.Count > 1) several++;
                Assert.All(names, n => Assert.True(n.Place.Left >= 0 && n.Place.Right <= 1150 && n.Place.Top >= 0 && n.Place.Bottom <= 760, $"{n} is cut off"));
                for (int a = 0; a < names.Count; a++)
                    for (int b = 0; b < a; b++) Assert.False(names[a].Place.IntersectsWith(names[b].Place), $"{names[a]} covers {names[b]}");
            }
        output.WriteLine($"{several} views with several names");
        Assert.True(several > 0, "never two names at once");
    });
}
