using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using AstroCore.Astronomy;
using SolarSystem3D.Desktop.Views;
using SolarSystem3D.Drawing;
using static SolarSystem3D.Desktop.Tests.MainWindowTests;

namespace SolarSystem3D.Desktop.Tests;

public class ViewCubeTests
{
    private static ViewCube Cube(ViewCamera camera)
    {
        var cube = new ViewCube();
        cube.Measure(new(200, 200));
        cube.Arrange(new(0, 0, 84, 84));
        cube.Follow(camera);
        return cube;
    }

    private static Point MiddleOf(ViewCube cube, string side) => cube.Seen().Single(s => s.Side.Name == side).Place.Transform(default);

    /// <summary>Round the Sun, from north to south: the sides that show are those that the eye is on.</summary>
    [Fact]
    public void ItShowsTheSidesWhereTheEyeIs() => Screen.Run(() =>
    {
        for (int longitude = -180; longitude < 180; longitude += 45)
            foreach (int latitude in new[] { -80, -30, 0, 30, 80 })
            {
                var camera = new ViewCamera { DistanceKm = 1000, Longitude = longitude + 10, Latitude = latitude + 3 };
                var cube = Cube(camera);
                var eye = camera.EyeKm.Normalized();
                string[] near = [.. ViewCube.Sides.Where(s => Vector3d.Dot(s.Out, eye) > 0).Select(s => s.Name)];
                Assert.Equal(near, cube.Seen().Select(s => s.Side.Name));
                // The side that is seen best is the one in the middle, and it is what a click there finds.
                Assert.Equal(ViewCube.Sides.MaxBy(s => Vector3d.Dot(s.Out, eye)), cube.SideAt(new(42, 42)));
                // Each lies in the picture where that way does.
                foreach (var (side, place, _) in cube.Seen())
                {
                    var at = place.Transform(default);
                    Assert.Equal((Math.Sign(Math.Round(Vector3d.Dot(side.Out, camera.Right), 6)), -Math.Sign(Math.Round(Vector3d.Dot(side.Out, camera.UpKm), 6))), (Math.Sign(Math.Round(at.X - 42, 4)), Math.Sign(Math.Round(at.Y - 42, 4))));
                    Assert.True(place.GetDeterminant() > 0, $"{side.Name} is mirrored"); // its name could not be read
                    Assert.All(new[] { place.Transform(new(-1, -1)), place.Transform(new(1, -1)), place.Transform(new(1, 1)), place.Transform(new(-1, 1)) }, p => Assert.True(p.X is > 0 and < 84 && p.Y is > 0 and < 84, $"{side.Name} {p}"));
                }
                Assert.False(cube.HitTest(new(1, 1)));
            }
    });

    [Fact]
    public void AClickLooksFromThatSideAndAnotherFromTheOpposite() => Screen.Run(async () =>
    {
        var window = await Show(1500, 900);
        var (cube, camera) = (window.ViewCube, window.Content3D.Camera);
        double distance = camera.DistanceKm;
        async Task Click(string side)
        {
            var at = cube.TranslatePoint(MiddleOf(cube, side), window)!.Value;
            window.MouseMove(at);
            for (int k = 0; k < 40 && !ToolTip.GetIsOpen(cube); k++) { await Task.Delay(25); Screen.Tick(); } // what the cube says about itself does not lie over it
            Assert.Equal(cube, window.InputHitTest(at));
            window.MouseDown(at, MouseButton.Left);
            window.MouseUp(at, MouseButton.Left);
            await Settled(window);
        }
        void From(double x, double y, double z)
        {
            var eye = camera.EyeKm.Normalized();
            Assert.True((eye - new Vector3d(x, y, z)).Length < 1e-6, $"{eye.X:0.000} {eye.Y:0.000} {eye.Z:0.000}");
            Assert.Equal(1, camera.DistanceKm / distance, 9);
            Assert.True((camera.LookKm + eye).Length < 1e-6);
        }
        // The overview. Once, among other tests, +X was seen too, and why is not known: if that comes again, this says how far the view was turned.
        Assert.True(cube.Seen().Select(s => s.Side.Name).SequenceEqual(["−Y", "N"]), $"{string.Join(", ", cube.Seen().Select(s => $"{s.Side.Name} {s.Seen:R}"))}; eye {camera.EyeKm}, moving {window.Controller.IsMoving}");
        await Click("−Y"); From(0, -1, 0);
        await Click("−Y"); From(0, 1, 0);
        await Click("+Y"); From(0, -1, 0);
        camera.Turn(-30, 40);
        await Settled(window);
        await Click("N"); From(0, 0, 1);
        await Click("N"); From(0, 0, -1);
        Assert.True(window.View.IsFocused);
        async Task Press(Key key, PhysicalKey physical) { window.KeyPress(key, RawInputModifiers.None, physical, null); window.KeyRelease(key, RawInputModifiers.None, physical, null); await Settled(window); }
        await Press(Key.X, PhysicalKey.X); From(1, 0, 0);
        await Press(Key.X, PhysicalKey.X); From(-1, 0, 0);
        await Press(Key.Y, PhysicalKey.Y); From(0, 1, 0);
        await Press(Key.N, PhysicalKey.N); From(0, 0, 1);
        Assert.Null(window.Vm.SelectedBody); // the click did not go through to the picture

        // Beside the cube, but inside its square, the mouse is on the picture.
        var beside = cube.TranslatePoint(new(2, 2), window)!.Value;
        window.MouseWheel(beside, new Vector(0, 1));
        await Settled(window);
        Assert.True(camera.DistanceKm < distance);
        window.Close();
    });

    /// <summary>A name under a control could not be read.</summary>
    [Fact]
    public void NoNameIsUnderAControl() => Screen.Run(async () =>
    {
        var window = await Show(1100, 700);
        window.Vm.Display.LabelAsteroids = window.Vm.Display.LabelComets = true;
        await Settled(window);
        Assert.Equal(3, window.Content3D.Covered.Count);
        Assert.Contains(window.ViewCube.Bounds, window.Content3D.Covered);
        var names = Scene.NameLayer.Place(window.Content3D, (t, s) => new(t.Length * s * 0.55, s + 4));
        Assert.True(names.Count > 20);
        Assert.All(names, n => Assert.DoesNotContain(window.Content3D.Covered, c => c.Intersects(n.Place)));
        window.Content3D.Covered = [new(0, 0, 1100, 700)];
        Assert.Empty(Scene.NameLayer.Place(window.Content3D, (t, s) => new(t.Length * s * 0.55, s + 4)));
        window.Close();
    });
}
