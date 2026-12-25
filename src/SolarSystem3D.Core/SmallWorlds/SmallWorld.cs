using AstroCore.Bodies;

namespace SolarSystem3D.Core.SmallWorlds;

/// <summary>An asteroid, a comet, a dwarf planet or a small moon that the app knows more of than its orbit.</summary>
/// <param name="Id">Its id in JPL's catalogs, the app's built-in ones and a downloaded one alike, and in the paths.</param>
/// <param name="Name">As a sentence has it: "Eros", "Comet 67P".</param>
/// <param name="Spin">How it turns. Null if that is not known.</param>
/// <param name="Shape">Its measured shape, in the axes of <paramref name="Spin"/>. Null for a ball.</param>
/// <param name="TrackId">Its track in <see cref="Missions.PathData"/>, if a spacecraft visits it. Null for the moons, which have their own orbits.</param>
/// <param name="MeanRadiusKm">The radius of a ball of the same volume.</param>
/// <param name="Source">Where its size and its shape are published.</param>
public sealed record SmallWorld(string Id, string Name, IBodyRotation? Spin, BodyShape? Shape, int? TrackId, double MeanRadiusKm, string Source)
{
    /// <summary>The picture of its ground, if the app has one: Vesta and Ceres.</summary>
    public WorldMap? Map { get; init; }

    /// <summary>The shape is a smooth ball, flattened or not, with the measured radii, and not measured hill by hill: Ceres.</summary>
    public bool IsSmooth { get; init; }

    /// <summary>What has to be said where its shape is shown, because so little is known of it: Halley's Comet. Null for the others.</summary>
    public ShapeDoubt? Doubt { get; init; }

    /// <summary>
    /// Its track is used only while a craft that flies to it is shown (<see cref="SolarSystem.Craft"/>). At any other time it goes on the app's own orbit, on every date: Halley's Comet, which was in the
    /// app long before a mission to it.
    /// </summary>
    public bool OnlyOnItsMission { get; init; }
}

/// <summary>How well the shape of a world is known, and which way it faces.</summary>
/// <param name="From">What the shape was made from: a sentence.</param>
/// <param name="Near">What to say near the date when it was seen.</param>
/// <param name="Later">And at any other date: its periods are not known well enough to say how it is turned years before or after.</param>
/// <param name="SeenJdTT">That date.</param>
/// <param name="NearDays">How many days before and after it are near.</param>
public sealed record ShapeDoubt(string From, string Near, string Later, double SeenJdTT, double NearDays)
{
    public string At(double jdTT) => Math.Abs(jdTT - SeenJdTT) <= NearDays ? Near : Later;
}

/// <summary>A map of a small world, laid on its shape by longitude and latitude, as those of the globes are (<see cref="Globes.GlobeSpec"/>).</summary>
/// <param name="File">The picture, in the app's Assets/Maps: 4096 x 2048, east to the right, 180° west at the left edge.</param>
/// <param name="FeatureFile">The names of its features, in Data/Embedded/Features.</param>
public sealed record WorldMap(string File, string Caption, string Credit, string FeatureFile);
