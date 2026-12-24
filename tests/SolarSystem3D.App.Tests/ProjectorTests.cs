using System.Windows.Media.Media3D;
using SolarSystem3D.App.Rendering;

namespace SolarSystem3D.App.Tests;

public class ProjectorTests
{
    /// <summary>
    /// Every ball that a line of sight through the picture meets is counted as in view, from anywhere and however near; and one that is well outside is not. The lines are the judge here, not the angles.
    /// </summary>
    [Fact]
    public void ABallThatShowsInThePictureIsInView() => TestApp.OnUiThread(() =>
    {
        const double width = 1150, height = 760;
        var random = new Random(1);
        int near = 0, seen = 0, middleOutside = 0;
        for (int n = 0; n < 4000; n++)
        {
            Vector3D Any() { var v = new Vector3D(random.NextDouble() - 0.5, random.NextDouble() - 0.5, random.NextDouble() - 0.5); v.Normalize(); return v; }
            var camera = new PerspectiveCamera(new Point3D(), Any(), Any(), 45);
            var proj = new Projector(camera, width, height);
            double distance = 1 + Math.Pow(10, random.NextDouble() * 4 - 3); // 0.001 to 10 radii above the ground
            var center = (Point3D)(Any() * distance);
            var forward = camera.LookDirection;
            var right = Vector3D.CrossProduct(forward, camera.UpDirection); right.Normalize();
            var up = Vector3D.CrossProduct(right, forward);
            bool hit = false;
            for (int i = 0; i <= 24 && !hit; i++)
                for (int j = 0; j <= 16 && !hit; j++)
                {
                    var ray = forward * proj.PixelsPerRadian + right * (i / 24.0 - 0.5) * width + up * (j / 16.0 - 0.5) * height;
                    ray.Normalize();
                    double along = Vector3D.DotProduct((Vector3D)center, ray);
                    hit = along > 0 && distance * distance - along * along < 1;
                }
            bool counted = proj.SeesPartOf(center, 1);
            if (hit)
            {
                Assert.True(counted, $"a ball {distance:F3} radii away is in the picture");
                seen++;
                if (distance < 1.2) near++;
                if (!proj.TryProject(center, out var at) || !proj.IsOnScreen(at, proj.PixelSize(1, center))) middleOutside++; // what was asked before
            }
            // Well outside: farther from the middle of the picture than its corner by 5 degrees and more.
            double aside = Vector3D.AngleBetween(forward, (Vector3D)center) - Math.Asin(1 / distance) * 180 / Math.PI;
            if (aside > 32) Assert.False(counted, $"a ball {distance:F3} radii away is {aside:F0} degrees off the middle of the picture");
        }
        Assert.True(near > 200 && seen > 800 && middleOutside > 100, $"{near} near, {seen} seen, {middleOutside} with their middle outside: too few to tell");
        Assert.True(new Projector(new PerspectiveCamera(new Point3D(), new Vector3D(1, 0, 0), new Vector3D(0, 0, 1), 45), width, height).SeesPartOf(new Point3D(-0.5, 0, 0), 1)); // from inside
    });
}
