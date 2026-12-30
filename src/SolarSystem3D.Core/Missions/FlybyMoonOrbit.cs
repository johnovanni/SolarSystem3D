using AstroCore.Astronomy;
using AstroCore.Orbits;
using SolarSystem3D.Core.Orbits;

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
    private readonly MoonPull? _pull;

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

    /// <summary>A moon whose line is its orbit of the date (<see cref="LineAt"/>).</summary>
    internal FlybyMoonOrbit(PathTrack track, IOrbitModel outside, MoonPull? pull) : this(track, outside) => _pull = pull;

    /// <summary>
    /// Whether the track counts at all. If not, this is the own model on every date. Only Halley's Comet has it off, while no craft that flies to it is shown
    /// (<see cref="SmallWorlds.SmallWorld.OnlyOnItsMission"/>).
    /// </summary>
    public bool IsUsed { get; internal set; } = true;

    /// <summary>The own model, which counts outside the track.</summary>
    internal IOrbitModel Outside => _outside;

    /// <summary>The ellipse that the own model is on a date, if it is one.</summary>
    internal KeplerOrbit? EllipseAt(double jdTT) => _outside as KeplerOrbit ?? (_outside as ChangingOrbit)?.At(jdTT);

    private Func<double, Vector3d>? OwnLineAt(double jdTT) => _outside is PairMoonOrbit pair ? pair.LineAt(jdTT) : EllipseAt(jdTT)?.LineAt(jdTT);

    /// <summary>Whether the position on a date is JPL's alone, with nothing of the own model in it.</summary>
    public bool IsPreciseAt(double jdTT) => Weight(jdTT) >= 1;

    public Vector3d PositionAt(double jdTT) => PositionAt(jdTT, Weight(jdTT));

    /// <summary>Whether it glides on a date, from JPL's place to that of the own model or back. A moon can go far then in a short time: those two are up to 45 degrees apart.</summary>
    public bool IsGlidingAt(double jdTT) => Weight(jdTT) is > 0 and < 1;

    /// <summary>
    /// The orbit that a moon is on at a date, while the track counts: the place after a part of a turn from where it is then. Between JPL's orbit and the own model's it glides as the moon does, so the moon is always on it.
    /// While the own model holds, it is that one's; null for an asteroid. For Halley's Comet it is JPL's path, closed by the ellipse of the date.
    /// </summary>
    internal Func<double, Vector3d>? LineAt(double jdTT)
    {
        // Halley's Comet on its mission: beyond the track the ellipse of the date all round, so that the line closes.
        if (_outside is ChangingOrbit changing)
        {
            var ellipse = changing.At(jdTT);
            double turn = ellipse.PeriodDays!.Value;
            return part => Place(jdTT + turn * part, Weight(jdTT + turn * part), ellipse);
        }
        double weight = Weight(jdTT);
        if (!(weight > 0)) return OwnLineAt(jdTT);
        if (_pull is null || PeriodDays is not double period) return null;
        var here = PositionAt(jdTT, weight);
        var precise = _pull.OrbitAt(_track, jdTT);
        var own = OwnLineAt(jdTT) ?? (part => _outside.PositionAt(jdTT + period * part));
        return part =>
        {
            if (part == 0) return here;
            var place = precise(part);
            if (weight >= 1) return place;
            var outside = own(part);
            return outside + (place - outside) * weight;
        };
    }

    /// <summary>The position with the track, whether it is used now or not: the path of a craft that flies past is always counted from there.</summary>
    internal Vector3d InPlaceAt(double jdTT) => PositionAt(jdTT, WeightOfTheTrack(jdTT));

    private Vector3d PositionAt(double jdTT, double weight) => Place(jdTT, weight, _outside);

    private Vector3d Place(double jdTT, double weight, IOrbitModel own)
    {
        if (!(weight > 0)) return own.PositionAt(jdTT);
        var precise = _track.RelativeAt(jdTT);
        if (weight >= 1) return precise;
        var outside = own.PositionAt(jdTT);
        return outside + (precise - outside) * weight;
    }

    /// <summary>How much JPL's position counts: 1 in a flyby window, 0 outside the track, and a smooth step between.</summary>
    private double Weight(double jdTT) => IsUsed ? WeightOfTheTrack(jdTT) : 0;

    private double WeightOfTheTrack(double jdTT)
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
    /// During a flyby, a moon's orbit of the date, or an asteroid's path over one period centered on the date, so that the body lies on its line. Otherwise the own model's path.
    /// </summary>
    public IReadOnlyList<Vector3d> SamplePath(double jdTT, int segments, double maxRadiusAu)
    {
        if (!(Weight(jdTT) > 0) || PeriodDays is not double period) return _outside.SamplePath(jdTT, segments, maxRadiusAu);
        var points = new Vector3d[segments + 1];
        // Halley's Comet hurries round the Sun in months of its 76 years: points evenly in time would cut straight across there. So evenly around the ellipse, from one farthest point to the next.
        if (EllipseAt(jdTT) is { IsClosed: true, Eccentricity: > 0.9 } own)
        {
            double perihelion = jdTT - Math.IEEERemainder(own.MeanAnomalyAtEpoch + own.MeanMotion * (jdTT - own.Epoch), Math.Tau) / own.MeanMotion;
            for (int k = 0; k <= segments; k++)
            {
                double around = Math.Tau * ((double)k / segments - 0.5);
                double when = perihelion + (around - own.Eccentricity * Math.Sin(around)) / own.MeanMotion;
                points[k] = Place(when, Weight(when), own); // the ellipse of the date all round, so that the line closes
            }
            return points;
        }
        var line = LineAt(jdTT) ?? (part => PositionAt(jdTT + period * part));
        for (int k = 0; k <= segments; k++) points[k] = line((double)k / segments - 0.5);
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
