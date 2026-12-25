using AstroCore.Astronomy;
using AstroCore.Earth;
using SolarSystem3D.Core.SmallWorlds;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>
/// A world that tumbles as Halley's Comet does: its long axis goes round a fixed direction while it rolls about that axis. Belton et al. (1991) publish both periods, the angle between, and what
/// they come to together: one turn in 2.84 days, about an axis 21.4 degrees from the fixed direction. Those last two are not put in, so they test the rest.
/// </summary>
public class TumblingSpinTests(ITestOutputHelper output)
{
    private const double Epoch = 2446498.805; // 1986-03-09 07:20

    /// <summary>North is the big end, 66 degrees from the fixed direction.</summary>
    private static TumblingSpin Halley(double precession = 40, double roll = 250) => new(6.78, -60.42, 66, 3.69, 7.1, Epoch, precession, roll);

    private static Vector3d Long(TumblingSpin s, double jd) => s.AxesAt(jd) * new Vector3d(0, 0, 1);

    private static double Degrees(Vector3d a, Vector3d b) => Math.Acos(Math.Clamp(Vector3d.Dot(a.Normalized(), b.Normalized()), -1, 1)) / Frames.Deg;

    /// <summary>The fixed direction in the ecliptic, from its right ascension and declination.</summary>
    private static Vector3d Fixed => Matrix3d.RotationX(-Frames.ObliquityJ2000) * new Vector3d(
        Math.Cos(-60.42 * Frames.Deg) * Math.Cos(6.78 * Frames.Deg), Math.Cos(-60.42 * Frames.Deg) * Math.Sin(6.78 * Frames.Deg), Math.Sin(-60.42 * Frames.Deg));

    /// <summary>The axis it turns about at a moment, and degrees a day, from two of its positions a minute apart.</summary>
    private static (Vector3d Axis, double Rate) Turning(TumblingSpin s, double jd)
    {
        const double step = 1.0 / 1440;
        var turn = s.AxesAt(jd + step / 2) * s.AxesAt(jd - step / 2).Transpose();
        Vector3d x = turn * new Vector3d(1, 0, 0), y = turn * new Vector3d(0, 1, 0), z = turn * new Vector3d(0, 0, 1);
        var twice = new Vector3d(y.Z - z.Y, z.X - x.Z, x.Y - y.X); // 2 sin(angle) times the axis
        return (twice.Normalized(), Math.Asin(twice.Length / 2) / Frames.Deg / step);
    }

    [Fact]
    public void TogetherTheTwoMotionsAreThePublishedSpin()
    {
        for (int k = 0; k < 50; k++)
        {
            double jd = Epoch + k * 0.37;
            var (axis, rate) = Turning(Halley(), jd);
            if (k == 0) output.WriteLine($"one turn in {360 / rate:F3} days, {Degrees(axis, Fixed):F2} degrees from the fixed direction");
            Assert.Equal(2.84, 360 / rate, 0.01);
            Assert.Equal(21.4, Degrees(axis, Fixed), 0.1);
        }
    }

    [Fact]
    public void TheLongAxisGoesRoundTheFixedDirection()
    {
        var s = Halley();
        for (double jd = Epoch - 9; jd < Epoch + 9; jd += 0.31) Assert.Equal(66, Degrees(Long(s, jd), Fixed), 1e-6);
        Assert.Equal(0, Degrees(Long(s, Epoch), Long(s, Epoch + 3.69)), 1e-5);
        Assert.Equal(132, Degrees(Long(s, Epoch), Long(s, Epoch + 3.69 / 2)), 1e-6); // straight across the cone, twice 66 degrees
        // Counterclockwise seen from the tip of the fixed direction.
        Assert.True(Vector3d.Dot(Vector3d.Cross(Long(s, Epoch), Long(s, Epoch + 0.1)), Fixed) > 0);
    }

    [Fact]
    public void AtTheEpochItStandsAsGiven()
    {
        var a = Halley(0, 0).AxesAt(Epoch);
        var b = Halley(0, 30).AxesAt(Epoch);
        Assert.Equal(0, Degrees(a * new Vector3d(0, 0, 1), b * new Vector3d(0, 0, 1)), 1e-5);
        Assert.Equal(30, Degrees(a * new Vector3d(1, 0, 0), b * new Vector3d(1, 0, 0)), 1e-6);
        Assert.Equal(1, Vector3d.Dot(Vector3d.Cross(b * new Vector3d(1, 0, 0), b * new Vector3d(0, 1, 0)), b * new Vector3d(0, 0, 1)), 1e-12); // no mirror image
    }

    [Fact]
    public void PlacesOnItAreFoundTheSameWayBack()
    {
        var s = Halley();
        var utc = new DateTime(1986, 3, 6, 7, 20, 6, DateTimeKind.Utc);
        foreach (var way in new[] { new Vector3d(1, 0, 0), new Vector3d(0.3, -0.8, 0.5), new Vector3d(-0.1, 0.2, -0.9) })
            Assert.Equal(0, Degrees(s.BodyFixedToEcliptic(utc) * s.ToBodyFixed(way, utc).ToUnitVector(), way), 1e-5);
    }
}
