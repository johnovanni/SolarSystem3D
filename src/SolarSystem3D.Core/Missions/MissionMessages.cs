using System.Globalization;

namespace SolarSystem3D.Core.Missions;

/// <summary>A message shown at the top of the view until the next event or until it is closed.</summary>
/// <param name="DateText">The event's date, or empty for a message about a date outside the path.</param>
public sealed record MissionMessage(string Title, string DateText, string Text);

/// <summary>Which message to show, and what it says.</summary>
public static class MissionMessages
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static MissionMessage For(MissionEvent e)
    {
        ArgumentNullException.ThrowIfNull(e);
        return new MissionMessage(e.Name, e.DateText, e.Message);
    }

    /// <summary>Why the spacecraft is hidden: before its path starts, in orbit where the path has a gap, or after the mission ends.</summary>
    public static MissionMessage Hidden(Mission m, MissionState state)
    {
        ArgumentNullException.ThrowIfNull(m);
        switch (state)
        {
            case MissionState.BeforeLaunch:
                // This also shows between the real launch and the start of the path, so it must not say that the launch is still to come.
                var start = m.Events[0].Utc;
                // A path that starts at the launch itself, as Mars Pathfinder's does, is not "0 minutes after launch".
                string after = (start - m.LaunchUtc).TotalMinutes < 1 ? "at the launch" : string.Create(Inv, $"{(start - m.LaunchUtc).TotalMinutes:0} minutes after launch");
                return new MissionMessage("Before the path starts", "", string.Create(Inv,
                    $"{m.Name} is not shown on this date. Its path starts on {start:MMMM d, yyyy}, at {start:HH:mm} UTC, {after}."));
            case MissionState.AfterEnd:
                // A craft that stands on the ground has no "predicted path": the app only shows it until its mission's end.
                return new MissionMessage("After the path ends", "", m.Landing is null
                    ? string.Create(Inv, $"{m.Name} is not shown on this date. Its predicted path ends on {m.EndUtc:MMMM d, yyyy} UTC.")
                    : string.Create(Inv, $"{m.Name} is not shown on this date. The app shows it until {m.EndUtc:MMMM d, yyyy} UTC."));
            case MissionState.InOrbit:
                // A first wording: the views and texts for landings are made later.
                return new MissionMessage("In orbit", "", $"{m.Name} is in orbit on this date, and its orbit is not drawn.");
            default:
                throw new ArgumentOutOfRangeException(nameof(state), state, "The spacecraft is not hidden.");
        }
    }

    /// <summary>
    /// The event that the clock reached or passed, going either way from one moment to another; the last one, if it passed several. Null for
    /// none. The event it started from does not count.
    /// </summary>
    public static MissionEvent? Reached(Mission m, DateTime from, DateTime to)
    {
        ArgumentNullException.ThrowIfNull(m);
        return to > from
            ? m.Events.LastOrDefault(e => e.Utc > from && e.Utc <= to)
            : m.Events.FirstOrDefault(e => e.Utc < from && e.Utc >= to);
    }
}
