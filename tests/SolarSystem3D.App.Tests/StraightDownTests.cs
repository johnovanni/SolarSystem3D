using System.Reflection;
using System.Windows;
using System.Windows.Media.Media3D;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>Looking straight north or south, "up" cannot be north: a camera that looks along its own up has no view, and turning it gives numbers that are none.</summary>
public class StraightDownTests(ITestOutputHelper output)
{
    /// <summary>What HelixToolkit's mouse handler does for a move of the mouse.</summary>
    private static void Drag(TestWindow w, double right, double down)
    {
        var controller = w.Viewport.CameraController!;
        var handler = controller.GetType().GetField("rotateHandler", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(controller)!;
        handler.GetType().GetMethod("RotateTurntable")!.Invoke(handler, [new Vector(right, down), w.Camera().Position + w.Camera().LookDirection]);
    }

    /// <summary>What a click on the view cube does, when its animation is over.</summary>
    private static void ClickCube(TestWindow w, Vector3D look, Vector3D up)
    {
        w.Viewport.CameraController!.ChangeDirection(look, up, 500);
        w.StopAnimations();
        w.Seconds(0.1);
    }

    private void IsAView(TestWindow w, string when)
    {
        var (p, look, up) = (w.Camera().Position, w.Camera().LookDirection, w.Camera().UpDirection);
        output.WriteLine($"{when}: at {p}, looking {look}, up {up}");
        Assert.True(double.IsFinite(p.X + p.Y + p.Z + look.X + look.Y + look.Z + up.X + up.Y + up.Z), $"{when}: at {p}, looking {look}, up {up}");
        double apart = Vector3D.AngleBetween(look, up);
        Assert.True(apart is > 2 and < 178, $"{when}: it looks {apart:F1} degrees from its own up");
        Assert.True(((Vector3D)p + look).Length < 1e-6 * look.Length, $"{when}: the body is not in the middle");
    }

    /// <summary>N or S on the view cube, then Go to, a drag, Overview and the view cube again: there is always a view, with the body in its middle.</summary>
    [Theory]
    [InlineData(-1, 0, 0)]
    [InlineData(1, 0, 0)]
    [InlineData(-1, 1, 0)] // pixels off the straight line: half a degree each
    [InlineData(1, 2, 3)]
    public void AfterLookingStraightDownOrUpEveryViewWorks(double z, int right, int down) => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        foreach (var cubeUp in new[] { new Vector3D(0, 1, 0), new Vector3D(-1, 0, 0) })
        {
            ClickCube(w, new Vector3D(0, 0, z), cubeUp);
            IsAView(w, "view cube");
            if (right != 0 || down != 0) Drag(w, right, down);
            var was = w.Camera().UpDirection;
            foreach (var name in new[] { "Mars", "Jupiter" })
            {
                w.Vm.GoToCommand.Execute(name);
                w.StopAnimations();
                w.Seconds(0.1);
                Assert.Equal(name, w.Controller.Center!.Name);
                IsAView(w, name);
                Assert.True(Vector3D.AngleBetween(was, w.Camera().UpDirection) < 1, "The view rolled.");
            }
            for (int k = 0; k < 10; k++)
            {
                Drag(w, 3, k < 5 ? 4 : -4);
                w.Seconds(0.1);
                IsAView(w, "drag");
            }
            w.Vm.ResetViewCommand.Execute(null);
            w.StopAnimations();
            w.Seconds(0.1);
            IsAView(w, "Overview");
            Assert.Equal(new Vector3D(0, 0, 1), w.Camera().UpDirection);
            ClickCube(w, new Vector3D(1, 0, 0), new Vector3D(0, 0, 1));
            IsAView(w, "a side of the view cube");
        }
    });

    /// <summary>In every other direction north is up after Go to, exactly, as ever.</summary>
    [Fact]
    public void OtherwiseNorthIsUpAsBefore() => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        foreach (var look in new[] { new Vector3D(1, 0, 0), new Vector3D(0, -1, 0), new Vector3D(0, 11, -7.5), new Vector3D(0.1, 0, -1), new Vector3D(0, 0.1, 1) })
        {
            ClickCube(w, look, new Vector3D(0.3, 0.9, 0.2));
            w.Vm.GoToCommand.Execute("Mars");
            w.StopAnimations();
            w.Seconds(0.1);
            IsAView(w, look.ToString());
            Assert.Equal(new Vector3D(0, 0, 1), w.Camera().UpDirection);
        }
    });
}
