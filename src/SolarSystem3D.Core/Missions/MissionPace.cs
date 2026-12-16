namespace SolarSystem3D.Core.Missions;

/// <summary>The automatic speed: quick between events, slow around them.</summary>
public static class MissionPace
{
    public const double CruiseSeconds = 20, EventSeconds = 30, EaseSeconds = 1.5;

    /// <summary>Where every path so far ends, because the app's precise planets end there.</summary>
    public static readonly DateTime PathEnd = new(2050, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>A Mars day (a sol) in seconds: the time from noon to noon at one place.</summary>
    public const double MarsDaySeconds = 88_775.244;

    /// <summary>The most simulated seconds per real second on Mars's ground, so that day and night do not flicker: one hour per real second.</summary>
    public const double GroundRate = 3600;

    /// <summary>
    /// Where the automatic speed stops the clock: a Mars day (a sol) after a landing, or null for a mission that does not land. Choosing an event,
    /// or Play, goes on from there. It is meant for the clock running forward: the stop is the next one ahead, so it is the same from any date
    /// before it, and null from the stop itself or any later date, such as a later event the user came from or went to. Running backwards, the
    /// clock does not stop at it. Whoever moves the clock decides which way it goes; this only says where the one stop is.
    /// </summary>
    public static DateTime? StopAfter(Mission m, DateTime utc)
    {
        ArgumentNullException.ThrowIfNull(m);
        if (m.Landing is not { } site) return null;
        var stop = site.TouchdownUtc.AddSeconds(MarsDaySeconds);
        return utc < stop ? stop : null;
    }

    /// <summary>
    /// Simulated seconds per real second, and the event it is slowed for: null once the speed is back to at least half the cruise speed, as it no
    /// longer looks slow. On the ground of a planet it is also limited to <see cref="GroundRate"/> (the event named is then the nearest one, or
    /// none far from all of them). Each stretch between events has a cruise speed, and
    /// each event has a slow speed in its window. Away from its stretch or window, each allows more speed the farther off it is, and the
    /// lowest one counts, so the speed never jumps. Before the first event and after the path ends, the speed levels off at the cruise speed
    /// of the stretch next to it. It depends only on the date, so it is the same running backwards.
    /// </summary>
    public static (double Rate, MissionEvent? SlowedFor) At(Mission m, DateTime utc)
    {
        ArgumentNullException.ThrowIfNull(m);
        var (rate, slowedFor) = Uncapped(m, utc);
        // From the touchdown on, never more than an hour per real second, so that day and night on Mars do not flicker. The speed is much lower
        // than this at the touchdown, whatever the next event is, so the limit makes no step. It depends only on the date.
        if (m.Landing is { } site && utc >= site.TouchdownUtc && rate > GroundRate) rate = GroundRate;
        return (rate, slowedFor);
    }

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
