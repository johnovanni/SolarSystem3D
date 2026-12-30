using System.Globalization;
using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>A message shown at the top of the view, until another takes its place or until it is closed.</summary>
/// <param name="DateText">The event's date, or empty for a message about a date outside the path.</param>
public sealed record MissionMessage(string Title, string DateText, string Text)
{
    /// <summary>How long it takes to read, in seconds: 3 to notice it, and then 3 words a second.</summary>
    public double ReadingSeconds => 3 + $"{Title} {DateText} {Text}".Split(' ', StringSplitOptions.RemoveEmptyEntries).Length / 3.0;
}

/// <summary>Which message to show, and what it says.</summary>
public static class MissionMessages
{
    /// <summary>" until 23:41 UTC", with the date only when it is not the day shown: the note sits under the craft buttons in one line (Apollo 12's names are long).</summary>
    private static string Until(DateTime end, DateTime now) =>
        end.Date == now.Date ? string.Create(Inv, $" until {end:HH:mm} UTC") : string.Create(Inv, $" until {end:HH:mm} UTC on {end:MMMM d, yyyy}");

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static MissionMessage For(MissionEvent e)
    {
        ArgumentNullException.ThrowIfNull(e);
        return new MissionMessage(e.Name, e.DateText, e.Message);
    }

    /// <summary>
    /// What to say on a date set by hand: the message of the latest event if the date is close to it, and otherwise what comes next. Close is within a
    /// day, or as long as the automatic speed stays slow for it, but not if the next event is nearer.
    /// <para>The message stays while the clock runs on to the next event, so it says when that is, and not in how long.</para>
    /// </summary>
    /// <param name="latest">The latest event by then; with <paramref name="craft"/>, the latest of that craft.</param>
    /// <param name="craft">Only what comes next for this craft counts. Null: for any craft of the mission.</param>
    public static MissionMessage At(Mission m, MissionEvent latest, DateTime utc, MissionCraft? craft = null)
    {
        ArgumentNullException.ThrowIfNull(m);
        ArgumentNullException.ThrowIfNull(latest);
        if (m.Events.SkipWhile(e => e != latest).Skip(1).FirstOrDefault(e => e.Utc > utc && (craft is null || m.CraftFor(e.CraftId) == craft)) is not { } next) return For(latest);
        var since = utc - latest.Utc;
        if (since <= next.Utc - utc && (since <= TimeSpan.FromDays(1) || since <= latest.SlowHalfWidth)) return For(latest);
        return Next(m, next, latest);
    }

    /// <summary>What comes next, and what came last.</summary>
    /// <param name="latest">Null for none: only what comes next is said.</param>
    public static MissionMessage Next(Mission m, MissionEvent next, MissionEvent? latest)
    {
        ArgumentNullException.ThrowIfNull(m);
        ArgumentNullException.ThrowIfNull(next);
        // An event of which only the day is known has noon for its time (MissionCatalog): that is not to be given as its time.
        string when = next.Utc.TimeOfDay == TimeSpan.FromHours(12) ? string.Create(Inv, $"{next.Utc:MMMM d, yyyy} UTC") : string.Create(Inv, $"{next.Utc:MMMM d, yyyy, HH:mm} UTC");
        return new MissionMessage($"Next: {Called(next)}", when, latest is null ? "" : string.Create(Inv, $"Latest event: {Called(latest)}, {latest.Utc:MMMM d, yyyy}."));

        string Called(MissionEvent e) => m.Craft.Count < 2 ? e.Name : $"{e.Name} ({m.CraftFor(e.CraftId).InTimeline})";
    }

    /// <summary>
    /// What shows when the clock has stopped by itself a local day after a landing (<see cref="MissionPace.StopAfter"/>): "one Mars day", or "one Titan
    /// day (16 Earth days)", as a Titan day is not near an Earth day.
    /// </summary>
    /// <param name="ground">The body landed on.</param>
    /// <param name="laterEvent">Whether an event is still ahead, so that Next event is a way on.</param>
    public static MissionMessage StoppedAfterLanding(GroundFacts ground, bool laterEvent)
    {
        ArgumentNullException.ThrowIfNull(ground);
        string stopped = $"Stopped {ground.OneDayWords}{ground.DayLengthWords} after landing.";
        return new("Clock stopped", "", laterEvent ? $"{stopped} Press Next event or Play (space bar) to go on." : $"{stopped} Press Play (space bar) to go on.");
    }

    /// <summary>
    /// Why a craft of the mission is hidden: before its path starts, while another craft carries it, in orbit where the path has a gap, or after its
    /// path or the mission ends.
    /// </summary>
    /// <param name="craft">The craft that is hidden: the one the view follows.</param>
    /// <param name="utc">The date, for a craft carried by one craft and later docked with another (an Apollo ascent stage): which of them it is with. Without it, the first.</param>
    public static MissionMessage Hidden(Mission m, MissionCraft craft, MissionState state, DateTime? utc = null)
    {
        ArgumentNullException.ThrowIfNull(m);
        ArgumentNullException.ThrowIfNull(craft);
        switch (state)
        {
            case MissionState.BeforeLaunch:
                // This also shows between the real launch and the start of the path, so it must not say that the launch is still to come.
                var start = m.Events[0].Utc;
                // A path that starts at the launch itself, as Mars Pathfinder's does, is not "0 minutes after launch".
                // Galileo's starts hours after it, as the Space Shuttle first took it into orbit.
                string after = (start - m.LaunchUtc).TotalMinutes switch
                {
                    < 1 => "at the launch",
                    < 120 and var minutes => string.Create(Inv, $"{minutes:0} minutes after launch"),
                    < 48 * 60 and var minutes => string.Create(Inv, $"{minutes / 60:0.0} hours after launch"),
                    var minutes => string.Create(Inv, $"{minutes / 1440:0.0} days after launch"),
                };
                return new MissionMessage("Before the path starts", "", string.Create(Inv,
                    $"{m.Name} is not shown on this date. Its path starts on {start:MMMM d, yyyy}, at {start:HH:mm} UTC, {after}."));
            case MissionState.Carried when utc is { } when && craft.DocksWithId is { } dockedWith && m.CarrierAt(craft, when) is { } docked && docked.Id == dockedWith:
            {
                // Docked with it, in a gap of its path: until the path goes on, if it does.
                var track = PathData.Default.Track(craft.NaifId);
                double jd = AstroTime.ToJulianDayTT(when);
                var next = track.Stretches.Where(s => s.Start > jd).Select(s => s.Start).DefaultIfEmpty(double.NaN).First();
                string until = "";
                if (!double.IsNaN(next))
                {
                    var on = AstroTime.FromJulianDayUtc(next);
                    on = on.AddSeconds(-AstroTime.TtMinusUtcSeconds(on));
                    until = Until(on, when);
                }
                else if (craft.EndUtc < MissionPace.PathEnd) until = Until(craft.EndUtc, when);
                return new MissionMessage($"Docked with {docked.Name}", "", $"{craft.InSentence} is docked with {docked.Name}{until}.");
            }
            case MissionState.Carried:
                // Where it is: aboard the other craft, until its own path starts.
                var carrier = m.CraftFor(craft.CarriedById ?? craft.DocksWithId);
                var own = AstroTime.FromJulianDayUtc(PathData.Default.Track(craft.NaifId).StartJd); // TT, a minute ahead of UTC
                own = own.AddSeconds(-AstroTime.TtMinusUtcSeconds(own));
                return new MissionMessage($"Carried by {carrier.Name}", "", string.Create(Inv, $"{craft.InSentence} rides on {(carrier.InSentence.StartsWith("The ", StringComparison.Ordinal) ? "the" + carrier.InSentence[3..] : carrier.InSentence)} until {own:MMMM d, yyyy}."));
            case MissionState.AfterEnd:
                // A craft that stands on the ground has no "predicted path": the app only shows it until its mission's end. A craft whose path ends
                // for a reason of its own says only that, in its own words ("Cassini burned up in Saturn's atmosphere..."), with no title: its note
                // takes the place of "After the path ends", and fits the room kept for a message where more words would not.
                string name = Of(m, craft);
                if (craft.EndNote is { } note) return new MissionMessage("", "", note);
                return new MissionMessage("After the path ends", "", craft.Landing is null
                    ? string.Create(Inv, $"{name} is not shown on this date. Its predicted path ends on {craft.EndUtc:MMMM d, yyyy} UTC.")
                    : string.Create(Inv, $"{name} is not shown on this date. The app shows it until {craft.EndUtc:MMMM d, yyyy} UTC."));
            case MissionState.InOrbit when craft.GapNote is { } why:
            {
                var track = PathData.Default.Track(craft.NaifId);
                string around = track.GapCenterIdAt(AstroTime.ToJulianDayTT(utc ?? craft.EndUtc.AddDays(-1)));
                return new MissionMessage(around == GroundFacts.MarsId ? "In orbit around Mars" : "In orbit", "", why);
            }
            case MissionState.InOrbit:
                // Why no marker, where the craft is, and when the marker is back: the gap in the path ends on the day of the landing.
                string? body = craft.Landing is { } landing ? GroundFacts.For(landing).Name : null;
                // Without a landing there may be several gaps close together, over which the message stays: it must be true between them too, when the marker shows.
                string gone = craft.Landing is { } site
                    ? string.Create(Inv, $"The app has no tracked orbit for it, so no marker shows until {site.TouchdownUtc:MMMM d, yyyy}, the day its lander touches down.")
                    : "Where the app has no tracked orbit for it, no marker shows.";
                return new MissionMessage(body is null ? "In orbit" : $"In orbit around {body}", "", $"{Of(m, craft)} is {(body is null ? "in orbit" : $"circling {body}")}. {gone}");
            default:
                throw new ArgumentOutOfRangeException(nameof(state), state, "The spacecraft is not hidden.");
        }
    }

    /// <summary>The mission's name for its main craft, as the ten missions with one craft are named for it; otherwise the craft's own.</summary>
    private static string Of(Mission m, MissionCraft craft) => m.Craft.Count == 1 ? m.Name : craft.Name;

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
