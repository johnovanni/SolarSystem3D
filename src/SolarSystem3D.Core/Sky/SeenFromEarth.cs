using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Eclipses;

namespace SolarSystem3D.Core.Sky;

/// <summary>
/// Where a body stands among the stars, seen from the middle of the Earth. The body is where it was when the light left it that arrives now. Left out is that all stars and bodies near it are moved alike, by up to 20
/// seconds of arc, because the Earth itself moves (aberration).
/// </summary>
/// <param name="Direction">Along the axes of the ecliptic of J2000, of length 1.</param>
public readonly record struct SeenFromEarth(Vector3d Direction)
{
    private const string EarthId = "399";

    /// <returns>Null for the Earth itself.</returns>
    public static SeenFromEarth? Of(CelestialBody body, SolarSystem system, double jdTT)
    {
        if (body.Id == EarthId || system.Find("Earth") is not { } earth) return null;
        var way = body.PositionAt(EclipseFinder.SeenJd(earth, body, jdTT)) - earth.PositionAt(jdTT);
        return way.Length > 0 ? new(way.Normalized()) : null;
    }

    /// <summary>Along the ecliptic of J2000, from its equinox, in degrees from 0 to 360.</summary>
    public double LongitudeDeg => Frames.NormalizeDegrees(Math.Atan2(Direction.Y, Direction.X) * 180 / Math.PI);

    /// <summary>North of the ecliptic.</summary>
    public double LatitudeDeg => Math.Asin(Math.Clamp(Direction.Z, -1, 1)) * 180 / Math.PI;

    /// <summary>"In Taurus, 2.3° north of the ecliptic".</summary>
    public string InWords
    {
        get
        {
            string latitude = Math.Abs(LatitudeDeg).ToString("0.0", CultureInfo.InvariantCulture);
            return $"In {Constellations.At(Frames.EclipticFromEquatorial.Transpose() * Direction).Name}, {(latitude == "0.0" ? "on the ecliptic" : $"{latitude}° {(LatitudeDeg > 0 ? "north" : "south")} of the ecliptic")}";
        }
    }
}
