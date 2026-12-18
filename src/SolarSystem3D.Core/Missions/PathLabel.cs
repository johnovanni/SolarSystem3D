namespace SolarSystem3D.Core.Missions;

/// <summary>How a piece of a spacecraft's path is known. The values are the numbers in the path file.</summary>
public enum PathLabel
{
    /// <summary>Fitted to radio tracking and pictures from the flight.</summary>
    Tracked = 0,
    /// <summary>JPL's mission-design path, which its own notes say has "a rough accuracy".</summary>
    Approximate = 1,
    /// <summary>Carried on from the last tracking.</summary>
    Predicted = 2,
    /// <summary>Worked out, not tracked. The moons carry it too, since no spacecraft is tracked there; it is never shown for them.</summary>
    Calculated = 3,
    /// <summary>
    /// Tianwen-1's path before November 2020. No official path from China was found. The first nine days, July 23 to August 1, 2020, are fitted to
    /// what volunteers saw in their telescopes. After that they received positions that the probe radioed, which come from China's own tracking or
    /// its plans, and worked out the path from them. Drawn solid.
    /// </summary>
    TrackedByVolunteers = 4,
    /// <summary>The Pioneers' path from NASA's old files, which its archive rebuilt without knowing well how they were made.</summary>
    OldArchive = 5,
}

public static class PathLabels
{
    /// <summary>The label as the user reads it.</summary>
    public static string Text(this PathLabel l) => l switch
    {
        PathLabel.Tracked => "Tracked",
        PathLabel.Approximate => "Approximate (JPL design path)",
        PathLabel.Predicted => "Predicted",
        PathLabel.Calculated => "Calculated",
        PathLabel.TrackedByVolunteers => "Tracked by volunteers, unofficial",
        PathLabel.OldArchive => "Approximate (old NASA files)",
        _ => throw new ArgumentOutOfRangeException(nameof(l), l, null),
    };

    /// <summary>
    /// For the flybys of Jupiter, instead of the sentence for <see cref="PathLabel.Tracked"/>: CREDITS.md says why their files are labeled so.
    /// </summary>
    public const string InferredTracking =
        "JPL's file does not say how this part was made, but its author describes fitting such paths to radio tracking from the flight.";

    /// <summary>
    /// How good it is, in one plain sentence. The figures are the corrections listed in Data/Embedded/Missions/CREDITS.md, which show how far the
    /// design paths were from the tracked ones where they meet. The paths after 1992 carry on from the last tracking that JPL's files used; the
    /// Voyagers have been tracked since.
    /// </summary>
    public static string Accuracy(this PathLabel l) => l switch
    {
        PathLabel.Tracked => "Fitted to radio tracking of the spacecraft during the flight.",
        PathLabel.Approximate => "This is JPL's design path: where it meets tracked parts it was mostly within 15,000 km of them, at worst about 65,000 km, and in between its error is not known.",
        PathLabel.Predicted => "Predicted from the last tracking used for this path, in 1992.",
        PathLabel.Calculated => "Worked out from the known dates and gravity, not tracked.",
        PathLabel.TrackedByVolunteers => "Volunteers fitted it to their own sightings until August 1, 2020, and then worked it out from positions the probe radioed, from China's own tracking or plans; no official path was found.",
        PathLabel.OldArchive => "NASA rebuilt this path from old files for its archive, and says how they were made is not well known.",
        _ => throw new ArgumentOutOfRangeException(nameof(l), l, null),
    };

    /// <summary>A solid line means fitted to real tracking, by the space agency or by volunteers. Everything else is dashed.</summary>
    public static bool IsSolid(this PathLabel l) => l is PathLabel.Tracked or PathLabel.TrackedByVolunteers;
}
