using AstroCore.Astronomy;
using AstroCore.Orbits;

namespace SolarSystem3D.Core.Orbits;

/// <summary>
/// The orbit of a moon that goes round two bodies: the four small moons of Pluto. They go round the common center of Pluto and Charon, which lies outside Pluto, and Pluto swings about it by 2,100 km. Places
/// are counted from Pluto, as those of all moons are from their planet.
/// </summary>
internal sealed class PairMoonOrbit(KeplerOrbit around, IOrbitModel partner) : IOrbitModel
{
    /// <summary>GM in km³/s², PLU060 (https://ssd.jpl.nasa.gov/sats/phys_par/, read 2026-12-27).</summary>
    public const double PlutoGm = 869.3, CharonGm = 106.1;

    /// <summary>How far the common center is from Pluto, as a part of the way to Charon.</summary>
    public const double Share = CharonGm / (PlutoGm + CharonGm);

    private Vector3d MiddleAt(double jdTT) => partner.PositionAt(jdTT) * Share;

    public Vector3d PositionAt(double jdTT) => MiddleAt(jdTT) + around.PositionAt(jdTT);
    public double? PeriodDays => around.PeriodDays;

    /// <summary>The orbit as it lies on a date, about where the common center is then. The way seen from Pluto would be a curl that does not close.</summary>
    public Func<double, Vector3d> LineAt(double jdTT)
    {
        var middle = MiddleAt(jdTT);
        double period = around.PeriodDays!.Value;
        var own = around.LineAt(jdTT) ?? (part => around.PositionAt(jdTT + period * part));
        return part => middle + own(part);
    }

    public IReadOnlyList<Vector3d> SamplePath(double jdTT, int segments, double maxRadiusAu)
    {
        var middle = MiddleAt(jdTT);
        return [.. around.SamplePath(jdTT, segments, maxRadiusAu).Select(p => middle + p)];
    }

    public OrbitSummary Describe(double jdTT) => around.Describe(jdTT);
}
