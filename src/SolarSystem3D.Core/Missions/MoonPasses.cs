using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// The line of a craft that passes a moon of the planet it is seen from. A moon goes up to 26 km every second, so as seen from the planet the line passes the place where the moon was or will be at the
/// time of each of its points, and can look as if it went right through the moon as it is now. So the part of the line near the moon goes along with it: each point is drawn as far from the moon as the
/// craft is at its time. That part fades into the rest with the distance from the moon, and comes as the craft draws near, so that nothing jumps. The craft is always on the line.
/// </summary>
internal sealed class MoonPasses(PathTrack track, Func<string, double, Vector3d> bodyPositionAt)
{
    private const double AuKm = 149_597_870.7;

    /// <summary>
    /// The moons, and how near the craft must be, in km, for the line to go wholly with one; from twice as far on it begins to. That is 60 radii, where it is 2 degrees wide, but at most a fifth
    /// of its distance from the planet. Charon is not here: it is near to Pluto and goes only 0.2 km a second, and there Pluto matters more.
    /// </summary>
    private static readonly (string Planet, string Moon, double NearKm)[] Moons =
    [
        ("599", "505", 5_000), ("599", "501", 84_000), ("599", "502", 94_000), ("599", "503", 158_000), ("599", "504", 145_000),
        ("699", "601", 12_000), ("699", "602", 15_000), ("699", "603", 32_000), ("699", "604", 34_000), ("699", "605", 46_000), ("699", "606", 150_000), ("699", "607", 8_000), ("699", "608", 44_000),
        ("699", "609", 6_400), ("799", "701", 35_000), ("799", "702", 35_000), ("799", "703", 47_000), ("799", "704", 46_000), ("799", "705", 14_000), ("899", "801", 70_000),
    ];

    /// <summary>From when to when the craft is near a moon, so that an earlier or later pass of the same moon does not count.</summary>
    private sealed record Pass(string Moon, double NearKm, double From, double To);

    /// <param name="Moon">The moon, if the line there is more as seen from it than from the planet, or null.</param>
    /// <param name="Placed">Where to draw a place of the path, by its date and where it is from the planet then.</param>
    /// <param name="FromMoon">How far such a place is from the nearest of the moons being passed, in AU: the pieces of the line are shorter near one. Infinite outside the passes.</param>
    /// <param name="Clear">Takes out of a line, given as pairs of points, what lies around the moon but was flown at another time, when the moon was elsewhere: orbits often cross where they met before.</param>
    public sealed record Passed(string? Moon, Func<double, Vector3d, Vector3d> Placed, Func<double, Vector3d, double> FromMoon, Func<List<PathLines.Point>, List<PathLines.Point>> Clear);

    /// <summary>How near a craft must be to a moon for the line to go wholly with it, km.</summary>
    internal static double NearKmOf(string moon) => Moons.Single(m => m.Moon == moon).NearKm;

    private readonly Dictionary<string, Pass> _found = [];
    private readonly Dictionary<(string Moon, double Jd), Vector3d> _moons = [];

    /// <summary>What is being passed at a date: the moon, and where to draw each place of the path. Null far from every moon.</summary>
    /// <param name="planet">The body that the line is drawn around, where the craft must be at the date.</param>
    public Passed? At(string planet, double jdNow)
    {
        var passes = Moons.Where(m => m.Planet == planet).Select(m => Find(m.Planet, m.Moon, m.NearKm, jdNow)).OfType<Pass>().ToArray();
        if (passes.Length == 0) return null;
        if (_moons.Count > 100_000) _moons.Clear();
        var now = passes.Select(p => MoonAt(planet, p.Moon, jdNow)).ToArray();
        var parts = Parts(jdNow, CraftAt(planet, jdNow));
        if (parts.All(p => p == 0)) return null;
        int most = Array.IndexOf(parts, parts.Max());
        return new(parts[most] >= 0.5 ? passes[most].Moon : null, (jd, place) =>
        {
            var there = Parts(jd, place);
            var moved = place;
            for (int k = 0; k < passes.Length; k++)
                if (parts[k] * there[k] > 0) moved += (now[k] - MoonAt(planet, passes[k].Moon, jd)) * (parts[k] * there[k]);
            return moved;
        }, (jd, place) =>
        {
            double least = double.PositiveInfinity;
            foreach (var pass in passes)
                if (pass.From <= jd && jd <= pass.To) least = Math.Min(least, (place - MoonAt(planet, pass.Moon, jd)).Length);
            return least;
        }, pieces => parts[most] >= 0.5 ? Cleared(pieces, passes[most], now[most]) : pieces);

        // How much a place of a date goes with each moon, from 0 to 1. Near two of them it goes with the one that it is nearer to for its size.
        double[] Parts(double jd, Vector3d place)
        {
            var near = new double[passes.Length];
            for (int k = 0; k < passes.Length; k++)
                if (passes[k].From <= jd && jd <= passes[k].To) near[k] = Nearness((place - MoonAt(planet, passes[k].Moon, jd)).Length * AuKm, passes[k].NearKm);
            if (passes.Length == 1) return near;
            return [.. near.Select((n, k) => near.Where((_, j) => j != k).Aggregate(n, (part, other) => part * (1 - other)))];
        }
    }

    /// <summary>The pieces without what lies within a twelfth of the near distance of the moon, about 5 radii, but for those of the pass itself.</summary>
    private static List<PathLines.Point> Cleared(List<PathLines.Point> pieces, Pass pass, Vector3d moon)
    {
        double radius = pass.NearKm / 12 / AuKm;
        var left = new List<PathLines.Point>(pieces.Count);
        for (int k = 0; k + 1 < pieces.Count; k += 2)
        {
            var (a, b) = (pieces[k], pieces[k + 1]);
            Vector3d from = a.At - moon, along = b.At - a.At;
            double length = along.LengthSquared, half = Vector3d.Dot(from, along), inside = half * half - length * (from.LengthSquared - radius * radius);
            double first = 1, last = 1;
            if ((b.Jd < pass.From || a.Jd > pass.To) && length > 0 && inside > 0)
                (first, last) = (Math.Clamp((-half - Math.Sqrt(inside)) / length, 0, 1), Math.Clamp((-half + Math.Sqrt(inside)) / length, 0, 1));
            if (first == last) left.AddRange([a, b]);
            else
            {
                if (first > 0) left.AddRange([a, Between(a, b, first)]);
                if (last < 1) left.AddRange([Between(a, b, last), b]);
            }
        }
        return left;

        static PathLines.Point Between(PathLines.Point a, PathLines.Point b, double part) =>
            new(a.Jd + (b.Jd - a.Jd) * part, a.At + (b.At - a.At) * part, a.FromCenter + (b.FromCenter - a.FromCenter) * part);
    }

    private static double Nearness(double km, double nearKm)
    {
        double part = Math.Clamp(2 - km / nearKm, 0, 1);
        return part * part * (3 - 2 * part);
    }

    private Vector3d CraftAt(string planet, double jd) => PathLines.PositionIn(track, planet, jd, bodyPositionAt);

    private Vector3d MoonAt(string planet, string moon, double jd)
    {
        if (!_moons.TryGetValue((moon, jd), out var at)) _moons[(moon, jd)] = at = bodyPositionAt(moon, jd) - bodyPositionAt(planet, jd);
        return at;
    }

    private Pass? Find(string planet, string moon, double nearKm, double jdNow)
    {
        double Away(double jd) => (CraftAt(planet, jd) - MoonAt(planet, moon, jd)).Length * AuKm;
        if (Away(jdNow) >= 2 * nearKm) return null;
        if (_found.TryGetValue(moon, out var known) && known.From <= jdNow && jdNow <= known.To) return known;
        return _found[moon] = new(moon, nearKm, Leaves(-1), Leaves(1));

        // No craft comes or goes faster than 90 km/s here, so a step of the time that it needs at least does not step over the end of the pass.
        double Leaves(int way)
        {
            double jd = jdNow;
            while (track.Covers(jd) && Away(jd) is var km && km < 2 * nearKm) jd += way * Math.Max((2 * nearKm - km) / 90, 20) / 86_400;
            return jd;
        }
    }
}
