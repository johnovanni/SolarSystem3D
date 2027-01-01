using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// The line of a craft that passes a moon of the planet it is seen from. A moon goes up to 26 km every second, so as seen from the planet the line passes the place where the moon was or will be at the
/// time of each of its points, and can look as if it went right through the moon as it is now. So while the craft is near a moon only the path near it is drawn, as seen from the moon: each point as far
/// from it as the craft is at its time. The ends of that fade away. They cannot be led over into the path as seen from the planet, as that is another line: it would have bends that were never flown.
/// Where one line takes the place of the other, both are faint. The craft is always on the line.
/// </summary>
internal sealed class MoonPasses(PathTrack track, Func<string, double, Vector3d> bodyPositionAt)
{
    private const double AuKm = 149_597_870.7;

    /// <summary>
    /// The moons, and how near the craft must be, in km, for the line to go with one (<see cref="Changes"/>). That is 60 radii, where it is 2 degrees wide, but at most a fifth
    /// of its distance from the planet. Charon is not here: it is near to Pluto and goes only 0.2 km a second, and there Pluto matters more.
    /// </summary>
    private static readonly (string Planet, string Moon, double NearKm)[] Moons =
    [
        ("599", "505", 5_000), ("599", "501", 84_000), ("599", "502", 94_000), ("599", "503", 158_000), ("599", "504", 145_000),
        ("699", "601", 12_000), ("699", "602", 15_000), ("699", "603", 32_000), ("699", "604", 34_000), ("699", "605", 46_000), ("699", "606", 150_000), ("699", "607", 8_000), ("699", "608", 44_000),
        ("699", "609", 6_400), ("799", "701", 35_000), ("799", "702", 35_000), ("799", "703", 47_000), ("799", "704", 46_000), ("799", "705", 14_000), ("899", "801", 70_000),
    ];

    /// <summary>In near distances: where the lines change places; how long before and after that they are fainter; from where on the line near the moon fades, and where it is gone.</summary>
    private const double Changes = 1.125, Fades = 0.125, Whole = 1.25, Gone = 2;

    /// <summary>The line is never fainter than this, so that there is always one.</summary>
    private const double Faintest = 0.25;

    /// <summary>From when to when the craft is near enough to a moon for the line there to be seen. An earlier or later pass of the same moon is another one.</summary>
    private sealed record Pass(string Moon, double NearKm, double From, double To);

    /// <summary>The line near a moon.</summary>
    /// <param name="From">The line begins on this date, and ends on <paramref name="To"/>.</param>
    /// <param name="Placed">Where to draw a place of the path, by its date and where it is from the planet then.</param>
    /// <param name="FromMoon">How far such a place is from the moon, in AU: the pieces of the line are shorter near it.</param>
    public sealed record Passed(string Moon, double From, double To, PathFade Fade, Func<double, Vector3d, Vector3d> Placed, Func<double, Vector3d, double> FromMoon);

    /// <summary>How near a craft must be to a moon for the line to go with it, km, but for an eighth.</summary>
    internal static double NearKmOf(string moon) => Moons.Single(m => m.Moon == moon).NearKm;

    private readonly Dictionary<string, Pass> _found = [];
    private readonly Dictionary<(string Moon, double Jd), Vector3d> _moons = [];

    /// <summary>The line near the moon that is being passed at a date, or null for the line as seen from the planet, and how strongly to draw it, up to 1.</summary>
    /// <param name="planet">The body that the line is drawn around, where the craft must be at the date.</param>
    public (Passed? Line, double Strength) At(string planet, double jdNow)
    {
        // The nearest moon, and the next one, for their sizes.
        (string Moon, double NearKm, double Away) least = ("", 0, double.PositiveInfinity);
        double next = double.PositiveInfinity;
        Vector3d? craft = null;
        foreach (var (around, moon, nearKm) in Moons)
        {
            if (around != planet) continue;
            double away = ((craft ??= CraftAt(planet, jdNow)) - MoonAt(planet, moon, jdNow)).Length * AuKm / nearKm;
            if (away < least.Away) (least, next) = ((moon, nearKm, away), least.Away);
            else next = Math.Min(next, away);
        }
        if (_moons.Count > 100_000) _moons.Clear();
        double strength = Math.Clamp(Math.Abs(least.Away - Changes) / Fades, Faintest, 1);
        if (least.Away >= Changes) return (null, strength);
        if (next < Changes) strength = Math.Min(strength, Math.Clamp((next - least.Away) / Fades, Faintest, 1)); // near to both, the line changes from one to the other
        var pass = Find(planet, least.Moon, least.NearKm, jdNow);
        var now = MoonAt(planet, pass.Moon, jdNow);
        return (new(pass.Moon, pass.From, pass.To, new(now, Whole * pass.NearKm / AuKm, Gone * pass.NearKm / AuKm),
            (jd, place) => place - MoonAt(planet, pass.Moon, jd) + now, (jd, place) => (place - MoonAt(planet, pass.Moon, jd)).Length), strength);
    }

    private Vector3d CraftAt(string planet, double jd) => PathLines.PositionIn(track, planet, jd, bodyPositionAt);

    private Vector3d MoonAt(string planet, string moon, double jd)
    {
        if (!_moons.TryGetValue((moon, jd), out var at)) _moons[(moon, jd)] = at = bodyPositionAt(moon, jd) - bodyPositionAt(planet, jd);
        return at;
    }

    private Pass Find(string planet, string moon, double nearKm, double jdNow)
    {
        double Away(double jd) => (CraftAt(planet, jd) - MoonAt(planet, moon, jd)).Length * AuKm;
        if (_found.TryGetValue(moon, out var known) && known.From <= jdNow && jdNow <= known.To) return known;
        return _found[moon] = new(moon, nearKm, Leaves(-1), Leaves(1));

        // No craft comes or goes faster than 90 km/s here, so a step of the time that it needs at least does not step over the end of the pass.
        double Leaves(int way)
        {
            double jd = jdNow;
            while (track.Covers(jd) && Away(jd) is var km && km < Gone * nearKm) jd += way * Math.Max((Gone * nearKm - km) / 90, 20) / 86_400;
            return jd;
        }
    }
}
