namespace SolarSystem3D.Core.Missions;

/// <summary>One spacecraft of a mission. Most missions have one; Cassini-Huygens has two.</summary>
/// <param name="Id">Its name for the events and the buttons, such as "huygens".</param>
/// <param name="NaifId">Its path in <see cref="PathData"/>.</param>
public sealed record MissionCraft(string Id, string Name, int NaifId)
{
    /// <summary>Where it came down, or null if it did not.</summary>
    public LandingSite? Landing { get; init; }

    /// <summary>Where its path comes from, in a few words, for the facts shown with it.</summary>
    public string Source { get; init; } = "";

    /// <summary>What to add about how far the path can be trusted. Null for nothing.</summary>
    public string? AccuracyNote { get; init; }

    /// <summary>Until when it is shown: on its path, and then at its landing place.</summary>
    public DateTime EndUtc { get; init; } = MissionPace.PathEnd;

    /// <summary>What is said once its path has ended without a landing, such as "Cassini burned up in Saturn's atmosphere." Null: the usual words.</summary>
    public string? EndNote { get; init; }

    /// <summary>The craft it is carried by before its own path starts, such as "cassini" for Huygens. Null for none.</summary>
    public string? CarriedById { get; init; }
}
