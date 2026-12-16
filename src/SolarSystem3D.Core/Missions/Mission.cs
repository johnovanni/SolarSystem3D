namespace SolarSystem3D.Core.Missions;

/// <summary>One thing that happened on a mission.</summary>
/// <param name="Name">A short name for the timeline, such as "Saturn".</param>
/// <param name="DateText">The date as the user reads it. It says UTC, as the clock may be showing local time.</param>
/// <param name="Utc">Where the clock goes for this event. It is always a moment the path covers.</param>
/// <param name="Message">One or two plain sentences, under 160 characters.</param>
/// <param name="SlowHalfWidth">The automatic speed is slow from this long before the event until this long after it.</param>
/// <param name="SlowedFor">What the speed is slowed for, to follow "slowed for": "Saturn", "the photo".</param>
/// <param name="LookAtBodyId">The body passed, by its Horizons id, or null when nothing is near.</param>
public sealed record MissionEvent(
    string Name, string DateText, DateTime Utc, string Message, TimeSpan SlowHalfWidth, string? SlowedFor, string? LookAtBodyId);

/// <summary>A spacecraft's mission.</summary>
/// <param name="Group">The heading it is listed under.</param>
/// <param name="LaunchUtc">The real launch. NASA's path, and so the first event, starts about an hour later.</param>
/// <param name="NaifId">Its path in <see cref="PathData"/>.</param>
/// <param name="Events">In order of date. The first is the launch.</param>
public sealed record Mission(
    string Id, string Name, string Group, string Operator, DateTime LaunchUtc, int NaifId, IReadOnlyList<MissionEvent> Events)
{
    /// <summary>Who flew it and when, such as "NASA, launched 1977".</summary>
    public string FlownBy => $"{Operator}, launched {LaunchUtc.Year}";
}
