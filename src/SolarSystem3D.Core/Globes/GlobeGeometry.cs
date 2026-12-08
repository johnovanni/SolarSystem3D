using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Globes;

/// <summary>Pure geometry for globes: model matrix, surface points and the day/night line.</summary>
public static class GlobeGeometry
{
    /// <summary>Kilometres per astronomical unit (same value AstroCore and the App use privately).</summary>
    public const double AuKm = 149_597_870.7;

    /// <summary>
    /// 16 values in WPF <c>Matrix3D</c> constructor order (M11..M44, row-vector convention) mapping unit-equatorial
    /// body-fixed points to scene coordinates: uniform scale r, then <paramref name="bodyToEcliptic"/>, then translation
    /// to <paramref name="scenePosition"/>. r = EquatorialKm / AuKm × <paramref name="bodyScale"/>.
    /// The scale is uniform because every body-fixed point source (GlobeCore's <c>BodyMesh</c>,
    /// <see cref="SurfacePoint"/>, <see cref="Terminator"/>) already lies on the unit-equatorial ellipsoid
    /// x²+y²+(z/PolarRatio)²=1; flattening Z here as well would make the polar radius r·PolarRatio².
    /// </summary>
    public static double[] ModelMatrix(GlobeSpec s, Matrix3d bodyToEcliptic, double bodyScale, Vector3d scenePosition)
    {
        double r = s.EquatorialKm / AuKm * bodyScale;
        // Rows are the images of the body-fixed basis vectors (columns of the rotation, scaled).
        var ex = bodyToEcliptic * new Vector3d(1, 0, 0) * r;
        var ey = bodyToEcliptic * new Vector3d(0, 1, 0) * r;
        var ez = bodyToEcliptic * new Vector3d(0, 0, 1) * r;
        return new[]
        {
            ex.X, ex.Y, ex.Z, 0,
            ey.X, ey.Y, ey.Z, 0,
            ez.X, ez.Y, ez.Z, 0,
            scenePosition.X, scenePosition.Y, scenePosition.Z, 1,
        };
    }

    /// <summary>
    /// Body-fixed point (unit equatorial radius) at planetocentric latitude / east longitude, on the ellipsoid
    /// x²+y²+(z/b)²=1. It lies on the radial line of the planetocentric latitude, matching GlobeCore's body mesh.
    /// </summary>
    public static Vector3d SurfacePoint(GlobeSpec s, double latDeg, double lonEastDeg)
    {
        double b = s.PolarRatio;
        double lat = latDeg * Math.PI / 180, lon = lonEastDeg * Math.PI / 180;
        double dx = Math.Cos(lat) * Math.Cos(lon), dy = Math.Cos(lat) * Math.Sin(lon), dz = Math.Sin(lat);
        double k = Math.Sqrt(dx * dx + dy * dy + (dz / b) * (dz / b));
        return new Vector3d(dx / k, dy / k, dz / k);
    }

    /// <summary>
    /// Points of the geometric day/night line on the ellipsoid x²+y²+(z/b)²=1 (b = <paramref name="polarRatio"/>),
    /// where the surface normal is perpendicular to the Sun direction, each scaled by <paramref name="lift"/>.
    /// </summary>
    public static IReadOnlyList<Vector3d> Terminator(Vector3d sunDirBodyFixed, double polarRatio, int count, double lift)
    {
        double b = polarRatio;
        var sp = new Vector3d(sunDirBodyFixed.X, sunDirBodyFixed.Y, sunDirBodyFixed.Z / b).Normalized();
        // Orthonormal basis (e1, e2) of the plane perpendicular to sp.
        var helper = Math.Abs(sp.Z) < 0.9 ? new Vector3d(0, 0, 1) : new Vector3d(1, 0, 0);
        var e1 = Vector3d.Cross(sp, helper).Normalized();
        var e2 = Vector3d.Cross(sp, e1);
        var points = new Vector3d[count];
        for (int i = 0; i < count; i++)
        {
            double a = 2 * Math.PI * i / count;
            var u = e1 * Math.Cos(a) + e2 * Math.Sin(a);
            points[i] = new Vector3d(u.X, u.Y, b * u.Z) * lift;
        }
        return points;
    }
}
