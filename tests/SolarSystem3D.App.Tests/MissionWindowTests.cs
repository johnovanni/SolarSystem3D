using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using HelixToolkit.Wpf;
using SolarSystem3D.App.Controllers;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.App.Views;
using SolarSystem3D.Core.Missions;
using MissionMessage = SolarSystem3D.App.Views.MissionMessage;

namespace SolarSystem3D.App.Tests;

/// <summary>The main window during a mission: what shows, whether it can be read, and the keyboard. Nothing is opened on the screen.</summary>
public class MissionWindowTests
{
    private static readonly Mission Voyager1 = NumberedMissions.Numbered(0), Voyager2 = NumberedMissions.Numbered(1);

    private static DateTime Utc(int year, int month = 1, int day = 1) => new(year, month, day, 0, 0, 0, DateTimeKind.Utc);
    private static MissionEvent Named(Mission m, string name) => m.Events.Single(e => e.Name == name);

    private static TabControl Tabs(TestWindow w) => w.Named<TabControl>("Tabs");

    private static TestWindow Started(Mission m, int width = 1536, int height = 816, bool maximized = true)
    {
        var w = new TestWindow(width, height, maximized).Load();
        Tabs(w).SelectedIndex = 1;
        w.Vm.Missions.StartCommand.Execute(m);
        w.Vm.Clock.IsRunning = false;
        w.Seconds(2);
        return w;
    }

    // ------------------------------------------------------------------ the tests leave the owner alone

    /// <summary>The check at the end of each of these tests also finds a window that has closed again. Nothing is really shown here.</summary>
    /// <summary>Every message that says what comes next, for the whole mission and for each craft alone.</summary>
    private static IEnumerable<Core.Missions.MissionMessage> Coming(Mission m) => m.Craft.Select(c => m.Events.Where(e => m.CraftFor(e.CraftId) == c).ToArray()).Append([.. m.Events])
        .SelectMany(own => own.SkipLast(1).Zip(own.Skip(1), (e, next) => MissionMessages.At(m, e, next.Utc.AddTicks(-1), own.Length == m.Events.Count ? null : m.CraftFor(e.CraftId))));

    [Fact]
    public void AWindowThatOpensAndClosesIsNoticed() => TestWindow.Run(() =>
    {
        using var w = new HwndSource(new HwndSourceParameters("hidden test window", 1, 1) { WindowStyle = unchecked((int)0x80000000) }); // WS_POPUP, not shown
        Assert.Empty(WindowWatch.Instance.Shown(w.Handle));
        WindowWatch.Pretend(w.Handle);
        Assert.Contains("hidden test window", Assert.Single(WindowWatch.Instance.Shown(w.Handle)));
        WindowWatch.PretendKeyboard(w.Handle);
        Assert.Contains("took the keyboard", Assert.Single(WindowWatch.Instance.Shown(w.Handle)));
        Assert.Empty(WindowWatch.Instance.Shown(w.Handle));
    });

    [Fact]
    public void TheOwnersCatalogsAreOutOfReach() => TestWindow.Run(() =>
    {
        using var w = new TestWindow();
        string own = new Core.Data.CatalogStore().CacheDirectory;
        Assert.DoesNotContain(own, w.Vm.Store.CacheDirectory, StringComparison.OrdinalIgnoreCase);
        Assert.False(System.IO.Directory.Exists(w.Vm.Store.CacheDirectory));
        Assert.DoesNotContain(own, new TestScene().Vm.Store.CacheDirectory, StringComparison.OrdinalIgnoreCase);
    });

    // ------------------------------------------------------------------ what shows in each state

    [Fact]
    public void WithoutAMissionThereIsOnlyTheTab() => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        Assert.Equal(["Explore", "Missions"], TestWindow.Visible<TabItem>(w.Root).Select(t => (string)t.Header));
        Assert.Contains("Find an object", TestWindow.Texts(Tabs(w)));
        Assert.Empty(TestWindow.Visible<MissionBar>(w.Root));
        Assert.Empty(TestWindow.Visible<MissionMessage>(w.Root));
        Assert.Empty(TestWindow.Visible<CraftPanel>(w.Root));
        Assert.DoesNotContain("", TestWindow.Visible<Button>(w.Root).Select(b => b.Content as string ?? "?"));
        Assert.Contains("Center on it", TestWindow.Texts(w.Root));

        Tabs(w).SelectedIndex = 1;
        w.Layout();
        Assert.Equal(["Find a mission", "Type a name or a place, such as Saturn.",
            "The Moon", .. MissionCatalog.All.Where(m => m.Group == "The Moon").SelectMany(m => new[] { m.Name, m.FlownBy }),
            "Mars", .. MissionCatalog.All.Where(m => m.Group == "Mars").SelectMany(m => new[] { m.Name, m.FlownBy }),
            "Outer planets", "Pioneer 10", "NASA, launched 1972", "Pioneer 11", "NASA, launched 1973", "Voyager 1", "NASA, launched 1977", "Voyager 2", "NASA, launched 1977", "Galileo", "NASA, launched 1989", "Cassini–Huygens", "NASA, ESA and Italy (ASI), launched 1997", "New Horizons", "NASA, launched 2006", "Juno", "NASA, launched 2011",
            "Asteroids and comets", .. MissionCatalog.All.Where(m => m.Group == "Asteroids and comets").SelectMany(m => new[] { m.Name, m.FlownBy }),
            "Mercury and Venus", .. MissionCatalog.All.Where(m => m.Group == "Mercury and Venus").SelectMany(m => new[] { m.Name, m.FlownBy }),
            "The spacecraft's path", "Tracked", "Not tracked"], TestWindow.Texts(w.Find<MissionsPanel>()));
        w.Vm.Missions.FindText = "Sputnik";
        w.Layout();
        Assert.Contains("No mission found for \"Sputnik\".", TestWindow.Texts(w.Find<MissionsPanel>()));
    });

    [Fact]
    public void DuringAMission() => TestWindow.Run(() =>
    {
        using var w = Started(Voyager1);
        var missions = w.Vm.Missions;
        missions.GoToEventCommand.Execute(Named(Voyager1, "Saturn"));
        w.Seconds(2);

        Assert.Equal(["Saturn", "November 12, 1980 UTC", "Close", Named(Voyager1, "Saturn").Message], TestWindow.Texts(w.Find<MissionMessage>()));
        Assert.Equal([.. Voyager1.Events.SelectMany(e => new[] { e.Name, $"{e.Utc.Year}" }), "◀ Previous event", "Next event ▶", "Speed: auto, slowed for Saturn"],
            TestWindow.Texts(w.Find<MissionBar>()));
        var panel = TestWindow.Texts(w.Find<CraftPanel>());
        Assert.Equal(["NASA, launched 1977", "✓ Ride along", "Whole path", "Leave mission", "Nearest planet", "Saturn"], panel.Take(6));
        Assert.Contains("Tracked", panel);
        Assert.Equal(["Keys during a mission", "Ctrl+Left: previous event", "Ctrl+Right: next event", "Esc: close the message"], panel.TakeLast(4));
        Assert.Contains("✓ Showing now", TestWindow.Texts(w.Find<MissionsPanel>()));
        Assert.Contains("Path shown as seen from Saturn", TestWindow.Texts(w.Root));
        Assert.DoesNotContain("Center on it", TestWindow.Texts(w.Root));

        w.Click(w.Button("Whole path"));
        w.Seconds(2);
        Assert.Contains("✓ Whole path", TestWindow.Texts(w.Find<CraftPanel>()));
        Assert.Contains("Ride along", TestWindow.Texts(w.Find<CraftPanel>()));
        Assert.DoesNotContain("Path shown as seen from Saturn", TestWindow.Texts(w.Root));

        w.Click(w.Button("Close the message"));
        Assert.Empty(TestWindow.Visible<MissionMessage>(w.Root));

        // Another body: its usual panel, with a way back.
        w.Vm.SelectedBody = w.Vm.System!.Find("Saturn");
        w.Layout();
        Assert.Empty(TestWindow.Visible<CraftPanel>(w.Root));
        Assert.Contains("Center on it", TestWindow.Texts(w.Root));
        Assert.Contains("Semi-major axis", TestWindow.Texts(w.Root));
        w.Click(w.Button("Back to Voyager 1"));
        Assert.Single(TestWindow.Visible<CraftPanel>(w.Root));
        Assert.True(missions.IsWholePath);

        Tabs(w).SelectedIndex = 0; // does not leave the mission
        w.Layout();
        Assert.True(missions.IsOn);
        Assert.Single(TestWindow.Visible<MissionBar>(w.Root));

        w.Click(w.Button("Leave mission"));
        w.Seconds(2);
        Assert.Empty(TestWindow.Visible<MissionBar>(w.Root));
        Assert.Empty(TestWindow.Visible<CraftPanel>(w.Root));
        Assert.Contains("Nothing selected", TestWindow.Texts(w.Root));
    });

    [Fact]
    public void ANarrowBarNamesOnlyTheLastAndTheNextEvent() => TestWindow.Run(() =>
    {
        using var w = Started(Voyager1, 1000, 640, false);
        Assert.Equal(["Latest event: Launch, 1977", "Next event: Jupiter, 1979", "◀ Previous event", "Next event ▶", "Speed: auto, slowed for launch"],
            TestWindow.Texts(w.Find<MissionBar>()));
        Assert.Equal(8, TestWindow.Visible<Button>(w.Find<MissionBar>()).Count(b => b.DataContext is ViewModels.MissionEventItem));
        w.Vm.Missions.StartCommand.Execute(Voyager2);
        w.Seconds(2);
        Assert.Equal(8, TestWindow.Visible<Button>(w.Find<MissionBar>()).Count(b => b.DataContext is ViewModels.MissionEventItem));
    });

    // ------------------------------------------------------------------ moons and maps behind the craft

    private static void LoadMaps(TestWindow w)
    {
        for (int k = 0; k < 400; k++)
        {
            w.Controller.RefreshNow();
            if (w.Controller.WhenGlobesIdle().IsCompleted) break;
            Thread.Sleep(25);
            TestWindow.Pump(DispatcherPriority.Background);
        }
        Assert.True(w.Controller.WhenGlobesIdle().IsCompleted, "The maps did not load.");
        w.Seconds(0.1);
    }

    private static Core.Globes.GlobeSpec? Globe(SolarSystem3D.Core.Bodies.CelestialBody body) => Core.Globes.GlobeCatalog.TryGet(body.Id, out var spec) ? spec : null;

    /// <summary>The ball drawn for a body: its mesh, and its radius on screen in pixels.</summary>
    private static (MeshGeometry3D Mesh, double Pixels) Ball(TestWindow w, SolarSystem3D.Core.Bodies.CelestialBody body, double scale = 1)
    {
        var at = body.Position - w.Controller.Center!.Position;
        double radius = (Globe(body)?.EquatorialKm ?? body.RadiusKm) / 149_597_870.7 * scale;
        IEnumerable<GeometryModel3D> Models(Model3D? m) => m switch { Model3DGroup g => g.Children.SelectMany(Models), GeometryModel3D one => [one], _ => [] };
        var model = w.Viewport.Children.OfType<ModelVisual3D>().SelectMany(v => Models(v.Content)).Single(g => g.Transform.Value is var t &&
            Math.Abs(new Vector3D(t.M11, t.M12, t.M13).Length / radius - 1) < 1e-6 && (new Vector3D(t.OffsetX - at.X, t.OffsetY - at.Y, t.OffsetZ - at.Z)).Length < 1e-3 * radius);
        var proj = new Rendering.Projector((PerspectiveCamera)w.Viewport.Camera!, w.Viewport.ActualWidth, w.Viewport.ActualHeight);
        return ((MeshGeometry3D)model.Geometry, proj.PixelSize(radius, new Point3D(at.X, at.Y, at.Z)));
    }

    /// <summary>How far the flat sides of a ball fall short of a round one, as a part of its radius.</summary>
    private static double Flat(MeshGeometry3D mesh)
    {
        double shortest = 1;
        for (int k = 0; k + 2 < mesh.TriangleIndices.Count; k += 3)
            for (int side = 0; side < 3; side++)
            {
                var (a, b) = (mesh.Positions[mesh.TriangleIndices[k + side]], mesh.Positions[mesh.TriangleIndices[k + (side + 1) % 3]]);
                shortest = Math.Min(shortest, ((Vector3D)a + (Vector3D)b).Length / 2);
            }
        return 1 - shortest;
    }

    /// <summary>A moon that the craft passes has its name and counts as in view, though its planet is far off to the side, and it looks round.</summary>
    [Theory]
    [InlineData(0, "Io")]
    [InlineData(0, "Titan")]
    [InlineData(1, "Ganymede")]
    [InlineData(1, "Triton")]
    public void AMoonThatIsPassedIsNamedAndRound(int mission, string name) => TestWindow.Run(() =>
    {
        using var w = Started(NumberedMissions.Numbered(mission));
        var moon = (SolarSystem3D.Core.Bodies.NaturalSatellite)w.Vm.System!.Find(name)!;
        var flat = new Dictionary<MeshGeometry3D, double>();
        w.Vm.Missions.GoToEventCommand.Execute(Named(NumberedMissions.Numbered(mission), name));
        w.Seconds(2);
        Assert.Contains(name, TestWindow.Texts(w.Named<Canvas>("Overlay")));
        Assert.DoesNotContain("·   0 moons in view", w.Vm.StatusText);

        // All the way to it, too: the ball changes only while the change is smaller than half a pixel.
        w.Vm.Clock.Utc = Named(NumberedMissions.Numbered(mission), name).Utc.AddHours(-8);
        w.Seconds(2);
        w.Vm.Clock.IsRunning = true;
        var meshes = new HashSet<MeshGeometry3D>();
        while (w.Vm.Clock.Utc < Named(NumberedMissions.Numbered(mission), name).Utc.AddMinutes(10))
        {
            w.Controller.Frame(w.Now(0.1));
            var (mesh, pixels) = Ball(w, moon);
            var place = moon.Position - w.Controller.Center!.Position;
            var proj = new Rendering.Projector((PerspectiveCamera)w.Viewport.Camera!, w.Viewport.ActualWidth, w.Viewport.ActualHeight);
            if (!proj.TryProject(new Point3D(place.X, place.Y, place.Z), out var at) || !proj.IsOnScreen(at, pixels)) continue; // out of view it may be simple
            meshes.Add(mesh);
        }
        var globe = Assert.Single(meshes); // these moons are globes, which have one fine mesh at any size (180 by 90 sides)
        Assert.True(globe.Positions.Count > 16_000);
        Assert.Equal(Globe(moon)!.PolarRatio, globe.Positions.Max(p => p.Z), 0.001);
        // The other moons stay simple.
        var others = w.Vm.System.Moons.Where(m => m.RadiusKm > 100 && Globe(m) is null).ToList();
        foreach (var m in others) flat.TryAdd(Ball(w, m).Mesh, Flat(Ball(w, m).Mesh));
        Assert.True(others.Count(m => flat.GetValueOrDefault(Ball(w, m).Mesh, 1) < 0.005) <= 2);
    });

    /// <summary>With everything drawn a thousand times too large, a moon can be large but out of view. It stays simple.</summary>
    [Fact]
    public void AMoonOutOfViewStaysSimple() => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        w.Vm.GoToCommand.Execute("Saturn");
        w.StopAnimations();
        w.Vm.Display.BodyScale = 1000;
        w.Controller.Wheel(1200);
        w.StopAnimations();
        w.Seconds(0.2);
        var center = w.Controller.Center!.Position;
        var proj = new Rendering.Projector((PerspectiveCamera)w.Viewport.Camera!, w.Viewport.ActualWidth, w.Viewport.ActualHeight);
        int fine = 0, outOfView = 0;
        foreach (var moon in w.Vm.System!.Moons.Where(m => Globe(m) is null))
        {
            var p = moon.Position - center;
            var at = new Point3D(p.X, p.Y, p.Z);
            double px = proj.PixelSize(moon.RadiusKm * 1000 / 149_597_870.7, at);
            bool inView = proj.TryProject(at, out var screen) && proj.IsOnScreen(screen, px);
            bool isFine = Ball(w, moon, 1000).Mesh.Positions.Count > 1000;
            if (!inView && px > 12) outOfView++;
            if (isFine) fine++;
            Assert.True(isFine == (inView && px >= 12), $"{moon.Name}: {2 * px:F0} pixels wide, in view {inView}, fine {isFine}");
        }
        Assert.True(outOfView > 0 && fine > 0, $"{outOfView} out of view, {fine} fine");
    });

    /// <summary>
    /// HelixToolkit has gestures of its own that fit everything into the view or make the camera a flat one. The first goes by the shapes that are drawn, and
    /// those out of view are not. After the second, Overview and Go to do nothing. So they are off, and the other gestures are as they were.
    /// </summary>
    [Fact]
    public void NoGestureFitsEverythingOrFlattensTheView() => TestWindow.Run(() =>
    {
        using var w = new TestWindow();
        static string Name(InputGesture? gesture) => gesture switch
        {
            KeyGesture key => $"{key.Modifiers}+{key.Key}", MouseGesture mouse => $"{mouse.Modifiers}+{mouse.MouseAction}", _ => "",
        };
        var gestures = w.Viewport.CameraController!.InputBindings.Cast<InputBinding>().Select(b => (b.Command, Gesture: Name(b.Gesture))).Where(b => b.Gesture != "").ToList();
        string[] Of(ICommand command) => [.. gestures.Where(g => g.Command == command).Select(g => g.Gesture)];
        Assert.Empty(Of(CameraController.ZoomExtentsCommand));
        Assert.Empty(Of(HelixViewport3D.OrthographicToggleCommand));
        Assert.Equal(["None+Home"], Of(CameraController.ResetCameraCommand)); // the app takes this key first, for Overview
        Assert.Equal(["None+LeftClick"], Of(CameraController.RotateCommand));
        Assert.Equal(["None+RightClick", "None+MiddleClick"], Of(CameraController.PanCommand));
        Assert.Equal(["Control+U"], Of(CameraController.TopViewCommand));
    });

    [Fact]
    public void OneMoonIsNotCalledMoons() => TestWindow.Run(() =>
    {
        using var w = Started(Voyager1);
        Assert.EndsWith("·   1 moon in view", w.Vm.StatusText);
        w.Vm.Missions.GoToEventCommand.Execute(Named(Voyager1, "Saturn"));
        w.Seconds(2);
        Assert.Matches(@"·   \d{2,} moons in view$", w.Vm.StatusText);
    });

    private static string MapNote(string planet) => planet == "Neptune"
        ? "There is no good picture of Neptune's far north, so a plain color is shown there"
        : $"Parts of {planet} are missing from the map and show as black";
    private static IEnumerable<string> MapNotes(TestWindow w) =>
        TestWindow.Texts(w.Root).Where(t => t.Contains("missing from the map") || t.Contains("no good picture"));

    /// <summary>
    /// Where a clear part of a planet is black because its map has no picture there, a note says so during a mission. It shows only with that map on
    /// show, and is clear of the message, the craft, its name and the view cube at every size.
    /// </summary>
    [Fact]
    public void MissingPartsOfAMapAreExplained() => TestWindow.Run(() =>
    {
        foreach (var (width, height, maximized) in Sizes)
        {
            using var w = Started(Voyager2, width, height, maximized);
            LoadMaps(w);
            Assert.Empty(MapNotes(w)); // Earth's map is complete
            w.Vm.Missions.GoToEventCommand.Execute(Named(Voyager2, "Jupiter"));
            w.Seconds(2);
            LoadMaps(w);
            Assert.Empty(MapNotes(w)); // only the poles are missing, and they hardly show
            foreach (string complete in new[] { "Saturn", "Uranus" }) // from Hubble's older maps, and Voyager's own photos
            {
                w.Vm.Missions.GoToEventCommand.Execute(Named(Voyager2, complete));
                w.Seconds(2);
                LoadMaps(w);
                Assert.Empty(MapNotes(w));
            }
            foreach (string planet in new[] { "Neptune" })
            {
                w.Vm.Missions.GoToEventCommand.Execute(Named(Voyager2, planet));
                w.Seconds(0.1);
                if (width == 1536) Assert.Empty(MapNotes(w)); // no map yet
                w.Seconds(2);
                LoadMaps(w);
                string where = $"{width}x{height}, {planet}";
                Assert.Equal([MapNote(planet)], MapNotes(w));

                var note = TestWindow.Visible<TextBlock>(w.Root).Single(t => t.Text == MapNote(planet));
                AssertWhole(note, where);
                Assert.True(note.FontSize >= 14 && Contrast(note) >= 4.5);
                var view = w.Bounds(w.Viewport);
                var overlay = w.Named<Canvas>("Overlay");
                var craft = Rect.Union(w.Bounds(TestWindow.Visible<Border>(overlay).Single(b => b.Child is TextBlock t && t.Text == "Voyager 2")),
                    w.Bounds(TestWindow.Visible<System.Windows.Shapes.Ellipse>(overlay).Single(e => e.ActualWidth is > 15 and < 17)));
                var cube = new Rect(view.Right - 75, view.Bottom - 75, 75, 75);
                var box = w.Bounds((FrameworkElement)VisualTreeHelper.GetParent(VisualTreeHelper.GetParent(note))); // with the note about the path
                Assert.True(view.Contains(box), $"{where}: the note at {box} is not in the view {view}");
                foreach (var (what, at) in new[] { ("craft", craft), ("cube", cube), ("message", w.Bounds(w.Find<MissionMessage>())) })
                    Assert.False(box.IntersectsWith(at), $"{where}: the note at {box} is on the {what} at {at}");
            }
            w.Vm.Missions.WholePathCommand.Execute(null);
            w.Seconds(2);
            Assert.Empty(MapNotes(w)); // every planet is a dot
            w.Vm.Missions.LeaveCommand.Execute(null);
            w.Seconds(2);
            w.Vm.Clock.Utc = Named(Voyager2, "Uranus").Utc;
            w.Vm.GoToCommand.Execute("Uranus");
            w.StopAnimations();
            w.Controller.Wheel(1200);
            w.StopAnimations();
            LoadMaps(w);
            Assert.Empty(MapNotes(w)); // not without a mission: the panel says it
        }
    });

    /// <summary>With a landed craft and with Tianwen-1 in orbit the note is whole, readable and clear of the view cube, and says what is true there.</summary>
    [Fact]
    public void TheNoteIsWholeForALandedCraftAndInOrbit() => TestWindow.Run(() =>
    {
        var (curiosity, tianwen) = (MissionCatalog.All.Single(m => m.Id == "curiosity"), MissionCatalog.All.Single(m => m.Id == "tianwen-1"));
        foreach (var (width, height, maximized) in Sizes)
            foreach (var (mission, utc, expected) in new[]
            {
                (curiosity, curiosity.Landing!.TouchdownUtc.AddHours(1), "Planets and moons are drawn 2 times too large. The marker is on the ground of the larger Mars"),
                (tianwen, Utc(2021, 3, 20), "Planets and moons are drawn 2 times too large"),
            })
            {
                using var w = Started(mission, width, height, maximized);
                w.Vm.Clock.Utc = utc;
                w.Seconds(0.5);
                var slider = TestWindow.Logical<Slider>(w.Root).Single(s => s.Maximum == 3 && s.Minimum == 0);
                slider.Value = Math.Log10(2);
                w.Layout();
                string where = $"{width}x{height}, {mission.Name}";
                var note = TestWindow.Visible<TextBlock>(w.Root).Single(t => t.Text.Contains("too large"));
                Assert.Equal(expected, note.Text);
                AssertWhole(note, where);
                Assert.True(note.FontSize >= 14 && Contrast(note) >= 4.5, where);
                var view = w.Bounds(w.Viewport);
                var cube = new Rect(view.Right - 75, view.Bottom - 75, 75, 75);
                var box = w.Bounds(note);
                Assert.True(view.Contains(box) && !box.IntersectsWith(cube), $"{where}: the note is at {box}");
            }
    });

    /// <summary>
    /// The note about planets that are drawn too large comes and goes with the slider, at once. Together with the other notes it is whole and clear of the
    /// message, the craft, its name and the view cube at every size.
    /// </summary>
    [Fact]
    public void PlanetsDrawnTooLargeAreExplained() => TestWindow.Run(() =>
    {
        foreach (var (width, height, maximized) in Sizes)
            foreach (var (mission, name) in new[] { (Voyager1, "Launch"), (Voyager1, "Jupiter"), (Voyager2, "Uranus"), (Voyager2, "Neptune") })
            {
                using var w = Started(mission, width, height, maximized);
                w.Vm.Missions.GoToEventCommand.Execute(Named(mission, name));
                w.Seconds(2);
                LoadMaps(w);
                var slider = TestWindow.Logical<Slider>(w.Root).Single(s => s.Maximum == 3 && s.Minimum == 0);
                TextBlock? Note() => TestWindow.Visible<TextBlock>(w.Root).SingleOrDefault(t => t.Text.Contains("too large"));
                Assert.Null(Note());
                foreach (var (at, times) in new[] { (Math.Log10(2), "2"), (1.0, "10"), (3.0, "1000") })
                {
                    string where = $"{width}x{height}, {mission.Name}, {name}, {times} times";
                    slider.Value = at;
                    w.Layout(); // no frame is drawn in between
                    var note = Note();
                    Assert.Equal($"Planets and moons are drawn {times} times too large, so the spacecraft can look inside them", note?.Text);
                    w.Seconds(0.5);
                    AssertWhole(note!, where);
                    Assert.True(note!.FontSize >= 14 && Contrast(note) >= 4.5);
                    var view = w.Bounds(w.Viewport);
                    var overlay = w.Named<Canvas>("Overlay");
                    var craft = Rect.Union(w.Bounds(TestWindow.Visible<Border>(overlay).Single(b => b.Child is TextBlock t && t.Text == mission.Name)),
                        w.Bounds(TestWindow.Visible<System.Windows.Shapes.Ellipse>(overlay).Single(e => e.ActualWidth is > 15 and < 17)));
                    var cube = new Rect(view.Right - 75, view.Bottom - 75, 75, 75);
                    var box = w.Bounds((FrameworkElement)VisualTreeHelper.GetParent(VisualTreeHelper.GetParent(note)));
                    Assert.True(view.Contains(box), $"{where}: the notes at {box} are not in the view {view}");
                    foreach (var (what, place) in new[] { ("craft", craft), ("cube", cube), ("message", w.Bounds(w.Find<MissionMessage>())) })
                        Assert.False(box.IntersectsWith(place), $"{where}: the notes at {box} are on the {what} at {place}");
                }
                slider.Value = 0;
                w.Layout();
                Assert.Null(Note());
            }
    });

    /// <summary>On the way to Neptune its north comes into view. The note comes once, when a clear part of the planet is black, and does not flicker.</summary>
    [Fact]
    public void TheNoteComesWhenTheMissingPartShowsAndDoesNotFlicker() => TestWindow.Run(() =>
    {
        using var w = Started(Voyager2);
        w.Vm.Missions.GoToEventCommand.Execute(Named(Voyager2, "Neptune"));
        w.Seconds(2);
        LoadMaps(w);
        w.Vm.Clock.Utc = Named(Voyager2, "Neptune").Utc.AddHours(-8);
        w.Seconds(2);
        Assert.Empty(MapNotes(w));
        w.Vm.Clock.IsRunning = true;
        var changes = new List<(DateTime, bool)>();
        bool shows = false;
        while (w.Vm.Clock.Utc < Named(Voyager2, "Neptune").Utc)
        {
            w.Controller.Frame(w.Now(1 / 30.0));
            if (w.Vm.Missions.MapNote != "" == shows) continue;
            shows = !shows;
            changes.Add((w.Vm.Clock.Utc, shows));
        }
        Assert.Single(changes);
        Assert.True(shows);
    });

    /// <summary>The close-up's button and note are whole at every window size, and the moon is large.</summary>
    [Fact]
    public void ACloseUpIsExplained() => TestWindow.Run(() =>
    {
        foreach (var (width, height, maximized) in Sizes)
        {
            using var w = Started(Voyager2, width, height, maximized);
            w.Vm.Missions.GoToEventCommand.Execute(Named(Voyager2, "Triton"));
            w.Seconds(2);
            string where = $"{width}x{height}";
            var button = TestWindow.Visible<Button>(w.Find<CraftPanel>()).Single(b => b.Command == w.Vm.Missions.CloseUpCommand);
            AssertWhole(TestWindow.Visible<TextBlock>(button).Single(t => t.Text == "Close-up of Triton"), where);
            w.Vm.Missions.CloseUpCommand.Execute(null);
            w.Seconds(2);
            LoadMaps(w);
            var note = TestWindow.Visible<TextBlock>(w.Root).Single(t => t.Text == "Triton is shown from its sunlit side. The side toward Voyager 2 is mostly dark");
            AssertWhole(note, where);
            Assert.True(w.Bounds(w.Viewport).Contains(w.Bounds(note)), where);
            Assert.True(Ball(w, w.Vm.System!.Find("Triton")!).Pixels > 0.2 * w.Viewport.ActualWidth, where);
            w.Vm.GoToCommand.Execute("Neptune");
            w.Seconds(1);
            Assert.DoesNotContain(TestWindow.Texts(w.Root), t => t.Contains("sunlit side"));
        }
    });

    /// <summary>The maps that are said to have black areas are the ones that do: more than one part in a hundred of the globe.</summary>
    [Fact]
    public void TheCatalogKnowsWhichMapsHaveBlackAreas() => TestWindow.Run(() =>
    {
        foreach (var spec in Core.Globes.GlobeCatalog.All.Where(g => g.MapFile is not null))
        {
            var map = new System.Windows.Media.Imaging.BitmapImage();
            map.BeginInit();
            (map.UriSource, map.CacheOption, map.DecodePixelWidth) =
                (new Uri($"pack://application:,,,/SolarSystem3D.App;component/Assets/Maps/{spec.MapFile}"), System.Windows.Media.Imaging.BitmapCacheOption.OnLoad, 1024);
            map.EndInit();
            var gray = new System.Windows.Media.Imaging.FormatConvertedBitmap(map, PixelFormats.Bgr32, null, 0);
            var (wide, high) = (gray.PixelWidth, gray.PixelHeight);
            var pixels = new byte[wide * high * 4];
            gray.CopyPixels(pixels, wide * 4, 0);
            double black = 0, all = 0;
            for (int y = 0; y < high; y++)
            {
                double area = Math.Sin(Math.PI * (y + 0.5) / high);
                for (int x = 0; x < wide; x++)
                {
                    int at = 4 * (y * wide + x);
                    all += area;
                    if (Math.Max(pixels[at], Math.Max(pixels[at + 1], pixels[at + 2])) <= 8) black += area;
                }
            }
            Assert.True((spec.HasBlackAreas && spec.FilledNorthOf is null && spec.PlainColor is null) == black / all > 0.01, $"{spec.Name}: {black / all:P2} is black");
            if (spec.BodyId is "599" or "699" or "799" or "899" or "801") Assert.Equal(0, black);
            if (spec.PlainColor is null) continue;
            // The plain color in the catalog is the one in the picture: a third of Triton, all of it in the north.
            var filled = new Core.Globes.BlackAreas(pixels, wide, high, plainColor: spec.PlainColor);
            Assert.Equal(1, filled.PartOfDisk(new AstroCore.Astronomy.Vector3d(0, 0, 1.2), 1), 0.02);
            Assert.Equal(0, filled.PartOfDisk(new AstroCore.Astronomy.Vector3d(0, 0, -100), 1), 0.01);
        }
    });

    // ------------------------------------------------------------------ the Explore tab and the speed box

    /// <summary>Going to the missions and back leaves the Explore tab as it was: how far it was scrolled, what was open, and what was typed.</summary>
    [Fact]
    public void ExploreIsAsItWasAfterSwitchingTabs() => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        var explore = (ScrollViewer)((TabItem)Tabs(w).Items[0]).Content;
        var sections = TestWindow.Visible<Expander>(explore).ToList();
        Assert.Equal(["Objects", "Orbits", "Names", "Scene", "Asteroid colors", "Catalogs"], sections.Select(s => (string)s.Header));
        sections[1].IsExpanded = false;
        sections[5].IsExpanded = true;
        w.Vm.SearchText = "Titan";
        w.Layout();
        explore.ScrollToVerticalOffset(150);
        w.Layout();
        var before = TestWindow.Texts(explore);
        Assert.Equal(150, explore.VerticalOffset);

        for (int round = 0; round < 2; round++)
        {
            Tabs(w).SelectedIndex = 1;
            w.Seconds(0.2);
            Assert.False(explore.IsVisible);
            w.Vm.Missions.StartCommand.Execute(Voyager1);
            w.Seconds(0.2);
            Tabs(w).SelectedIndex = 0;
            w.Seconds(0.2);
            Assert.Equal(150, explore.VerticalOffset);
            Assert.Equal([true, false, true, true, false, true], sections.Select(s => s.IsExpanded));
            Assert.Equal(before, TestWindow.Texts(explore));
        }
        Assert.Equal(12, TestWindow.Visible<CheckBox>(explore).First().FontSize); // not the size of the tab's title
    });

    [Fact]
    public void TheSpeedBoxOffersAutoOnlyDuringAMission() => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        var box = w.Named<ComboBox>("SpeedBox");
        var week = TimeRate.All.Single(r => r.Name == "1 week / s");
        box.SelectedItem = week;
        Assert.Same(week, w.Vm.Clock.Rate);
        Assert.Equal(TimeRate.All, box.Items.Cast<TimeRate>());

        w.Vm.Missions.StartCommand.Execute(Voyager1);
        w.Seconds(0.2);
        Assert.Equal([TimeRate.Auto, .. TimeRate.All], box.Items.Cast<TimeRate>());
        Assert.Same(TimeRate.Auto, box.SelectedItem);
        box.SelectedItem = week; // the one from before
        Assert.False(w.Vm.Missions.IsAuto);
        box.SelectedItem = TimeRate.Auto;
        Assert.True(w.Vm.Missions.IsAuto);
        w.Vm.Missions.StartCommand.Execute(Voyager2);
        w.Seconds(0.2);
        Assert.Same(TimeRate.Auto, box.SelectedItem);

        w.Vm.Missions.LeaveCommand.Execute(null);
        w.Seconds(0.2);
        Assert.Equal(TimeRate.All, box.Items.Cast<TimeRate>());
        Assert.Same(week, box.SelectedItem);
        Assert.Same(week, w.Vm.Clock.Rate);
    });

    // ------------------------------------------------------------------ whether it can be read

    /// <summary>All of the missions' own parts of the window that are on screen.</summary>
    private static IEnumerable<FrameworkElement> MissionParts(TestWindow w) =>
        TestWindow.Visible<UserControl>(w.Root).Where(c => c.GetType().Namespace == typeof(MissionBar).Namespace)
            .Concat<FrameworkElement>(TestWindow.Visible<Button>(w.Root).Where(b => TestWindow.NameOf(b).StartsWith("Back to")))
            .Concat(TestWindow.Visible<TabItem>(w.Root));

    /// <summary>The owner's laptop, the smallest window, one just wide enough for the names of the events, and a large screen.</summary>
    private static readonly (int Width, int Height, bool Maximized)[] Sizes = [(1536, 816, true), (1000, 640, false), (1442, 700, false), (1920, 1040, true)];

    /// <summary>Every event of both missions, every message, both tabs, and the panel of a planet, at the sizes that matter.</summary>
    private static void InEveryState(Action<TestWindow, string> check)
    {
        foreach (var (width, height, maximized) in Sizes)
        {
            using var w = new TestWindow(width, height, maximized).Load();
            Tabs(w).SelectedIndex = 1;
            w.Layout();
            check(w, $"{width}x{height}, no mission");
            foreach (var m in MissionCatalog.All)
            {
                w.Vm.Missions.StartCommand.Execute(m);
                w.Vm.Clock.IsRunning = false;
                foreach (var e in m.Events)
                {
                    w.Vm.Missions.GoToEventCommand.Execute(e);
                    w.Seconds(0.1);
                    check(w, $"{width}x{height}, {m.Name}, {e.Name}");
                }
                // Tianwen-1 is also in orbit for three months, with no marker.
                foreach (var utc in new[] { Utc(1960), Utc(2060) }.Concat(m.Id == "tianwen-1" ? [Utc(2021, 3, 20)] : []))
                {
                    w.Vm.Clock.Utc = utc;
                    w.Seconds(0.1);
                    check(w, $"{width}x{height}, {m.Name}, {utc:yyyy-MM}");
                }
                // A lander: where the clock stops by itself, with its message, and the ground long after.
                if (m.Landing is { } site)
                {
                    w.Vm.Clock.Utc = site.TouchdownUtc.AddSeconds(GroundFacts.For("499").SolarDaySeconds);
                    w.Vm.Missions.Message = MissionMessages.StoppedAfterLanding(GroundFacts.For("499"), m.Events.Any(e => e.Utc > w.Vm.Clock.Utc));
                    w.Seconds(0.1);
                    check(w, $"{width}x{height}, {m.Name}, the stop");
                    w.Vm.Clock.Utc = site.TouchdownUtc.AddDays(30);
                    w.Seconds(0.1);
                    check(w, $"{width}x{height}, {m.Name}, on the ground later");
                }
                w.Vm.SelectedBody = w.Vm.System!.Find("Saturn");
                w.Seconds(0.1);
                check(w, $"{width}x{height}, {m.Name}, Saturn's panel");
            }
        }
    }

    /// <summary>Text of at least size 14 (18 for messages), never cut off, and at least 4.5 times brighter than what is behind it.</summary>
    [Fact]
    public void AllMissionTextCanBeRead() => TestWindow.Run(() => InEveryState((w, where) =>
    {
        foreach (var part in MissionParts(w))
            foreach (var text in TestWindow.Visible<TextBlock>(part).Where(t => t.Text != ""))
            {
                string what = $"{where}: \"{text.Text}\"";
                bool isMessage = part is MissionMessage && text.Text != "Close";
                Assert.True(text.FontSize >= (isMessage ? 18 : 14), $"{what} has size {text.FontSize}");
                double contrast = Contrast(text);
                Assert.True(contrast >= 4.5, $"{what} has a contrast of {contrast:F1}");
                AssertWhole(text, what);
                var bounds = w.Bounds(text);
                Assert.True(bounds.Left >= 0 && bounds.Right <= w.Width, $"{what} runs out of the window");
                if (part is MissionBar or MissionMessage)
                {
                    var around = w.Bounds(part);
                    around.Inflate(0.5, 0.5);
                    Assert.True(around.Contains(bounds) && around.Bottom <= w.Height, $"{what} runs out of its part");
                }
            }
    }));

    /// <summary>Whether the text has the room it asks for.</summary>
    private static void AssertWhole(TextBlock text, string what)
    {
        TextBlock Copy(string words, TextWrapping wrapping) => new()
        {
            Text = words, FontSize = text.FontSize, FontFamily = text.FontFamily, FontWeight = text.FontWeight, TextWrapping = wrapping, UseLayoutRounding = text.UseLayoutRounding,
        };
        double width = text.TextWrapping == TextWrapping.NoWrap ? double.PositiveInfinity : text.ActualWidth + 0.01;
        var copy = Copy(text.Text, text.TextWrapping);
        copy.Measure(new Size(width, double.PositiveInfinity));
        Assert.True(copy.DesiredSize.Height <= text.ActualHeight + 0.5 && copy.DesiredSize.Width <= text.ActualWidth + 0.5, $"{what} is cut off");
        foreach (string word in text.Text.Split(' '))
        {
            var one = Copy(word, TextWrapping.NoWrap);
            one.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Assert.True(one.DesiredSize.Width <= text.ActualWidth + 0.5, $"{what}: \"{word}\" is broken in two");
        }
    }

    private static double Contrast(TextBlock text)
    {
        Color? behind = null;
        for (DependencyObject? at = text; at is not null && behind is null; at = VisualTreeHelper.GetParent(at))
        {
            Assert.True(at is not UIElement { Opacity: < 1 });
            var brush = at switch { Border b => b.Background, Panel p => p.Background, _ => null };
            if (brush is SolidColorBrush { Color.A: 255 } solid) behind = solid.Color;
        }
        double front = Luminance(((SolidColorBrush)text.Foreground).Color), back = Luminance(behind!.Value);
        return (Math.Max(front, back) + 0.05) / (Math.Min(front, back) + 0.05);
    }

    private static double Luminance(Color c)
    {
        static double Linear(byte v) => v / 255.0 is var s && s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        return 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);
    }

    /// <summary>The message leaves the middle of the view, the view cube and the bar free, and so does the note about the path.</summary>
    [Fact]
    public void NothingCoversTheCraftTheCubeOrTheBar() => TestWindow.Run(() => InEveryState((w, where) =>
    {
        var view = w.Bounds(w.Viewport);
        var cube = new Rect(view.Right - 75, view.Bottom - 75, 75, 75); // the cube and its ring
        var craft = new Rect(view.Left + view.Width / 2 - 13, view.Top + view.Height / 2 - 13, 26, 26);
        foreach (var message in TestWindow.Visible<MissionMessage>(w.Root))
        {
            var bounds = w.Bounds(message);
            Assert.True(view.Contains(bounds), $"{where}: the message at {bounds} is not inside the view at {view}");
            Assert.False(bounds.IntersectsWith(cube), $"{where}: the message at {bounds} covers the cube at {cube}");
            Assert.False(bounds.IntersectsWith(craft), $"{where}: the message at {bounds} covers the craft at {craft}");
        }
        if (w.Vm.Missions.PathNote != "")
        {
            var note = w.Bounds(TestWindow.Visible<TextBlock>(w.Root).Single(t => t.Text == w.Vm.Missions.PathNote));
            Assert.True(view.Contains(note) && !note.IntersectsWith(cube) && !note.IntersectsWith(craft), $"{where}: the note is at {note}");
        }
        foreach (var bar in TestWindow.Visible<MissionBar>(w.Root)) Assert.True(w.Bounds(bar).Top >= view.Bottom - 0.01 && view.Height > 300, $"{where}: the view is {view}");
    }));

    /// <summary>
    /// In the whole path the craft is not in the middle. Its marker and its name stay inside the view and clear of the place of every message, also
    /// the tallest, and of the view cube. The view is the same with and without a message, so nothing moves when one is closed.
    /// </summary>
    [Fact]
    public void InTheWholePathNothingCoversTheCraftOrItsName() => TestWindow.Run(() =>
    {
        var wrong = new List<string>();
        foreach (var (width, height, maximized) in Sizes)
            foreach (var m in MissionCatalog.All)
            {
                using var w = Started(m, width, height, maximized);
                var missions = w.Vm.Missions;
                var messages = m.Events.Select(MissionMessages.For).Concat(Coming(m)).Append(MissionMessages.Hidden(m, m.Main, MissionState.BeforeLaunch)).ToList();
                var view = w.Bounds(w.Viewport);
                var cube = new Rect(view.Right - 75, view.Bottom - 75, 75, 75);
                Rect? covered = null;
                foreach (var message in messages)
                {
                    missions.Message = message;
                    w.Layout();
                    covered = Rect.Union(covered ?? Rect.Empty, w.Bounds(w.Find<MissionMessage>()));
                }
                // To the end of the mission: 2050, or Cassini's last signal in 2017, after which there is no marker (as the rulings on Task 3 stop
                // the facts at each craft's own end).
                for (var utc = m.Events[0].Utc.AddDays(1); utc.Year < 2050 && utc < m.EndUtc; utc = utc.AddDays(utc.Year < 1991 ? 73 : 731))
                {
                    w.Vm.Clock.Utc = utc;
                    missions.Message = messages[0];
                    missions.WholePathCommand.Execute(null);
                    for (int k = 0; k < 8; k++) w.Controller.Frame(w.Now(0.25));
                    w.Seconds(0.1);
                    var camera = w.Viewport.Camera!.Position;
                    missions.CloseMessageCommand.Execute(null);
                    w.Seconds(0.5);
                    Assert.True((w.Viewport.Camera!.Position - camera).Length < 1e-3 * ((System.Windows.Media.Media3D.Vector3D)camera).Length, $"{width}x{height}, {m.Name}, {utc:u}: the view moves from {camera} to {w.Viewport.Camera!.Position} when the message closes.");

                    if (missions.State == MissionState.InOrbit) continue; // Dawn after its last signal: in orbit around Ceres, and not drawn
                    if (missions.State == MissionState.AfterEnd && utc > missions.Session.Following!.EndUtc) continue; // Viking 1's orbiter was shut down in 1980; its lander worked on to 1982
                    if (BehindAPlanet(w)) continue; // Magellan, low around Venus, is behind it for a third of each turn, and its marker is rightly hidden
                    var overlay = w.Named<Canvas>("Overlay");
                    // The mission's name for a one-craft mission, and the followed craft's for Cassini–Huygens (controller's ruling on Task 3).
                    string label = m.Craft.Count == 1 ? m.Name : missions.Session.Following!.Name;
                    var shownNames = TestWindow.Visible<Border>(overlay).Where(b => b.Child is TextBlock).Select(b => ((TextBlock)b.Child).Text).ToList();
                    Assert.True(shownNames.Contains(label), $"{width}x{height}, {m.Name}, {utc:u}, {missions.State}: no {label} among {string.Join(", ", shownNames)}");
                    var name = w.Bounds(TestWindow.Visible<Border>(overlay).Single(b => b.Child is TextBlock t && t.Text == label));
                    var ring = w.Bounds(TestWindow.Visible<System.Windows.Shapes.Ellipse>(overlay).Single(e => e.ActualWidth is > 15 and < 17));
                    var craft = Rect.Union(name, ring);
                    string at = $"{width}x{height}, {m.Name}, {utc:yyyy-MM}: the craft at {craft}";
                    if (!view.Contains(craft)) wrong.Add($"{at} runs out of the view {view}");
                    if (craft.IntersectsWith(covered!.Value)) wrong.Add($"{at} is under a message at {covered}");
                    if (craft.IntersectsWith(cube)) wrong.Add($"{at} is on the cube at {cube}");
                }
            }
        Assert.True(wrong.Count == 0, $"{wrong.Count} times. {string.Join("\n", wrong.Take(6))}");
    });

    /// <summary>In the whole path the wheel goes out from there, and in and back again, in the smallest window too and up to the end of the path.</summary>
    [Fact]
    public void InTheWholePathTheWheelGoesOutAndComesBack() => TestWindow.Run(() =>
    {
        foreach (var (width, height) in new[] { (1536, 816), (1000, 640) })
            foreach (var m in MissionCatalog.All)
            {
                using var w = Started(m, width, height, width > 1000);
                foreach (var utc in new[] { Utc(2026, 12, 15), Utc(2049, 12, 1) })
                {
                    w.Vm.Clock.Utc = utc;
                    w.Vm.Missions.WholePathCommand.Execute(null);
                    w.Seconds(2);
                    double Far() => w.Viewport.Camera!.LookDirection.Length;
                    double start = Far();
                    void Turn(int delta, int times)
                    {
                        for (int k = 0; k < times; k++) w.Controller.Wheel(delta);
                        w.StopAnimations();
                    }
                    string at = $"{width}x{height}, {m.Name}, {utc:yyyy}, from {start:F0} AU";
                    Turn(-120, 1);
                    Assert.True(Math.Abs(Far() / start - 1 / 0.88) < 1e-6, $"{at}: one turn out goes to {Far():F0} AU");
                    // Around Magellan's last low orbits the whole path starts 29,000 km from Venus, about ten turns out from the camera's nearest to a planet,
                    // 1.5 times its radius, where the wheel rightly stops: there it goes in only eight turns. The same around the Moon, where Chang'e 3 and 4
                    // ended: from 8,100 km in to 2,606. Every other mission, eleven.
                    int turns = m.Id is "magellan" or "change3" or "change4" or "change5" or "change6" ? 8 : 11;
                    Turn(120, turns);
                    Turn(-120, turns - 1);
                    Assert.True(Math.Abs(Far() / start - 1) < 1e-6, $"{at}: in and out again comes back to {Far():F0} AU");
                }
            }
    });

    /// <summary>The bar is as high at every event, though the name of the latest one is bold and so wider: otherwise the view would jump.</summary>
    [Fact]
    public void TheBarKeepsItsHeight() => TestWindow.Run(() =>
    {
        foreach (var (width, height, maximized) in Sizes)
            foreach (var m in MissionCatalog.All)
            {
                using var w = Started(m, width, height, maximized);
                var heights = new List<double>();
                foreach (var e in m.Events)
                {
                    w.Vm.Missions.GoToEventCommand.Execute(e);
                    w.Layout();
                    heights.Add(w.Find<MissionBar>().ActualHeight);
                }
                Assert.True(heights.Max() - heights.Min() < 0.01, $"{width}x{height}, {m.Name}: {string.Join(", ", heights)}");
            }
    });

    /// <summary>The room that the whole path leaves at the top is at least as high as the tallest message, at every width, and not much higher.</summary>
    [Fact]
    public void TheRoomForMessagesIsEnough() => TestWindow.Run(() =>
    {
        var vm = TestApp.ViewModel(out _).Missions;
        var view = new MissionMessage { DataContext = vm, Margin = new Thickness(8) };
        var messages = MissionCatalog.All.SelectMany(m => m.Events.Select(MissionMessages.For)
            .Concat(Coming(m))
            .Append(MissionMessages.Hidden(m, m.Main, MissionState.BeforeLaunch)).Append(MissionMessages.Hidden(m, m.Main, MissionState.AfterEnd))).ToList();
        var tianwen = MissionCatalog.All.Single(m => m.Id == "tianwen-1");
        messages.AddRange([MissionMessages.StoppedAfterLanding(GroundFacts.For("499"), true), MissionMessages.StoppedAfterLanding(GroundFacts.For("499"), false),
            MissionMessages.Hidden(tianwen, tianwen.Main, MissionState.InOrbit)]);
        for (int width = 370; width <= 1400; width += width < 620 ? 5 : 60)
        {
            double tallest = 0;
            var tooTall = new List<string>();
            foreach (var message in messages)
            {
                vm.Message = message;
                TestWindow.Pump(DispatcherPriority.DataBind);
                for (int k = 0; k < 2; k++)
                {
                    view.Measure(new Size(width, double.PositiveInfinity));
                    view.Arrange(new Rect(view.DesiredSize));
                    view.UpdateLayout();
                }
                tallest = Math.Max(tallest, view.DesiredSize.Height);
                if (view.DesiredSize.Height > RideCamera.MessageHeight(width)) tooTall.Add(message.Text);
            }
            Assert.True(tallest <= RideCamera.MessageHeight(width) && tallest > RideCamera.MessageHeight(width) - 45,
                $"{width} wide: {tallest}, {RideCamera.MessageHeight(width)} kept free. Too tall: {string.Join(" | ", tooTall)}");
        }
    });

    /// <summary>The marks are evenly spaced, and differ by shape and not only by color: an open ring, a filled ring, and a larger one for the last event.</summary>
    [Fact]
    public void TheMarksAreEvenlySpacedAndTellThemselvesApartByShape() => TestWindow.Run(() =>
    {
        foreach (var (width, height) in new[] { (1536, 816), (1000, 640) })
        {
            using var w = Started(Voyager1, width, height, width > 1000);
            w.Vm.Missions.GoToEventCommand.Execute(Voyager1.Events[3]);
            w.Seconds(0.1);
            var marks = TestWindow.Visible<Button>(w.Find<MissionBar>()).Where(b => b.DataContext is ViewModels.MissionEventItem)
                .Select(b => TestWindow.Visible<System.Windows.Shapes.Ellipse>(b).ToList()).ToList();
            Assert.Equal([2, 2, 2, 2, 1, 1, 1, 1], marks.Select(m => m.Count)); // the second one fills the ring
            Assert.Equal([14, 14, 14, 26, 14, 14, 14, 14], marks.Select(m => m[0].ActualWidth));
            var at = marks.Select(m => w.Bounds(m[0]) is var r ? r.Left + r.Width / 2 : 0).ToList();
            var steps = at.Zip(at.Skip(1), (a, b) => b - a).ToList();
            Assert.True(steps.Max() - steps.Min() < 1.5, string.Join(", ", steps));
            Assert.True(steps.Min() >= 40); // room to click
        }
    });

    // ------------------------------------------------------------------ the keyboard

    [Theory]
    [InlineData(Key.Space)]
    [InlineData(Key.Enter)]
    public void SpaceAndEnterPressTheMissionButtonWithTheFocus(Key key) => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        var missions = w.Vm.Missions;
        Tabs(w).SelectedIndex = 1;
        w.Layout();
        w.Button("Voyager 1, NASA, launched 1977").Focus();
        w.Press(key);
        Assert.Same(Voyager1, missions.Current);
        Assert.True(w.Vm.Clock.IsRunning);

        // Now the view has the focus: Space pauses, and does not start the mission again.
        Assert.Same(w.Viewport, Keyboard.FocusedElement);
        w.Press(Key.Space);
        Assert.False(w.Vm.Clock.IsRunning);
        w.Button("Voyager 1, NASA, launched 1977, showing now").Focus();
        w.Press(key);
        Assert.Same(w.Viewport, Keyboard.FocusedElement);

        w.Button("Saturn, November 12, 1980 UTC, still to come").Focus();
        w.Press(key);
        Assert.Equal(4, missions.EventIndex);
        Assert.Equal("Saturn, November 12, 1980 UTC, the latest event reached", TestWindow.NameOf((UIElement)Keyboard.FocusedElement));
        w.Button("Next event").Focus();
        w.Press(key);
        Assert.Equal(5, missions.EventIndex);
        w.Button("Whole path").Focus();
        w.Press(key);
        Assert.True(missions.IsWholePath);

        // These go away when pressed. Then the view has the focus, and Space plays.
        w.Button("Close the message").Focus();
        w.Press(key);
        Assert.Null(missions.Message);
        Assert.Same(w.Viewport, Keyboard.FocusedElement);
        Assert.False(w.Vm.Clock.IsRunning);
        w.Press(Key.Space);
        Assert.True(w.Vm.Clock.IsRunning);
        w.Vm.SelectedBody = w.Vm.System!.Find("Saturn");
        w.Layout();
        w.Button("Back to Voyager 1").Focus();
        w.Press(key);
        Assert.True(w.Vm.IsCraftSelected);
        w.Button("Leave mission").Focus();
        w.Press(key);
        Assert.False(missions.IsOn);
        Assert.Same(w.Viewport, Keyboard.FocusedElement);
    });

    /// <summary>After a click with the mouse, Space plays and pauses: it does not start the mission again or go on to another event.</summary>
    [Fact]
    public void AfterAClickSpacePlaysAndPauses() => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        Tabs(w).SelectedIndex = 1;
        w.Layout();
        w.Click(w.Button("Voyager 1, NASA, launched 1977"));
        Assert.True(w.Vm.Clock.IsRunning);
        w.Press(Key.Space);
        Assert.False(w.Vm.Clock.IsRunning);
        w.Click(w.Button("Next event"));
        Assert.Equal(1, w.Vm.Missions.EventIndex);
        w.Press(Key.Space);
        Assert.Equal((1, true), (w.Vm.Missions.EventIndex, w.Vm.Clock.IsRunning));
    });

    [Fact]
    public void SpaceElsewhereStillPlaysAndPauses() => TestWindow.Run(() =>
    {
        using var w = Started(Voyager1);
        Tabs(w).SelectedIndex = 0;
        w.Layout();
        var explore = (ScrollViewer)((TabItem)Tabs(w).Items[0]).Content;
        foreach (var element in new UIElement[] { w.Viewport, TestWindow.Visible<CheckBox>(explore).First(), w.Button("Now"), w.Button("Jupiter"), (TabItem)Tabs(w).Items[0] })
        {
            bool running = w.Vm.Clock.IsRunning;
            Assert.True(element.Focus());
            w.Press(Key.Space);
            Assert.Equal(!running, w.Vm.Clock.IsRunning);
        }
        Assert.True(w.Vm.Display.ShowDwarfPlanets);
        Tabs(w).SelectedIndex = 1;
        w.Layout();
        bool was = w.Vm.Clock.IsRunning;
        TestWindow.Visible<TextBox>(w.Find<MissionsPanel>()).Single().Focus();
        w.Press(Key.Space);
        Assert.Equal(was, w.Vm.Clock.IsRunning); // typed into the box
    });

    [Fact]
    public void CtrlArrowsStepThroughTheEventsAndEscapeClosesTheMessage() => TestWindow.Run(() =>
    {
        using var w = Started(Voyager2);
        w.Viewport.Focus();
        w.PressCtrl(Key.Right);
        w.PressCtrl(Key.Right);
        Assert.Equal(2, w.Vm.Missions.EventIndex);
        w.PressCtrl(Key.Left);
        Assert.Equal(1, w.Vm.Missions.EventIndex);
        Assert.True(w.Window.Shortcuts.Press(Key.Right, ModifierKeys.Control, isRepeat: true)); // held down
        Assert.Equal(1, w.Vm.Missions.EventIndex);
        w.Press(Key.Escape);
        Assert.Null(w.Vm.Missions.Message);
        Assert.False(w.Window.Shortcuts.Press(Key.Escape, ModifierKeys.None, false)); // nothing to close: for others
    });

    [Fact]
    public void WhatTheKeysMean() => TestWindow.Run(() =>
    {
        static Shortcut For(Key key, ModifierKeys modifiers, object? focused, bool on = true, bool message = true, bool popup = false) =>
            KeyboardShortcuts.For(key, modifiers, focused, on, message, popup);
        var (none, ctrl) = (ModifierKeys.None, ModifierKeys.Control);
        Assert.Equal(Shortcut.PreviousEvent, For(Key.Left, ctrl, null));
        Assert.Equal(Shortcut.NextEvent, For(Key.Right, ctrl, new Button()));
        Assert.Equal(Shortcut.NextEvent, For(Key.Right, ctrl, new ComboBox()));
        Assert.Equal(Shortcut.None, For(Key.Right, none, null)); // turns the view
        Assert.Equal(Shortcut.None, For(Key.Right, ctrl, null, on: false));
        Assert.Equal(Shortcut.None, For(Key.Left, ctrl, new TextBox())); // moves by a word
        Assert.Equal(Shortcut.CloseMessage, For(Key.Escape, none, new TextBox()));
        Assert.Equal(Shortcut.None, For(Key.Escape, none, null, message: false));
        Assert.Equal(Shortcut.None, For(Key.Escape, none, new ComboBoxItem(), popup: true)); // closes the open list first
        Assert.Equal(Shortcut.None, For(Key.Right, ctrl, new ComboBoxItem(), popup: true));
        foreach (bool on in new[] { false, true }) // as before the missions
        {
            Assert.Equal((Shortcut.PlayPause, Shortcut.Overview, Shortcut.CenterOnSelected),
                (For(Key.Space, none, new Button(), on), For(Key.Home, none, null, on), For(Key.F, none, null, on)));
            foreach (var typing in new object[] { new TextBox(), new ComboBox { IsEditable = true }, new DatePicker() })
                Assert.All(new[] { Key.Space, Key.Home, Key.F }, k => Assert.Equal(Shortcut.None, For(k, none, typing, on)));
            // A closed list of choices has no use for Space, so it plays. The others choose in it.
            Assert.Equal((Shortcut.PlayPause, Shortcut.None, Shortcut.None), (For(Key.Space, none, new ComboBox(), on), For(Key.Home, none, new ComboBox(), on), For(Key.F, none, new ComboBox(), on)));
            Assert.Equal(Shortcut.None, For(Key.Space, none, new ComboBoxItem(), on, popup: true)); // an open one
        }
    });

    [Fact]
    public void TheTabKeyGoesFromLeftToRight() => TestWindow.Run(() =>
    {
        using var w = Started(Voyager1);
        var order = new List<UIElement>();
        TestWindow.Visible<TextBox>(w.Root).First().Focus(); // the date
        for (int k = 0; k < 200; k++)
        {
            var at = (UIElement)Keyboard.FocusedElement;
            if (order.Contains(at)) break;
            order.Add(at);
            at.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        }
        var names = order.Select(TestWindow.NameOf).ToList();
        int first = names.IndexOf("Speed");
        // The Moon is listed first, then Mars, each in order of launch, and then the Pioneers and the Voyagers.
        Assert.Equal(["Speed", "Missions", "Find a mission", .. MissionCatalog.All.Where(m => m.Group == "The Moon").Select(m => $"{m.Name}, {m.FlownBy}"), "Mariner 4, NASA, launched 1964", "Viking 1, NASA, launched 1975", "Viking 2, NASA, launched 1975", "Mars Pathfinder, NASA, launched 1996", "Spirit, NASA, launched 2003", "Opportunity, NASA, launched 2003",
            "Phoenix, NASA, launched 2007", "Curiosity, NASA, launched 2011", "InSight, NASA, launched 2018", "Tianwen-1, China (CNSA), launched 2020",
            "Perseverance, NASA, launched 2020", "Pioneer 10, NASA, launched 1972", "Pioneer 11, NASA, launched 1973", "Voyager 1, NASA, launched 1977, showing now",
            "Voyager 2, NASA, launched 1977"], names.Skip(first).Take(18 + MissionCatalog.All.Count(m => m.Group == "The Moon")));
        int close = names.IndexOf("Close the message");
        Assert.True(close > first + 14);
        Assert.Equal(["Close the message", .. Voyager1.Events.Select((e, k) => $"{e.Name}, {e.DateText}, {(k == 0 ? "the latest event reached" : "still to come")}"),
            "Next event", "Ride along, on", "Whole path", "Leave mission"], names.Skip(close));
        Assert.Equal(1, Tabs(w).SelectedIndex); // going past the tabs does not change them

        ((TabItem)Tabs(w).Items[1]).Focus();
        w.Press(Key.Left);
        Assert.Equal(0, Tabs(w).SelectedIndex);
        w.Press(Key.Right);
        Assert.Equal(1, Tabs(w).SelectedIndex);
    });

    /// <summary>
    /// When a button has nothing more to do, the focus goes to its neighbor and is not lost. Each press goes on by one event, with the focus kept on Next
    /// event until the last. The key is Enter: WPF's buttons take Space only while the computer's real left mouse button is up and the mouse is not captured
    /// (ButtonBase.OnKeyDown and OnKeyUp), so during a long run a hand on the mouse lost presses here (5 of 7). Space on these buttons is pressed in
    /// <see cref="SpaceAndEnterPressTheMissionButtonWithTheFocus"/>.
    /// </summary>
    [Fact]
    public void AtTheLastEventTheFocusGoesToPrevious() => TestWindow.Run(() =>
    {
        using var w = Started(Voyager2);
        var next = w.Button("Next event");
        next.Focus();
        for (int k = 1; k < Voyager2.Events.Count; k++)
        {
            Assert.Same(next, Keyboard.FocusedElement);
            w.Press(Key.Enter);
            Assert.Equal(k, w.Vm.Missions.EventIndex);
        }
        Assert.Equal(Voyager2.Events.Count - 1, w.Vm.Missions.EventIndex);
        Assert.False(next.IsEnabled);
        Assert.Same(w.Button("Previous event"), Keyboard.FocusedElement);
    });

    /// <summary>A yellow ring, at least 2 wide, shows around every control of the missions that has the focus, and only then.</summary>
    [Fact]
    public void TheFocusCanBeSeenOnEveryNewControl() => TestWindow.Run(() =>
    {
        using var w = Started(Voyager1);
        w.Vm.Missions.GoToEventCommand.Execute(Voyager1.Events[1]);
        w.Seconds(0.1);
        var accent = ((SolidColorBrush)Application.Current.Resources["AccentBrush"]).Color;
        var controls = MissionParts(w).SelectMany(p => p is UserControl ? TestWindow.Visible<Control>(p).Where(c => c is Button or TextBox) : [(Control)p]).ToList();
        Assert.Equal(2 + 1 + MissionCatalog.All.Count + 1 + 8 + 2 + 4, controls.Count); // tabs, box, missions, close, events, previous and next, four in the panel (Io has a close-up)
        foreach (var control in controls)
        {
            Border Ring() => (Border)VisualTreeHelper.GetChild(control, 0);
            Color Shown() => ((SolidColorBrush)Ring().BorderBrush).Color;
            w.Viewport.Focus();
            Assert.NotEqual(accent, Shown());
            Assert.True(control.Focus());
            Assert.Equal(accent, Shown());
            Assert.True(Ring().BorderThickness.Left >= 2);
        }
    });

    /// <summary>Page Down reaches the facts below the edge, with the focus on a button of the panel.</summary>
    [Fact]
    public void ThePanelScrollsFromTheKeyboard() => TestWindow.Run(() =>
    {
        using var w = Started(Voyager1, 1000, 640, false);
        var panel = w.Find<CraftPanel>();
        DependencyObject at = panel;
        while (at is not ScrollViewer) at = VisualTreeHelper.GetParent(at);
        var scroll = (ScrollViewer)at;
        Assert.True(scroll.ScrollableHeight > 0);
        w.Button("Leave mission").Focus();
        w.Press(Key.PageDown);
        Assert.True(scroll.VerticalOffset > 0);
    });

    // ------------------------------------------------------------------ the list of ten and the panel of a lander

    /// <summary>
    /// When the clock stops by itself the view takes the keyboard from a mission button, which would press itself on Space; then Space plays. A box
    /// that is typed in keeps it: the rest of the typing would be shortcuts. Play and Pause have names.
    /// </summary>
    [Fact]
    public void AfterTheStopTheSpaceBarPlays() => TestWindow.Run(() =>
    {
        var spirit = MissionCatalog.All.Single(m => m.Id == "spirit");
        using var w = Started(spirit);
        Assert.Equal("Play", TestWindow.NameOf(w.Button("Play")));
        w.Vm.Clock.Utc = spirit.Landing!.TouchdownUtc.AddMinutes(-30);
        w.Button("Next event").Focus();
        w.Vm.Clock.IsRunning = true;
        Assert.Equal("Pause", TestWindow.NameOf(w.Button("Pause")));
        for (int k = 0; k < 4800 && w.Vm.Clock.IsRunning; k++) w.Vm.Clock.Advance(TimeSpan.FromSeconds(0.25));
        TestWindow.Pump(DispatcherPriority.Input);
        Assert.False(w.Vm.Clock.IsRunning);
        Assert.Same(w.Viewport, Keyboard.FocusedElement);
        w.Press(Key.Space);
        Assert.True(w.Vm.Clock.IsRunning);
    });

    /// <summary>After Auto is chosen the closed Speed box keeps the keyboard, and Space plays from there, as the message of the stop says.</summary>
    [Fact]
    public void SpacePlaysFromTheClosedSpeedBox() => TestWindow.Run(() =>
    {
        using var w = Started(Voyager1);
        w.Vm.Clock.IsRunning = false;
        var box = w.Named<ComboBox>("SpeedBox");
        Assert.True(box.Focus());
        w.Press(Key.Space);
        Assert.True(w.Vm.Clock.IsRunning);
        Assert.False(box.IsDropDownOpen);
        Assert.Same(box, Keyboard.FocusedElement);
        w.Press(Key.Space);
        Assert.False(w.Vm.Clock.IsRunning);
    });

    /// <summary>The stop leaves the keyboard where text is typed or a choice made: the two search boxes, the date, the time and the speed box.</summary>
    [Fact]
    public void TheStopLeavesTheKeyboardInABoxThatIsTypedIn() => TestWindow.Run(() =>
    {
        var spirit = MissionCatalog.All.Single(m => m.Id == "spirit");
        using var w = Started(spirit);
        foreach (int tab in new[] { 1, 0 })
        {
            Tabs(w).SelectedIndex = tab;
            w.Layout();
            var boxes = new List<UIElement>();
            boxes.Add(TestWindow.Visible<TextBox>(Tabs(w)).First()); // "Find a mission", or "Find an object" on the other tab
            boxes.Add(w.Named<TextBox>("TimeBox"));
            boxes.Add(TestWindow.Visible<TextBox>(TestWindow.Visible<DatePicker>(w.Root).Single()).Single()); // the date
            boxes.Add(w.Named<ComboBox>("SpeedBox"));
            foreach (var box in boxes)
            {
                w.Vm.Clock.Utc = spirit.Landing!.TouchdownUtc.AddMinutes(-30);
                w.Vm.Missions.SpeedChoice = TimeRate.Auto;
                w.Vm.Clock.IsRunning = true;
                Assert.True(box.Focus(), "can not focus " + box.GetType().Name + " on tab " + tab);
                for (int k = 0; k < 4800 && w.Vm.Clock.IsRunning; k++) w.Vm.Clock.Advance(TimeSpan.FromSeconds(0.25));
                TestWindow.Pump(DispatcherPriority.Input);
                Assert.False(w.Vm.Clock.IsRunning);
                Assert.True(box.IsKeyboardFocusWithin, TestWindow.NameOf(box) + " lost the keyboard to " + Keyboard.FocusedElement);
            }
        }
    });

    private static ScrollViewer ScrollOf(DependencyObject inside)
    {
        DependencyObject? at = inside;
        while (at is not ScrollViewer) at = VisualTreeHelper.GetParent(at) ?? throw new InvalidOperationException("No scroll viewer around it.");
        return (ScrollViewer)at;
    }

    /// <summary>
    /// Every mission in the smallest window: the list scrolls, the search box is at the top, the key at the bottom, the keyboard reaches every mission, and no word of the
    /// list is cut off.
    /// </summary>
    [Fact]
    public void TheListScrollsAndEverythingInItCanBeReached() => TestWindow.Run(() =>
    {
        foreach (var (width, height, maximized) in new[] { (1000, 640, false), (1536, 816, true) })
        {
            using var w = new TestWindow(width, height, maximized).Load();
            Tabs(w).SelectedIndex = 1;
            w.Layout();
            var panel = w.Find<MissionsPanel>();
            var scroll = TestWindow.Visible<ScrollViewer>(panel).First();
            var port = w.Bounds(scroll);
            var buttons = TestWindow.Visible<Button>(panel).ToList();
            Assert.Equal(MissionCatalog.All.Count, buttons.Count);
            string at = $"{width}x{height}";
            Assert.True(w.Bounds((TextBox)panel.FindName("FindBox")).Top >= port.Top - 0.5, at);
            Assert.Equal(Visibility.Collapsed, scroll.ComputedHorizontalScrollBarVisibility);
            if (width == 1000) Assert.True(scroll.ScrollableHeight > 0, at); // they do not all fit

            // The names, in the order of the list: the Moon first, then Mars, then the outer planets, each in order of launch. (Voyager 1 comes before Voyager 2, as is usual,
            // though it left 16 days later.)
            Assert.Equal([.. MissionCatalog.All.Where(m => m.Group == "The Moon").Select(m => $"{m.Name}, {m.FlownBy}"), "Mariner 4, NASA, launched 1964", "Viking 1, NASA, launched 1975", "Viking 2, NASA, launched 1975", "Mars Pathfinder, NASA, launched 1996", "Spirit, NASA, launched 2003", "Opportunity, NASA, launched 2003", "Phoenix, NASA, launched 2007",
                "Curiosity, NASA, launched 2011", "InSight, NASA, launched 2018", "Tianwen-1, China (CNSA), launched 2020", "Perseverance, NASA, launched 2020",
                "Pioneer 10, NASA, launched 1972", "Pioneer 11, NASA, launched 1973", "Voyager 1, NASA, launched 1977", "Voyager 2, NASA, launched 1977",
                "Galileo, NASA, launched 1989", "Cassini–Huygens, NASA, ESA and Italy (ASI), launched 1997", "New Horizons, NASA, launched 2006", "Juno, NASA, launched 2011",
                "NEAR Shoemaker, NASA, launched 1996", "Rosetta and Philae, ESA, launched 2004", "Dawn, NASA, launched 2007", "Hayabusa2, Japan (JAXA), launched 2014", "OSIRIS-REx, NASA, launched 2016", "Mariner 2, NASA, launched 1962", "Venera 7, USSR, launched 1970", "Venera 9, USSR, launched 1975", "Venera 10, USSR, launched 1975", "Venera 13, USSR, launched 1981", "Venera 14, USSR, launched 1981", "Vega 1, USSR, launched 1984", "Vega 2, USSR, launched 1984", "Magellan, NASA, launched 1989", "MESSENGER, NASA, launched 2004", "Akatsuki, Japan (JAXA), launched 2010", "BepiColombo, ESA and Japan (JAXA), launched 2018"], buttons.Select(TestWindow.NameOf));
            Assert.Equal(["Mars", "Outer planets", "Asteroids and comets", "Mercury and Venus"], TestWindow.Texts(panel).Where(t => t is "Mars" or "Outer planets" or "Asteroids and comets" or "Mercury and Venus"));

            // Tab goes from the search box through the missions in that order, and each one that has the focus is in view.
            ((TextBox)panel.FindName("FindBox")).Focus();
            var visited = new List<string>();
            for (int k = 0; k < buttons.Count; k++)
            {
                ((UIElement)Keyboard.FocusedElement).MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                w.Layout();
                var focused = (Button)Keyboard.FocusedElement;
                visited.Add(TestWindow.NameOf(focused));
                var bounds = w.Bounds(focused);
                Assert.True(port.Contains(Rect.Inflate(bounds, -0.5, -0.5)), $"{at}: {visited[^1]} is at {bounds}, the list shows {port}");
                foreach (var text in TestWindow.Visible<TextBlock>(focused))
                {
                    AssertWhole(text, $"{at}: {text.Text}");
                    Assert.True(port.Contains(Rect.Inflate(w.Bounds(text), -0.5, -0.5)), $"{at}: \"{text.Text}\" is at {w.Bounds(text)}, the list shows {port}");
                }
            }
            Assert.Equal(buttons.Select(TestWindow.NameOf), visited);

            // At the very end the key is in view, with its two lines.
            scroll.ScrollToEnd();
            w.Layout();
            foreach (var line in new[] { "The spacecraft's path", "Tracked", "Not tracked" })
            {
                var text = TestWindow.Visible<TextBlock>(panel).Single(t => t.Text == line);
                var bounds = w.Bounds(text);
                Assert.True(bounds.Top >= port.Top - 0.5 && bounds.Bottom <= port.Bottom + 0.5, $"{at}: \"{line}\" is at {bounds}, the list shows {port}");
                AssertWhole(text, $"{at}: {line}");
            }
        }
    });

    /// <summary>
    /// At the two sizes that matter the buttons and the first facts of the panel are in view without scrolling, and none of its words are cut off, for
    /// each state of a lander (coming down, on the ground, in orbit) and for a Voyager at Io, which has the fourth button.
    /// </summary>
    [Fact]
    public void TheButtonsAndTheFirstFactsAreInViewWithoutScrolling() => TestWindow.Run(() =>
    {
        foreach (var (width, height, maximized) in new[] { (1000, 640, false), (1536, 816, true) })
            foreach (var m in MissionCatalog.All.Where(m => m.Landing is not null).Append(Voyager1))
            {
                using var w = Started(m, width, height, maximized);
                var dates = new List<(string, DateTime)>();
                if (m.Landing is { } site)
                {
                    dates.Add(("coming down", m.Events.SingleOrDefault(e => e.Name == "Entering the atmosphere")?.Utc.AddSeconds(60) ?? site.TouchdownUtc.AddHours(-1)));
                    dates.Add(("on the ground", site.TouchdownUtc.AddHours(2)));
                    if (m.Id == "tianwen-1") dates.Add(("in orbit", Utc(2021, 3, 20)));
                }
                else dates.Add(("at Io", Named(m, "Io").Utc));
                foreach (var (what, utc) in dates)
                {
                    w.Vm.Clock.Utc = utc;
                    w.Seconds(0.1);
                    var panel = w.Find<CraftPanel>();
                    var scroll = ScrollOf(panel);
                    var port = w.Bounds(scroll);
                    string at = $"{width}x{height}, {m.Name} {what}";
                    Assert.Equal(0, scroll.VerticalOffset);
                    foreach (var button in TestWindow.Visible<Button>(panel))
                    {
                        var bounds = w.Bounds(button);
                        Assert.True(bounds.Bottom <= port.Bottom + 0.5 && bounds.Top >= port.Top - 0.5, $"{at}: the button {TestWindow.NameOf(button)} is at {bounds}, the panel shows {port}");
                    }
                    var texts = TestWindow.Visible<TextBlock>(panel).ToList();
                    foreach (var (label, value) in w.Vm.InfoRows.Take(3).Select(r => (r.Label, r.Value)))
                        foreach (var shown in new[] { label, value })
                        {
                            var text = texts.First(t => t.Text == shown);
                            var bounds = w.Bounds(text);
                            Assert.True(bounds.Bottom <= port.Bottom + 0.5, $"{at}: \"{shown}\" is at {bounds}, the panel shows {port}");
                            AssertWhole(text, $"{at}: {shown}");
                        }
                }
            }
    });

    // ------------------------------------------------------------------ screen readers

    [Fact]
    public void EveryNewControlHasANameAndTheMessageIsAPoliteLiveRegion() => TestWindow.Run(() =>
    {
        using var w = Started(Voyager1);
        Assert.All(MissionParts(w).SelectMany(p => TestWindow.Visible<Control>(p).Where(c => c is Button or TextBox)), c => Assert.Matches("^[A-Z][A-Za-z0-9 ,'()–-]+$", TestWindow.NameOf(c))); // the en dash of Cassini–Huygens

        var message = w.Find<MissionMessage>();
        var peer = UIElementAutomationPeer.CreatePeerForElement(message);
        Assert.Equal(AutomationLiveSetting.Polite, peer.GetLiveSetting());
        Assert.Equal($"Launch. September 5, 1977 UTC. {Voyager1.Events[0].Message}", peer.GetName());
        w.Vm.Missions.NextEventCommand.Execute(null);
        TestWindow.Pump(DispatcherPriority.Loaded);
        Assert.StartsWith("Jupiter. March 5, 1979 UTC. Voyager 1 passes Jupiter", peer.GetName());
        w.Vm.Clock.Utc = Utc(1960);
        Assert.StartsWith("Before the path starts. Voyager 1 is not shown", peer.GetName());
    });

    // ------------------------------------------------------------------ Cassini and Huygens: the two craft buttons

    private static readonly Mission CassiniHuygens = MissionCatalog.All.Single(m => m.Id == "cassini-huygens");
    private static readonly MissionCraft Cassini = CassiniHuygens.CraftFor("cassini"), Huygens = CassiniHuygens.CraftFor("huygens");
    private static readonly DateTime Touchdown = LandingSites.Huygens.TouchdownUtc;
    private const string RidesOnCassini = "Huygens rides on Cassini until December 25, 2004.";

    /// <summary>The names of the controls in the order the Tab key takes, from the date box round to where it started.</summary>
    private static List<string> TabOrder()
    {
        var order = new List<UIElement>();
        for (int k = 0; k < 400; k++) // every mission in the list is a stop; it ends at the first one met again
        {
            var at = (UIElement)Keyboard.FocusedElement;
            if (order.Contains(at)) break;
            order.Add(at);
            at.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        }
        return order.Select(TestWindow.NameOf).ToList();
    }

    /// <summary>
    /// The buttons "Cassini" and "Huygens" at the top of the panel: in the order of the Tab key, pressed with Space and Enter, the followed one with a check
    /// mark, the focus ring on each, spoken names, and Huygens greyed and passed by while Cassini carries it, with the reason beside it in words.
    /// </summary>
    [Fact]
    public void TheCraftButtonsWorkFromTheKeyboard() => TestWindow.Run(() =>
    {
        using var w = Started(CassiniHuygens);
        var missions = w.Vm.Missions;
        var panel = w.Find<CraftPanel>();
        Assert.Equal(["NASA, ESA and Italy (ASI), launched 1997", "✓ Cassini", "Huygens", RidesOnCassini, "✓ Ride along", "Whole path", "Leave mission"],
            TestWindow.Texts(panel).Take(7));
        var greyed = w.Button("Huygens, rides on Cassini until December 25, 2004");
        Assert.False(greyed.IsEnabled);
        Assert.Equal(FontWeights.SemiBold, w.Button("Cassini, followed").FontWeight);

        TestWindow.Visible<TextBox>(w.Root).First().Focus(); // the date
        var names = TabOrder();
        int next = names.IndexOf("Next event");
        Assert.Equal(["Next event", "Cassini, followed", "Ride along, on", "Whole path", "Leave mission"], names.Skip(next));

        // Both can be followed from the separation on.
        w.Vm.Clock.Utc = Utc(2005);
        w.Seconds(0.1);
        Assert.DoesNotContain(RidesOnCassini, TestWindow.Texts(panel));
        TestWindow.Visible<TextBox>(w.Root).First().Focus();
        names = TabOrder();
        Assert.Equal(["Next event", "Cassini, followed", "Huygens", "Ride along, on", "Whole path", "Leave mission"], names.Skip(names.IndexOf("Next event")));
        foreach (var name in new[] { "Cassini, followed", "Huygens" })
            Assert.Matches("^[A-Z][A-Za-z0-9 ,'()–-]+$", name);

        var accent = ((SolidColorBrush)Application.Current.Resources["AccentBrush"]).Color;
        foreach (var (key, from, to) in new[] { (Key.Space, "Huygens", Huygens), (Key.Enter, "Cassini", Cassini) })
        {
            var button = w.Button(from);
            Assert.True(button.Focus());
            Assert.Equal(accent, ((SolidColorBrush)((Border)VisualTreeHelper.GetChild(button, 0)).BorderBrush).Color);
            w.Press(key);
            Assert.True(missions.Session.Following == to, $"{key} on {from}");
            Assert.Equal((to.Name, to.Name), (missions.Craft!.Name, w.Vm.SelectedTitle));
            Assert.Equal($"{to.Name}, followed", TestWindow.NameOf((UIElement)Keyboard.FocusedElement)); // the focus stays on it
            Assert.Contains($"✓ {to.Name}", TestWindow.Texts(w.Find<CraftPanel>()));
            Assert.Equal(FontWeights.SemiBold, button.FontWeight);
            w.Seconds(2);
            Assert.Same(missions.Craft, w.Controller.Center); // the view has gone to it
            Assert.Same(missions.Craft, w.Controller.System!.Craft);
        }

        // Following Huygens with its button in focus, back to before the separation: the view gives way to Cassini, and so does the focus.
        w.Click(w.Button("Huygens"));
        w.Button("Huygens, followed").Focus();
        w.Vm.Clock.Utc = Utc(2004, 6);
        w.Seconds(0.1);
        Assert.Equal("Cassini", missions.Craft!.Name);
        Assert.Equal("Cassini, followed", TestWindow.NameOf((UIElement)Keyboard.FocusedElement));
        Assert.Contains(RidesOnCassini, TestWindow.Texts(w.Find<CraftPanel>()));
    });

    /// <summary>The mark of an event on the bar, as the mouse finds it.</summary>
    private static Button Mark(TestWindow w, string name) =>
        TestWindow.Visible<Button>(w.Find<MissionBar>()).Single(b => b.DataContext is ViewModels.MissionEventItem item && item.Event == Named(CassiniHuygens, name));

    /// <summary>HelixToolkit's own way to turn the view, as its mouse handler does for each move of the mouse: about the point looked at, half a degree a pixel.</summary>
    private static void HelixDrag(TestWindow w, double right, double down)
    {
        var controller = w.Viewport.CameraController!;
        var handler = controller.GetType().GetField("rotateHandler", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(controller)!;
        var camera = (PerspectiveCamera)w.Viewport.Camera!;
        handler.GetType().GetMethod("RotateTurntable")!.Invoke(handler, [new Vector(right, down), camera.Position + camera.LookDirection]);
    }

    /// <summary>The line from the eye to the followed craft goes through a planet: the app hides the marker and the name there.</summary>
    private static bool BehindAPlanet(TestWindow w)
    {
        const double AuKm = 149_597_870.7;
        var p = w.Viewport.Camera!.Position;
        var eye = w.Controller.Center!.Position + new AstroCore.Astronomy.Vector3d(p.X, p.Y, p.Z);
        var to = w.Vm.Missions.Craft!.Position - eye;
        return w.Vm.System!.MajorBodies.Any(b =>
        {
            var from = b.Position - eye;
            double along = AstroCore.Astronomy.Vector3d.Dot(from, to) / (to.Length * to.Length);
            return along is > 0 and < 1 && (from - to * along).Length * AuKm < b.RadiusKm;
        });
    }

    /// <summary>How far the camera is from Huygens and above Titan's ground (a sphere of 2,575 km), in km, and how far from looking at the craft, in degrees.</summary>
    private static (double FromCraft, double Height, double Aside) Seen(TestWindow w)
    {
        const double AuKm = 149_597_870.7;
        var camera = (PerspectiveCamera)w.Viewport.Camera!;
        var craft = w.Vm.Missions.Craft!;
        var at = new AstroCore.Astronomy.Vector3d(camera.Position.X, camera.Position.Y, camera.Position.Z);
        double height = (at + craft.Position - w.Vm.System!.Find("Titan")!.Position).Length * AuKm - 2575;
        return (at.Length * AuKm, height, Vector3D.AngleBetween(camera.LookDirection, -(Vector3D)camera.Position));
    }

    /// <summary>
    /// Cassini–Huygens with the real input, in the hidden window (Task 6): started with the keyboard and with the mouse; Huygens followed by clicking its event's
    /// mark and back to Cassini by its button; a drag and the wheel during the descent; a date typed into the date box; running backwards over the separation
    /// with the button; and leaving from Huygens on the ground.
    /// </summary>
    [Fact]
    public void CassiniHuygensWithTheMouseAndTheKeyboard() => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        var missions = w.Vm.Missions;
        Tabs(w).SelectedIndex = 1;
        w.Layout();
        const string start = "Cassini–Huygens, NASA, ESA and Italy (ASI), launched 1997";

        // Started with the keyboard, left, and started with the mouse.
        w.Button(start).Focus();
        w.Press(Key.Enter);
        Assert.Same(CassiniHuygens, missions.Current);
        Assert.True(w.Vm.Clock.IsRunning);
        Assert.Equal("Cassini", missions.Craft!.Name);
        w.Click(w.Button("Leave mission"));
        w.Seconds(1);
        Assert.False(missions.IsOn);
        w.Click(w.Button(start));
        Assert.Same(CassiniHuygens, missions.Current);
        Assert.True(w.Vm.Clock.IsRunning);
        w.Press(Key.Space);
        Assert.False(w.Vm.Clock.IsRunning);
        w.Seconds(2);
        Assert.Same(missions.Craft, w.Controller.Center);

        // An event of Huygens' follows Huygens; the button goes back to Cassini, and the other button to Huygens.
        w.Click(Mark(w, "Separation"));
        w.Seconds(2);
        Assert.Equal(("Huygens", "huygens"), (missions.Craft!.Name, missions.Session.Following!.Id));
        Assert.Same(missions.Craft, w.Controller.Center);
        w.Click(w.Button("Cassini"));
        w.Seconds(2);
        Assert.Equal("Cassini", missions.Craft!.Name);
        Assert.Same(missions.Craft, w.Controller.Center);
        w.Click(w.Button("Huygens"));
        w.Seconds(2);
        Assert.Equal("Huygens", missions.Craft!.Name);

        // A drag during the descent turns the view, which stays on Huygens and above the ground, also while the clock runs.
        w.Click(Mark(w, "Parachute"));
        w.Vm.Clock.Utc = Named(CassiniHuygens, "Parachute").Utc.AddMinutes(30);
        w.Seconds(2);
        Assert.Equal((MissionState.Flying, "Huygens"), (missions.State, missions.Craft!.Name));
        var before = ((PerspectiveCamera)w.Viewport.Camera!).LookDirection;
        w.Controller.Missions.Press();
        for (int k = 0; k < 20; k++)
        {
            w.Controller.Missions.Drag();
            HelixDrag(w, 4, -2);
            w.Controller.Frame(w.Now(1 / 60.0));
            Assert.True(Seen(w).Aside < 0.01 && Seen(w).Height > 45, $"drag {k}: {Seen(w)}");
        }
        w.Controller.Missions.Release();
        double turned = Vector3D.AngleBetween(before, ((PerspectiveCamera)w.Viewport.Camera!).LookDirection);
        Assert.True(turned > 10, $"the drag turned the view {turned:F1} degrees");
        w.Vm.Clock.IsRunning = true;
        for (int k = 0; k < 60; k++)
        {
            w.Controller.Frame(w.Now(1 / 30.0));
            Assert.True(Seen(w).Aside < 0.01 && Seen(w).Height > 45, $"running {k}: {Seen(w)}");
        }
        w.Vm.Clock.IsRunning = false;

        // The wheel comes to 300 km from Huygens near the ground, and no nearer.
        for (int k = 0; k < 200; k++) w.Controller.Wheel(120);
        w.StopAnimations();
        w.Seconds(1);
        Assert.True(Math.Abs(Seen(w).FromCraft - 300) < 1 && Seen(w).Height > 45, $"{Seen(w)}");

        // A date typed in the middle of the 13 years: Cassini on its orbit, seen from Saturn, on the first frame.
        w.Click(w.Button("Cassini"));
        w.Seconds(2);
        var date = new DateTime(2012, 3, 15);
        var box = TestWindow.Visible<TextBox>(TestWindow.Visible<DatePicker>(w.Root).Single()).Single();
        box.Focus();
        box.Text = date.ToString("d", System.Globalization.CultureInfo.CurrentCulture);
        w.Press(Key.Enter);
        w.Controller.Frame(w.Now(1 / 30.0));
        Assert.Equal(date, w.Vm.Clock.Utc.Date);
        Assert.Equal(("Cassini", MissionState.Flying), (missions.Craft!.Name, missions.State));
        Assert.NotNull(w.Controller.CraftMarker);
        Assert.Equal("699", w.Controller.PathSeenFrom);
        w.Seconds(2);
        Assert.Same(missions.Craft, w.Controller.Center);

        // Backwards over the separation with the button: Huygens goes back into Cassini, and the view to Cassini.
        w.Click(Mark(w, "Separation"));
        w.Vm.Clock.Utc = Named(CassiniHuygens, "Separation").Utc.AddMinutes(30);
        w.Seconds(2);
        Assert.Equal("Huygens", missions.Craft!.Name);
        w.Click(TestWindow.Visible<Button>(w.Root).Single(b => b.Command == w.Vm.PlayBackwardCommand));
        Assert.True(w.Vm.Clock.IsRunning && w.Vm.Clock.IsReversed);
        for (int k = 0; k < 30 * 30 && w.Vm.Clock.Utc > Named(CassiniHuygens, "Separation").Utc.AddMinutes(-20); k++) w.Controller.Frame(w.Now(1 / 30.0));
        Assert.True(w.Vm.Clock.Utc < Named(CassiniHuygens, "Separation").Utc, $"{w.Vm.Clock.Utc:u}");
        w.Press(Key.Space);
        w.Seconds(2);
        Assert.Equal("Cassini", missions.Craft!.Name);
        Assert.Same(missions.Craft, w.Controller.Center);
        Assert.Contains(RidesOnCassini, TestWindow.Texts(w.Find<CraftPanel>()));

        // Leaving from Huygens on the ground, with the mouse.
        w.Click(Mark(w, "Landing"));
        w.Seconds(2);
        Assert.Equal(("Huygens", MissionState.Landed), (missions.Craft!.Name, missions.State));
        w.Click(w.Button("Leave mission"));
        w.Seconds(2);
        Assert.False(missions.IsOn);
        Assert.Empty(TestWindow.Visible<MissionBar>(w.Root));
        Assert.Empty(TestWindow.Visible<CraftPanel>(w.Root));
    });

    /// <summary>
    /// After Cassini's end, the button goes back to it from Huygens on Titan: its end note shows, and the view stays on Saturn, where its path ended.
    /// </summary>
    [Fact]
    public void AfterTheEndTheViewOfCassiniStaysOnSaturn() => TestWindow.Run(() =>
    {
        using var w = Started(CassiniHuygens);
        var missions = w.Vm.Missions;
        w.Vm.Clock.Utc = Utc(2018);
        w.Click(w.Button("Huygens"));
        w.Seconds(2);
        Assert.Equal(("Huygens", MissionState.Landed), (missions.Craft!.Name, missions.State));
        w.Click(w.Button("Cassini"));
        w.Seconds(3);
        Assert.Equal((MissionState.AfterEnd, Cassini.EndNote), (missions.State, missions.Message!.Text));
        Assert.Equal(["Close", Cassini.EndNote!], TestWindow.Texts(w.Find<MissionMessage>()));
        var cam = (PerspectiveCamera)w.Viewport.Camera!;
        var proj = new Rendering.Projector(cam, w.Viewport.ActualWidth, w.Viewport.ActualHeight);
        var saturn = w.Vm.System!.Find("Saturn")!.Position - w.Controller.Center!.Position;
        Assert.True(proj.TryProject(new Point3D(saturn.X, saturn.Y, saturn.Z), out var at) && proj.IsOnScreen(at), $"Saturn at {at}");
    });

    /// <summary>
    /// In each state of both craft, at every size down to 1000×640, the buttons, the reason beside Huygens' button and the first facts are in view without
    /// scrolling, and no word of the panel or of the message is cut off or too small. The new messages fit the room that the view keeps for them.
    /// </summary>
    [Fact]
    public void TheCraftPanelFitsInEachState() => TestWindow.Run(() =>
    {
        foreach (var (width, height, maximized) in Sizes)
        {
            using var w = Started(CassiniHuygens, width, height, maximized);
            var missions = w.Vm.Missions;
            var states = new (string What, Action Set)[]
            {
                ("carried", () => w.Vm.Clock.Utc = Utc(2002)),
                ("Huygens coasting", () => { w.Vm.Clock.Utc = Utc(2005); missions.FollowCraftCommand.Execute(Huygens); }),
                ("Huygens coming down", () => w.Vm.Clock.Utc = Touchdown.AddMinutes(-60)),
                ("Huygens on the ground", () => w.Vm.Clock.Utc = Touchdown.AddHours(5)),
                ("the stop", () =>
                {
                    (w.Vm.Clock.Utc, missions.SpeedChoice, w.Vm.Clock.IsRunning) = (Touchdown.AddDays(15), TimeRate.Auto, true);
                    for (int k = 0; k < 400 && w.Vm.Clock.IsRunning; k++) w.Vm.Clock.Advance(TimeSpan.FromSeconds(0.25));
                    Assert.Equal("Clock stopped", missions.Message!.Title);
                }),
                ("Cassini after its end", () => { w.Vm.Clock.Utc = Utc(2018); missions.FollowCraftCommand.Execute(Cassini); }),
            };
            foreach (var (what, set) in states)
            {
                set();
                w.Seconds(0.1);
                string at = $"{width}x{height}, {what}";
                var panel = w.Find<CraftPanel>();
                var scroll = ScrollOf(panel);
                var port = w.Bounds(scroll);
                Assert.Equal(0, scroll.VerticalOffset);
                bool InPort(Rect r) => r.Top >= port.Top - 0.5 && r.Bottom <= port.Bottom + 0.5;
                foreach (var button in TestWindow.Visible<Button>(panel))
                    Assert.True(InPort(w.Bounds(button)), $"{at}: the button {TestWindow.NameOf(button)} is at {w.Bounds(button)}, the panel shows {port}");
                var texts = TestWindow.Visible<TextBlock>(panel).ToList();
                if (missions.CraftNote != "") Assert.True(InPort(w.Bounds(texts.Single(t => t.Text == missions.CraftNote))), $"{at}: the reason");
                foreach (var (label, value) in w.Vm.InfoRows.Take(3).Select(r => (r.Label, r.Value)))
                    foreach (var shown in new[] { label, value })
                        Assert.True(InPort(w.Bounds(texts.First(t => t.Text == shown))), $"{at}: \"{shown}\" is out of view");
                foreach (var part in new UserControl[] { panel }.Concat(TestWindow.Visible<MissionMessage>(w.Root)))
                    foreach (var text in TestWindow.Visible<TextBlock>(part).Where(t => t.Text != ""))
                    {
                        AssertWhole(text, $"{at}: \"{text.Text}\"");
                        Assert.True(text.FontSize >= (part is MissionMessage && text.Text != "Close" ? 18 : 14), $"{at}: \"{text.Text}\" has size {text.FontSize}");
                        Assert.True(Contrast(text) >= 4.5, $"{at}: \"{text.Text}\" has a contrast of {Contrast(text):F1}");
                    }
                var area = w.Bounds(w.Viewport);
                var craft = new Rect(area.Left + area.Width / 2 - 13, area.Top + area.Height / 2 - 13, 26, 26);
                foreach (var message in TestWindow.Visible<MissionMessage>(w.Root))
                    Assert.True(area.Contains(w.Bounds(message)) && !w.Bounds(message).IntersectsWith(craft), $"{at}: the message is at {w.Bounds(message)}");
            }
        }

        // The stop on Titan and Cassini's end note fit the room for messages, as every other message does.
        var vm = TestApp.ViewModel(out _).Missions;
        var view = new MissionMessage { DataContext = vm, Margin = new Thickness(8) };
        var titan = GroundFacts.For("606");
        var messages = new[] { MissionMessages.StoppedAfterLanding(titan, true), MissionMessages.StoppedAfterLanding(titan, false), MissionMessages.Hidden(CassiniHuygens, Cassini, MissionState.AfterEnd) };
        for (int width = 370; width <= 1400; width += width < 620 ? 5 : 60)
            foreach (var message in messages)
            {
                vm.Message = message;
                TestWindow.Pump(DispatcherPriority.DataBind);
                for (int k = 0; k < 2; k++)
                {
                    view.Measure(new Size(width, double.PositiveInfinity));
                    view.Arrange(new Rect(view.DesiredSize));
                    view.UpdateLayout();
                }
                Assert.True(view.DesiredSize.Height <= RideCamera.MessageHeight(width), $"{width} wide: \"{message.Text}\" is {view.DesiredSize.Height} high");
            }
    });
}
