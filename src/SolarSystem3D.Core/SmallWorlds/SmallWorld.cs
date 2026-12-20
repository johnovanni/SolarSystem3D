using AstroCore.Bodies;

namespace SolarSystem3D.Core.SmallWorlds;

/// <summary>An asteroid, a comet, a dwarf planet or a small moon that the app knows more of than its orbit.</summary>
/// <param name="Id">Its id in JPL's catalogs, the app's built-in ones and a downloaded one alike, and in the paths.</param>
/// <param name="Name">As a sentence has it: "Eros", "Comet 67P".</param>
/// <param name="Spin">How it turns. Null if that is not known, or if it tumbles.</param>
/// <param name="Shape">Its measured shape, in the axes of <paramref name="Spin"/>. Null for a ball.</param>
/// <param name="TrackId">Its track in <see cref="Missions.PathData"/>, if a spacecraft visits it. Null for the moons, which have their own orbits.</param>
/// <param name="MeanRadiusKm">The radius of a ball of the same volume.</param>
/// <param name="Source">Where its size and its shape are published.</param>
public sealed record SmallWorld(string Id, string Name, IBodyRotation? Spin, BodyShape? Shape, int? TrackId, double MeanRadiusKm, string Source);
