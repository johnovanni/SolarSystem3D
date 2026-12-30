using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// Every fourth mission. The slowest tests go through all missions, for 8 to 16 minutes each; in four parts tools/Run-Tests.ps1 can share them out over the processor's cores. A new mission is in one of them by itself.
/// </summary>
public static class MissionQuarters
{
    public static TheoryData<string> Of(int quarter)
    {
        var ids = new TheoryData<string>();
        foreach (var m in MissionCatalog.All.Where((_, k) => k % 4 == quarter)) ids.Add(m.Id);
        return ids;
    }
}

public class MissionQuartersTests
{
    [Fact]
    public void EveryMissionIsInOneQuarter() =>
        Assert.Equal(MissionCatalog.All.Select(m => m.Id).Order(), Enumerable.Range(0, 4).SelectMany(k => MissionQuarters.Of(k)).Select(row => (string)((object[])row)[0]).Order());
}
