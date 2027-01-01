using AstroCore.Astronomy;
using SolarSystem3D.Core.Sky;

namespace SolarSystem3D.Tests;

/// <summary>Where the Sun goes among the stars near it.</summary>
public class SolarApexTests
{
    private static Vector3d At(double ra, double dec)
    {
        double a = ra * Math.PI / 180, d = dec * Math.PI / 180;
        return new(Math.Cos(d) * Math.Cos(a), Math.Cos(d) * Math.Sin(a), Math.Sin(d));
    }

    private static double Apart(Vector3d a, Vector3d b) => Math.Atan2(Vector3d.Cross(a, b).Length, Vector3d.Dot(a, b)) * 180 / Math.PI;

    /// <summary>The paper gives the Sun's motion toward the middle of the Milky Way, along its turning and toward its north pole. That pole and that middle are at published places.</summary>
    [Fact]
    public void TheWayIsThatOfThePublishedMotion()
    {
        var way = Frames.EclipticFromEquatorial.Transpose() * SolarApex.Way;
        Assert.Equal(1, way.Length, 9);
        var (middle, pole) = (At(266.40500, -28.93617), At(192.85948, 27.12825));
        double speed = Math.Sqrt(11.1 * 11.1 + 12.24 * 12.24 + 7.25 * 7.25);
        Assert.Equal(speed, SolarApex.KmPerSecond, 6);
        Assert.Equal(11.1 / speed, Vector3d.Dot(way, middle), 4);
        Assert.Equal(12.24 / speed, Vector3d.Dot(way, Vector3d.Cross(pole, middle)), 4);
        Assert.Equal(7.25 / speed, Vector3d.Dot(way, pole), 4);
    }

    /// <summary>Near the old value, 18 h and +30° for 1900, and in the same constellation.</summary>
    [Fact]
    public void ItIsInHerculesAndTheOtherEndInLepus()
    {
        var way = Frames.EclipticFromEquatorial.Transpose() * SolarApex.Way;
        Assert.Equal("Hercules", Constellations.At(way).Name);
        Assert.Equal("Lepus", Constellations.At(-way).Name);
        Assert.InRange(Apart(way, At(270.96, 30.0)), 7, 9);
    }
}
