using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.SmallWorlds;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// Height above a body's surface. For the bodies AstroCore has a shape for (see <see cref="GlobeCatalog"/>) that is the flattened IAU shape,
/// turned as the body was at the time; for the small worlds it is the measured shape (<see cref="SmallWorldCatalog"/>), and the height is from its nearest point; for Jupiter, Saturn, Uranus and Neptune it is the level where the pressure is 1 bar. Every other
/// body is a ball of its mean radius.
/// </summary>
public static class SurfaceHeight
{
    /// <summary>From this many radii off, a small world counts as a ball: what it sticks out is a thousandth of the distance.</summary>
    private const double FarInRadii = 1000;

    /// <summary>Height in km of a point outside the body, along the line that meets the surface at a right angle.</summary>
    /// <param name="heliocentricAu">The point, from the Sun, in AU, J2000 ecliptic.</param>
    /// <param name="utc">The time, which says where the body is and how it is turned. The body need not have been updated to it.</param>
    public static double Km(CelestialBody body, Vector3d heliocentricAu, DateTime utc)
    {
        ArgumentNullException.ThrowIfNull(body);
        double jdTT = AstroTime.ToJulianDayTT(utc);
        var center = Vector3d.Zero;
        for (CelestialBody? b = body; b != null; b = b.Parent) center += b.RelativePositionAt(jdTT);
        var offset = (heliocentricAu - center) * GlobeGeometry.AuKm;

        if (SmallWorldCatalog.TryGet(body.Id, out var world) && world is { Shape: { } measured, Spin: { } spin })
            return offset.Length > FarInRadii * measured.GreatestRadiusKm ? offset.Length - body.RadiusKm : measured.HeightKm(spin.BodyFixedToEcliptic(utc).Transpose() * offset);
        if (!GlobeCatalog.TryGet(body.Id, out var shape)) return offset.Length - body.RadiusKm;
        double latitude = shape.Rotation.ToBodyFixed(offset, utc).LatitudeDeg * Frames.Deg;
        return AboveEllipsoid(offset.Length * Math.Cos(latitude), offset.Length * Math.Sin(latitude), shape.EquatorialKm, shape.PolarKm);
    }

    /// <summary>
    /// Bowring's method, repeated. The first round is already close, and each round shrinks the error many times over, so four are enough for
    /// Saturn, the flattest planet, at any height. (Tests hold it within 10 m from the surface up.)
    /// </summary>
    /// <param name="fromAxis">Distance from the spin axis, km.</param>
    /// <param name="fromEquator">Distance from the plane of the equator, km; negative in the south.</param>
    private static double AboveEllipsoid(double fromAxis, double fromEquator, double equatorialKm, double polarKm)
    {
        double a = equatorialKm, b = polarKm, e2 = 1 - b * b / (a * a);
        double beta = Math.Atan2(a * fromEquator, b * fromAxis), latitude = 0;
        for (int round = 0; round < 4; round++)
        {
            double sin = Math.Sin(beta), cos = Math.Cos(beta);
            latitude = Math.Atan2(fromEquator + e2 * a * a / b * sin * sin * sin, fromAxis - e2 * a * cos * cos * cos);
            beta = Math.Atan2(b * Math.Sin(latitude), a * Math.Cos(latitude));
        }
        double s = Math.Sin(latitude);
        return fromAxis * Math.Cos(latitude) + fromEquator * s - a * Math.Sqrt(1 - e2 * s * s);
    }
}
