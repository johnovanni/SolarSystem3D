using AstroCore.Astronomy;
using AstroCore.Orbits;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// A moon that a spacecraft passed: JPL's position during the flybys, and the moon's own model at every other date. Its track reaches
/// <see cref="EaseDays"/> past each side of a flyby window, and over that day it glides from one to the other, so nothing jumps.
/// </summary>
public sealed class FlybyMoonOrbit : IOrbitModel
{
    private const double EaseDays = 1;

    private readonly PathTrack _track;
    private readonly IOrbitModel _outside;

    /// <param name="track">JPL's positions, from the same planet as <paramref name="outside"/>.</param>
    /// <param name="outside">The moon's own model. It also gives the period and the orbit figures for every date.</param>
    public FlybyMoonOrbit(PathTrack track, IOrbitModel outside)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(outside);
        _track = track;
        _outside = outside;
    }

    public Vector3d PositionAt(double jdTT)
    {
        double weight = Weight(jdTT);
        if (!(weight > 0)) return _outside.PositionAt(jdTT);
        var precise = _track.RelativeAt(jdTT);
        if (weight >= 1) return precise;
        var outside = _outside.PositionAt(jdTT);
        return outside + (precise - outside) * weight;
    }

    /// <summary>How much JPL's position counts: 1 in a flyby window, 0 outside the track, and a smooth step between.</summary>
    private double Weight(double jdTT)
    {
        foreach (var (start, end, _, _) in _track.Stretches)
        {
            if (!(jdTT > start && jdTT < end)) continue;
            double t = Math.Min(1, Math.Min(jdTT - start, end - jdTT) / EaseDays);
            return t * t * (3 - 2 * t);
        }
        return 0;
    }

    public double? PeriodDays => _outside.PeriodDays;

    /// <summary>
    /// During a flyby, the path over one period centered on the date, so that the moon lies on its line. Otherwise the own model's path.
    /// </summary>
    public IReadOnlyList<Vector3d> SamplePath(double jdTT, int segments, double maxRadiusAu)
    {
        if (!(Weight(jdTT) > 0) || PeriodDays is not double period) return _outside.SamplePath(jdTT, segments, maxRadiusAu);
        var points = new Vector3d[segments + 1];
        for (int k = 0; k <= segments; k++) points[k] = PositionAt(jdTT + period * ((double)k / segments - 0.5));
        return points;
    }

    /// <summary>The own model's orbit figures. During a flyby the source says where the position comes from.</summary>
    public OrbitSummary Describe(double jdTT)
    {
        var figures = _outside.Describe(jdTT);
        double weight = Weight(jdTT);
        if (!(weight > 0)) return figures;
        string position = weight >= 1 ? "JPL Horizons" : "changing between JPL Horizons and the approximate model";
        return figures with { Source = $"Position: {position}. Orbit figures: {figures.Source}" };
    }
}
