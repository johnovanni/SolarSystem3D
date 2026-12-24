using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using SolarSystem3D.App.Controllers;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;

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

    /// <summary>Runs a test on the thread that WPF is used on.</summary>
    public static void OnUiThread(Action test) => TestWindow.Run(test);

    /// <summary>Stops WPF from making frames of its own: only <see cref="SceneController.Frame"/> moves this scene.</summary>
    public static void MakeFramesByHand(SceneController controller) => CompositionTarget.Rendering -=
        typeof(SceneController).GetMethod("OnRendering", BindingFlags.Instance | BindingFlags.NonPublic)!.CreateDelegate<EventHandler>(controller);
}

/// <summary>The app's own scene, camera and view models, with a 3D view of 1,150 x 760 that is in no window. Its frames are made by hand.</summary>
internal sealed class TestScene
{
    private const double FrameSeconds = 1 / 30.0;
    private TimeSpan _now = TimeSpan.FromSeconds(1);

    /// <param name="names">Whether the names on the view have room: without a size of their own, as in most tests, only the spacecraft's are placed.</param>
    public TestScene(bool names = false)
    {
        Vm = TestApp.EmptyViewModel();
        Vm.Clock.Utc = new DateTime(2026, 12, 15, 18, 30, 0, DateTimeKind.Utc);
        Viewport = new HelixViewport3D
        {
            Camera = new PerspectiveCamera(new Point3D(0, -11, 7.5), new Vector3D(0, 11, -7.5), new Vector3D(0, 0, 1), 45),
        };
        Viewport.Measure(new Size(1150, 760));
        Viewport.Arrange(new Rect(0, 0, 1150, 760));
        var canvas = _overlay = new Canvas();
        if (names)
        {
            canvas.Measure(new Size(1150, 760));
            canvas.Arrange(new Rect(0, 0, 1150, 760));
        }
        Controller = new SceneController(Viewport, new LabelOverlay(canvas), Vm, drawGlobes: false);
        TestApp.MakeFramesByHand(Controller);
        TestApp.ViewModel(out var loaded);
        // The missions do not need thousands of asteroids, and the tests are quicker. They need those that a craft passes.
        loaded.ReplaceSmallBodies(loaded.SmallBodies.Where((b, k) => k < 40 || MissionSmallBodies.Find(b.Id) is not null).ToList());
        System = loaded;
        Controller.Attach(loaded, new CatalogLoadReport(0, 0, 0, 0, false, false, false));
        Settle();
        Frames(2);
    }

    private readonly Canvas _overlay;
    /// <summary>The names on the view now, those of the craft too.</summary>
    public List<string> Names => _overlay.Children.OfType<Border>().Where(b => b.Visibility == Visibility.Visible).Select(b => ((TextBlock)b.Child).Text).ToList();

    public MainViewModel Vm { get; }
    public MissionsViewModel Missions => Vm.Missions;
    public SolarSystem System { get; }
    public HelixViewport3D Viewport { get; }
    public SceneController Controller { get; }
    public PerspectiveCamera Camera => (PerspectiveCamera)Viewport.Camera!;

    /// <summary>Where a body is in the scene, whose center is at (0,0,0).</summary>
    public Point3D ScenePoint(SolarSystem3D.Core.Bodies.CelestialBody body)
    {
        var p = body.Position - Controller.Center!.Position;
        return new Point3D(p.X, p.Y, p.Z);
    }

    public void Frame(double seconds = FrameSeconds)
    {
        _now += TimeSpan.FromSeconds(seconds);
        Controller.Frame(_now);
    }

    public void Frames(int count) { for (int k = 0; k < count; k++) Frame(); }

    /// <summary>Ends the moves that WPF animates, which stand still here, as no window draws them.</summary>
    public void Settle()
    {
        foreach (var property in new[] { ProjectionCamera.PositionProperty, ProjectionCamera.LookDirectionProperty, ProjectionCamera.UpDirectionProperty })
            Camera.BeginAnimation(property, null);
    }

    public void Seconds(double seconds) => Frames((int)Math.Round(seconds / FrameSeconds));
}
