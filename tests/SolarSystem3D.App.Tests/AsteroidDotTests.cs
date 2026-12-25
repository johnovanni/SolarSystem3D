using System.Reflection;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// The dots of asteroids and comets seen from nearby. WPF rounds every corner of a shape to single precision: in steps of some 36 km for a place given from the Sun in the
/// asteroid belt, and 570 km at Arrokoth. From a few thousand km away, that turns a dot of 2 pixels into triangles that jump about.
/// </summary>
public class AsteroidDotTests(ITestOutputHelper output)
{
    private static PerspectiveCamera Camera(TestWindow s) => (PerspectiveCamera)s.Viewport.Camera!;

    private static void Frames(TestWindow s, int count)
    {
        for (int k = 0; k < count; k++) s.Controller.Frame(s.Now(1 / 30.0));
    }

    private static void Remake(ScreenSpaceVisual3D shapes)
    {
        const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic;
        if ((bool)shapes.GetType().GetMethod("UpdateTransforms", any)!.Invoke(shapes, null)!) shapes.GetType().GetMethod("UpdateGeometry", any)!.Invoke(shapes, null);
    }

    /// <summary>Every dot in view, as WPF draws it: where it is on the screen, how large it should be, and how far its farthest corner is from where it should be.</summary>
    private static List<(System.Windows.Point At, double Size, double Off)> Dots(TestWindow s)
    {
        var found = new List<(System.Windows.Point, double, double)>();
        var proj = new Projector(Camera(s), s.Viewport.ActualWidth, s.Viewport.ActualHeight);
        foreach (var dots in s.Viewport.Children.OfType<QuickPoints>())
        {
            Remake(dots);
            if (dots.Content is not GeometryModel3D { Geometry: MeshGeometry3D { Positions: { } corners } }) continue;
            var move = dots.Transform.Value;
            for (int k = 0; k + 3 < corners.Count; k += 4)
            {
                if (k > 0 && corners[k] == corners[0]) break; // the rest only fill the list
                var middle = corners[k] + (corners[k + 3] - corners[k]) / 2;
                if (!proj.TryProject(move.Transform(middle), out var at) || !proj.IsOnScreen(at)) continue;
                double off = 0;
                for (int c = k; c < k + 4; c++)
                {
                    Point3D exact = corners[c], rounded = new((float)exact.X, (float)exact.Y, (float)exact.Z);
                    if (!proj.TryProject(move.Transform(exact), out var here) || !proj.TryProject(move.Transform(rounded), out var there)) continue;
                    off = Math.Max(off, (there - here).Length);
                }
                found.Add((at, dots.Size, off));
            }
        }
        return found;
    }

    /// <summary>
    /// A frame with the dots of all asteroids and comets brought up to date. The app does that at most ten times a second, and a test plays far more frames in a second. A change of any
    /// switch has it done at once; this one changes nothing else here.
    /// </summary>
    private static void FreshFrame(TestWindow s)
    {
        s.Vm.Display.LabelFeatures = !s.Vm.Display.LabelFeatures;
        s.Controller.Frame(s.Now(1 / 30.0));
    }

    private static void AssertNoneIsTorn(TestWindow s, string when)
    {
        var torn = Dots(s).Where(d => d.Off > 0.5).ToList();
        Assert.True(torn.Count == 0, $"{when}: {string.Join("; ", torn.Select(d => $"a dot of {d.Size} pixels at {d.At:F0} has a corner {d.Off:F1} pixels off"))}");
    }

    /// <summary>The asteroid that a craft passes is a ball or one dot, with nothing else beside it. Away from the pass it is a dot among the others.</summary>
    [Theory]
    [InlineData("galileo", "Gaspra", "20000951")]
    [InlineData("galileo", "Ida", "20000243")]
    [InlineData("new-horizons", "Arrokoth", "20486958")]
    public void NoTrianglesBesideAnAsteroidThatIsPassed(string missionId, string name, string id) => TestWindow.Run(() =>
    {
        using var s = new TestWindow().Load();
        var mission = MissionCatalog.All.Single(m => m.Id == missionId);
        var e = mission.Events.Single(x => x.Name == name);
        s.Vm.Missions.StartCommand.Execute(mission);
        s.Vm.Clock.IsRunning = false;
        s.Vm.Missions.GoToEventCommand.Execute(e);
        s.Seconds(2);
        var asteroid = s.Controller.System!.Body(id);
        s.Vm.Clock.Utc = e.Utc.AddMinutes(-30);
        s.Seconds(3);
        s.Vm.Clock.IsRunning = true;
        int frames = 0, twice = 0;
        for (; s.Vm.Clock.Utc < e.Utc.AddMinutes(30); frames++)
        {
            FreshFrame(s);
            AssertNoneIsTorn(s, $"{s.Vm.Clock.Utc:u}");
            var shown = s.Controller.AsteroidShown(asteroid);
            Assert.True(shown.Ball != shown.Dot);
            if (s.Controller.IsAmongTheSmallDots(asteroid)) twice++;
        }
        Assert.Equal(0, twice);
        output.WriteLine($"{frames} frames");
        Assert.True(frames > 100);

        s.Vm.Clock.IsRunning = false;
        s.Vm.Clock.Utc = e.Utc.AddDays(30);
        s.Seconds(1);
        Assert.Equal((false, false), s.Controller.AsteroidShown(asteroid));
        Assert.True(s.Controller.IsAmongTheSmallDots(asteroid));
        s.Vm.Clock.Utc = e.Utc;
        Frames(s, 2);
        Assert.False(s.Controller.IsAmongTheSmallDots(asteroid)); // at once, also with the clock stopped
        s.Vm.Missions.LeaveCommand.Execute(null);
        Frames(s, 2);
        Assert.True(s.Controller.IsAmongTheSmallDots(asteroid));
    });

    /// <summary>An asteroid or a comet without a shape of its own in the middle of the view, seen from as near as the app goes to it, has its one dot in the middle. It moves with the clock.</summary>
    [Theory]
    [InlineData(typeof(Asteroid))]
    [InlineData(typeof(Comet))]
    public void NoTrianglesOfASmallBodyInTheMiddle(Type kind) => TestWindow.Run(() =>
    {
        using var s = new TestWindow().Load();
        TestApp.ViewModel(out var fresh);
        s.Controller.ReplaceSmallBodies(fresh.Asteroids.Take(40).Concat<CelestialBody>(fresh.Comets.Take(400))); // the other tests have no comets
        Frames(s, 2);
        var utc = s.Vm.Clock.Utc;
        s.Vm.Clock.IsRunning = false;
        CelestialBody body = kind == typeof(Comet)
            ? s.Controller.System!.Comets.First(c => MissionSmallBodies.Find(c.Id) is null && c.IsPlausiblyPresent(s.Controller.System!.JulianDateTT) && c.Position.Length is > 2 and < 50)
            : s.Controller.System!.Asteroids.First(a => MissionSmallBodies.Find(a.Id) is null);
        s.Vm.SelectedBody = body;
        s.Vm.CenterOnSelectedCommand.Execute(null);
        s.StopAnimations();
        Assert.Same(body, s.Controller.Center);
        Camera(s).LookDirection = new Vector3D(0, 2e-6, -1e-6);
        Camera(s).Position = new Point3D(0, -2e-6, 1e-6);
        Frames(s, 5);
        for (int k = 0; k < 60; k++)
        {
            s.Vm.Clock.Utc = utc.AddMinutes(k);
            FreshFrame(s);
            AssertNoneIsTorn(s, $"{body.Name}, {s.Vm.Clock.Utc:u}");
            var middle = new System.Windows.Point(s.Viewport.ActualWidth / 2, s.Viewport.ActualHeight / 2);
            Assert.Single(Dots(s), d => (d.At - middle).Length < 1);
            Assert.False(s.Controller.IsAmongTheSmallDots(body));
        }

        if (body is Comet) s.Vm.Display.ShowComets = false; else s.Vm.Display.ShowAsteroids = false;
        Frames(s, 2);
        Assert.DoesNotContain(Dots(s), d => Math.Abs(d.Size - (body is Comet ? 2.5 : 2)) < 0.1); // its own kind; the other kind stays
        s.Vm.Display.ShowComets = s.Vm.Display.ShowAsteroids = true;
        s.Vm.ResetViewCommand.Execute(null);
        s.StopAnimations();
        Frames(s, 2);
        Assert.True(s.Controller.IsAmongTheSmallDots(body));
    });
}
