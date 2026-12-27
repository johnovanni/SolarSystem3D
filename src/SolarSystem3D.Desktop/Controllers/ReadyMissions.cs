using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.Desktop.Controllers;

/// <summary>While the missions move to this app, in three parts: which of them it can show. This goes with the last part.</summary>
internal static class ReadyMissions
{
    private static readonly HashSet<string> InDeepSpace =
        ["pioneer-10", "pioneer-11", "voyager-1", "voyager-2", "new-horizons", "juno", "mariner-2", "mariner-4", "magellan", "messenger", "akatsuki", "bepicolombo", "dawn"];

    /// <summary>When a mission comes, or nothing if it is here.</summary>
    public static string Comes(Mission mission) => InDeepSpace.Contains(mission.Id) ? "" : mission.StaysNearEarth ? "Comes in part 3" : "Comes in part 2";

    public static IEnumerable<Mission> All => MissionCatalog.All.Where(m => Comes(m) == "");
}
