using System.Globalization;
using System.IO;
using System.Windows.Media.Media3D;
using SolarSystem3D.Core.Bodies;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// Which moons are in the picture, from several places. The new app's tests read the same file (<c>SceneContentTests</c>), so that both show the same ones. To write it anew, set SOLAR_WRITE_MOONS to 1.
/// </summary>
public class MoonsInViewTests
{
    private static readonly (string Body, double Au)[] Views =
        [("Earth", 0.02), ("Earth", 0.5), ("Earth", 1.5), ("Jupiter", 0.02), ("Jupiter", 0.2), ("Jupiter", 5), ("Saturn", 0.02), ("Saturn", 0.2), ("Saturn", 5), ("Io", 0.0005), ("Titan", 0.004)];

    [Fact]
    public void AreThoseOfTheFile() => TestWindow.Run(() =>
    {
        string file = Path.Combine(AppContext.BaseDirectory, "moons-in-view.txt");
        using var s = new TestWindow().Load();
        var camera = (PerspectiveCamera)s.Viewport.Camera!;
        var system = s.Controller.System!;
        var lines = new List<string>();
        foreach (var (name, au) in Views)
        {
            s.Controller.CenterOn(system.Find(name)!);
            var way = new Vector3D(0, 11, -7.5);
            way.Normalize();
            (camera.Position, camera.LookDirection, camera.UpDirection) = (new Point3D() - way * au, way * au, new Vector3D(0, 0, 1));
            s.Controller.RefreshNow();
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"{name};{au};{s.Viewport.ActualWidth};{s.Viewport.ActualHeight};{string.Join(',', s.Controller.MoonsInView.Select(m => m.Id).Order(StringComparer.Ordinal))}"));
        }
        if (Environment.GetEnvironmentVariable("SOLAR_WRITE_MOONS") == "1") File.WriteAllLines(Path.Combine(AppContext.BaseDirectory, "moons-in-view-new.txt"), lines);
        Assert.Equal(File.ReadAllLines(file), lines);
    });
}
