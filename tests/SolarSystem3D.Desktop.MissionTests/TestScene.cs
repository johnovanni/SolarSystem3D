using System.Windows;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.App.Missions;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.SmallWorlds;
using SolarSystem3D.Desktop.Controllers;
using SolarSystem3D.Desktop.Scene;

namespace SolarSystem3D.App.Tests;

internal static class TestApp
{
    /// <summary>The built-in catalogs, whatever has been downloaded on this computer.</summary>
    public static readonly CatalogStore BuiltIn = new(Path.Combine(Path.GetTempPath(), "SolarSystem3D.no-such-folder"));

    /// <summary>A view model with nothing loaded. It must never get at the user's own downloaded catalogs, which it can replace and delete.</summary>
    public static MainViewModel EmptyViewModel() => new(BuiltIn);

    /// <summary>The facts in the panel as they are now.</summary>
    public static List<(string Label, string Value)> Rows(MainViewModel vm) => vm.InfoRows.Select(r => (r.Label, r.Value)).ToList();

    /// <summary>A view model with the solar system loaded, and no scene.</summary>
    public static MainViewModel ViewModel(out SolarSystem system)
    {
        system = new SolarSystemFactory(BuiltIn).Create(out var report);
        var vm = EmptyViewModel();
        system.Update(vm.Clock.JulianDateTT);
        vm.AttachSystem(system, report);
        return vm;
    }

    /// <summary>The scene of the new app needs no thread of its own.</summary>
    public static void OnUiThread(Action test) => test();
}

/// <summary>The new app's scene, camera and view models, with a view of 1,150 x 760 and no window. Its pictures are made by hand, and nothing is painted.</summary>
internal sealed class TestScene
{
    private const double FrameSeconds = 1 / 30.0;

    /// <param name="names">Only the app for Windows makes a difference.</param>
    public TestScene(bool names = false)
    {
        Vm = TestApp.EmptyViewModel();
        Vm.Clock.Utc = new DateTime(2026, 12, 15, 18, 30, 0, DateTimeKind.Utc);
        Scene = new(Vm.Display) { DrawsGlobes = true };
        Scene.Camera.Resize(1150, 760);
        var control = new SceneController(Vm, Scene);
        Controller = new(control, Scene);
        Camera = new(control, Scene);
        Viewport = new(Scene);
        TestApp.ViewModel(out var loaded);
        // The missions do not need thousands of asteroids, and the tests are quicker. They need those that a craft passes.
        loaded.ReplaceSmallBodies(loaded.SmallBodies.Where((b, k) => k < 40 || MissionSmallBodies.Find(b.Id) is not null).ToList());
        System = loaded;
        control.Attach(loaded, new CatalogLoadReport(0, 0, 0, 0, false, false, false));
        Settle();
        Frames(2);
    }

    internal SceneContent Scene { get; }
    /// <summary>The names on the view now, those of the craft too.</summary>
    public List<string> Names => Controller.Labels.ToList();
    public MainViewModel Vm { get; }
    public MissionsViewModel Missions => Vm.Missions;
    public SolarSystem System { get; }
    public TestView Viewport { get; }
    public TestControls Controller { get; }
    public PerspectiveCamera Camera { get; }

    /// <summary>Where a body is in the scene, whose center is at (0,0,0).</summary>
    public Point3D ScenePoint(CelestialBody body)
    {
        var p = body.Position - Controller.Center!.Position;
        return new Point3D(p.X, p.Y, p.Z);
    }

    public void Frame(double seconds = FrameSeconds) => Controller.App.Frame(TimeSpan.FromSeconds(seconds));
    public void Frames(int count) { for (int k = 0; k < count; k++) Frame(); }
    /// <summary>Ends the moves of the app's own.</summary>
    public void Settle() => Controller.App.Arrive();
    public void Seconds(double seconds) => Frames((int)Math.Round(seconds / FrameSeconds));
}

/// <summary>The view, whose size a test can change.</summary>
internal sealed class TestView(SceneContent scene)
{
    public double ActualWidth => scene.Camera.Width;
    public double ActualHeight => scene.Camera.Height;
    public void Measure(Size size) { }
    public void Arrange(Rect place) => scene.Camera.Resize((int)place.Width, (int)place.Height);
}

/// <summary>The controller of the new app under the names of the other one.</summary>
internal sealed class TestControls(SceneController app, SceneContent scene)
{
    public SceneController App => app;
    public MissionCamera Missions => app.Missions;
    public TestLines MissionLines { get; } = new(scene.Mission.Paths);
    public CelestialBody? Center => scene.Origin;
    public CelestialBody? ZoomToward => app.ZoomToward;
    public string? PathSeenFrom => scene.Mission.Paths.FrameBodyId;
    public Point? CraftMarker => scene.Mission.Marks().Craft is { } p ? new(p.X, p.Y) : null;
    /// <summary>The mark of a landing place comes with the landings.</summary>
    public Point? LandingPlaceMarker => null;
    public IReadOnlyList<Point> OtherCraftMarkers => [.. scene.Mission.Marks().Others.Select(o => new Point(o.At.X, o.At.Y))];
    public IEnumerable<string> Labels => NameLayer.Place(scene, (text, size) => new(text.Length * size * 0.55, size + 4)).Select(n => n.Text);
    public void Wheel(int delta) => app.Wheel(delta / 120.0);
    public void RefreshNow() => app.RefreshNow();
    public CelestialBody? BodyAt(Point at) => Picker.At(scene, new(at.X, at.Y));
    public int MoonsInView => NameLayer.MoonsInView(scene);
    public bool IsDrawnAsShape(CelestialBody body) => scene.Shapes.Any(s => s.Body == body);
    public Matrix3d? ShapeAxes(CelestialBody body) => scene.Shapes.Where(s => s.Body == body).Select(s => (Matrix3d?)s.Shape.Turn).FirstOrDefault();

    /// <summary>How an asteroid that is passed shows now.</summary>
    public (bool Ball, bool Dot) AsteroidShown(CelestialBody asteroid)
    {
        if (scene.Balls.FirstOrDefault(b => b.Body == asteroid) is not { Body: not null } it) return (false, false);
        bool ball = scene.Camera.DotsAcross(2 * it.Ball.RadiusKm, it.Ball.Km) >= it.Ball.LeastDots;
        return (ball, !ball);
    }

    public void ReplaceSmallBodies(IEnumerable<CelestialBody> bodies) => app.ReplaceSmallBodies(bodies);
}

/// <summary>The lines of the mission as they are drawn: pairs of ends, in AU.</summary>
internal sealed class TestLines(MissionPaths paths)
{
    private readonly Dictionary<PathPart, (IReadOnlyList<Vector3d> Drawn, List<Point3D> Points)> _made = [];

    /// <summary>The same list until the line is made anew.</summary>
    private List<Point3D> Of(PathPart part)
    {
        if (!_made.TryGetValue(part, out var made) || !ReferenceEquals(made.Drawn, paths[part])) _made[part] = made = (paths[part], [.. paths[part].Select(p => new Point3D(p.X, p.Y, p.Z))]);
        return made.Points;
    }

    public List<Point3D> PastPoints => Of(PathPart.Past);
    public List<Point3D> FuturePoints => Of(PathPart.Future);
    public List<Point3D> OtherPoints => Of(PathPart.Others);
    public List<Point3D> OrbitPoints => Of(PathPart.Orbits);
    public List<Point3D> OrbitDashPoints => Of(PathPart.Dashes);
    public IReadOnlyList<Vector3d> OrbitLines => paths.OrbitLines;
    public bool HasMoreToDraw => paths.HasMoreToDraw;
    public string? FrameBodyId => paths.FrameBodyId;
}
