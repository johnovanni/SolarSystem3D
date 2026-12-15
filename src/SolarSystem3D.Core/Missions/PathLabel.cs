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
        _ => throw new ArgumentOutOfRangeException(nameof(l), l, null),
    };

    /// <summary>A solid line means fitted to real tracking. Everything else is dashed.</summary>
    public static bool IsSolid(this PathLabel l) => l == PathLabel.Tracked;
}
