using AstroCore.Astronomy;
using AstroCore.Orbits;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.SmallWorlds;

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

    /// <summary>
    /// Ends of a turn that are farther apart than this part of their distance are left so: Earth's pull in 2029 gives Apophis another orbit, and a line brought together over that would be none of its orbits.
    /// Leucus, a Trojan of Jupiter, comes to 0.22.
    /// </summary>
    private const double Widest = 0.3;

    /// <summary>Only the Moon's path is computed and shorter than this, in days.</summary>
    private const double Month = 60;

    /// <summary>The line over one period with the body in the middle of it, from its far side round to its far side.</summary>
    /// <param name="orbit">An orbit with a period.</param>
    /// <param name="jdTT">The date.</param>
    /// <param name="samples">How many pieces the line has.</param>
    public static IReadOnlyList<Vector3d> Around(IOrbitModel orbit, double jdTT, int samples)
    {
        ArgumentNullException.ThrowIfNull(orbit);
        // Halley's Comet on its own orbit: the ellipse of the date, which closes. Half a turn before and after, its figures are others.
        if ((orbit is FlybyMoonOrbit { IsUsed: false } unused ? unused.Outside : orbit) is ChangingOrbit changing) orbit = changing.At(jdTT);
        double period = orbit.PeriodDays ?? throw new ArgumentException("The orbit has no period.", nameof(orbit));
        var kepler = orbit as KeplerOrbit ?? (orbit as FlybyMoonOrbit)?.EllipseAt(jdTT);
        // Plain loops: the lines of a hundred moons are made anew while the clock runs fast.
        int half = Math.Max(1, samples / 2);
        // A moon's line is its orbit as it lies on the date; any other body's goes through the places where it is within half a period.
        var at = orbit switch { FlybyMoonOrbit moon => moon.LineAt(jdTT), PairMoonOrbit pair => pair.LineAt(jdTT), _ => kepler?.LineAt(jdTT) };
        bool comesApart = at is null && (orbit is FlybyMoonOrbit or CompanionOrbit || (kepler is null && period < Month));
        at ??= part => orbit.PositionAt(jdTT + period * part);
        if (kepler is not { IsClosed: true, Eccentricity: > Long })
        {
            if (comesApart) at = Closed(at, -0.5);
            var even = new Vector3d[2 * half + 1];
            for (int k = -half; k <= half; k++) even[k + half] = at(Cube(k, half) / 2);
            return even;
        }

        double e = kepler.Eccentricity;
        double now = Conic.SolveElliptic(kepler.MeanAnomalyAtEpoch + kepler.MeanMotion * (jdTT - kepler.Epoch), e), sinNow = Math.Sin(now);
        if (comesApart) at = Closed(at, e * sinNow / Math.PI - 0.5); // the far side is not half a period away
        // Half of the places are close together near the body. The other half are after even turns. All are counted from the body, round the orbit.
        int quarter = Math.Max(1, samples / 4), count = 0;
        var around = new double[2 * quarter + 1 + half + 1];
        for (int k = -quarter; k <= quarter; k++) around[count++] = Math.PI * Cube(k, quarter);
        foreach (double angle in EvenTurns(e, half))
        {
            double ahead = Math.IEEERemainder(angle - now, Math.Tau);
            if (Math.Abs(ahead) > 10 * Same) around[count++] = ahead;
        }
        Array.Sort(around, 0, count);
        var places = new List<Vector3d>(count);
        double last = double.NegativeInfinity;
        for (int k = 0; k < count; k++)
        {
            double ahead = around[k];
            if (ahead - last < Same) continue;
            last = ahead;
            // From the eccentric anomaly to the date, by Kepler's equation; counted from the body's own place, so that it is exactly there.
            places.Add(at((ahead - e * (Math.Sin(now + ahead) - sinNow)) / Math.Tau));
        }
        return places;
    }

    /// <summary>
    /// A path over one turn, with its ends brought together. The Sun changes the Moon's orbit from month to month, so on the far side they are up to 12,000 km apart (SS-062).
    /// The planets do the same to the small worlds that craft visit, over years. Each place gives way by a share of that gap
    /// that grows with the third power of its distance from the body: nothing near it, and half of the gap at each end.
    /// </summary>
    /// <param name="from">Where the turn begins, in turns from the body.</param>
    private static Func<double, Vector3d> Closed(Func<double, Vector3d> path, double from)
    {
        double to = from + 1;
        Vector3d first = path(from), last = path(to), share = (last - first) / (to * to * to - from * from * from);
        if ((last - first).Length > Widest * last.Length) return path;
        return part => path(part) - share * (part * part * part);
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
        var added = Enumerable.Range(-16, 33).Select(k => orbit.PositionAt(jdTT + days * Cube(k, 16))).Where(p => Part(from, to, p) is > 0 and < 1).ToList();
        if (Part(from, to, added[^1]) < Part(from, to, added[0])) added.Reverse();
        return [.. line.Take(piece + 1), .. added, .. line.Skip(piece + 1)];
    }

    /// <summary>
    /// A line through places of an orbit, with more between two of them wherever the piece would leave the orbit by too much for a camera near the Sun. A comet's line needs that: places after even angles lie at
    /// 1 AU and then at 60, and from beside the Sun the last piece makes a sharp corner.
    /// </summary>
    /// <param name="angles">The first places, in order.</param>
    /// <param name="at">The place at an angle, from the Sun or the planet.</param>
    /// <param name="pieces">Seen from the Sun, no piece is farther off than those of a circle of so many.</param>
    internal static IReadOnlyList<Vector3d> Rounded(IReadOnlyList<double> angles, Func<double, Vector3d> at, int pieces)
    {
        var line = new List<Vector3d>(2 * angles.Count);
        if (angles.Count == 0) return line;
        double off = Math.Tau / pieces * (Math.Tau / pieces) / 8;
        line.Add(at(angles[0]));
        for (int k = 1; k < angles.Count; k++) Go(angles[k - 1], line[^1], angles[k], at(angles[k]), 12);
        return line;

        void Go(double fromAngle, Vector3d from, double toAngle, Vector3d to, int halvings)
        {
            double angle = (fromAngle + toAngle) / 2;
            var middle = at(angle);
            var piece = to - from;
            if (halvings > 0 && Vector3d.Cross(middle - from, piece).Length > off * middle.Length * piece.Length)
            {
                Go(fromAngle, from, angle, middle, halvings - 1);
                Go(angle, middle, toAngle, to, halvings - 1);
            }
            else line.Add(to);
        }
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

    /// <summary>From -1 to 1 for k from -half to half, close together around 0, which is one of them.</summary>
    private static double Cube(int k, int half)
    {
        double u = (double)k / half;
        return u * u * u;
    }

    private static double Part(Vector3d from, Vector3d to, Vector3d place) => Vector3d.Dot(place - from, to - from) / (to - from).LengthSquared;
}
