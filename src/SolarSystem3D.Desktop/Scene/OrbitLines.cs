using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Orbits;

namespace SolarSystem3D.Desktop.Scene;

/// <summary>The points of orbit lines and of the grid, in AU from what the body goes round.</summary>
internal sealed class OrbitLines
{
    public static readonly double[] GridRadii = [1, 2, 3, 5, 10, 20, 30, 40, 50, 100];
    /// <summary>The line to the vernal equinox goes this much beyond the last circle.</summary>
    public const double EquinoxLine = 1.05;

    private readonly OrbitCache _cache = new();

    public void Clear() => _cache.Clear();

    /// <summary>
    /// A line with no corners near the body, which is on a point of it. For open orbits, and for those of thousands of years, it is the kept path, led through the body.
    /// </summary>
    public IReadOnlyList<Vector3d> Around(CelestialBody body, double jd, int pieces) => body.Orbit is not { } orbit ? []
        : orbit.PeriodDays is > 0 and <= 5e6 ? OrbitLine.Around(orbit, jd, pieces) : OrbitLine.Through(_cache.GetPath(body, jd, pieces, 1000), orbit, jd);

    /// <summary>The orbit's shape, evenly drawn. The same list as before as long as it still holds.</summary>
    public IReadOnlyList<Vector3d> Kept(CelestialBody body, double jd, int pieces, double farthestAu = 100) => _cache.GetPath(body, jd, pieces, farthestAu);

    /// <summary>Whether a line made for one date will do on another: the body has gone less than half a degree. A moon that glides to JPL's places or back goes faster, and its orbit changes with it.</summary>
    public static bool StillHolds(CelestialBody body, double madeForJd, double jd) =>
        Math.Abs(jd - madeForJd) < (body.Orbit?.PeriodDays ?? 365) / 720 && !(body is NaturalSatellite { Orbit: FlybyMoonOrbit orbit } && (orbit.IsGlidingAt(jd) || orbit.IsGlidingAt(madeForJd)) && jd != madeForJd);

    /// <summary>Circles about the Sun in the plane of the ecliptic, and twelve lines outward, the longest toward the vernal equinox.</summary>
    public static IEnumerable<IReadOnlyList<Vector3d>> Grid()
    {
        foreach (double r in GridRadii) yield return [.. Enumerable.Range(0, 121).Select(k => At(r, k % 120 / 120.0))];
        for (int k = 0; k < 12; k++) yield return [At(k == 0 ? 0 : GridRadii[0], k / 12.0), At(GridRadii[^1] * (k == 0 ? EquinoxLine : 1), k / 12.0)];
        static Vector3d At(double r, double turn) => new(r * Math.Cos(Math.Tau * turn), r * Math.Sin(Math.Tau * turn), 0);
    }
}
