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

    /// <summary>
    /// The last path stays for a day after the end of the craft and then goes: MESSENGER's orbits were still drawn years after it fell onto Mercury (the owner, 2026-12-28). The view of the whole path
    /// keeps it.
    /// </summary>
    [Theory, MemberData(nameof(Names))]
    public void ItsLineGoesADayLater(string name)
    {
        var craft = Spacecraft.For(Ending[name].Craft, Sky);
        double end = craft.Track.EndJd;
        string body = craft.Track.CenterIdAt(end);
        craft.Track.FindOrbits();
        foreach (var from in new[] { PathFrame.Flyby, PathFrame.Sun })
        {
            var line = new MissionLine(craft, null);
            int Points(double days)
            {
                var origin = Sky.PositionAt(body, end + days);
                line.Update(end + days, from, origin, new PathView(new Vector3d(0.001, 0.001, 0.001), 1100));
                Assert.Empty(line.Future);
                return line.Past.Count;
            }
            Assert.True(Points(0.001) > 0, "at the end");
            Assert.True(Points(1) > 0, "a day later");
            foreach (double days in new[] { 1.1, 30, 1_700 }) Assert.True(Points(days) > 0 == (from == PathFrame.Sun), $"{days} days later, {from}: {line.Past.Count}");
            Assert.True(Points(0.5) > 0, "back at half a day later");
        }
    }

    public static IEnumerable<object[]> Missions => MissionCatalog.All.Select(m => new object[] { m.Id });

    /// <summary>
    /// The clock stops when the last craft that flew has ended and the last event is over, also where a lander stands on: after Venera 9's end Auto went on to 2050, at three years a second, and Venus whirled.
    /// </summary>
    [Theory, MemberData(nameof(Missions))]
    public void TheClockStopsWhenNothingFliesAnyMore(string id)
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var flew = m.Craft.Where(c => !c.Lands).ToList();
        if (flew.Count == 0 || flew.Any(c => c.EndUtc == MissionPace.PathEnd)) return;
        var over = flew.Select(c => c.EndUtc).Append(m.Events[^1].Utc).Max();
        Assert.InRange(m.EndUtc, m.Events[^1].Utc, over.AddDays(1)); // Apollo 10 and BepiColombo stop with their main craft, before the other one has ended
    }

    /// <summary>With Play it goes on from there, but no quicker than an orbit is shown, or than it went just before.</summary>
    [Theory, MemberData(nameof(Missions))]
    public void AfterTheEndTheClockStaysCalm(string id)
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        if (m.EndUtc == MissionPace.PathEnd) return;
        foreach (var craft in m.Craft)
        {
            double before = MissionPace.At(m, craft, m.EndUtc).Rate;
            foreach (double days in (double[])[0.01, 1, 20, 400, 5_000])
                Assert.InRange(MissionPace.At(m, craft, m.EndUtc.AddDays(days)).Rate, 0, Math.Max(MissionPace.OrbitRate, before) * 1.000001);
        }
    }

    [Fact]
    public void TheListHoldsTheStagesThatStruckTheMoon() =>
        Assert.Superset(new HashSet<string> { "change5/ascent", "change6/ascent", "apollo12/ascent", "apollo14/ascent", "apollo15/ascent", "apollo17/ascent" }, Ending.Keys.ToHashSet());
}
