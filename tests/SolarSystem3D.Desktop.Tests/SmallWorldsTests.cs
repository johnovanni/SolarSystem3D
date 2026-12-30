using Avalonia;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.SmallWorlds;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Desktop.Controllers;
using SolarSystem3D.Desktop.Scene;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Tests;

/// <summary>The worlds with measured shapes in the scene: which are drawn so, how they are turned, their names, notes and dust, and their time lapse.</summary>
public class SmallWorldsTests
{
    public SmallWorldsTests() => SmallWorldCatalog.PrepareShapes().Wait();

    private const string Vesta = "20000004", Eros = "20000433", Halley = "1000036";
    private static CelestialBody Of(SolarSystem system, string id) => system.AllBodies.First(b => b.Id == id && SmallWorlds.Has(b, out _));
    private static double Jd(int year, int month, int day) => AstroTime.ToJulianDayTT(new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc));

    /// <summary>Looks at a body that is so many dots wide at its widest.</summary>
    private static void Look(SceneContent scene, CelestialBody body, double wide, double longitude = -90, double latitude = 20, double? jd = null)
    {
        scene.Update(jd ?? SceneContentTests.Date);
        scene.SetOrigin(body);
        double dots = scene.Camera.Width / 2.0 / Math.Tan(scene.Camera.FieldOfView * Math.PI / 360), radius = scene.DrawnRadius(body);
        scene.Camera.Pose = ViewPose.At(longitude, latitude, 2 * radius * dots / wide);
        scene.Update(jd ?? SceneContentTests.Date);
    }

    // ------------------------------------------------------------------ the scene

    [Fact]
    public void EveryWorldWithAMeasuredShapeHasItWhenItIsLargeEnough()
    {
        var (system, scene, _) = SceneContentTests.Load();
        int seen = 0;
        foreach (var world in SmallWorldCatalog.All.Where(w => w is { Shape: not null, Spin: not null }))
        {
            if (system.AllBodies.FirstOrDefault(b => b.Id == world.Id) is not { } body) continue;
            seen++;
            Look(scene, body, 7);
            Assert.DoesNotContain(scene.Shapes, s => s.Body == body);
            Look(scene, body, 60);
            var (_, _, shape) = Assert.Single(scene.Shapes, s => s.Body == body);
            Assert.Same(shape, Assert.Single(scene.Layers.Shapes, s => s.Km == shape.Km));
            Assert.Equal((Vector3d.Zero, 1.0), (shape.Km, shape.Scale));
            Assert.Equal(world.Shape!.GreatestRadiusKm, shape.RadiusKm, 1e-9);
            Assert.Equal(!world.IsSmooth, shape.ShadesItself);
            var turn = world.Spin!.BodyFixedToEcliptic(scene.Utc);
            foreach (var axis in new Vector3d[] { new(1, 0, 0), new(0, 1, 0), new(0, 0, 1) }) Assert.True((turn * axis - shape.Turn * axis).Length < 1e-9);
            Assert.DoesNotContain(scene.Layers.Balls, b => b.Km == Vector3d.Zero); // and not a ball as well
            Assert.DoesNotContain(scene.Globes, g => g.Body == body);
        }
        Assert.True(seen >= 10, $"{seen}");
        foreach (string id in new[] { "20000001", Vesta, Eros, Halley, "1000012", "401", "402" }) Assert.Contains(system.AllBodies, b => b.Id == id);
    }

    /// <summary>To sort the triangles of a shape can take a tenth of a second. The picture does not wait for that.</summary>
    [Fact]
    public void AShapeThatIsNotReadyIsABallUntilThen()
    {
        var shape = BodyShape.Ellipsoid(10, 8, 6, 24);
        Assert.False(SmallWorlds.IsReady(shape));
        shape.Prepare();
        Assert.True(SmallWorlds.IsReady(shape));
    }

    [Fact]
    public void ItIsDrawnLargerWithBodySizeAndTheEyeStaysOutsideItsFarthestHill()
    {
        var (vm, scene, to) = Load(Eros);
        double greatest = SmallWorldCatalog.TryGet(Eros, out var world) ? world.Shape!.GreatestRadiusKm : 0;
        Assert.Equal(greatest, scene.Camera.RadiusKm);
        for (int k = 0; k < 60; k++) { to.Wheel(3); Wait(to, 0.25); }
        Assert.Equal(1.05 * greatest, scene.Camera.DistanceKm, 1e-3 * greatest);
        vm.Display.BodyScale = 5;
        Wait(to, 0.1);
        Assert.Equal(5, Assert.Single(scene.Shapes).Shape.Scale);
        Assert.Equal(1.05 * 5 * greatest, scene.Camera.DistanceKm, 1e-3 * greatest);
    }

    [Fact]
    public void VestaAndCeresHaveTheirMapsAndSayWhatIsMissing()
    {
        var read = new List<string>();
        var system = new SolarSystemFactory(SceneContentTests.BuiltIn).Create(out _);
        system.Update(SceneContentTests.Date);
        using var card = GraphicsCard.Open();
        using var target = new PictureTarget(card, 900, 700);
        var scene = new SceneContent(new DisplayOptions(), (file, width) =>
        {
            lock (read) read.Add(file);
            var dots = new byte[4 * width * width / 2]; // black in the south, gray in the north; and in a small picture the black is lost, as happens to thin strips of it
            for (int k = 0; k < dots.Length; k++) dots[k] = k % 4 == 3 ? (byte)255 : k < dots.Length / 2 || width < 4096 ? (byte)120 : (byte)0;
            return MapPicture.FromBgra(dots, width, width / 2);
        });
        scene.Camera.Resize(900, 700);
        scene.Attach(system);
        scene.Open(card);
        foreach (var (id, file) in new[] { (Vesta, "vesta.jpg"), ("20000001", "ceres.jpg") })
        {
            var body = Of(system, id);
            foreach (var (latitude, black) in new[] { (-60, true), (80, false) })
            {
                Look(scene, body, 400, latitude: latitude);
                for (int k = 0; k < 500 && !(scene.Maps.IsIdle && scene.Layers.MapWidth(scene.Shapes[0].Shape.Map!.Value) > 0); k++) { Thread.Sleep(10); scene.Update(SceneContentTests.Date); using var frame = new Frame(card, target, scene.Camera, scene.JdTT); scene.Draw(frame); }
                scene.Update(SceneContentTests.Date);
                Assert.Contains(file, read);
                Assert.Equal(1, scene.Shapes[0].Shape.MapPart);
                Assert.Equal(black ? $"Parts of {SmallWorldCatalog.All.First(w => w.Id == id).Name} are missing from the map and show as black" : null, scene.BlackAreasInView?.MissingNote);
            }
        }
        scene.Close();
    }

    /// <summary>The app's own files.</summary>
    [Fact]
    public void TheirMapsAreInTheApp() => Screen.Run(() =>
    {
        foreach (var map in SmallWorlds.Maps)
        {
            // Their files have shades of gray only. The small picture and the large one show the same.
            var (small, large) = (GlobeMaps.Read(map.MapFile!, 1024), GlobeMaps.Read(map.MapFile!, GlobeMaps.FullWidth));
            Assert.Equal((1024, 4096), (small.Width, large.Width));
            double off = 0, count = 0;
            for (int y = 100; y < 400; y += 7)
                for (int x = 0; x < 1024; x += 11)
                {
                    int one = 4 * (y * 1024 + x);
                    Assert.Equal((small.Levels[0][one], small.Levels[0][one + 1]), (small.Levels[0][one + 1], small.Levels[0][one + 2]));
                    off += Math.Abs(small.Levels[0][one] - large.Levels[2][one]);
                    count++;
                }
            Assert.InRange(off / count, 0, 5);
        }
        Assert.Equal(2, SmallWorlds.Maps.Count);
    });

    /// <summary>The map of Ceres lies on it the right way round: at the published place of Occator, 19.82 N, 239.33 E, are the bright spots, seen from above at noon there.</summary>
    [Fact]
    public void TheBrightSpotsAreInOccator() => Screen.Run(() =>
    {
        const string Ceres = "20000001";
        var system = new SolarSystemFactory(SceneContentTests.BuiltIn).Create(out _);
        using var card = GraphicsCard.Open();
        using var target = new PictureTarget(card, 900, 700);
        var scene = new SceneContent(new DisplayOptions(), GlobeMaps.Read);
        scene.Camera.Resize(900, 700);
        scene.Attach(system);
        scene.Open(card);
        var ceres = Of(system, Ceres);
        double latitude = 19.82 * Math.PI / 180, longitude = 239.33 * Math.PI / 180;
        var place = new Vector3d(Math.Cos(latitude) * Math.Cos(longitude), Math.Cos(latitude) * Math.Sin(longitude), Math.Sin(latitude));
        SmallWorldCatalog.TryGet(Ceres, out var world);
        double noon = Enumerable.Range(0, 110).Select(k => new DateTime(2016, 3, 1, 0, 0, 0, DateTimeKind.Utc).AddMinutes(5 * k))
            .Select(t => (Jd: AstroTime.ToJulianDayTT(t), Out: world!.Spin!.BodyFixedToEcliptic(t) * place)).MaxBy(t => Vector3d.Dot(t.Out, -ceres.PositionAt(t.Jd).Normalized())).Jd;
        Look(scene, ceres, 600, jd: noon);
        var up = scene.Shapes.Single(s => s.Body == ceres).Shape.Turn * place;
        var north = (new Vector3d(0, 0, 1) - up * up.Z).Normalized(); // square to the look
        void Above() { scene.Camera.Place(up * 1200, up * -1, north); scene.Update(noon); }
        Above();
        for (int k = 0; k < 500 && !(scene.Maps.IsIdle && scene.Shapes[0].Shape.MapPart == 1); k++) { Thread.Sleep(10); Above(); using var wait = new Frame(card, target, scene.Camera, scene.JdTT); scene.Draw(wait); }
        Above();
        using (var frame = new Frame(card, target, scene.Camera, scene.JdTT)) scene.Draw(frame);
        var dots = target.Read();
        double Bright(int right, int down) => (from y in Enumerable.Range(340 + down, 21) from x in Enumerable.Range(440 + right, 21) select (double)dots[4 * (y * 900 + x) + 1]).Average();
        double middle = Bright(0, 0), around = new[] { (120, 0), (-120, 0), (0, 120), (0, -120) }.Average(p => Bright(p.Item1, p.Item2));
        scene.Close();
        Assert.True(middle > 1.2 * around && around > 20, $"{middle:F0} in the middle, {around:F0} around it");
    });

    // ------------------------------------------------------------------ names and clicks

    [Fact]
    public void NamesOfPlacesLieOnTheHillsAndHideBehindThem()
    {
        var (system, scene, options) = SceneContentTests.Load();
        options.LabelFeatures = true;
        var body = Of(system, Vesta);
        var seen = new HashSet<string>();
        var shape = SmallWorldCatalog.All.First(w => w.Id == Vesta).Shape!;
        var features = FeatureNames.Load(SmallWorlds.Maps.Single(m => m.BodyId == Vesta).FeatureFile).ToLookup(f => f.Name);
        for (int longitude = 0; longitude < 360; longitude += 60)
        {
            Look(scene, body, 600, longitude);
            var drawn = scene.Shapes.Single(s => s.Body == body).Shape;
            var places = NameLayer.Place(scene, (text, size) => new Size(6 * text.Length, size)).Where(n => n.Dot is not null).ToList();
            Assert.NotEmpty(places);
            foreach (var name in places)
            {
                seen.Add(name.Text);
                var eye = drawn.Turn.Transpose() * scene.Camera.EyeKm;
                Assert.Contains(features[name.Text], f =>
                {
                    double lat = f.LatDeg * Math.PI / 180, lon = f.LonEastDeg * Math.PI / 180;
                    var ground = shape.GroundBelow(new(Math.Cos(lat) * Math.Cos(lon), Math.Cos(lat) * Math.Sin(lon), Math.Sin(lat)))!.Value;
                    var (x, y) = scene.Camera.Project(drawn.Turn * ground)!.Value;
                    return Math.Abs(x - name.Dot!.Value.X) < 1.5 && Math.Abs(y - name.Dot.Value.Y) < 1.5 && !shape.IsBetween(eye, ground * 1.003, 0.01 * shape.GreatestRadiusKm);
                });
            }
        }
        Assert.True(seen.Count > 20, $"{seen.Count}");
        // The world's own name stands at its middle, which is inside it.
        Assert.Contains(NameLayer.Place(scene, (text, size) => new Size(6 * text.Length, size)), n => n.Text.Contains("Vesta") && n.Dot is null);
    }

    /// <summary>Eros is three times as long as it is thick. What is beside it can be seen and clicked on, though it is nearer to its middle than its ends are.</summary>
    [Fact]
    public void WhatIsBesideTheRockIsNeitherHiddenNorMeant()
    {
        var (system, scene, _) = SceneContentTests.Load();
        var body = Of(system, Eros);
        Look(scene, body, 600);
        var shape = scene.ShapesInView().Single().Shape;
        int on = 0, beside = 0;
        for (int k = 0; k < 400; k++)
        {
            double x = 463 - 290 + k % 20 * 29, y = 356 - 290 + k / 20 * 29;
            var way = scene.Camera.WayTo(x, y);
            var behind = scene.Camera.EyeKm + way * (3 * scene.Camera.DistanceKm);
            bool hit = shape.Hides(behind);
            if (hit) on++; else beside++;
            Assert.Equal(hit, shape.FarAlong(way) is not null);
            if (shape.FarAlong(way) is { } far) Assert.Equal(0, SmallWorldCatalog.All.First(w => w.Id == Eros).Shape!.HeightKm(shape.Own(scene.Camera.EyeKm + way * far)), 1e-3);
            if (hit) Assert.Same(body, Picker.At(scene, new(x, y)));
            else if (Math.Max(Math.Abs(x - 463), Math.Abs(y - 356)) > 12) Assert.NotSame(body, Picker.At(scene, new(x, y)));
        }
        Assert.True(on > 40 && beside > 100, $"{on}, {beside}");
        Assert.False(shape.Hides(Vector3d.Zero));
    }

    // ------------------------------------------------------------------ dust and notes

    [Fact]
    public void HalleyHasDustOnlyNearTheSunAndTheNoteSaysThatItsBrightnessWasChosen()
    {
        var (system, scene, _) = SceneContentTests.Load();
        var halley = Of(system, Halley);
        Dust? DustOn(double jd, double wide = 200)
        {
            Look(scene, halley, wide, jd: jd);
            return scene.Shapes.Single(s => s.Body == halley).Shape.Dust;
        }
        double near = DustOn(Jd(1986, 2, 9))!.Brightness, passed = DustOn(Jd(1986, 3, 14))!.Brightness;
        Assert.InRange(near, 0.02, 0.06);
        Assert.Equal(near, passed, 1e-9); // 0.9 AU: all of it
        Assert.Contains("haze", scene.ShapeNote);
        Assert.StartsWith("Halley's shape is known to about 1 km, and", scene.ShapeNote);
        double r = halley.Position.Length;
        for (double jd = Jd(1986, 5, 1); jd < Jd(1986, 12, 1); jd += 5)
        {
            double light = DustOn(jd)?.Brightness ?? 0;
            Assert.True(light <= near, $"{light}");
            Assert.True(halley.Position.Length > r);
            Assert.Equal(halley.Position.Length < 3, light > 0);
            (r, near) = (halley.Position.Length, light);
        }
        Assert.Null(DustOn(SceneContentTests.Date));
        Assert.Equal("Halley's shape is known to about 1 km. Which way it faces on this date is not known", scene.ShapeNote);
        Assert.True(DustOn(Jd(1986, 2, 9), 12)!.Brightness < 0.5 * passed); // it comes softly
        DustOn(Jd(1986, 2, 9), 20);
        Assert.Equal("The dust of Halley's Comet is drawn as a haze. How bright that is was chosen, and its tail is not shown", scene.ShapeNote); // says whose, also where the shape is too small to tell
        DustOn(Jd(1986, 2, 9), 200);
        scene.Camera.Place(new(40, 0, 0), new(1, 0, 0), new(0, 0, 1)); // in the haze, looking away from the rock
        scene.Update(Jd(1986, 2, 9));
        Assert.Contains("How bright that is was chosen", scene.ShapeNote);
        Assert.DoesNotContain("known to about", scene.ShapeNote);
        Look(scene, halley, 40);
        Assert.Equal("", scene.ShapeNote); // too small to tell its shape
        scene.Camera.Place(new(100, 0, 0), new(1, 0, 0), new(0, 0, 1));
        scene.Update(SceneContentTests.Date);
        Assert.Equal("", scene.ShapeNote); // and out of view
        foreach (string id in new[] { "1000012", Eros, Vesta, "401" })
        {
            Look(scene, Of(system, id), 200);
            Assert.Null(scene.Shapes.Single(s => s.World.Id == id).Shape.Dust);
        }
    }

    [Fact]
    public void TheShapeRowSaysWhatThisAppDoesNotDraw()
    {
        var system = new SolarSystemFactory(SceneContentTests.BuiltIn).Create(out var report);
        string Row(string id, bool shadows)
        {
            var vm = new MainViewModel(SceneContentTests.BuiltIn) { DrawsShadowsAndHaze = shadows };
            vm.AttachSystem(system, report);
            vm.SelectedBody = Of(system, id);
            return vm.InfoRows.Single(r => r.Label == "Shape").Value;
        }
        Assert.EndsWith(" There are no shadows of one part on another.", Row(Eros, false));
        Assert.EndsWith(" There are no shadows of one part on another, and no haze or tail.", Row(Halley, false));
        Assert.DoesNotContain("shadows", Row(Eros, true));
        Assert.EndsWith(" Near the Sun its dust is drawn as a haze, whose brightness was chosen. There is no tail.", Row(Halley, true));
        Assert.EndsWith(" There is no haze and no tail.", Row("1000012", true));
        foreach (bool shadows in new[] { false, true }) Assert.Equal("A smooth ball, flattened by its turning, with the measured radii.", Row("20000001", shadows));
    }

    // ------------------------------------------------------------------ the time lapse

    private static (MainViewModel Vm, SceneContent Scene, SceneController To) Load(string id)
    {
        var vm = new MainViewModel(SceneContentTests.BuiltIn);
        vm.Clock.Utc = new(2026, 12, 15, 18, 30, 0, DateTimeKind.Utc);
        var scene = new SceneContent(vm.Display);
        scene.Camera.Resize(1200, 800);
        var to = new SceneController(vm, scene);
        to.Attach(new SolarSystemFactory(SceneContentTests.BuiltIn).Create(out var report), report);
        to.Focus(Of(scene.System!, id));
        Wait(to, 1);
        return (vm, scene, to);
    }
    private static void Wait(SceneController to, double seconds) { for (double t = 0; t < seconds; t += 0.05) to.Frame(TimeSpan.FromSeconds(0.05)); }
    private static Vector3d Way(SceneContent scene) => Assert.Single(scene.Shapes).Shape.Turn * new Vector3d(1, 0, 0);
    private static Vector3d True(SceneContent scene) => scene.Shapes[0].World.Spin!.BodyFixedToEcliptic(scene.Utc) * new Vector3d(1, 0, 0);
    private static void SetRate(MainViewModel vm, double secondsPerSecond) => vm.Clock.Rate = TimeRate.All.MinBy(r => Math.Abs(r.SecondsPerSecond - secondsPerSecond))!;

    [Fact]
    public void AWorldThatTurnsTooFastToShowHoldsStillAndThenCatchesUp()
    {
        var (vm, scene, to) = Load(Eros);
        SetRate(vm, 600);
        vm.Clock.IsRunning = true;
        Wait(to, 1);
        Assert.Equal("", vm.Missions.LapseNote);
        Assert.True((Way(scene) - True(scene)).Length < 1e-9);
        SetRate(vm, 86400);
        Wait(to, 0.2);
        var held = Way(scene);
        double moved = 0;
        for (int k = 0; k < 40; k++) { Wait(to, 0.05); moved = Math.Max(moved, (Way(scene) - held).Length); }
        Assert.True(moved < 0.01, $"{moved}");
        Assert.StartsWith("Eros turns once in 5.3 hours: too fast to show", vm.Missions.LapseNote);
        // The clock stops: it runs on to its true turn, softly.
        vm.Clock.IsRunning = false;
        var last = Way(scene);
        double fastest = 0;
        for (int k = 0; k < 400; k++) { Wait(to, 0.05); fastest = Math.Max(fastest, (Way(scene) - last).Length); last = Way(scene); }
        Assert.True((Way(scene) - True(scene)).Length < 1e-6);
        Assert.InRange(fastest, 1e-4, 0.35);
        Assert.Equal("", vm.Missions.LapseNote);
    }

    [Fact]
    public void ADateThatIsSetShowsItAsItWasThen()
    {
        var (vm, scene, to) = Load(Eros);
        SetRate(vm, 86400);
        vm.Clock.IsRunning = true;
        Wait(to, 1.3);
        Assert.NotEmpty(scene.HeldWorlds);
        vm.Clock.IsRunning = false;
        vm.Clock.Utc = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        Wait(to, 0.05);
        Assert.Empty(scene.HeldWorlds);
        Assert.True((Way(scene) - True(scene)).Length < 1e-9);
    }

    [Fact]
    public void AMoonIsNeverHeldAndHalleyIsInBothOfItsMotions()
    {
        var (vm, scene, to) = Load("401");
        SetRate(vm, 86400);
        vm.Clock.IsRunning = true;
        Wait(to, 1);
        Assert.Empty(scene.HeldWorlds);
        Assert.Equal("", vm.Missions.LapseNote);

        (vm, scene, to) = Load(Halley);
        SetRate(vm, 30 * 86400);
        vm.Clock.IsRunning = true;
        Wait(to, 0.3);
        var turn = scene.Shapes[0].Shape.Turn;
        double moved = 0;
        for (int k = 0; k < 40; k++)
        {
            Wait(to, 0.05);
            foreach (var axis in new Vector3d[] { new(1, 0, 0), new(0, 0, 1) }) moved = Math.Max(moved, (scene.Shapes[0].Shape.Turn * axis - turn * axis).Length);
        }
        Assert.True(moved < 0.02, $"{moved}");
        Assert.StartsWith("Halley's Comet tumbles once around in ", vm.Missions.LapseNote);
        // Far off, where it is a dot, there is nothing to say.
        to.ResetView();
        Wait(to, 1);
        Assert.Equal("", vm.Missions.LapseNote);
    }
}
