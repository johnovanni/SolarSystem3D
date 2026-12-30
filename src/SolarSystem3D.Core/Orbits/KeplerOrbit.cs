using AstroCore.Astronomy;
using AstroCore.Orbits;

namespace SolarSystem3D.Core.Orbits;

/// <summary>
/// Two-body Keplerian orbit with optional uniform precession of node and apsides.
/// Used for asteroids, comets and natural satellites (JPL mean elements).
/// </summary>
/// <remarks>
/// Angles are measured in a reference plane described by <see cref="Frame"/> (identity = J2000 ecliptic).
/// The node and the argument of periapsis drift linearly; the mean anomaly advances at <see cref="MeanMotion"/>.
/// </remarks>
public sealed class KeplerOrbit : IOrbitModel
{
    private const double AuKm = 149_597_870.7;
    private readonly Matrix3d? _cachedRotation;

    public double PeriapsisDistance { get; }   // AU
    public double Eccentricity { get; }
    public double Inclination { get; }         // rad
    public double AscendingNode { get; }       // rad, at epoch
    public double ArgPeriapsis { get; }        // rad, at epoch
    public double Epoch { get; }               // TT JD
    public double MeanAnomalyAtEpoch { get; }  // rad (unused for parabolic orbits)
    public double MeanMotion { get; }          // rad/day (rate of mean anomaly)
    public double NodeRate { get; }            // rad/day
    public double ApsisRate { get; }           // rad/day (argument of periapsis)
    /// <summary>A slow swing ahead of the even motion and behind it: how far (rad), how fast (rad/day) and where in it the epoch is (rad). Mimas and Tethys have one.</summary>
    public (double Size, double Rate, double Phase) Swing { get; private init; }
    public double SqrtGm { get; }              // AU^1.5/day
    public Matrix3d Frame { get; }
    public string ReferencePlaneName { get; }
    public string Source { get; }

    public double SemiMajorAxis => Math.Abs(Eccentricity - 1) < 1e-7 ? double.PositiveInfinity : PeriapsisDistance / (1 - Eccentricity);
    public bool IsParabolic => Math.Abs(Eccentricity - 1) < 1e-7;
    public bool IsClosed => Eccentricity < 1 && !IsParabolic;

    private KeplerOrbit(double q, double e, double i, double node, double w, double epoch, double m0, double n,
                        double nodeRate, double apsisRate, double sqrtGm, Matrix3d frame, string planeName, string source)
    {
        PeriapsisDistance = q; Eccentricity = e; Inclination = i; AscendingNode = node; ArgPeriapsis = w;
        Epoch = epoch; MeanAnomalyAtEpoch = m0; MeanMotion = n; NodeRate = nodeRate; ApsisRate = apsisRate;
        SqrtGm = sqrtGm; Frame = frame; ReferencePlaneName = planeName; Source = source;
        if (nodeRate == 0 && apsisRate == 0)
            _cachedRotation = frame * Conic.OrbitRotation(i, node, w);
    }

    /// <summary>Heliocentric orbit from classic elements (a in AU, angles in degrees) — e.g. JPL SBDB asteroids.</summary>
    public static KeplerOrbit FromMeanAnomaly(double aAu, double e, double iDeg, double nodeDeg, double argPeriDeg,
                                              double meanAnomalyDeg, double epochJd, string source = "JPL SBDB osculating elements")
    {
        const double d = Frames.Deg;
        double n = Conic.GaussK / Math.Pow(Math.Abs(aAu), 1.5);
        return new KeplerOrbit(aAu * (1 - e), e, iDeg * d, nodeDeg * d, argPeriDeg * d, epochJd, meanAnomalyDeg * d, n,
                               0, 0, Conic.GaussK, Matrix3d.Identity, "J2000 ecliptic", source);
    }

    /// <summary>Heliocentric orbit from perihelion distance and time of perihelion — e.g. JPL SBDB comets.</summary>
    public static KeplerOrbit FromPerihelion(double qAu, double e, double iDeg, double nodeDeg, double argPeriDeg,
                                             double perihelionJd, string source = "JPL SBDB osculating elements")
    {
        const double d = Frames.Deg;
        double n = 0;
        if (Math.Abs(e - 1) >= 1e-7)
            n = Conic.GaussK / Math.Pow(Math.Abs(qAu / (1 - e)), 1.5);
        return new KeplerOrbit(qAu, e, iDeg * d, nodeDeg * d, argPeriDeg * d, perihelionJd, 0, n,
                               0, 0, Conic.GaussK, Matrix3d.Identity, "J2000 ecliptic", source);
    }

    /// <summary>
    /// Planet-centric satellite orbit from JPL mean elements.
    /// </summary>
    /// <param name="periodDays">Orbital period; sets the mean-anomaly rate unless <paramref name="meanAnomalyRateDegPerDay"/> is given.</param>
    /// <param name="apsisPeriodYears">The time in which the long axis goes round once in the plane of the orbit (0 or NaN = never). Negative: it turns against the moon's motion, as that of Hyperion.</param>
    /// <param name="nodePeriodYears">The time in which the node goes round once, against the moon's motion (0 or NaN = never). Negative: with it.</param>
    /// <param name="meanAnomalyRateDegPerDay">Mean-anomaly rate calibrated against JPL Horizons, if available.</param>
    /// <param name="source">Where the figures come from, for the user, if not from JPL's table.</param>
    /// <param name="swing">The slow swing of a moon that another one pulls ahead and back: how far, in how many years, and where in the swing the epoch is.</param>
    public static KeplerOrbit ForSatellite(double aKm, double e, double argPeriDeg, double meanAnomalyDeg, double iDeg,
                                           double nodeDeg, double periodDays, double apsisPeriodYears, double nodePeriodYears,
                                           double epochJd, Matrix3d frame, string planeName, double? meanAnomalyRateDegPerDay = null, string? source = null,
                                           (double Deg, double Years, double PhaseDeg)? swing = null)
    {
        const double d = Frames.Deg;
        double aAu = aKm / AuKm;
        double n = meanAnomalyRateDegPerDay is double rate ? rate * d : 2 * Math.PI / periodDays;
        double apsisRate = apsisPeriodYears is > 0 or < 0 ? 2 * Math.PI / (apsisPeriodYears * AstroTime.DaysPerJulianYear) : 0;
        double nodeRate = nodePeriodYears is > 0 or < 0 ? -2 * Math.PI / (nodePeriodYears * AstroTime.DaysPerJulianYear) : 0;
        // For a moon that goes round backward, "against its motion" is forward. The axis is counted along the orbit, so it needs no change (SS-009).
        if (iDeg > 90) nodeRate = -nodeRate;
        // sqrt(GM_planet) implied by Kepler's third law, used only for parabolic fallbacks.
        double sqrtGm = n * Math.Pow(aAu, 1.5);
        return new KeplerOrbit(aAu * (1 - e), e, iDeg * d, nodeDeg * d, argPeriDeg * d, epochJd, meanAnomalyDeg * d, n,
                               nodeRate, apsisRate, sqrtGm, frame, planeName,
                               source ?? (meanAnomalyRateDegPerDay.HasValue ? "JPL mean satellite elements, phase calibrated to JPL Horizons"
                                                                  : "JPL mean satellite elements"))
        {
            Swing = swing is var (deg, years, phase) ? (deg * d, 2 * Math.PI / (years * AstroTime.DaysPerJulianYear), phase * d) : default,
        };
    }

    /// <summary>The time for one turn as seen against the stars. On an orbit that goes round backward, a node that moves forward comes to meet the body.</summary>
    public double? PeriodDays => IsClosed ? 2 * Math.PI / (MeanMotion + ApsisRate + (Inclination > Math.PI / 2 ? -NodeRate : NodeRate)) : null;

    private (double node, double argPeri) AnglesAt(double jd)
    {
        double dt = jd - Epoch;
        return (AscendingNode + NodeRate * dt, ArgPeriapsis + ApsisRate * dt);
    }

    private double MeanAnomalyAt(double jd) => MeanAnomalyAtEpoch + MeanMotion * (jd - Epoch) + Swing.Size * Math.Sin(Swing.Phase + Swing.Rate * (jd - Epoch));

    private Matrix3d RotationAt(double jd)
    {
        if (_cachedRotation.HasValue) return _cachedRotation.Value;
        var (node, w) = AnglesAt(jd);
        return Frame * Conic.OrbitRotation(Inclination, node, w);
    }

    public Vector3d PositionAt(double jdTT)
    {
        double x, y;
        if (IsParabolic)
        {
            (x, y) = Conic.PlanePositionFromTime(PeriapsisDistance, Eccentricity, jdTT - Epoch, SqrtGm);
        }
        else
        {
            (x, y) = Conic.PlanePositionFromMeanAnomaly(SemiMajorAxis, Eccentricity, MeanAnomalyAt(jdTT));
        }
        return RotationAt(jdTT) * new Vector3d(x, y, 0);
    }

    /// <summary>
    /// The orbit as it lies on a date: the place after a part of a turn from where the body is then. Null for an orbit that does not turn, whose places are the same on every date. One that turns does not come back to where it
    /// began, and the line of its places would have a gap.
    /// </summary>
    internal Func<double, Vector3d>? LineAt(double jdTT)
    {
        if (_cachedRotation.HasValue || !IsClosed) return null;
        var rot = RotationAt(jdTT);
        double now = MeanAnomalyAt(jdTT);
        return part =>
        {
            var (x, y) = Conic.PlanePositionFromMeanAnomaly(SemiMajorAxis, Eccentricity, now + Math.Tau * part);
            return rot * new Vector3d(x, y, 0);
        };
    }

    public IReadOnlyList<Vector3d> SamplePath(double jdTT, int segments, double maxRadiusAu)
    {
        var rot = RotationAt(jdTT);
        // All of an ellipse, after even turns: its far end is as round as the end at the Sun.
        if (IsClosed && SemiMajorAxis * (1 + Eccentricity) <= maxRadiusAu)
        {
            double a = SemiMajorAxis, narrow = Math.Sqrt((1 - Eccentricity) * (1 + Eccentricity));
            return OrbitLine.Rounded([.. OrbitLine.EvenTurns(Eccentricity, segments)], around => rot * new Vector3d(a * (Math.Cos(around) - Eccentricity), a * narrow * Math.Sin(around), 0), segments);
        }
        double p = PeriapsisDistance * (1 + Eccentricity);
        return OrbitLine.Rounded([.. Conic.SamplePlaneCurve(PeriapsisDistance, Eccentricity, segments, maxRadiusAu, out _).Select(place => Math.Atan2(place.y, place.x))],
            from => rot * (new Vector3d(Math.Cos(from), Math.Sin(from), 0) * (p / (1 + Eccentricity * Math.Cos(from)))), segments);
    }

    public OrbitSummary Describe(double jdTT) => new(
        IsParabolic ? null : SemiMajorAxis,
        Eccentricity,
        Inclination / Frames.Deg,
        PeriapsisDistance,
        IsClosed ? SemiMajorAxis * (1 + Eccentricity) : null,
        PeriodDays,
        ReferencePlaneName,
        Source);
}
