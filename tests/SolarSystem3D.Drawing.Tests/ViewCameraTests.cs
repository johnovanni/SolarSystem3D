using AstroCore.Astronomy;

namespace SolarSystem3D.Drawing.Tests;

public class ViewCameraTests
{
    private const double Radius = 1737.4;

    private static ViewCamera Camera(double radii = 6, int width = 1920, int height = 1009)
    {
        var camera = new ViewCamera { RadiusKm = Radius, DistanceKm = Radius * radii, Longitude = 37, Latitude = 21 };
        camera.Resize(width, height);
        return camera;
    }

    /// <summary>The outline of the ball in the middle of the view, in dots.</summary>
    private static (double Left, double Top, double Right, double Bottom) Outline(ViewCamera camera)
    {
        var eye = camera.EyeKm;
        double d = eye.Length;
        var toward = eye / d;
        var a = Vector3d.Cross(toward, new(0.3, -0.5, 0.8)).Normalized();
        var b = Vector3d.Cross(toward, a);
        double left = 1e9, top = 1e9, right = -1e9, bottom = -1e9;
        for (int k = 0; k < 7200; k++)
        {
            double t = k * Math.Tau / 7200;
            var edge = toward * (Radius * Radius / d) + (a * Math.Cos(t) + b * Math.Sin(t)) * (Radius * Math.Sqrt(1 - Radius * Radius / (d * d)));
            var (x, y) = camera.Project(edge)!.Value;
            (left, top, right, bottom) = (Math.Min(left, x), Math.Min(top, y), Math.Max(right, x), Math.Max(bottom, y));
        }
        return (left, top, right, bottom);
    }

    [Fact]
    public void TheMiddleOfTheBodyIsInTheMiddle()
    {
        var (x, y) = Camera().Project(Vector3d.Zero)!.Value;
        Assert.Equal(960, x, 9);
        Assert.Equal(504.5, y, 9);
    }

    [Fact]
    public void TheViewIs45DegreesWide()
    {
        var camera = Camera();
        double far = camera.DistanceKm, aside = far * Math.Tan(22.5 * Math.PI / 180);
        var (x, _) = camera.Project(camera.Right * aside)!.Value;
        Assert.Equal(1920, x, 9);
    }

    [Theory]
    [InlineData(300, 0), InlineData(760, 0), InlineData(0, -300), InlineData(700, 330)]
    public void SlidingMovesTheBallUnderTheMouseAndKeepsItRound(double dx, double dy)
    {
        var camera = Camera();
        var before = Outline(camera);
        for (int k = 0; k < 100; k++) camera.Slide(dx / 100, dy / 100);
        var (x, y) = camera.Project(Vector3d.Zero)!.Value;
        Assert.Equal(960 + dx, x, 2);
        Assert.Equal(504.5 + dy, y, 2);
        var after = Outline(camera);
        Assert.Equal(after.Right - after.Left, after.Bottom - after.Top, 2);
        Assert.Equal(before.Right - before.Left, after.Right - after.Left, 2);
    }

    [Theory]
    [InlineData(10), InlineData(25), InlineData(40)]
    public void GoingRoundInCirclesDoesNotLeanTheBall(double degrees)
    {
        var camera = Camera();
        double most = 0;
        camera.LookRound(degrees, 0);
        for (int k = 0; k < 5 * 360; k++)
        {
            double a = k * Math.PI / 180, b = (k + 1) * Math.PI / 180;
            camera.LookRound(degrees * (Math.Cos(b) - Math.Cos(a)), degrees * (Math.Sin(b) - Math.Sin(a)));
            most = Math.Max(most, Math.Abs(camera.BallLeans));
        }
        for (int k = 0; k < 50; k++) camera.LookRound(-degrees / 50, 0); // and back
        Assert.InRange(most, 0, 1.5);
        Assert.InRange(Math.Abs(camera.BallLeans), 0, 0.1);
    }

    [Fact]
    public void NearTheGroundTheHorizonStaysLevelAllTheWayRound()
    {
        var camera = Camera(radii: 1.05);
        for (int k = 0; k < 70; k++) camera.LookRound(0, 1); // up to about the horizon, which is 18 degrees below the level here
        for (int k = 0; k < 20; k++) camera.LookRound(1, 0); // lets a small lean go away
        double most = 0;
        for (int k = 0; k < 360; k++)
        {
            camera.LookRound(1, 0);
            most = Math.Max(most, Math.Abs(camera.HorizonLeans));
        }
        Assert.InRange(most, 0, 0.1);
    }

    [Fact]
    public void TurningKeepsTheBallWhereItWasSlidTo()
    {
        var camera = Camera();
        camera.Slide(400, -120);
        var (x0, y0) = camera.Project(Vector3d.Zero)!.Value;
        Assert.Equal(1360, x0, 1); // also in one long pull
        Assert.Equal(384.5, y0, 1);
        var eye = camera.EyeKm;
        camera.Turn(35, 10);
        Assert.NotEqual(eye, camera.EyeKm);
        Assert.Equal(6 * Radius, camera.EyeKm.Length, 6);
        var (x, y) = camera.Project(Vector3d.Zero)!.Value;
        Assert.Equal(x0, x, 6);
        Assert.Equal(y0, y, 6);
    }

    [Theory]
    [InlineData(90), InlineData(-90)]
    public void StraightFromThePoleThereIsAPicture(double latitude)
    {
        var camera = Camera();
        camera.Latitude = latitude;
        camera.Turn(0, latitude); // no further than the pole
        Assert.Equal(latitude, camera.Latitude);
        var (x, y) = camera.Project(new(500, 0, 0))!.Value;
        Assert.True(double.IsFinite(x) && double.IsFinite(y));
        Assert.Equal(1, camera.Right.Length, 12);
    }

    [Fact]
    public void WhatIsBehindTheEyeHasNoPlace() => Assert.Null(Camera().Project(Camera().EyeKm * 2));

    [Fact]
    public void ANewOriginLeavesTheEyeAndTheWayItLooks()
    {
        var camera = Camera();
        camera.Slide(200, 50);
        Vector3d eye = camera.EyeKm, look = camera.LookKm, moon = new(40_000, -5_000, 2_000);
        camera.MoveOrigin(moon, 100);
        Assert.Equal(0, (camera.EyeKm - (eye - moon)).Length, 6);
        Assert.Equal(0, (camera.LookKm - look).Length, 9);
        Assert.Equal(100, camera.RadiusKm);
    }

    [Fact]
    public void DotsAcrossIsTheSizeInThePicture()
    {
        var camera = Camera(radii: 1000);
        var edge = Outline(camera);
        Assert.Equal(edge.Right - edge.Left, camera.DotsAcross(2 * Radius, Vector3d.Zero), 2);
    }

    [Fact]
    public void TheCardSeesWhatProjectSays()
    {
        var camera = Camera();
        camera.Slide(333, 111);
        var numbers = camera.ForTheCard();
        Vector3d place = new(700, 900, -300);
        var from = place - camera.EyeKm;
        var clip = System.Numerics.Vector4.Transform(new System.Numerics.Vector4((float)from.X, (float)from.Y, (float)from.Z, 1), numbers.ViewProjection);
        var (x, y) = camera.Project(place)!.Value;
        Assert.Equal(x, (clip.X / clip.W + 1) / 2 * 1920, 2);
        Assert.Equal(y, (1 - clip.Y / clip.W) / 2 * 1009, 2);
        Assert.InRange(clip.Z / clip.W, 0, 1);
    }

    [Theory]
    [InlineData(1, 1), InlineData(0, 0)]
    public void ATinyWindowIsNoTrouble(int width, int height)
    {
        var camera = Camera(width: width, height: height);
        camera.Slide(1, 1);
        Assert.True(double.IsFinite(camera.Project(Vector3d.Zero)!.Value.X));
    }

    /// <summary>A ball is in view as soon as a part of it can be, also when its middle is beside the picture or behind the eye.</summary>
    [Fact]
    public void ABallIsSeenAsSoonAsAPartOfItCanBe()
    {
        var camera = new ViewCamera { RadiusKm = 1000, DistanceKm = 10000, Longitude = -90 }; // at (0, -10000, 0), looking along y, 45 degrees wide
        camera.Resize(1000, 1000);
        Assert.True(camera.Sees(Vector3d.Zero, 1));
        Assert.False(camera.Sees(new(0, -20000, 0), 1000));
        Assert.True(camera.Sees(new(0, -20000, 0), 10001)); // the eye is inside it
        Assert.True(camera.Sees(new(4000, 0, 0), 1));
        Assert.False(camera.Sees(new(9000, 0, 0), 1));
        Assert.True(camera.Sees(new(9000, 0, 0), 4000));
        camera.Slide(-900, 0); // now what was far to the right is in the picture, and the ball in the middle is not
        Assert.True(camera.Sees(new(7000, 0, 0), 1));
        Assert.False(camera.Sees(new(-5000, 0, 0), 1));
    }
}
