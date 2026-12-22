using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>Where a craft is said to be after its path has ended, which is what a view that follows it is centered on.</summary>
public class PathEndTests
{
    private static readonly Dictionary<string, (Mission Mission, MissionCraft Craft)> Ending = (
        from m in MissionCatalog.All
        from c in m.Craft
        where c.Landing is null or { HasGround: false } && PathData.Default.Track(c.NaifId) is var t && t.CenterIdAt(t.EndJd) != PathLines.SunId
        select (m, c)).ToDictionary(p => $"{p.m.Id}/{p.c.Id}");

    public static IEnumerable<object[]> Names => Ending.Keys.Select(k => new object[] { k });

    /// <summary>
    /// A path that ends at a planet or moon ends beside it, and stays there as that body goes on round the Sun. An ascent stage that struck the Moon once stayed
    /// behind in space: a day later the Moon was 2.5 million km away, and the view went with the stage until the next event.
    /// </summary>
    [Theory, MemberData(nameof(Names))]
    public void ItStaysBesideTheBodyThatItEndedAt(string name)
    {
        var craft = Spacecraft.For(Ending[name].Craft, Sky);
        double end = craft.Track.EndJd;
        string body = craft.Track.CenterIdAt(end);
        Vector3d From(double jd) => (craft.PositionAt(jd) - Sky.PositionAt(body, jd)) * 149_597_870.7;
        foreach (double days in (double[])[1 / 1440.0, 1, 30]) Assert.InRange((From(end + days) - From(end)).Length, 0, 1);
    }

    [Fact]
    public void TheListHoldsTheStagesThatStruckTheMoon() =>
        Assert.Superset(new HashSet<string> { "change5/ascent", "change6/ascent", "apollo12/ascent", "apollo14/ascent", "apollo15/ascent", "apollo17/ascent" }, Ending.Keys.ToHashSet());
}
