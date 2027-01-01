using System.Diagnostics.CodeAnalysis;

namespace SolarSystem3D.Core.Missions;

/// <summary>A craft's own sentences on how good its path is, for a part of the path that its <see cref="PathLabel"/> does not tell apart.</summary>
/// <param name="TrackedNearJupiter">Where it is tracked and Jupiter is the nearest planet: for the Voyagers, whose files do not say how that part was made.</param>
/// <param name="CalculatedDescent">In the air, where its way down is calculated: for Tianwen-1 and Pathfinder, each made in its own way.</param>
public sealed record AccuracyWhere(string? TrackedNearJupiter = null, string? CalculatedDescent = null);

/// <summary>One spacecraft of a mission. Most missions have one; Cassini–Huygens and Galileo have two.</summary>
/// <param name="Id">Its name for the events and the buttons, such as "huygens".</param>
/// <param name="NaifId">Its path in <see cref="PathData"/>.</param>
public sealed record MissionCraft(string Id, string Name, int NaifId)
{
    /// <summary>What to call it at the start of a sentence: its name, or such as "The probe".</summary>
    public string InSentence { get; init; } = Name;

    /// <summary>What to call it before the name of an event in the timeline, where there is little room: its name, or such as "Probe".</summary>
    public string InTimeline { get; init; } = Name;

    /// <summary>Where it came down, or null if it did not.</summary>
    public LandingSite? Landing { get; init; }

    /// <summary>Whether it landed: not if it has no <see cref="Landing"/>, nor if it sank into a planet with no ground.</summary>
    [MemberNotNullWhen(true, nameof(Landing))]
    public bool Lands => LandingSite.IsOnTheGround(Landing);

    /// <summary>Where its path comes from, in a few words, for the facts shown with it.</summary>
    public string Source { get; init; } = "";

    /// <summary>What to add about how far the path can be trusted. Null for nothing.</summary>
    public string? AccuracyNote { get; init; }

    /// <summary>
    /// A craft's own sentence on how good its path is, for some of the labels, such as how Juno's forecast was made. It takes the place of the usual one
    /// (<see cref="PathLabels.Accuracy"/>). Null: the usual ones. The usual sentence for <see cref="PathLabel.Predicted"/> is true for the Voyagers only.
    /// </summary>
    public IReadOnlyDictionary<PathLabel, string>? AccuracyOf { get; init; }

    /// <summary>Its own sentences for a part of its path that the label does not tell apart. Null for nearly every craft.</summary>
    public AccuracyWhere? AccuracyWhere { get; init; }

    /// <summary>
    /// A craft's own name for some of the labels, such as "Approximate (ESA's mission file)": the usual one for <see cref="PathLabel.Approximate"/> says that it is JPL's. Null: the usual ones
    /// (<see cref="PathLabels.Text"/>).
    /// </summary>
    public IReadOnlyDictionary<PathLabel, string>? NameOf { get; init; }

    /// <summary>Until when it is shown: on its path, and then at its landing place.</summary>
    public DateTime EndUtc { get; init; } = MissionPace.PathEnd;

    /// <summary>What is said once its path has ended without a landing, such as "Cassini burned up in Saturn's atmosphere." Null: the usual words.</summary>
    public string? EndNote { get; init; }

    /// <summary>What is said while it is in orbit and its orbit is not drawn (a gap in its path), such as why, and until when. Null: the usual words.</summary>
    public string? GapNote { get; init; }

    /// <summary>The craft it is carried by before its own path starts, such as "cassini" for Huygens. Null for none.</summary>
    public string? CarriedById { get; init; }

    /// <summary>
    /// The craft it docks with, such as "csm" for an Apollo ascent stage: a gap in its path is time docked with that one, which carries it (<see cref="MissionState.Carried"/>),
    /// and the view follows that one. After the gap its path may go on: the ascent stage cast off. Null for none: a gap is time in orbit with no path.
    /// </summary>
    public string? DocksWithId { get; init; }
}
