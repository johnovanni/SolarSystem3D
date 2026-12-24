using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>The automatic speed: quick between events, slow around them, and limited on the ground and in orbit.</summary>
public static class MissionPace
{
    public const double CruiseSeconds = 20, EventSeconds = 30, EaseSeconds = 1.5;

    /// <summary>Where every path so far ends, because the app's precise planets end there.</summary>
    public static readonly DateTime PathEnd = new(2050, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>The most simulated seconds per real second in orbit, so that each orbit can be seen: 5 days.</summary>
    public const double OrbitRate = 5 * 86_400;

    /// <summary>
    /// How long a path must stay centered on one planet for the craft to count as in orbit, in days. The Voyagers' flybys stay centered on a planet
    /// for up to 92 days (Voyager 2 at Neptune), and Cassini's on Jupiter for 61; Cassini stays at Saturn for 13 years.
    /// </summary>
    public const double OrbitStayDays = 365;

    /// <summary>
    /// A shorter run round a planet is a long stay too when the craft goes all the way round it this many times: the parts of Magellan's tapes between their holes.
    /// A flyby never goes even half way round.
    /// </summary>
    internal const double StayTurns = 3;

    /// <summary>
    /// Where the automatic speed stops the clock: a local day after the followed craft lands (<see cref="GroundFacts.ClockStopSeconds"/>; a day on the Moon), or null for a
    /// craft that does not land, or that sinks into a planet with no ground. Choosing an event, or Play, goes on from there. It is meant for the clock running forward: the stop is the next one
    /// ahead, so it is the same from any date before it, and null from the stop itself or any later date, such as a later event the user came from or
    /// went to. Running backwards, the clock does not stop at it. Whoever moves the clock decides which way it goes; this only says where the one stop is.
    /// </summary>
    /// <param name="following">The craft the view follows: its landing counts.</param>
    public static DateTime? StopAfter(Mission m, MissionCraft following, DateTime utc)
    {
        ArgumentNullException.ThrowIfNull(m);
        ArgumentNullException.ThrowIfNull(following);
        if (!following.Lands) return null;
        var stop = following.Landing.TouchdownUtc.AddSeconds(GroundFacts.For(following.Landing).ClockStopSeconds);
        return utc < stop ? stop : null;
    }

    /// <summary>
    /// Simulated seconds per real second, and the event it is slowed for: null once the speed is back to at least half the cruise speed, as it no
    /// longer looks slow. Each stretch between events has a cruise speed, and each event has a slow speed in its window. Away from its stretch or
    /// window, each allows more speed the farther off it is, and the lowest one counts, so the speed never jumps. Before the first event and after the
    /// path ends, the speed levels off at the cruise speed of the stretch next to it. On the ground of the followed craft's landing place it is also
    /// limited to <see cref="GroundFacts.GroundRate"/> (the event named is then the nearest one, or none far from all of them), and in orbit, where its
    /// path stays centered on one planet for more than <see cref="OrbitStayDays"/>, to <see cref="OrbitRate"/>, allowing more the farther off that
    /// stay, as for a stretch. Where that sets the speed, no event is named, as none is the reason. While the followed craft is carried, and after its path
    /// has ended in a planet, its carrier's path counts for that. The speed depends only on the date, so it is the same running backwards.
    /// <para>After the mission's end, where the clock has stopped (<see cref="Mission.EndUtc"/>) and Play was pressed, nothing of it is left to hurry to: no quicker than in orbit, or than at the end if that was
    /// quicker. It had gone on to 2050 at some years a second, and the planet in the middle whirled.</para>
    /// </summary>
    /// <param name="following">The craft the view follows: its landing and its path count.</param>
    public static (double Rate, MissionEvent? SlowedFor) At(Mission m, MissionCraft following, DateTime utc)
    {
        ArgumentNullException.ThrowIfNull(m);
        ArgumentNullException.ThrowIfNull(following);
        var now = During(m, following, utc);
        return utc > m.EndUtc && m.EndUtc < PathEnd && Math.Max(OrbitRate, During(m, following, m.EndUtc).Rate) is var most && most < now.Rate ? (most, null) : now;
    }

    private static (double Rate, MissionEvent? SlowedFor) During(Mission m, MissionCraft following, DateTime utc)
    {
        var (rate, slowedFor) = Uncapped(m, utc);
        // From the touchdown on, never more than a local day in about 25 real seconds, so that day and night do not flicker. The speed is much lower
        // than this at the touchdown, whatever the next event is, so the limit makes no step. It depends only on the date.
        // On a small world that holds for the first day only. Then it may run on, quicker and quicker, as the time lapse holds the ground: the next event can be months away. After the last one it keeps to the pace of the ground.
        if (following.Lands && utc >= following.Landing.TouchdownUtc)
        {
            var ground = GroundFacts.For(following.Landing);
            double afterADay = (utc - following.Landing.TouchdownUtc).TotalSeconds - ground.SolarDaySeconds, toTheLast = (m.Events[^1].Utc - utc).TotalSeconds;
            rate = Math.Min(rate, ground.GroundRate + (following.Landing.BodyFixedKm is null ? 0 : Math.Max(0, Math.Min(afterADay, toTheLast)) / EaseSeconds));
        }
        foreach (var (start, end) in OrbitStays(PacedBy(m, following, utc).NaifId))
        {
            double jd = AstroTime.ToJulianDayTT(utc), outside = Math.Max(0, Math.Max(start - jd, jd - end)) * 86_400;
            double most = OrbitRate + outside / EaseSeconds;
            if (most < rate) (rate, slowedFor) = (most, null);
        }
        // Coming down on a small world the ground must not be held by a time lapse, nor still catch up after one: the craft is shown over the ground.
        if (following.Landing is { BodyFixedKm: not null } site && PathData.Default.Contains(following.NaifId) && site.ComingDownFromJd(PathData.Default.Track(following.NaifId)) is { } from)
        {
            double turn = GroundFacts.For(site).SolarDaySeconds, jd = AstroTime.ToJulianDayTT(utc);
            double outside = Math.Max(0, Math.Max((from - jd) * 86_400 - SmallDescentLeadTurns * turn, (jd - AstroTime.ToJulianDayTT(site.TouchdownUtc)) * 86_400));
            double most = turn / SmallDescentTurnSeconds + outside / EaseSeconds;
            if (most < rate) (rate, slowedFor) = (most, m.Events.FirstOrDefault(e => e.Utc == site.TouchdownUtc));
        }
        return (rate, slowedFor);
    }

    /// <summary>On the way down to a small world it turns once in this many real seconds at the quickest: twice as slow as a time lapse would hold it (<see cref="TimeLapse"/>), so that it can also make up for one.</summary>
    private const double SmallDescentTurnSeconds = 2 * TimeLapse.FastestSeconds;

    /// <summary>For this many turns before the way down too: enough for a world that was held to make up for up to a whole turn.</summary>
    private const double SmallDescentLeadTurns = 1.2;

    /// <summary>
    /// Whose path sets the pace in orbit: the carrier's while the craft is carried, before its own path starts (Huygens rides on Cassini, around Saturn
    /// from the arrival), also after its path has ended in a planet with no ground (the view then still shows Jupiter, which Galileo orbits), and otherwise the
    /// craft's own.
    /// </summary>
    private static MissionCraft PacedBy(Mission m, MissionCraft craft, DateTime utc)
    {
        // Docked with another craft, in a gap of its path (an Apollo ascent stage): that one's pace.
        if (craft.DocksWithId is not null && m.CarrierAt(craft, utc) is { } docked && docked.Id == craft.DocksWithId) return PacedBy(m, docked, utc);
        if (craft.CarriedById is not { } carrier || !PathData.Default.Contains(craft.NaifId)) return craft;
        var track = PathData.Default.Track(craft.NaifId);
        double jd = AstroTime.ToJulianDayTT(utc);
        return jd < track.StartJd || (craft.Landing is { HasGround: false } && jd > track.EndJd) ? PacedBy(m, m.CraftFor(carrier), utc) : craft;
    }

    /// <summary>
    /// The stretches of a craft's path, as TT Julian dates, that stay centered on one planet without a break for more than <see cref="OrbitStayDays"/>, or on a small world for more
    /// than <see cref="SmallStayDays"/>. Worked out once for each craft. None for a path that is not in <see cref="PathData.Default"/>, such as one made up for a test.
    /// </summary>
    private static IReadOnlyList<(double Start, double End)> OrbitStays(int naifId) => Stays.GetOrAdd(naifId, id =>
        PathData.Default.Contains(id) ? LongStays(PathData.Default.Track(id)).Concat(SmallStays(PathData.Default.Track(id))).Select(s => (s.Start, s.End)).ToList() : []);

    /// <summary>
    /// The stretches of a path, as TT Julian dates, that stay centered on one planet without a break for more than <see cref="OrbitStayDays"/>, with that
    /// planet: Cassini's 13 years at Saturn, or on our Moon: GRAIL's year. Not those centered on another moon or an asteroid. The automatic speed and the view of the whole path both use them.
    /// </summary>
    internal static IReadOnlyList<(double Start, double End, string CenterId)> LongStays(PathTrack track) => LongStaysOf.GetValue(track, FindLongStays);

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<PathTrack, IReadOnlyList<(double Start, double End, string CenterId)>> LongStaysOf = new();

    private static IReadOnlyList<(double Start, double End, string CenterId)> FindLongStays(PathTrack track)
    {
        var stays = new List<(double Start, double End, string CenterId)>();
        (double Start, double End, string Center)? run = null;
        foreach (var (start, end, _, center) in track.Stretches.Append((0.0, 0.0, PathLabel.Tracked, PathLines.SunId)))
        {
            if (run is { } r && r.Center == center && r.End == start) { run = r with { End = end }; continue; }
            if (run is { } done && Planets.Contains(done.Center) && (done.End - done.Start > OrbitStayDays || track.TurnsAround(done.Start, done.End) >= StayTurns))
                stays.Add((done.Start, done.End, done.Center));
            run = (start, end, center);
        }
        return stays;
    }

    /// <summary>
    /// A long stay whose orbits keep within this many km of the planet: seen from the Sun, its line is cut as finely as the planet's own path (MESSENGER, Magellan, BepiColombo's MPO,
    /// and Akatsuki, whose orbits reach 370,000 km: seen from the Sun's frame while the craft is still far from the planet, a few pixels; in the last days before its frame turns to the
    /// planet they would be larger, and are drawn smooth along the planet's path). Cassini's, Juno's and Galileo's orbits reach millions of km, and are followed.
    /// </summary>
    internal const double TightKm = 500_000;

    /// <summary>
    /// The long stays (<see cref="LongStays"/>) where nine in ten of the farthest points keep within <see cref="TightKm"/> of the planet: MPO's stay at Mercury begins with the
    /// loops of its capture, out to 200,000 km, and then comes in. Worked out once for each track.
    /// <para>A stay at the Moon is tight without its farthest points: its paths are stored from the Moon only within 66,000 km of it (tools/missions/build_moon_paths.py, MOON_KM).
    /// Finding GRAIL's 4,277 farthest points took 0.84 s on the thread that shows the mission, when it was started.</para>
    /// </summary>
    internal static IReadOnlyList<(double Start, double End, string CenterId)> TightStays(PathTrack track) => TightStaysOf.GetValue(track, t =>
        LongStays(t).Where(s => IsTightAtOnce(s.CenterId) || (t.ApoapsesIn((s.Start, s.End)) is { Count: > 0 } far
            && far.Count(jd => t.RelativeAt(jd).Length * 149_597_870.7 < TightKm) >= TightPart * far.Count)).ToList());

    /// <summary>Whether every long stay around a body is tight, without its farthest points: the Moon's (<see cref="TightStays"/>).</summary>
    internal static bool IsTightAtOnce(string centerId) => centerId == MoonId;

    private const string MoonId = "301";

    /// <summary>The part of a stay's farthest points that must be near for it to be tight.</summary>
    private const double TightPart = 0.9;

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<PathTrack, IReadOnlyList<(double Start, double End, string CenterId)>> TightStaysOf = new();

    /// <summary>How long a path must stay centered on a small world to count as a stay there, in days. The flybys of asteroids are centered on them for 6 days at most, and the last piece of Dawn's path has 27.</summary>
    internal const double SmallStayDays = 20;

    /// <summary>
    /// The stretches of a path, as TT Julian dates, that stay centered on one small world (<see cref="SmallWorlds.SmallWorldCatalog"/>) for more than <see cref="SmallStayDays"/>, with
    /// that world: NEAR's year at Eros. Worked out once for each track.
    /// </summary>
    internal static IReadOnlyList<(double Start, double End, string CenterId)> SmallStays(PathTrack track) => SmallStaysOf.GetValue(track, t =>
    {
        var stays = new List<(double Start, double End, string CenterId)>();
        foreach (var (start, end, _, center) in t.Stretches)
        {
            if (!SmallWorlds.SmallWorldCatalog.TryGet(center, out _)) continue;
            if (stays.Count > 0 && stays[^1] is var last && last.CenterId == center && last.End == start) stays[^1] = last with { End = end };
            else stays.Add((start, end, center));
        }
        return stays.Where(s => s.End - s.Start > SmallStayDays).ToList();
    });

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<PathTrack, IReadOnlyList<(double Start, double End, string CenterId)>> SmallStaysOf = new();

    /// <summary>The eight planets, by their Horizons ids, and our Moon: GRAIL's year of orbits and Apollo's days around it are stays as Cassini's at Saturn.</summary>
    private static readonly HashSet<string> Planets = ["199", "299", "399", "499", "599", "699", "799", "899", "301"];

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, IReadOnlyList<(double Start, double End)>> Stays = new();

    /// <summary>
    /// How many real seconds the automatic speed takes from some simulated seconds before an event until the event, if nothing else slows it: evenly within the
    /// event's slow window, and quicker the farther off it is.
    /// </summary>
    internal static double RealSecondsTo(MissionEvent e, double secondsBefore)
    {
        double half = e.SlowHalfWidth.TotalSeconds, slow = 2 * half / EventSeconds;
        return secondsBefore <= half ? secondsBefore / slow : half / slow + EaseSeconds * Math.Log(1 + (secondsBefore - half) / (EaseSeconds * slow));
    }

    private static (double Rate, MissionEvent? SlowedFor) Uncapped(Mission m, DateTime utc)
    {
        var events = m.Events;
        double rate = double.PositiveInfinity, cruise = 0;
        for (int k = 0; k < events.Count; k++)
        {
            // The last stretch runs to the end of the path.
            bool isFirst = k == 0, isLast = k == events.Count - 1;
            DateTime start = events[k].Utc, end = isLast ? PathEnd : events[k + 1].Utc;
            double before = isFirst ? 0 : (start - utc).TotalSeconds, after = isLast ? 0 : (utc - end).TotalSeconds;
            double outside = Math.Max(0, Math.Max(before, after));
            double stretch = (end - start).TotalSeconds / CruiseSeconds;
            if (outside == 0) cruise = stretch; // of the stretch the date is in
            rate = Math.Min(rate, stretch + outside / EaseSeconds);
        }

        MissionEvent? slowedFor = null, nearest = null;
        double nearestSeconds = double.PositiveInfinity;
        foreach (var e in events)
        {
            if (e.SlowHalfWidth <= TimeSpan.Zero) continue; // no slow window: the clock only passes it
            double away = Math.Abs((utc - e.Utc).TotalSeconds), half = e.SlowHalfWidth.TotalSeconds;
            double limit = 2 * half / EventSeconds + Math.Max(0, away - half) / EaseSeconds;
            if (limit < rate) (rate, slowedFor) = (limit, e);
            if (away <= half && away < nearestSeconds) (nearest, nearestSeconds) = (e, away);
        }
        // Two events close together: the short stretch between them sets the speed, so it is slow because of them.
        if (nearest is not null) return (rate, slowedFor ?? nearest);
        return (rate, rate < cruise / 2 ? slowedFor : null);
    }
}
