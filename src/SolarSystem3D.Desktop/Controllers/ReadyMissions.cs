using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.Desktop.Controllers;

/// <summary>While the missions move to this app, in three parts: which of them it can show. This goes with the last part.</summary>
internal static class ReadyMissions
{
    /// <summary>When a mission comes, or nothing if it is here.</summary>
    public static string Comes(Mission mission) => mission.StaysNearEarth ? "Comes in part 3" : "";

    public static IEnumerable<Mission> All => MissionCatalog.All.Where(m => Comes(m) == "");
}
