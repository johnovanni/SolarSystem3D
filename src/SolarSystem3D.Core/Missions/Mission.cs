using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>One thing that happened on a mission.</summary>
/// <param name="Name">A short name for the timeline, such as "Saturn".</param>
/// <param name="DateText">The date as the user reads it. It says UTC, as the clock may be showing local time.</param>
/// <param name="Utc">Where the clock goes for this event. It is always a moment the path covers.</param>
/// <param name="Message">One or two plain sentences, under 160 characters.</param>
/// <param name="SlowHalfWidth">
/// The automatic speed is slow from this long before the event until this long after it. Zero for none: the clock only passes the event, as for
/// Tianwen-1's orbit, after which the craft is hidden and there is nothing to watch.
/// </param>
/// <param name="SlowedFor">What the speed is slowed for, to follow "slowed for": "Saturn", "the photo".</param>
/// <param name="LookAtBodyId">The body passed, by its Horizons id, or null when nothing is near.</param>
public sealed record MissionEvent(
    string Name, string DateText, DateTime Utc, string Message, TimeSpan SlowHalfWidth, string? SlowedFor, string? LookAtBodyId)
{
    /// <summary>The <see cref="MissionCraft.Id"/> of the craft it belongs to, such as "huygens" for the separation. Null: the main craft.</summary>
    public string? CraftId { get; init; }
}

/// <summary>A spacecraft's mission.</summary>
/// <param name="Group">The heading it is listed under.</param>
/// <param name="LaunchUtc">The real launch. NASA's path, and so the first event, starts about an hour later.</param>
/// <param name="NaifId">Its path in <see cref="PathData"/>: the main craft's.</param>
/// <param name="Events">In order of date. The first is the launch.</param>
public sealed record Mission(
    string Id, string Name, string Group, string Operator, DateTime LaunchUtc, int NaifId, IReadOnlyList<MissionEvent> Events)
{
    /// <summary>Where it came down, or null if it did not: the Voyagers fly on. The main craft's.</summary>
    public LandingSite? Landing { get; init; }

    /// <summary>Words the search also finds, beside the name, group, operator and events: what kind of craft it is, such as "rover lander".</summary>
    public string SearchWords { get; init; } = "";

    /// <summary>Where its path comes from, in a few words, for the facts shown with it. The main craft's.</summary>
    public string Source { get; init; } = "";

    /// <summary>What to add about how far the path can be trusted, such as that the rovers' drives are not drawn. Null for nothing. The main craft's.</summary>
    public string? AccuracyNote { get; init; }

    /// <summary>
    /// A craft's own sentence on how good its path is, for some of the labels, such as how Juno's forecast was made. It takes the place of the usual one
    /// (<see cref="PathLabels.Accuracy"/>). Null: the usual ones. The usual sentence for <see cref="PathLabel.Predicted"/> is true for the Voyagers only. The main craft's.
    /// </summary>
    public IReadOnlyDictionary<PathLabel, string>? AccuracyOf { get; init; }

    /// <summary>Its own sentences for a part of its path that the label does not tell apart. Null for nearly every craft. The main craft's.</summary>
    public AccuracyWhere? AccuracyWhere { get; init; }

    /// <summary>
    /// Where the clock stops. The craft is shown on its path, and then at its landing place, until this date; after it nothing is shown.
    /// It is the end of the app's precise planets.
    /// </summary>
    public DateTime EndUtc { get; init; } = MissionPace.PathEnd;

    /// <summary>
    /// Its spacecraft. The first is the main one, which the view follows at the start. Unless given, one craft made from <see cref="Id"/>,
    /// <see cref="Name"/>, <see cref="NaifId"/>, <see cref="Landing"/>, <see cref="Source"/>, <see cref="AccuracyNote"/>, <see cref="AccuracyOf"/>, <see cref="AccuracyWhere"/> and <see cref="EndUtc"/>.
    /// </summary>
    public IReadOnlyList<MissionCraft> Craft
    {
        // Made when asked, so that it always matches the properties it is made from, also after "with".
        get => _craft ?? [new MissionCraft(Id, Name, NaifId) { Landing = Landing, Source = Source, AccuracyNote = AccuracyNote, AccuracyOf = AccuracyOf, AccuracyWhere = AccuracyWhere, EndUtc = EndUtc }];
        init => _craft = value is { Count: > 0 } ? value : throw new ArgumentException("A mission has at least one craft.", nameof(value));
    }
    private readonly IReadOnlyList<MissionCraft>? _craft;

    /// <summary>
    /// Whether every craft of the mission stays near Earth and the Moon, so that its whole path is drawn as seen from Earth (<see cref="PathTrack.WholeFrameId"/>), and the
    /// Moon is shown while it is on.
    /// </summary>
    /// <para>The main craft decides, as long as no craft goes farther than Earth and the Moon: Apollo 13's Aquarius, let go near Earth an hour before the entry, has no piece at
    /// the Moon, and so is seen from the Sun on its own (PathTrack.WholeFrameId), as OSIRIS-REx's capsule is.</para>
    public bool StaysNearEarth => PathData.Default.Track(Main.NaifId).WholeFrameId == PathLines.EarthId
                                  && Craft.All(c => PathData.Default.Track(c.NaifId).Stretches.All(s => s.CenterId is PathLines.EarthId or PathLines.MoonId));

    /// <summary>The main craft: the first of <see cref="Craft"/>.</summary>
    public MissionCraft Main => Craft[0];

    /// <summary>The craft with this <see cref="MissionCraft.Id"/>, or the main one for null. Throws <see cref="ArgumentException"/> if there is none.</summary>
    public MissionCraft CraftFor(string? craftId) =>
        craftId is null ? Main : Craft.FirstOrDefault(c => c.Id == craftId) ?? throw new ArgumentException($"{Name} has no craft {craftId}.", nameof(craftId));

    /// <summary>
    /// The craft that carries one of its craft at a date, by the path alone: the one it rides on before its own path starts (<see cref="MissionCraft.CarriedById"/>),
    /// or the one it is docked with in a gap of its path or after a path that ends at it, until the craft's end (<see cref="MissionCraft.DocksWithId"/>). Null otherwise,
    /// and for a path not in <see cref="PathData.Default"/>.
    /// </summary>
    public MissionCraft? CarrierAt(MissionCraft craft, DateTime utc)
    {
        ArgumentNullException.ThrowIfNull(craft);
        if (!PathData.Default.Contains(craft.NaifId)) return null;
        var track = PathData.Default.Track(craft.NaifId);
        double jdTT = AstroTime.ToJulianDayTT(utc);
        if (jdTT < track.StartJd) return craft.CarriedById is { } carrier ? CraftFor(carrier) : null;
        return craft.DocksWithId is { } other && (track.IsInGap(jdTT) || (jdTT > track.EndJd && utc < craft.EndUtc)) ? CraftFor(other) : null;
    }

    /// <summary>Who flew it and when, such as "NASA, launched 1977".</summary>
    public string FlownBy => $"{Operator}, launched {LaunchUtc.Year}";
}
