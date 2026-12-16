namespace SolarSystem3D.Core.Missions;

/// <summary>The automatic speed: quick between events, slow around them.</summary>
public static class MissionPace
{
    public const double CruiseSeconds = 20, EventSeconds = 30, EaseSeconds = 1.5;

    /// <summary>Where every path so far ends, because the app's precise planets end there.</summary>
    public static readonly DateTime PathEnd = new(2050, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Simulated seconds per real second, and the event it is slowed for: null once the speed is back to at least half the cruise speed, as it no
    /// longer looks slow. Each stretch between events has a cruise speed, and
    /// each event has a slow speed in its window. Away from its stretch or window, each allows more speed the farther off it is, and the
    /// lowest one counts, so the speed never jumps. Before the first event and after the path ends, the speed levels off at the cruise speed
    /// of the stretch next to it. It depends only on the date, so it is the same running backwards.
    /// </summary>
    public static (double Rate, MissionEvent? SlowedFor) At(Mission m, DateTime utc)
    {
        ArgumentNullException.ThrowIfNull(m);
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
