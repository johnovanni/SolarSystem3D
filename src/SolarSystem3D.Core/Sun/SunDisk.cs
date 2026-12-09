using AstroCore.Astronomy;
using AstroCore.Bodies;

namespace SolarSystem3D.Core.Sun;

/// <summary>
/// Geometry of a Sun picture. Pictures are solar north up with solar WEST to the right as seen from Earth
/// (image x right, y down). The Sun rotates from the east limb (left) toward the west limb (right), and Carrington
/// longitude (the IAU Sun body frame, east-positive in the sense of increasing with rotation phase) therefore
/// INCREASES toward the west (right) limb: the east limb is at L0 - 90 degrees and the west limb at L0 + 90 degrees.
/// </summary>
public static class SunDisk
{
    private const double D2R = Math.PI / 180;

    /// <summary>Orthographic inverse: pixel to Carrington latitude and longitude (degrees, longitude 0..360), or null off the disk.</summary>
    public static (double LatDeg, double LonDeg)? ToHeliographic(double x, double y, double cx, double cy, double radiusPx, double b0Deg, double l0Deg)
    {
        if (radiusPx <= 0) throw new ArgumentOutOfRangeException(nameof(radiusPx));
        double px = (x - cx) / radiusPx;   // toward west
        double py = (cy - y) / radiusPx;   // toward north
        double rr = px * px + py * py;
        if (rr > 1) return null;
        double pz = Math.Sqrt(1 - rr);     // toward the observer
        double b = b0Deg * D2R;
        double sinLat = Math.Clamp(py * Math.Cos(b) + pz * Math.Sin(b), -1, 1);
        double dLon = Math.Atan2(px, pz * Math.Cos(b) - py * Math.Sin(b)) / D2R;
        double lon = (l0Deg + dLon) % 360;
        if (lon < 0) lon += 360;
        return (Math.Asin(sinLat) / D2R, lon);
    }

    /// <summary>Carrington latitude and longitude to pixel, or null on the far side.</summary>
    public static (double X, double Y)? ToPixel(double latDeg, double lonDeg, double cx, double cy, double radiusPx, double b0Deg, double l0Deg)
    {
        if (radiusPx <= 0) throw new ArgumentOutOfRangeException(nameof(radiusPx));
        double phi = latDeg * D2R, lam = (lonDeg - l0Deg) * D2R, b = b0Deg * D2R;
        double west = Math.Cos(phi) * Math.Sin(lam);
        double north = Math.Sin(phi) * Math.Cos(b) - Math.Cos(phi) * Math.Cos(lam) * Math.Sin(b);
        double toward = Math.Cos(phi) * Math.Cos(lam) * Math.Cos(b) + Math.Sin(phi) * Math.Sin(b);
        if (toward < 0) return null;
        return (cx + radiusPx * west, cy - radiusPx * north);
    }

    /// <summary>B0 (heliographic latitude) and L0 (Carrington longitude) of the sub-Earth point, with light-time, from the IAU Sun model.</summary>
    public static (double B0Deg, double L0Deg) EarthView(DateTime takenUtc, Vector3d earthHelio)
    {
        var p = BodySubPoints.SubObserverPoint(_ => Vector3d.Zero, BodyRotations.Sun, _ => earthHelio, takenUtc);
        return (p.LatitudeDeg, p.LongitudeDeg);
    }
}
