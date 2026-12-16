using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;

namespace SolarSystem3D.Core.Missions;

/// <summary>A body near the spacecraft.</summary>
/// <param name="HeightKm">How far the craft is above its surface (<see cref="SurfaceHeight"/>).</param>
/// <param name="Speed">Of the craft relative to it, km/s.</param>
public sealed record NearBody(CelestialBody Body, double HeightKm, double Speed);

/// <summary>
/// What the app says about a spacecraft at a date. All of it is worked out for that date from the path and the bodies' orbits, so it does not
/// matter whether the bodies have been moved to it yet.
/// </summary>
/// <param name="Nearest">
/// The nearest of the eight planets and the five recognized dwarf planets: Ceres, Pluto, Haumea, Makemake and Eris. The candidates do not count, as
/// the app has only some of them. Beyond the planets it is a dwarf planet for decades: for Voyager 1, Haumea in 2026.
/// </param>
/// <param name="Moon">
/// The nearest of its moons that are exactly where JPL has them on this date: our Moon, or the main moons during a flyby. Null if there are none.
/// A planet and a moon are given side by side because a moon is often the nearer one while the craft passes the planet, as Io was at Jupiter.
/// </param>
/// <param name="SunKm">From the center of the Sun.</param>
/// <param name="EarthKm">From the center of Earth.</param>
/// <param name="SunSpeed">Relative to the Sun, km/s.</param>
public sealed record MissionFacts(NearBody Nearest, NearBody? Moon, double SunKm, double EarthKm, double SunSpeed, PathLabel Label)
{
    private const double AuKm = 149_597_870.7, LightKmPerSecond = 299_792.458;
    private const string EarthId = "399", JupiterId = "599";

    /// <summary>Our own Moon.</summary>
    public const string MoonId = "301";

    /// <summary>From here in, a distance says what it is measured to: the surface or the center.</summary>
    private const double CloseKm = 10_000_000;

    /// <summary>Half the time step for speeds: short enough for the tightest flyby, long enough for the precision of a Julian date (0.04 ms).</summary>
    private const double HalfStepDays = 30 / 86400.0;

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>The facts at a date, or null if the path does not cover it.</summary>
    public static MissionFacts? At(Spacecraft craft, SolarSystem system, DateTime utc)
    {
        ArgumentNullException.ThrowIfNull(craft);
        ArgumentNullException.ThrowIfNull(system);
        double jd = AstroTime.ToJulianDayTT(utc);
        if (!craft.Track.Covers(jd)) return null;

        var position = craft.PositionAt(jd);
        NearBody? NearestOf(IEnumerable<CelestialBody> bodies)
        {
            var near = bodies.Select(b => (Body: b, Km: SurfaceHeight.Km(b, position, utc))).OrderBy(b => b.Km).FirstOrDefault();
            return near.Body is null ? null : new NearBody(near.Body, near.Km, SpeedRelativeTo(craft, near.Body, utc));
        }

        var nearest = NearestOf(system.MajorBodies.Where(b => b is Planet or DwarfPlanet { IsIauRecognized: true }))!;
        return new MissionFacts(nearest, NearestOf(nearest.Body.Satellites.Where(m => IsWhereJplHasIt(m, jd))),
            position.Length * AuKm, (position - system.PositionAt(EarthId, jd)).Length * AuKm, SpeedRelativeTo(craft, system.Sun, utc), craft.Track.LabelAt(jd));
    }

    private static bool IsWhereJplHasIt(CelestialBody moon, double jd) =>
        moon.Id == MoonId || (int.TryParse(moon.Id, Inv, out int id) && PathData.Default.Contains(id) && PathData.Default.Track(id).Covers(jd));

    /// <summary>
    /// How fast the craft moves relative to a body, km/s: the change of place along both paths over a minute around the date. The minute stops at
    /// the ends of the unbroken run of the path that holds the date (a gap for orbit, or the touchdown), as the craft is elsewhere beyond them.
    /// </summary>
    public static double SpeedRelativeTo(Spacecraft craft, CelestialBody body, DateTime utc)
    {
        ArgumentNullException.ThrowIfNull(craft);
        ArgumentNullException.ThrowIfNull(body);
        double jd = AstroTime.ToJulianDayTT(utc);
        var (runStart, runEnd) = craft.Track.Covers(jd) ? craft.Track.RunAt(jd) : (craft.Track.StartJd, craft.Track.EndJd);
        if (craft.Landing is { } site) runEnd = Math.Min(runEnd, site.LandedFromJd(craft.Track));
        double from = Math.Max(runStart, jd - HalfStepDays), to = Math.Min(runEnd, jd + HalfStepDays);
        Vector3d Offset(double at) => craft.PositionAt(at) - body.PositionAt(at);
        return (Offset(to) - Offset(from)).Length * AuKm / ((to - from) * 86400);
    }

    // ------------------------------------------------------------------ the text

    /// <summary>The facts as the user reads them, in order.</summary>
    public IReadOnlyList<(string Label, string Value)> Rows
    {
        get
        {
            var rows = new List<(string, string)>();
            // Never "nearest body": an asteroid, a comet or a small moon may be nearer.
            if (Nearest.Body is DwarfPlanet) rows.Add(("Nearest planet or dwarf planet", $"{Nearest.Body.Name}, a dwarf planet"));
            else rows.Add(("Nearest planet", Nearest.Body.Name));
            // Not "Distance to Earth", beside "Distance from Earth", which is from its center.
            rows.Add((Nearest.Body.Id == EarthId ? "Height above Earth" : $"Distance to {Nearest.Body.Name}", Height(Nearest)));
            if (Moon is not null)
            {
                rows.Add(("Nearest main moon", Moon.Body.Id == MoonId ? "The Moon" : Moon.Body.Name)); // the planet also has small ones
                rows.Add(($"Distance to {(Moon.Body.Id == MoonId ? "the Moon" : Moon.Body.Name)}", Height(Moon)));
            }
            rows.Add(("Distance from the Sun", Distance(SunKm)));
            rows.Add(("Distance from Earth", EarthKm < CloseKm ? Near(EarthKm, false) + " from its center" : Distance(EarthKm)));
            rows.Add(("Light time from Earth", LightTime(EarthKm / LightKmPerSecond)));
            rows.Add(("Speed relative to the Sun", Speed(SunSpeed)));
            rows.Add(($"Speed relative to {Nearest.Body.Name}", Speed(Nearest.Speed)));
            if (Moon is not null) rows.Add(($"Speed relative to {(Moon.Body.Id == MoonId ? "the Moon" : Moon.Body.Name)}", Speed(Moon.Speed)));
            rows.Add(("Path", Label.Text()));
            rows.Add(("Accuracy", IsTrackingInferred ? PathLabels.InferredTracking : Label.Accuracy()));
            rows.Add(("Source", "NASA/JPL, Voyager path files (NAIF archive)"));
            return rows;
        }
    }

    /// <summary>The two flybys of Jupiter are tracked by inference only (CREDITS.md). Every tracked part near Jupiter is one of them.</summary>
    private bool IsTrackingInferred => Label == PathLabel.Tracked && Nearest.Body.Id == JupiterId;

    private string Height(NearBody near)
    {
        if (near.HeightKm >= CloseKm) return Distance(near.HeightKm);
        bool clouds = near.Body.Id is "599" or "699" or "799" or "899";
        return Near(near.HeightKm, clouds) + (clouds ? " above the cloud tops" : " above the surface");
    }

    /// <summary>
    /// A distance under <see cref="CloseKm"/>. On a path that is not tracked its error can be thousands of km, so two figures are enough. Cloud tops
    /// are not sharp, so a height above them has three. Farther off, <see cref="Distance"/> shows nothing as fine as the error.
    /// </summary>
    private string Near(double km, bool clouds) => Label != PathLabel.Tracked ? "About " + Distance(Rounded(km, 2)) : clouds ? "About " + Distance(Rounded(km, 3)) : Distance(km);

    private static double Rounded(double km, int figures)
    {
        if (!(km >= 1)) return 0;
        double unit = Math.Pow(10, Math.Floor(Math.Log10(km)) + 1 - figures);
        return unit <= 1 ? Math.Round(km) : Math.Round(km / unit) * unit;
    }

    private static string Speed(double kmPerSecond) => string.Create(Inv, $"{kmPerSecond:F1} km/s");

    /// <summary>In km when close, and otherwise in million or billion km, as the messages have it, with AU (kept on one line).</summary>
    public static string Distance(double km) => km switch
    {
        < CloseKm => string.Create(Inv, $"{km:N0} km"),
        < 1e9 => string.Create(Inv, $"{km / 1e6:F1} million km ({km / AuKm:F2}\u00A0AU)"),
        _ => string.Create(Inv, $"{km / 1e9:F2} billion km ({km / AuKm:F2}\u00A0AU)"),
    };

    public static string LightTime(double seconds)
    {
        if (seconds < 1) return "Less than 1 second";
        if (seconds < 59.5) return Count(Math.Round(seconds), "second");
        if (seconds < 3597) return string.Create(Inv, $"{seconds / 60:F1} minutes");
        double minutes = Math.Round(seconds / 60);
        return $"{Count(Math.Floor(minutes / 60), "hour")} {Count(minutes % 60, "minute")}";
    }

    private static string Count(double n, string what) => string.Create(Inv, $"{n:F0} {what}{(n == 1 ? "" : "s")}");
}
