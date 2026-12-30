using AstroCore.Astronomy;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.Drawing.Tests;

public class BallTests(Drawn drawn) : IClassFixture<Drawn>
{
    private static readonly Rgb White = new(255, 255, 255), Red = new(255, 0, 0), Blue = new(0, 0, 255);
    private const double Radius = 1737.4, Au = Drawn.AuKm;

    private Picture Draw(ViewCamera camera, params Ball[] balls)
    {
        drawn.Balls.Set(balls);
        var picture = drawn.Draw(camera, 0, drawn.Balls);
        drawn.Card.ThrowIfRefused();
        return picture;
    }

    [Theory]
    [InlineData(6, 0, 0), InlineData(6, 500, 100), InlineData(6, -540, 0), InlineData(40, 850, -400), InlineData(4.8, 0, 0)]
    public void TheOutlineIsWhereProjectPutsItAndRound(double radii, double dx, double dy)
    {
        var camera = new ViewCamera { RadiusKm = Radius, DistanceKm = Radius * radii, Longitude = 211, Latitude = -17 };
        camera.Resize(Drawn.Width, Drawn.Height);
        for (int k = 0; k < 50; k++) camera.Slide(dx / 50, dy / 50);
        var picture = Draw(camera, new Ball(Vector3d.Zero, Radius, White, true, 4));
        var (left, top, right, bottom) = picture.Edges();
        var (x, y) = camera.Project(Vector3d.Zero)!.Value;
        double half = 1 / Math.Sqrt(radii * radii - 1) * 1920 / 2 / Math.Tan(22.5 * Math.PI / 180);
        Assert.Equal(x - half, left, 0.5);
        Assert.Equal(x + half, right, 0.5);
        Assert.Equal(y - half, top, 0.5);
        Assert.Equal(y + half, bottom, 0.5);
        Assert.InRange(Math.Abs(right - left - (bottom - top)), 0, 1);
    }

    /// <summary>With the Sun in the middle and the Earth 1.4 million km before the eye, the Earth covers the Sun, as large as it is, and is not cut away (SS-087).</summary>
    [Fact]
    public void ABallNearTheEyeHidesTheOneInTheMiddle()
    {
        var camera = new ViewCamera { RadiusKm = 695_700, DistanceKm = Au + 1.4e6 };
        camera.Resize(Drawn.Width, Drawn.Height);
        var earth = camera.EyeKm.Normalized() * Au;
        camera.ClearKm = 1.4e6 - 6378;
        var picture = Draw(camera, new Ball(Vector3d.Zero, 695_700, White, true, 0), new Ball(earth, 6378, Blue, false, 0));
        double sun = camera.DotsAcross(695_700, Vector3d.Zero), size = camera.DotsAcross(6378, earth);
        Assert.InRange(size / sun, 0.95, 1.05); // so far behind the Earth its shadow ends
        Assert.Equal((0, 0), (picture.Color(960, 504, 0), picture.Color(960, 504, 1)));
        Assert.InRange(picture.Color(960, 504, 2), 40, 60); // the night
    }

    [Fact]
    public void TheSideTowardTheSunIsLit()
    {
        var camera = new ViewCamera { RadiusKm = Radius, DistanceKm = Radius * 6 };
        var sun = new Ball(camera.Right * Au, 696_000, White, true, 0); // far to the right, out of the picture
        var picture = Draw(camera, new Ball(Vector3d.Zero, Radius, White, false, 0), sun);
        Assert.True(picture.Light(960 + 300, 504) > 0.75, "right");
        Assert.InRange(picture.Light(960 - 300, 504), 0.1, 0.3); // the night, just visible
        double at = Enumerable.Range(700, 500).First(x => picture.Light(x, 504) > 0.205); // where the light begins
        Assert.Equal(960, at, 12.0);
    }

    [Fact]
    public void AMoonIsHiddenBehindItsPlanetOnly()
    {
        // 10 million km away, and only 100 km between their surfaces.
        var camera = new ViewCamera { RadiusKm = 6378, DistanceKm = 1e7, FieldOfView = 0.2 };
        var toEye = camera.EyeKm.Normalized();
        var planet = new Ball(Vector3d.Zero, 6378, Red, true, 0);
        Ball Moon(double side) => new(toEye * (side * (6378 + 100 + 1737)), 1737, Blue, true, 0);
        foreach (bool planetFirst in new[] { true, false })
        {
            Ball[] With(double side) => planetFirst ? [planet, Moon(side)] : [Moon(side), planet];
            var before = Draw(camera, With(1));
            var behind = Draw(camera, With(-1));
            int middle = (504 * 1920 + 960) * 4;
            Assert.Equal([0, 0, 255], before.Dots[middle..(middle + 3)]);
            Assert.Equal([255, 0, 0], behind.Dots[middle..(middle + 3)]);
        }
    }

    [Fact]
    public void ASmallBallIsADotOfTheLeastSize()
    {
        var camera = new ViewCamera { DistanceKm = Au };
        var (_, _, light) = Draw(camera, new Ball(Vector3d.Zero, 6378, White, false, 9)).Middle(960, 504, 20);
        Assert.Equal(Math.PI * 4.5 * 4.5, light, 2.0);
        var far = Draw(camera, new Ball(camera.EyeKm * 2, 6378, White, true, 9)); // behind the eye
        Assert.Equal(0, far.Dots.Where((_, i) => i % 4 != 3).Max(b => (int)b));
    }

    [Fact]
    public void ABallHidesTheLinesAndDotsBehindItAndNotThoseBefore()
    {
        var camera = new ViewCamera { RadiusKm = Radius, DistanceKm = Radius * 10 };
        var toEye = camera.EyeKm.Normalized();
        drawn.Balls.Set([new Ball(Vector3d.Zero, Radius, Red, true, 0)]);
        foreach (double side in new[] { -2.0, 2 })
        {
            drawn.Lines.Set(1, [toEye * (side * Radius) + camera.Right * -1e5, toEye * (side * Radius) + camera.Right * 1e5], Blue, 3, 1);
            var picture = drawn.Draw(camera, 0, drawn.Balls, drawn.Lines);
            int middle = (504 * 1920 + 960) * 4;
            Assert.Equal(side > 0 ? [0, 0, 255] : [255, 0, 0], picture.Dots[middle..(middle + 3)]);
        }
        drawn.Lines.Remove(1);
    }

    [Fact]
    public void NearTheGroundTheBallFillsTheLowerHalf()
    {
        var camera = new ViewCamera { RadiusKm = Radius, DistanceKm = Radius * 1.05 };
        camera.Resize(Drawn.Width, Drawn.Height);
        for (int k = 0; k < 72; k++) camera.LookRound(0, 1); // the horizon is 17.8 degrees below the level
        var picture = Draw(camera, new Ball(Vector3d.Zero, Radius, White, true, 0));
        double horizon = Enumerable.Range(0, 1009).First(y => picture.Light(960, y) > 0.5);
        Assert.Equal(504.5 + Math.Tan((-0.25) * Math.PI / 180) * 960 / Math.Tan(22.5 * Math.PI / 180), horizon, 12.0);
        Assert.Equal(1, picture.Light(960, 1000), 2);
        Assert.Equal(0, picture.Light(960, 100), 2);
    }
}
