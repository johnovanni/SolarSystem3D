using AstroCore.Astronomy;
using AstroCore.Bodies;

namespace SolarSystem3D.Core.Missions;

/// <summary>What differs between the bodies a craft can land on, or sink into.</summary>
/// <param name="BodyId">Its Horizons id, as in <see cref="LandingSite.BodyId"/>.</param>
/// <param name="SolarDaySeconds">From noon to noon at one place, in seconds.</param>
/// <param name="AtmosphereTopKm">
/// How high a descent begins, above the body's smooth shape: Mars's 125 km, and half a kilometer more, so that an entry event given to a tenth of a
/// second is inside; Titan's 1,270 km, where Huygens' entry began; Jupiter's 450 km, where that of Galileo's probe did. Above it a calculated path is a coast.
/// </param>
/// <param name="NearGroundKm">Below this height above the body that it lands on, a craft is coming down, and the camera may come nearer.</param>
public sealed record GroundFacts(string BodyId, string Name, double SolarDaySeconds, double AtmosphereTopKm, double NearGroundKm)
{
    public const string MarsId = "499", TitanId = "606", JupiterId = "599", EarthId = "399";

    /// <summary>A Mars day (a sol), the time from noon to noon at one place on Mars.</summary>
    private const double MarsDaySeconds = 88_775.244;

    /// <summary>Saturn's sidereal year, in days (NASA's Saturn fact sheet).</summary>
    private const double SaturnYearDays = 10_759.22;

    /// <summary>Jupiter's sidereal year, in days (NASA's Jupiter fact sheet).</summary>
    private const double JupiterYearDays = 4_332.589;

    private static readonly GroundFacts Mars = new(MarsId, "Mars", MarsDaySeconds, 125.5, 1_000);

    /// <summary>For a capsule that comes home. NASA counts the entry from 125 km up here too.</summary>
    private static readonly GroundFacts Earth = new(EarthId, "Earth", 86_400, 125.5, 1_000);

    /// <summary>
    /// Titan turns once in 360 / 22.5769768 days (AstroCore's rotation, IAU 2009/2015) and is carried around the Sun with Saturn in the same direction,
    /// so the Sun comes back to the same place in its sky a little later than that: 15.969 days.
    /// </summary>
    private static readonly GroundFacts Titan = new(TitanId, "Titan",
        86_400 / (BodyRotations.Titan.Elements.W.C1 / 360 - 1 / SaturnYearDays), 1_270, 1_500);

    /// <summary>Jupiter turns once in 9.925 hours (System III, AstroCore's rotation). It has no ground: only the heights count for Galileo's probe.</summary>
    private static readonly GroundFacts Jupiter = new(JupiterId, "Jupiter",
        86_400 / (BodyRotations.Jupiter.Elements.W.C1 / 360 - 1 / JupiterYearDays), 450.5, 1_500);

    /// <summary>The facts of a body a craft can come down on: Mars ("499"), Earth ("399"), Titan ("606"), Jupiter ("599") or a small world. Throws <see cref="ArgumentException"/> for any other.</summary>
    public static GroundFacts For(string bodyId) => TryFor(bodyId) ?? throw new ArgumentException($"No craft in the app lands on {bodyId}.", nameof(bodyId));

    /// <summary>The same for a landing: how long a comet takes to turn changes over the years, so it is the turn about the time of the touchdown that counts.</summary>
    public static GroundFacts For(LandingSite site)
    {
        ArgumentNullException.ThrowIfNull(site);
        return site.BodyFixedKm is null ? For(site.BodyId) : Landed.GetOrAdd(site, s => OfSmallWorld(s.BodyId, AstroTime.ToJulianDayTT(s.TouchdownUtc)) ?? For(s.BodyId));
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<LandingSite, GroundFacts> Landed = new();

    /// <summary>The same, or null for a body that no craft comes down on.</summary>
    internal static GroundFacts? TryFor(string bodyId) => bodyId switch
    {
        MarsId => Mars,
        EarthId => Earth,
        TitanId => Titan,
        JupiterId => Jupiter,
        _ => Small.GetOrAdd(bodyId, id => OfSmallWorld(id, AstroTime.J2000)),
    };

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, GroundFacts?> Small = new();

    /// <summary>A small world that turns. Its day is a turn: it takes years to go around the Sun and hours to turn, so the two differ by seconds. It has no air.</summary>
    private static GroundFacts? OfSmallWorld(string bodyId, double jdTT) => ViewLimits.IsSmall(bodyId, out var world) && world.Spin is { } spin
        ? new(bodyId, world.Name, 86_400 * TimeLapse.TurnDays(spin, jdTT), 0, ViewLimits.For(bodyId, 0).NearGroundKm) { IsSmallWorld = true } : null;

    /// <summary>Whether this is a small world with a measured shape, and not a planet or a large moon.</summary>
    internal bool IsSmallWorld { get; private init; }

    /// <summary>
    /// The most simulated seconds per real second on this ground, so that day and night do not flicker: a local day in 88,775.244 / 3,600 real seconds,
    /// about 25, as a Mars day at one hour per real second. Mars: exactly 3,600.
    /// </summary>
    public double GroundRate => 3600 * (SolarDaySeconds / MarsDaySeconds);

    /// <summary>
    /// <see cref="GroundRate"/> in words, for the speed bar: "one hour a second" on Mars, and on Titan, where a day is 16 Earth days long,
    /// "15.5 hours a second" (55,951 seconds a second, rounded to a tenth of an hour).
    /// </summary>
    public string GroundRateWords => BodyId == MarsId ? "one hour a second"
        : GroundRate < 3600 ? string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{GroundRate / 60:0} minutes a second")
        : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{GroundRate / 3600:0.#} hours a second");

    /// <summary>
    /// The time of day at a landing place, in hours from 0 to 24. On Mars it is local mean solar time (<see cref="MissionFacts.LocalMeanSolarHours"/>),
    /// as NASA's landing pages give it. Elsewhere it is the Sun's place in the sky: 12 when the Sun is due north or south, with a local day divided into
    /// 24 equal hours.
    /// </summary>
    /// <param name="bodyFromSunAu">Where the body is from the Sun at this date, AU, J2000 ecliptic.</param>
    public double LocalHours(LandingSite site, Vector3d bodyFromSunAu, double jdTT)
    {
        ArgumentNullException.ThrowIfNull(site);
        if (BodyId == MarsId) return MissionFacts.LocalMeanSolarHours(site.EastLongitudeDeg, jdTT);
        var sun = site.AxesAt(jdTT).Transpose() * -bodyFromSunAu; // in the axes that turn with the body
        double belowTheSunDeg = Math.Atan2(sun.Y, sun.X) / Frames.Deg;
        double hours = (12 + (site.EastLongitudeDeg - belowTheSunDeg) / 15) % 24;
        return hours < 0 ? hours + 24 : hours;
    }

    /// <summary>How the local time is called on this ground, after the time itself.</summary>
    internal string LocalTimeWords => IsSmallWorld ? "by the Sun, a turn in 24 hours" : BodyId == MarsId ? "local mean solar time" : BodyId == EarthId ? "by the Sun" : $"by the Sun, a {Name} day in 24 hours";

    /// <summary>How long a local day is, for a message: nothing for a day about as long as Earth's, otherwise " (16 Earth days)".</summary>
    internal string DayLengthWords => IsSmallWorld ? $" ({TimeLapse.Hours(SolarDaySeconds / 3600)})" : IsLikeEarths ? "" : $" ({EarthDays:0} Earth days)";

    /// <summary>The label of the local time in the facts: "Local time there", and where a day is not near an Earth day, how long it is.</summary>
    internal string LocalTimeLabel => IsSmallWorld ? $"Local time there ({Name} turns in {TimeLapse.Hours(SolarDaySeconds / 3600)})" : IsLikeEarths ? "Local time there" : $"Local time there (a {Name} day is {EarthDays:0} Earth days)";

    /// <summary>A local day for a message: "one Mars day", "one turn of comet 67P".</summary>
    internal string OneDayWords => IsSmallWorld ? $"one turn of {TimeLapse.InText(SmallWorlds.SmallWorldCatalog.TryGet(BodyId, out var world) ? world : null)}" : BodyId == EarthId ? "a day" : $"one {Name} day";

    private bool IsLikeEarths => SolarDaySeconds < 2 * 86_400;

    private double EarthDays => Math.Round(SolarDaySeconds / 86_400);
}
