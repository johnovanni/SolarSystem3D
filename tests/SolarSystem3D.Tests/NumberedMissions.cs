using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.Tests;

/// <summary>
/// The first missions the app had, by the numbers the older tests know them by. Missions that are added later go in between in the catalog, by launch date, so
/// their places there change. Used by both test projects.
/// </summary>
internal static class NumberedMissions
{
    private static readonly string[] Ids = ["voyager-1", "voyager-2", "cassini-huygens"];

    public static Mission Numbered(int number) => MissionCatalog.All.Single(m => m.Id == Ids[number]);

    /// <summary>
    /// Whether the main craft of a mission comes down on Mars, Venus or a small world. The missions to the Moon, which come down there or at home, have tests of their own.
    /// </summary>
    public static bool LandsFarFromHome(this Mission m) => m.Landing is not null && m.Group != "The Moon";
}
