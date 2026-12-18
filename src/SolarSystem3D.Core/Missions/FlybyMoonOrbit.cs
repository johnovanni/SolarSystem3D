using AstroCore.Astronomy;
using AstroCore.Orbits;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// A moon that a spacecraft passed: JPL's position during the flybys, and the moon's own model at every other date. Its track reaches
/// a day past each side of a flyby window, and over that day it glides from one to the other, so nothing jumps. An asteroid is the same, with a track of a
/// century and a year on each side (<see cref="MissionSmallBodies"/>).
/// </summary>
public sealed class FlybyMoonOrbit : IOrbitModel
{
    private readonly PathTrack _track;
    private readonly IOrbitModel _outside;
    private readonly double _easeDays;

    /// <param name="track">JPL's positions, from the same planet as <paramref name="outside"/>.</param>
    /// <param name="outside">The moon's own model. It also gives the period and the orbit figures for every date.</param>
    /// <param name="easeDays">How long it glides at each end of a stretch of the track, in days.</param>
    public FlybyMoonOrbit(PathTrack track, IOrbitModel outside, double easeDays = 1)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(outside);
        _track = track;
        _outside = outside;
        _easeDays = easeDays;
    }

    /// <summary>Whether the position on a date is JPL's alone, with nothing of the own model in it.</summary>
    public bool IsPreciseAt(double jdTT) => Weight(jdTT) >= 1;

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
            double t = Math.Min(1, Math.Min(jdTT - start, end - jdTT) / _easeDays);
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
