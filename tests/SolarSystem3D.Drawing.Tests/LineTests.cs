using AstroCore.Astronomy;
using SolarSystem3D.Core.Viewing;
using Xunit.Abstractions;

namespace SolarSystem3D.Drawing.Tests;

public class LineTests(Drawn drawn, ITestOutputHelper output) : IClassFixture<Drawn>
{
    private static readonly Rgb White = new(255, 255, 255);
    private const double Au = Drawn.AuKm, Today = 2461400.5;

    /// <summary>The light in a column of the picture, in dots: the height of what is drawn there.</summary>
    private static double Height(Picture p, int x) => Enumerable.Range(0, p.Height).Sum(y => p.Light(x, y));

    [Theory]
    [InlineData(1, 1), InlineData(2.5, 1), InlineData(1, 0.4)]
    public void ALineNearTheEyeKeepsItsWidth(double width, double opacity)
    {
        // From left to right over 2 AU, passing 6,400 km from the eye.
        var camera = new ViewCamera { DistanceKm = 6400 };
        drawn.Lines.Set(1, [camera.Right * -Au, camera.Right * Au], White, width, opacity);
        var picture = drawn.Draw(camera, 0, drawn.Lines);
        foreach (int x in new[] { 3, 500, 960, 1400, 1916 }) Assert.Equal(width * opacity, Height(picture, x), 0.06);
        var (_, y, _) = picture.Middle(960, 504, 20);
        Assert.Equal(504.5, y, 0.05);
        drawn.Lines.Remove(1);
    }

    [Theory]
    [InlineData(6_400), InlineData(40_000), InlineData(1_000_000)]
    public void EarthsOrbitGoesThroughEarth(double distance)
    {
        var body = Drawn.System.Find("Earth")!;
        var earth = body.PositionAt(Today) * Au;
        // As the app samples it: with a point at Earth itself.
        var orbit = Enumerable.Range(-180, 361).Select(k => body.PositionAt(Today + Math.CopySign(Math.Pow(Math.Abs(k) / 180.0, 3), k) * 182.6) * Au).ToArray();
        drawn.Lines.Set(1, orbit, White, 1, 1);
        drawn.Lines.Place(1, -earth);
        var camera = Drawn.Toward(new(0.2, 0.3, -1), distance, 0);
        var picture = drawn.Draw(camera, Today, drawn.Lines);
        double near = double.MaxValue;
        for (int v = 495; v < 515; v++) for (int u = 950; u < 971; u++) if (picture.Light(u, v) > 0.4) near = Math.Min(near, Math.Sqrt(Math.Pow(u + 0.5 - 960, 2) + Math.Pow(v + 0.5 - 504.5, 2)));
        output.WriteLine($"{near:0.00} dots from the middle");
        Assert.InRange(near, 0, 1);
        drawn.Lines.Remove(1);
    }

    [Fact]
    public void ALineThatBeginsBehindTheEyeHasNoWideBand()
    {
        var camera = new ViewCamera { DistanceKm = 50_000 };
        var eye = camera.EyeKm;
        drawn.Lines.Set(1, [eye * 3 + new Vector3d(0, 700, 900), eye * -300 + new Vector3d(0, 9000, 100)], White, 1, 1);
        var picture = drawn.Draw(camera, 0, drawn.Lines);
        double all = picture.Dots.Where((_, i) => i % 4 == 0).Sum(b => b / 255.0);
        Assert.InRange(all, 100, 2500); // a line across the picture at most, and no more than its width
        drawn.Lines.Remove(1);
    }

    [Fact]
    public void LinesAreSetAnewMovedAndTakenAway()
    {
        var camera = new ViewCamera { DistanceKm = 10_000 };
        Vector3d r = camera.Right, u = new(0, 0, 1);
        double Light() => drawn.Draw(camera, 0, drawn.Lines).Dots.Where((_, i) => i % 4 == 0).Sum(b => b / 255.0);
        drawn.Lines.Set(1, [r * -9e4, r * 9e4], White, 1, 1);
        drawn.Lines.Set(2, [r * -9e4 + u * 500, r * 0 + u * 500, r * 9e4 + u * 500], White, 1, 1);
        Assert.Equal(2 * 1920, Light(), 30.0);
        drawn.Lines.Set(1, [r * -9e4, r * 0, r * 1e4, r * 9e4], White, 2, 1); // longer than before
        Assert.Equal(3 * 1920, Light(), 30.0);
        drawn.Lines.Set(2, [r * 0 + u * 500, r * 9e4 + u * 500], White, 1, 1); // shorter
        Assert.Equal(2.5 * 1920, Light(), 30.0);
        drawn.Lines.Place(1, u * 1e6); // out of the view
        Assert.Equal(0.5 * 1920, Light(), 30.0);
        drawn.Lines.Remove(2);
        Assert.Equal(0, Light());
        drawn.Lines.Place(1, u * -500);
        Assert.Equal(2 * 1920, Light(), 30.0);
        drawn.Lines.Set(1, [r], White, 1, 1); // no line
        Assert.Equal(0, Light());
        drawn.Lines.Remove(1);
        drawn.Lines.Remove(77);
        drawn.Card.ThrowIfRefused();
    }
}
