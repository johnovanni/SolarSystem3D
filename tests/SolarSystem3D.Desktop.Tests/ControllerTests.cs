using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using AstroCore.Astronomy;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Desktop.Controllers;
using SolarSystem3D.Desktop.Scene;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Tests;

/// <summary>The clock, the wheel, clicks and flights, without a window.</summary>
public class ControllerTests
{
    private const double AuKm = 149_597_870.7;
    private static readonly DateTime Utc = new(2026, 12, 15, 18, 30, 0, DateTimeKind.Utc);

    private static (MainViewModel Vm, SceneContent Scene, SceneController To) Load(CatalogStore? store = null)
    {
        var vm = new MainViewModel(store ?? SceneContentTests.BuiltIn);
        vm.Clock.Utc = Utc;
        var scene = new SceneContent(vm.Display);
        scene.Camera.Resize(1200, 800);
        var to = new SceneController(vm, scene);
        to.Attach(new SolarSystemFactory(SceneContentTests.BuiltIn).Create(out var report), report);
        Wait(to, 2);
        return (vm, scene, to);
    }

    private static void Wait(SceneController to, double seconds) { for (double t = 0; t < seconds; t += 0.05) to.Frame(TimeSpan.FromSeconds(0.05)); }

    private static Point Of(SceneContent scene, string name)
    {
        var (x, y) = scene.Camera.Project(scene.At(scene.System!.Find(name)!))!.Value;
        return new(x, y);
    }

    [Fact]
    public void AfterAStallTheClockMovesOnByAQuarterOfASecond()
    {
        var (vm, _, to) = Load();
        vm.Clock.Rate = TimeRate.All.Single(r => r.SecondsPerSecond == 3600);
        vm.Clock.IsRunning = true;
        to.Frame(TimeSpan.FromSeconds(5));
        Assert.Equal(900, (vm.Clock.Utc - Utc).TotalSeconds, 0.001);
        to.Frame(TimeSpan.FromSeconds(0.1));
        Assert.Equal(1260, (vm.Clock.Utc - Utc).TotalSeconds, 0.001);
    }

    /// <summary>The globe is wider at its equator than the mean radius says. The camera must be pushed out of the whole of it, and of Earth's air.</summary>
    [Theory]
    [InlineData("Earth"), InlineData("Mars"), InlineData("Saturn"), InlineData("Moon")]
    public void ABodyThatIsMadeLargerPushesTheCameraOut(string name)
    {
        var (vm, scene, to) = Load();
        vm.SelectedBody = scene.System!.Find(name);
        vm.CenterOnSelectedCommand.Execute(null);
        Wait(to, 5);
        double before = scene.Camera.DistanceKm;
        for (double power = 0; power <= 3; power += 0.01)
        {
            vm.Display.BodyScale = Math.Pow(10, power);
            to.Frame(TimeSpan.FromSeconds(1 / 60.0));
            to.Frame(TimeSpan.FromSeconds(1 / 60.0));
            double radius = scene.Globes.Single(g => g.Body.Name == name).Globe.RadiusKm;
            Assert.True(scene.Camera.DistanceKm > 1.0135 * radius, $"{name} at x{vm.Display.BodyScale:0}: {scene.Camera.DistanceKm / radius:0.0000} radii from its middle");
        }
        Assert.True(scene.Camera.DistanceKm > before);
    }

    // ------------------------------------------------------------------ during a mission

    /// <summary>A mission switches on the orbits of the small worlds that it goes to, under its own path, and takes them away again (SS-078).</summary>
    [Fact]
    public void AMissionShowsTheOrbitsOfItsWorlds()
    {
        var (vm, scene, to) = Load();
        int[] Orbits() { to.Frame(TimeSpan.FromSeconds(0.05)); return [.. scene.Layers.Lines.Keys.Where(k => SceneContent.PartOf(k) == Part.Worlds)]; }
        Assert.Empty(Orbits());
        vm.Missions.StartCommand.Execute(MissionCatalog.All.Single(m => m.Id == "near"));
        vm.Clock.IsRunning = false;
        foreach (var view in new[] { vm.Missions.RideAlongCommand, vm.Missions.WholePathCommand })
        {
            view.Execute(null);
            Wait(to, 3);
            Assert.Equal(["20000253", "20000433"], scene.MissionWorlds.Where(id => id.Length == 8).Order()); // Mathilde and Eros
            Assert.Equal(2, Orbits().Length);
            Assert.True(Orbits().Max() < scene.Layers.Lines.Keys.Where(k => SceneContent.PartOf(k) == Part.Mission).Min()); // drawn in this order
        }
        vm.Missions.LeaveCommand.Execute(null);
        Wait(to, 1);
        Assert.Empty(Orbits());
    }

    private static readonly Mission Voyager1 = MissionCatalog.All.Single(m => m.Id == "voyager-1");

    /// <summary>"Download latest" and "Use built-in snapshot" put other asteroids and comets in place of those there are. The craft stays in the middle, and the ride goes on past the next event.</summary>
    [Fact]
    public void NewCatalogsLeaveARideAsItIs()
    {
        var (vm, scene, to) = Load();
        var missions = vm.Missions;
        missions.StartCommand.Execute(Voyager1);
        vm.Clock.IsRunning = false;
        vm.Clock.Utc = new DateTime(1980, 11, 11, 0, 0, 0, DateTimeKind.Utc); // a day before Titan and Saturn
        missions.RideAlongCommand.Execute(null);
        Wait(to, 5);
        var craft = missions.Craft!;
        Assert.Same(craft, scene.Origin);
        var (eye, look, selected) = (scene.Camera.EyeKm, scene.Camera.LookKm, scene.Selected);
        to.ReplaceSmallBodies(new SolarSystemFactory(SceneContentTests.BuiltIn).Create(out _).SmallBodies.ToList());
        Assert.Same(craft, scene.Origin);
        Assert.Equal(("Voyager 1", selected), (vm.FocusName, scene.Selected));
        Assert.True((scene.Camera.EyeKm - eye).Length < 0.001 && (scene.Camera.LookKm - look).Length < 1e-9); // a meter
        int before = missions.EventIndex;
        vm.Clock.IsRunning = true;
        for (int k = 0; k < 2000 && missions.EventIndex == before; k++) to.Frame(TimeSpan.FromSeconds(0.05));
        Assert.NotEqual(before, missions.EventIndex);
        Wait(to, 3);
        Assert.Same(craft, scene.Origin);
        var (x, y) = scene.Camera.Project(scene.At(craft))!.Value;
        Assert.Equal((600, 400), (x, y), (a, b) => Math.Abs(a.Item1 - b.Item1) < 1 && Math.Abs(a.Item2 - b.Item2) < 1);
    }

    /// <summary>In the middle of a flight of the mission's camera a gesture takes the camera where it is: no jump, the clock goes on if it waited, and the ride does not take it back by itself.</summary>
    [Theory]
    [InlineData("drag"), InlineData("slide"), InlineData("two fingers"), InlineData("arrow key"), InlineData("cube")]
    public void AGestureTakesTheCameraOfAMission(string gesture)
    {
        void Do(SceneController to)
        {
            switch (gesture)
            {
                case "drag": to.Turn(1, 0); break;
                case "slide": to.Slide(1, 0); break;
                case "two fingers": to.Pinch(1.001); break;
                case "arrow key": to.TurnOn(3, 0); break;
                case "cube": to.LookFrom(new(1, 0, 0)); break;
            }
        }
        var (vm, scene, to) = Load();
        vm.Missions.StartCommand.Execute(Voyager1);
        Wait(to, 4);
        vm.Missions.GoToEventCommand.Execute(Voyager1.Events.Single(e => e.Name == "Saturn"));
        vm.Clock.IsRunning = true;
        Wait(to, 0.3);
        Assert.True(to.Missions.IsFlying && to.Missions.ClockWaits);
        var (utc, eye, far) = (vm.Clock.Utc, scene.Camera.EyeKm, scene.Camera.DistanceKm);
        Do(to);
        Assert.False(to.Missions.IsFlying);
        Assert.True((scene.Camera.EyeKm - eye).Length < 0.02 * far, $"{gesture}: a jump of {(scene.Camera.EyeKm - eye).Length / far:0.000} of the distance");
        Wait(to, 0.1);
        Assert.True(vm.Clock.Utc > utc);

        vm.Clock.Utc = new DateTime(1985, 1, 1, 0, 0, 0, DateTimeKind.Utc); // years from any event
        Wait(to, 0.3);
        Assert.True(to.Missions.IsFlying);
        Do(to);
        Wait(to, 3); // what a key or the cube began has come to rest
        var (look, distance) = (scene.Camera.LookKm, scene.Camera.DistanceKm);
        Wait(to, 3);
        Assert.True(vm.Clock.Utc.Year < 1990);
        Assert.Equal(1, scene.Camera.DistanceKm / distance, 1e-6);
        Assert.True((scene.Camera.LookKm - look).Length < 1e-6);
    }

    [Fact]
    public void ThatNoNameIsInViewIsSaidAfterASecond()
    {
        var (vm, scene, to) = Load();
        var moon = scene.System!.Find("Moon")!;
        void For(double seconds, string? nearest) { for (double t = 0; t < seconds; t += 0.05) { to.Frame(TimeSpan.FromSeconds(0.05)); to.NoteNames(nearest is null ? null : (moon, nearest)); } }
        For(0.9, "Tycho");
        Assert.Equal("", vm.Missions.NamesNote);
        For(0.3, "Tycho");
        Assert.Equal("None of the names on the Moon is in view. The nearest is Tycho.", vm.Missions.NamesNote);
        For(0.5, "Copernicus");
        Assert.EndsWith("Tycho.", vm.Missions.NamesNote); // it does not flicker while the ground passes by
        For(0.1, null);
        Assert.Equal("", vm.Missions.NamesNote); // it goes at once
    }

    [Fact]
    public void HowRingsAreDrawnIsSaidAfterASecondAndTakenBackAfterOne()
    {
        var (vm, scene, to) = Load();
        scene.SetOrigin(scene.System!.Find("Uranus")!);
        scene.Camera.Pose = ViewPose.At(40, 50, 260_000);
        Wait(to, 0.9);
        Assert.Equal("", vm.Missions.RingNote);
        Wait(to, 0.3);
        Assert.Equal(SolarSystem3D.Core.Rings.RingCatalog.For("799")!.Note, vm.Missions.RingNote);
        scene.Camera.DistanceKm = 9e6;
        Wait(to, 0.9);
        Assert.NotEqual("", vm.Missions.RingNote);
        Wait(to, 0.3);
        Assert.Equal("", vm.Missions.RingNote);
    }

    [Fact]
    public void TheOverviewIsThatOfTheOldApp()
    {
        var (vm, scene, to) = Load();
        var eye = scene.Camera.EyeKm / AuKm;
        Assert.Equal((0, -11, 7.5), (Math.Round(eye.X, 6), Math.Round(eye.Y, 6), Math.Round(eye.Z, 6)));
        Assert.Equal("Sun", vm.FocusName);
        Assert.StartsWith("Centered on Sun   ·   camera distance 13.314 AU   ·   ", vm.StatusText);

        to.Focus(scene.System!.Find("Saturn")!);
        to.Slide(200, 90);
        Wait(to, 1);
        vm.ResetViewCommand.Execute(null);
        Wait(to, 1);
        Assert.Equal((0, -11, 7.5), (Math.Round((scene.Camera.EyeKm / AuKm).X, 6), Math.Round((scene.Camera.EyeKm / AuKm).Y, 6), Math.Round((scene.Camera.EyeKm / AuKm).Z, 6)));
        var middle = Of(scene, "Sun");
        Assert.Equal((600, 400), (Math.Round(middle.X, 3), Math.Round(middle.Y, 3)));
    }

    [Theory]
    [InlineData("Earth"), InlineData("Phobos"), InlineData("2 Pallas"), InlineData("Sun")]
    public void TheWheelStopsJustAboveTheGroundAndFarOut(string name)
    {
        var (_, scene, to) = Load();
        var body = scene.System!.Find(name)!;
        to.Focus(body);
        Wait(to, 1);
        double last = scene.Camera.DistanceKm;
        for (int k = 0; k < 300; k++) { to.Wheel(1); Wait(to, 0.1); Assert.True(scene.Camera.DistanceKm <= last * (1 + 1e-12)); last = scene.Camera.DistanceKm; }
        Assert.Equal(1.05, last / scene.DrawnRadius(body), 6);
        for (int k = 0; k < 500; k++) to.Wheel(-1);
        Wait(to, 1);
        Assert.Equal(WheelZoom.MaxDistanceAu, scene.Camera.DistanceKm / AuKm, 1e-6);
        to.Wheel(-1);
        Wait(to, 1);
        Assert.Equal(WheelZoom.MaxDistanceAu, scene.Camera.DistanceKm / AuKm, 1e-6);
    }

    [Fact]
    public void QuickTurnsOfTheWheelAddUpAndFineOnesCount()
    {
        var (_, scene, to) = Load();
        double from = scene.Camera.DistanceKm, sun = scene.DrawnRadius(scene.System!.Sun);
        for (int k = 0; k < 5; k++) to.Wheel(1);
        Wait(to, 0.5);
        Assert.Equal(Math.Pow(0.88, 5), (scene.Camera.DistanceKm - sun) / (from - sun), 6);
        for (int k = 0; k < 50; k++) to.Wheel(-0.1); // two fingers on a Mac
        Wait(to, 0.5);
        Assert.Equal(1, (scene.Camera.DistanceKm - sun) / (from - sun), 6);
    }

    [Fact]
    public void AWheelTurnDuringAFlightIsNotLost()
    {
        var (_, scene, to) = Load();
        var earth = scene.System!.Find("Earth")!;
        to.Focus(earth);
        double end = to.ViewingDistanceKm(earth), r = scene.DrawnRadius(earth);
        Wait(to, 0.2);
        to.Wheel(1);
        Wait(to, 2);
        Assert.Equal(r + (end - r) * 0.88, scene.Camera.DistanceKm, end * 1e-9);
        var middle = Of(scene, "Earth");
        Assert.Equal((600, 400), (Math.Round(middle.X, 3), Math.Round(middle.Y, 3)));
    }

    [Fact]
    public void AClickSelectsAndTheWheelThenGoesThere()
    {
        var (vm, scene, to) = Load();
        to.Click(Of(scene, "Jupiter"));
        Assert.Equal("Jupiter", vm.SelectedBody?.Name);
        Assert.Equal("Jupiter", scene.Selected?.Name);
        Assert.Equal("Sun", scene.Origin!.Name);
        double far = (scene.Camera.EyeKm - scene.At(scene.Selected!)).Length;
        to.Wheel(1);
        Wait(to, 1);
        Assert.Equal("Jupiter", scene.Origin!.Name);
        Assert.Equal("Jupiter", vm.FocusName);
        Assert.Equal(0.88, scene.Camera.DistanceKm / far, 4);
        var middle = Of(scene, "Jupiter");
        Assert.Equal((600, 400), (Math.Round(middle.X, 3), Math.Round(middle.Y, 3)));

        to.Click(new(3, 3)); // on nothing: Jupiter stays selected
        Assert.Equal("Jupiter", vm.SelectedBody?.Name);
    }

    [Fact]
    public void ADoubleClickCentersAndNothingJumps()
    {
        var (vm, scene, to) = Load();
        var at = Of(scene, "Mars");
        to.DoubleClick(at);
        Assert.Equal(("Mars", "Mars"), (vm.SelectedBody?.Name, scene.Origin!.Name));
        var still = Of(scene, "Mars");
        Assert.InRange(Math.Sqrt(Math.Pow(at.X - still.X, 2) + Math.Pow(at.Y - still.Y, 2)), 0, 0.01);
        Wait(to, 1);
        Assert.Equal(to.ViewingDistanceKm(scene.Origin), scene.Camera.DistanceKm, 1e-6 * scene.Camera.DistanceKm);
        to.Click(new(600, 400)); // the end of the double click
        Assert.Equal("Mars", scene.Origin!.Name);
    }

    [Fact]
    public void DraggingStopsAFlight()
    {
        var (_, scene, to) = Load();
        to.Focus(scene.System!.Find("Earth")!);
        Wait(to, 0.3);
        to.Turn(10, 0);
        double longitude = scene.Camera.Longitude, distance = scene.Camera.DistanceKm;
        Wait(to, 1);
        Assert.Equal((longitude, distance), (scene.Camera.Longitude, scene.Camera.DistanceKm));
    }

    [Fact]
    public async Task NewCatalogsKeepTheViewWhereItWas()
    {
        var (vm, scene, to) = Load();
        var pallas = scene.System!.Find("2 Pallas")!;
        vm.SelectedBody = pallas;
        to.Focus(pallas);
        Wait(to, 1);
        double distance = scene.Camera.DistanceKm;
        await to.ReloadSmallBodiesAsync();
        Wait(to, 0.2);
        Assert.Null(vm.SelectedBody);
        Assert.Null(scene.Selected);
        Assert.Equal("2 Pallas", scene.Origin!.Name);
        Assert.NotSame(pallas, scene.Origin);
        Assert.Equal(distance, scene.Camera.DistanceKm, distance * 1e-9);
        Assert.Contains("(built-in snapshot)", vm.CatalogStatus);
    }

    /// <summary>A file that cannot be read leaves everything as it was, and the panel says so instead of "Loading…" for ever (SS-080).</summary>
    [Fact]
    public async Task CatalogsThatCannotBeReadLeaveTheOldOnes()
    {
        string folder = Directory.CreateTempSubdirectory("SolarSystem3D-unreadable-").FullName;
        try
        {
            var (vm, scene, to) = Load(new CatalogStore(folder));
            var before = scene.System!.Asteroids.ToList();
            vm.CatalogStatus = "Loading…";
            File.WriteAllText(vm.Store.CachePath(CatalogStore.AsteroidsFile), "nothing\nof use");
            await to.ReloadSmallBodiesAsync();
            Assert.StartsWith("The new catalogs could not be read", vm.CatalogStatus);
            Assert.Equal(before, scene.System.Asteroids);
        }
        finally { Directory.Delete(folder, true); }
    }

    [Theory]
    [InlineData(1000), InlineData(1500), InlineData(1800), InlineData(3000)]
    public void AnyYearCanBeShown(int year)
    {
        var (vm, scene, to) = Load();
        vm.Clock.Utc = new(year, 12, 30, 0, 0, 0, DateTimeKind.Utc);
        vm.Clock.IsRunning = true;
        vm.Clock.Rate = TimeRate.All[^1];
        foreach (string name in new[] { "Moon", "Neptune", "Pluto", "Titan" }) { to.Focus(scene.System!.Find(name)!); Wait(to, 1); }
        Assert.All(scene.Balls, b => Assert.True(double.IsFinite(b.Ball.Km.Length), b.Body.Name));
        Assert.True(double.IsFinite(scene.Camera.EyeKm.Length));
    }
}

/// <summary>The whole window: mouse, touch, keys and the clock bar.</summary>
public class MainWindowTests
{
    internal static async Task<MainWindow> Show(double width = 900, double height = 600)
    {
        var window = new MainWindow(SceneContentTests.BuiltIn) { Width = width, Height = height };
        window.Show();
        await Screen.Until(() => window.Vm.IsLoaded, "the catalogs", 60);
        window.Vm.Clock.IsRunning = false;
        window.Vm.Clock.Utc = new(2026, 12, 15, 18, 30, 0, DateTimeKind.Utc);
        await Settled(window);
        return window;
    }

    internal static async Task Settled(MainWindow window)
    {
        int pictures = 0;
        void Count() => pictures++;
        window.View.AfterPicture += Count;
        await Screen.Until(() => pictures > 1 && !window.Controller.IsMoving, "a picture that stands still");
        window.View.AfterPicture -= Count;
    }

    private static Point Of(MainWindow window, string name)
    {
        var scene = window.Content3D;
        var (x, y) = scene.Camera.Project(scene.At(scene.System!.Find(name)!))!.Value;
        return window.View.TranslatePoint(new(x / scene.DotsPerPixel, y / scene.DotsPerPixel), window)!.Value;
    }

    [Fact]
    public void TheMouseClicksTurnsSlidesAndZooms() => Screen.Run(async () =>
    {
        var window = await Show();
        var camera = window.Content3D.Camera;
        var jupiter = Of(window, "Jupiter");
        window.MouseDown(jupiter, MouseButton.Left);
        window.MouseUp(jupiter, MouseButton.Left);
        Assert.Equal("Jupiter", window.Vm.SelectedBody?.Name);

        var middle = Of(window, "Sun");
        double longitude = camera.Longitude, latitude = camera.Latitude;
        ulong ms = 0;
        window.Gestures.Time = _ => ms += 10;
        void Drag(MouseButton button, RawInputModifiers held, double dx, double dy)
        {
            window.MouseDown(middle, button);
            for (int k = 1; k <= 3; k++) window.MouseMove(middle + new Point(dx * k / 3, dy * k / 3), held);
            ms += 250; // held still, so that it does not turn on
            window.MouseUp(middle + new Point(dx, dy), button);
        }
        Drag(MouseButton.Left, RawInputModifiers.LeftMouseButton, 100, -40);
        Assert.Equal((longitude - 35, latitude - 14), (Math.Round(camera.Longitude, 6), Math.Round(camera.Latitude, 6) + latitude - Math.Round(latitude, 6)), (a, b) => Math.Abs(a.Item1 - b.Item1) < 1e-4 && Math.Abs(a.Item2 - b.Item2) < 1e-4);
        Assert.Equal("Jupiter", window.Vm.SelectedBody?.Name); // a drag is no click

        foreach (var (button, held) in new[] { (MouseButton.Right, RawInputModifiers.RightMouseButton), (MouseButton.Middle, RawInputModifiers.MiddleMouseButton) })
        {
            await Settled(window);
            var before = Of(window, "Sun");
            Drag(button, held, 90, 50);
            await Settled(window);
            var after = Of(window, "Sun");
            Assert.InRange(after.X - before.X, 89, 91);
            Assert.InRange(after.Y - before.Y, 49, 51);
        }

        double distance = camera.DistanceKm;
        window.Vm.SelectedBody = null;
        window.MouseWheel(middle, new Vector(0, 1));
        await Settled(window);
        Assert.InRange(camera.DistanceKm / distance, 0.05, 0.95);
        window.Close();
    });

    /// <summary>The camera has begun to fly when the button comes up again: something else is under the mouse then.</summary>
    [Fact]
    public void TheEndOfADoubleClickSelectsNothingElse() => Screen.Run(async () =>
    {
        var window = await Show();
        var mouse = new Pointer(77, PointerType.Mouse, true);
        var pressed = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);
        var released = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);
        var jupiter = Of(window, "Jupiter");
        for (int count = 1; count <= 2; count++)
        {
            window.View.RaiseEvent(new PointerPressedEventArgs(window.View, mouse, window, jupiter, 0, pressed, KeyModifiers.None, count));
            if (count == 1) window.View.RaiseEvent(new PointerReleasedEventArgs(window.View, mouse, window, jupiter, 0, released, KeyModifiers.None, MouseButton.Left));
        }
        for (int k = 0; k < 3; k++) window.Controller.Frame(TimeSpan.FromSeconds(0.03));
        Assert.True(window.Controller.IsMoving);
        var other = Of(window, "Saturn");
        Assert.Equal("Saturn", Picker.At(window.Content3D, window.TranslatePoint(other, window.View)!.Value)?.Name);
        window.View.RaiseEvent(new PointerReleasedEventArgs(window.View, mouse, window, other, 0, released, KeyModifiers.None, MouseButton.Left));
        Assert.Equal(("Jupiter", "Jupiter"), (window.Vm.SelectedBody?.Name, window.Vm.FocusName));
        window.Close();
    });

    [Fact]
    public void AQuickDragTurnsOnALittle() => Screen.Run(async () =>
    {
        var window = await Show();
        var camera = window.Content3D.Camera;
        var middle = Of(window, "Sun");
        ulong ms = 0;
        window.Gestures.Time = _ => ms += 4; // 5 units each 4 ms: quick
        window.MouseDown(middle, MouseButton.Left);
        for (int k = 1; k <= 4; k++) window.MouseMove(middle + new Point(5 * k, 0), RawInputModifiers.LeftMouseButton);
        window.MouseUp(middle + new Point(20, 0), MouseButton.Left);
        double then = camera.Longitude;
        await Settled(window);
        Assert.InRange(then - camera.Longitude, 20, 120); // on, the same way, and then it rests
        window.Close();
    });

    [Fact]
    public void KeysPlayTurnAndShowTheOverview() => Screen.Run(async () =>
    {
        var window = await Show();
        var (vm, camera) = (window.Vm, window.Content3D.Camera);
        void Press(Key key, PhysicalKey physical, RawInputModifiers with = RawInputModifiers.None) { window.KeyPress(key, with, physical, null); window.KeyRelease(key, with, physical, null); }

        window.View.Focus();
        Press(Key.Space, PhysicalKey.Space);
        Assert.True(vm.Clock.IsRunning);
        window.Bar.Find<Button>("NowButton").Focus();
        Press(Key.Space, PhysicalKey.Space); // on a button too it plays and pauses
        Assert.False(vm.Clock.IsRunning);

        window.View.Focus();
        double longitude = camera.Longitude;
        Press(Key.Right, PhysicalKey.ArrowRight);
        await Settled(window);
        Assert.InRange(longitude - camera.Longitude, 2, 10);
        double latitude = camera.Latitude;
        Press(Key.Down, PhysicalKey.ArrowDown);
        await Settled(window);
        Assert.InRange(camera.Latitude - latitude, 2, 10);
        double distance = camera.DistanceKm;
        Press(Key.PageUp, PhysicalKey.PageUp);
        await Settled(window);
        Assert.InRange(camera.DistanceKm / distance, 0.5, 0.95);

        vm.SelectedBody = window.Content3D.System!.Find("Saturn");
        Press(Key.F, PhysicalKey.F);
        await Settled(window);
        Assert.Equal("Saturn", vm.FocusName);
        Press(Key.Home, PhysicalKey.Home);
        await Settled(window);
        Assert.Equal("Sun", vm.FocusName);

        // A Mac's small keyboard has no Home, Page Up and Page Down (SS-051).
        Press(Key.F, PhysicalKey.F);
        await Settled(window);
        Press(Key.H, PhysicalKey.H);
        await Settled(window);
        Assert.Equal("Sun", vm.FocusName);
        distance = camera.DistanceKm;
        Press(Key.OemPlus, PhysicalKey.Equal, RawInputModifiers.Shift);
        await Settled(window);
        Assert.InRange(camera.DistanceKm / distance, 0.5, 0.95);
        Press(Key.OemMinus, PhysicalKey.Minus);
        await Settled(window);
        Assert.Equal(1, camera.DistanceKm / distance, 6);

        var time = window.Bar.Find<TextBox>("TimeBox"); // in a box that is typed in, these are letters
        time.Focus();
        Press(Key.Space, PhysicalKey.Space);
        Assert.False(vm.Clock.IsRunning);
        window.Close();
    });

    [Fact]
    public void EditingTheDateOrTheTimePausesTheClock() => Screen.Run(async () =>
    {
        var window = await Show();
        var vm = window.Vm;
        var (time, date) = (window.Bar.Find<TextBox>("TimeBox"), window.Bar.Find<CalendarDatePicker>("DateBox"));
        vm.Clock.IsRunning = true;
        time.Focus();
        Assert.False(vm.Clock.IsRunning);
        time.SelectAll();
        window.KeyTextInput("07:15");
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Assert.Equal(new DateTime(2026, 12, 15, 7, 15, 0), vm.Clock.Utc);
        Assert.True(window.View.IsFocused);

        time.Focus();
        time.SelectAll();
        window.KeyTextInput("nonsense");
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Assert.Equal(new DateTime(2026, 12, 15, 7, 15, 0), vm.Clock.Utc);
        Screen.Tick();
        Assert.Equal("07:15:00", time.Text);

        vm.Clock.IsRunning = true;
        date.GetVisualDescendants().OfType<TextBox>().First().Focus();
        Assert.False(vm.Clock.IsRunning);
        date.SelectedDate = new(1066, 10, 14);
        Assert.Equal(new DateTime(1066, 10, 14, 7, 15, 0), vm.Clock.Utc);
        window.Close();
    });

    [Fact]
    public void TheEndsOfTheCalendarAreNoTroubleInAnyTimeZone() => Screen.Run(async () =>
    {
        var window = await Show();
        foreach (bool local in new[] { true, false })
            foreach (var utc in new[] { SimulationClock.MinTime, SimulationClock.MaxTime })
            {
                window.Vm.UseLocalTime = local;
                window.Vm.Clock.Utc = utc;
                await Settled(window);
                Assert.Equal(utc, window.Vm.Clock.Utc); // the date box did not write another date
                window.Vm.StepCommand.Execute("-1d");
                window.Vm.StepCommand.Execute("+1d");
            }
        window.Close();
    });

    /// <summary>The words of the old app's clock bar, read from its window. Signs that a screen reader cannot say have words here.</summary>
    [Fact]
    public void TheClockBarHasAllThatTheOldOneHas() => Screen.Run(async () =>
    {
        var window = await Show();
        var old = System.Xml.Linq.XDocument.Load(Path.Combine(AppContext.BaseDirectory, "MainWindow-1.8.1.xaml")).Root!;
        var bar = old.Elements().First(e => e.Name.LocalName == "DockPanel").Elements().First();
        string[] tips = [.. bar.Descendants().Select(e => (string?)e.Attribute("ToolTip")).OfType<string>()];
        string[] words = [.. bar.Descendants().Where(e => e.Name.LocalName is "Button" or "CheckBox").Select(e => (string)e.Attribute("Content")!).Where(c => !c.StartsWith('{') && !"◀▶".Contains(c[0]))];
        Assert.True(tips.Length >= 12 && words.Length >= 10);
        var now = window.Bar.GetVisualDescendants().OfType<Control>().ToList();
        Assert.All(tips, t => Assert.Contains(now, c => ToolTip.GetTip(c) as string == t));
        Assert.All(words, w => Assert.Contains(now.OfType<ContentControl>(), c => c.Content as string == w));
        foreach (string name in new[] { "Speed", "Play", "Run backwards", "Run forwards", "Date", "Time" }) Assert.Contains(now, c => AutomationProperties.GetName(c) == name);
        window.Vm.Clock.IsRunning = true;
        Assert.Contains(now, c => AutomationProperties.GetName(c) == "Pause");
        window.Close();
    });

    [Fact]
    public void NothingOfTheBarIsCutOffInANarrowWindow() => Screen.Run(async () =>
    {
        var window = await Show(640, 500);
        foreach (var c in window.Bar.GetVisualDescendants().OfType<Control>().Where(c => c is Button { Name: not null } or CheckBox or ComboBox))
        {
            var at = c.TranslatePoint(default, window)!.Value;
            Assert.True(at.X >= 0 && at.X + c.Bounds.Width <= 640, $"{c.Name} {(c as ContentControl)?.Content} at {at}");
        }
        window.Close();
    });

    [Fact]
    public void TheBarIsOneLineOnTheOwnersLaptop() => Screen.Run(async () =>
    {
        var window = await Show(1500, 800);
        Assert.InRange(window.Bar.Bounds.Height, 40, 66);
        window.Close();
    });

    [Fact]
    public void ACatalogThatCannotBeReadIsSaid() => Screen.Run(async () =>
    {
        string folder = Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var window = new MainWindow(SceneContentTests.BuiltIn, load: () => throw new IOException("The disk is gone."));
            window.Show();
            await Screen.Until(() => Views.MessageWindow.Showing is not null, "the message");
            Assert.Equal("Could not load the catalogs:\nThe disk is gone.", Views.MessageWindow.Showing!.Text);
            Assert.False(window.Find<TextBlock>("LoadingText").IsVisible);
            Views.MessageWindow.Showing.Close();
            window.Close();
        }
        finally { Directory.Delete(folder); }
    });
}
