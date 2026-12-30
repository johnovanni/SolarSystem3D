using AstroCore.Astronomy;
using AstroCore.Orbits;

namespace SolarSystem3D.Core.Orbits;

/// <summary>
/// An orbit whose figures are not the same on every date: one set until a date, another from a later one on, and between the two they go over smoothly. On every date it is a plain ellipse, and the body is on it.
/// The planets change the orbit of Halley's Comet from one turn to the next, so that no single set of figures puts it right in both 1910 and 2061.
/// </summary>
public sealed class ChangingOrbit : IOrbitModel
{
    private readonly KeplerOrbit _before, _after;
    private readonly double _fromJd, _untilJd;

    public ChangingOrbit(KeplerOrbit before, KeplerOrbit after, double fromJd, double untilJd)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        if (!before.IsClosed || !after.IsClosed || !(untilJd > fromJd)) throw new ArgumentException("Two closed orbits and two dates in their order are needed.");
        (_before, _after, _fromJd, _untilJd) = (before, after, fromJd, untilJd);
    }

    /// <summary>
    /// JPL's catalog has Halley's Comet as it was in 1968, which holds for its turn before 1986. These figures are fitted to its places in JPL Horizons from 1985 to 2063 by
    /// tools/fit_halley.py: within 2 million km from 1985 to 1987, and 7 million up to 2063.
    /// </summary>
    public static ChangingOrbit OfHalley(KeplerOrbit fromCatalog) => new(fromCatalog,
        KeplerOrbit.FromPerihelion(0.58857, 0.967041, 162.2132, 59.0714, 111.9604, 2446470.8905, "Fitted to JPL Horizons, 1985 to 2063"), 2444239.5, 2446066.5); // 1980 to 1985

    /// <summary>The orbit as it is on a date.</summary>
    public KeplerOrbit At(double jdTT)
    {
        double t = Math.Clamp((jdTT - _fromJd) / (_untilJd - _fromJd), 0, 1);
        if (t <= 0) return _before;
        if (t >= 1) return _after;
        double part = t * t * (3 - 2 * t);
        double Between(Func<KeplerOrbit, double> figure) => figure(_before) + (figure(_after) - figure(_before)) * part;
        return KeplerOrbit.FromPerihelion(Between(o => o.PeriapsisDistance), Between(o => o.Eccentricity), Between(o => o.Inclination) / Frames.Deg, Between(o => o.AscendingNode) / Frames.Deg,
            Between(o => o.ArgPeriapsis) / Frames.Deg, Between(o => o.Epoch), _after.Source);
    }

    /// <summary>The figures that hold from now on.</summary>
    public KeplerOrbit Latest => _after;

    public Vector3d PositionAt(double jdTT) => At(jdTT).PositionAt(jdTT);
    public double? PeriodDays => _after.PeriodDays;
    public IReadOnlyList<Vector3d> SamplePath(double jdTT, int segments, double maxRadiusAu) => At(jdTT).SamplePath(jdTT, segments, maxRadiusAu);
    public OrbitSummary Describe(double jdTT) => At(jdTT).Describe(jdTT);
}
