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

    /// <summary>As the paths of the missions are given: pairs of ends. Where one piece ends and the next begins there is no notch, and between two that do not meet it stays dark.</summary>
    [Fact]
    public void PiecesThatMeetAreOneLineAndOthersLeaveAGap()
    {
        var camera = new ViewCamera { DistanceKm = 10_000 };
        Vector3d r = camera.Right, u = new(0, 0, 1);
        Vector3d At(double x, double y) => r * x + u * y;
        drawn.Lines.SetPieces(1, [At(-9e4, 0), At(-1000, 0), At(-1000, 0), At(0, 700), At(1000, 0), At(9e4, 0)], White, 3, 1);
        var picture = drawn.Draw(camera, 0, drawn.Lines);
        int X(double x) => (int)(camera.Project(At(x, 0))!.Value.X);
        for (int x = 5; x < X(-1000) - 3; x += 7) Assert.Equal(3, Height(picture, x), 0.1);
        for (int x = X(-1000) - 3; x <= X(-1000) + 3; x++) Assert.True(Height(picture, x) > 2.7, $"a notch at {x}: {Height(picture, x):0.00}");
        for (int x = X(0) + 4; x < X(1000) - 4; x += 3) Assert.Equal(0, Height(picture, x));
        for (int x = X(1000) + 4; x < 1915; x += 7) Assert.Equal(3, Height(picture, x), 0.1);
        Assert.Throws<ArgumentException>(() => drawn.Lines.SetPieces(1, [r], White, 1, 1));
        drawn.Lines.SetPieces(1, [], White, 1, 1);
        Assert.Equal(0, drawn.Draw(camera, 0, drawn.Lines).Dots.Where((_, i) => i % 4 == 0).Sum(b => b));
        drawn.Lines.Remove(1);
    }

    /// <summary>The path near a moon ends nowhere, it only fades with the distance from it. Long pieces fade as short ones do, also one that begins behind the eye.</summary>
    [Theory]
    [InlineData(false, 1), InlineData(true, 1), InlineData(true, 0.5)]
    public void ALineFadesWithTheDistanceFromAPlace(bool inPieces, double opacity)
    {
        var camera = new ViewCamera { DistanceKm = 10_000 };
        Vector3d r = camera.Right, place = r * 500;
        if (inPieces) drawn.Lines.SetPieces(1, [r * -9e4, r * 200, r * 200, r * 9e4], White, 3, opacity, new(place, 1000, 3000));
        else drawn.Lines.Set(1, [r * -9e4, r * 9e4], White, 3, opacity, new(place, 1000, 3000));
        var picture = drawn.Draw(camera, 0, drawn.Lines);
        foreach (var (km, strength) in new[] { (0, 1.0), (900, 1), (-900, 1), (1500, 0.84375), (-1500, 0.84375), (2000, 0.5), (-2000, 0.5), (2500, 0.15625), (-2500, 0.15625), (3100, 0), (-3100, 0) })
            Assert.Equal(3 * strength * opacity, Height(picture, (int)camera.Project(place + r * km)!.Value.X), 0.1);
        drawn.Lines.Style(1, White, 3, 1); // and without
        Assert.Equal(3, Height(drawn.Draw(camera, 0, drawn.Lines), 5), 0.1);

        var eye = camera.EyeKm;
        drawn.Lines.Set(1, [eye * 2 + new Vector3d(0, 700, 0), eye * -2 + new Vector3d(0, 700, 0)], White, 3, 1, new(eye * 2, 100, 200)); // what is near the place is behind the eye
        Assert.Equal(0, drawn.Draw(camera, 0, drawn.Lines).Dots.Where((_, i) => i % 4 == 0).Sum(b => b));
        drawn.Lines.Remove(1);
    }

    /// <summary>The path flown grows in every picture. Then only it is sent, and not all the lines there are.</summary>
    [Fact]
    public void ALineThatGrowsSeldomMovesTheOthers()
    {
        var camera = new ViewCamera { DistanceKm = 10_000 };
        var points = new List<Vector3d>();
        int before = drawn.Lines.LaidOut;
        for (int k = 0; k < 1000; k++)
        {
            points.Add(camera.Right * (k * 10));
            points.Add(camera.Right * (k * 10 + 10));
            drawn.Lines.SetPieces(1, points, White, 1, 1);
            if (k % 10 == 0) drawn.Draw(camera, 0, drawn.Lines);
        }
        Assert.InRange(drawn.Lines.LaidOut - before, 1, 12);
        drawn.Lines.Remove(1);
    }

    /// <summary>Riding along with a craft far out: the path there is 40 AU long, and it must run through the craft, in the middle, and not tremble.</summary>
    [Fact]
    public void APathFromTheSunToNeptuneRunsThroughTheCraft()
    {
        for (int step = 0; step < 6; step++)
        {
            var craft = new Vector3d(-29.4, 3.1 + step * 1e-7, 1.234567) * Au;
            var camera = Drawn.Toward(new(0.2, 0.3, -1), 5000, 0);
            var way = new Vector3d(0.3, 0.9, 0.1).Normalized();
            drawn.Lines.SetPieces(1, [new Vector3d(0.4, 0.9, 0) * Au - craft, way * -3e8, way * -3e8, way * -2e4, way * -2e4, new(0, 0, 0)], White, 3, 1);
            var (x, y, light) = drawn.Draw(camera, 0, drawn.Lines).Middle(960, 504, 2);
            Assert.True(light > 1);
            Assert.InRange(Math.Sqrt(Math.Pow(x - 960, 2) + Math.Pow(y - 504.5, 2)), 0, 1.6); // the line ends here: the middle of its last dots is a little back
        }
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
