using AstroCore.Astronomy;
using AstroCore.Orbits;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.Core.Orbits;

/// <summary>
/// Which places of an orbit its line goes through. A body on a long narrow orbit hurries round the Sun in months and takes decades for the rest, so places evenly apart in time leave corners there. Places after
/// even turns of the line leave none anywhere. The body itself is always one of the places, and near it they are close together: a camera beside the body sees only that part.
/// </summary>
public static class OrbitLine
{
    /// <summary>Above this eccentricity, places evenly apart in time would leave corners that show.</summary>
    private const double Long = 0.2;

    /// <summary>Two places nearer to each other than this, in radians round the orbit, are one. Close to the Sun a date, which is good to 40 microseconds, could not tell them apart, and the line between would point anywhere.</summary>
    private const double Same = 1e-7;

    /// <summary>The line over one period with the body in the middle of it, from its far side round to its far side.</summary>
    /// <param name="orbit">An orbit with a period.</param>
    /// <param name="jdTT">The date.</param>
    /// <param name="samples">How many pieces the line has.</param>
    public static IReadOnlyList<Vector3d> Around(IOrbitModel orbit, double jdTT, int samples)
    {
        ArgumentNullException.ThrowIfNull(orbit);
        double period = orbit.PeriodDays ?? throw new ArgumentException("The orbit has no period.", nameof(orbit));
        var kepler = orbit as KeplerOrbit ?? (orbit as FlybyMoonOrbit)?.Outside as KeplerOrbit;
        if (kepler is not { IsClosed: true, Eccentricity: > Long }) return [.. Cubes(samples).Select(u => orbit.PositionAt(jdTT + period / 2 * u))];

        double e = kepler.Eccentricity, mean = kepler.MeanAnomalyAtEpoch + kepler.MeanMotion * (jdTT - kepler.Epoch);
        mean = Math.IEEERemainder(mean, Math.Tau);
        double now = Conic.SolveElliptic(mean, e);
        // Half of the places are close together near the body. The other half are after even turns.
        var around = Cubes(samples / 2).Select(u => Math.PI * u).Concat(EvenTurns(e, samples / 2).Select(angle => Math.IEEERemainder(angle - now, Math.Tau)).Where(ahead => Math.Abs(ahead) > 10 * Same));
        var places = new List<Vector3d>(samples + 1);
        double last = double.NegativeInfinity;
        foreach (double ahead in around.Order())
        {
            if (ahead - last < Same) continue;
            last = ahead;
            // From the eccentric anomaly to the date, by Kepler's equation; counted from the body's own place, so that it is exactly there.
            double days = (ahead - e * (Math.Sin(now + ahead) - Math.Sin(now))) / Math.Tau * period;
            places.Add(orbit.PositionAt(jdTT + days));
        }
        return places;
    }

    /// <summary>A line that was made without the body, with places added on both sides of it, so that it goes through it.</summary>
    public static IReadOnlyList<Vector3d> Through(IReadOnlyList<Vector3d> line, IOrbitModel orbit, double jdTT)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(orbit);
        var body = orbit.PositionAt(jdTT);
        // The piece that passes nearest to the body is the one that cuts the bow it is on.
        int piece = -1;
        double nearest = double.PositiveInfinity;
        for (int k = 0; k + 1 < line.Count; k++)
        {
            double part = Part(line[k], line[k + 1], body);
            if (!(part > 0 && part < 1)) continue;
            double off = (line[k] + (line[k + 1] - line[k]) * part - body).Length;
            if (off < nearest) (piece, nearest) = (k, off);
        }
        if (piece < 0) return line; // it is beyond the ends
        Vector3d from = line[piece], to = line[piece + 1];
        double speed = (orbit.PositionAt(jdTT + 0.5) - orbit.PositionAt(jdTT - 0.5)).Length, days = (to - from).Length / speed;
        var added = Cubes(32).Select(u => orbit.PositionAt(jdTT + days * u)).Where(p => Part(from, to, p) is > 0 and < 1).ToList();
        if (Part(from, to, added[^1]) < Part(from, to, added[0])) added.Reverse();
        return [.. line.Take(piece + 1), .. added, .. line.Skip(piece + 1)];
    }

    /// <summary>
    /// The eccentric anomalies of an ellipse, from one far end round to it again, between which its line turns by equal angles: close together at both ends, and far apart on the sides, which are nearly straight.
    /// </summary>
    internal static IEnumerable<double> EvenTurns(double e, int count)
    {
        double narrow = Math.Sqrt((1 - e) * (1 + e));
        for (int k = 0; k <= count; k++)
        {
            double turn = Math.PI * (2.0 * k / count - 1);
            yield return k == 0 ? -Math.PI : k == count ? Math.PI : Math.Atan2(narrow * Math.Sin(turn), Math.Cos(turn));
        }
    }

    /// <summary>From -1 to 1, close together around 0, which is one of them.</summary>
    private static IEnumerable<double> Cubes(int count)
    {
        int half = Math.Max(1, count / 2);
        for (int k = -half; k <= half; k++) yield return Math.Pow((double)k / half, 3);
    }

    private static double Part(Vector3d from, Vector3d to, Vector3d place) => Vector3d.Dot(place - from, to - from) / (to - from).LengthSquared;
}
