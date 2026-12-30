using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.ApolloChecks;

namespace SolarSystem3D.Tests;

/// <summary>
/// Apollo 15: Endeavour, Falcon down to Hadley Rille, and Falcon's ascent stage back to Endeavour and later into the Moon. Worked out from the mission report's table (a picture on the
/// Apollo Lunar Surface Journal's web page; tools/missions/build_apollo_paths.py, apollo/apollo15.json), dashed, within the limits the owner approved on 2026-12-21; but two days of
/// Endeavour are NAIF's tracked path (apollo15-1.bsp), solid, used up to the circularization's ignition, which the file does not have.
/// </summary>
public class ApolloFifteenTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "apollo15");
    private static readonly DateTime RangeZero = new(1971, 7, 26, 13, 34, 0, DateTimeKind.Utc);
    private static double Jd(string utc) => AstroTime.ToJulianDayTT(DateTime.SpecifyKind(DateTime.Parse(utc, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc));

    [Fact]
    public void NoCraftGoesUnderTheMoon() => ApolloChecks.StaysAboveTheMoon(M, output);

    [Fact]
    public void PassesThroughEveryRowOfItsTable() => PassesThroughEveryRow(M, output, 30);

    [Fact]
    public void EveryCoastIsWithinTheApprovedLimits() => CoastsAreWithinTheApprovedLimits(M, output);

    [Fact]
    public void FalconLandsAndLiftsOffAtLrosPlace()
    {
        LandsAtItsSite(M, M.CraftFor("lm"), LandingSites.Falcon, output);
        LiftsOffFromTheSite(M.CraftFor("ascent"), LandingSites.Falcon, Get(RangeZero, "171:37:23.2"), output);
    }

    /// <summary>NAIF's file covers July 30, 01:00 UTC, to August 1, 14:30, but for half an hour from 20:00 on July 30; it is used up to the circularization at 19:12:59.</summary>
    [Fact]
    public void TheTrackedDaysAreSolid()
    {
        var track = PathData.Default.Track(M.CraftFor("csm").NaifId);
        foreach (string utc in new[] { "1971-07-30 01:30", "1971-07-30 12:00", "1971-07-30 19:10", "1971-07-31 12:00", "1971-08-01 14:00" })
            Assert.Equal(PathLabel.Tracked, track.LabelAt(Jd(utc)));
        foreach (string utc in new[] { "1971-07-30 00:30", "1971-07-30 19:20", "1971-07-30 20:15", "1971-08-01 15:00", "1971-08-02 12:00" })
            Assert.Equal(PathLabel.Calculated, track.LabelAt(Jd(utc)));
    }

    /// <summary>Where the tracked days meet the calculated path, the path does not jump: the change in its step over a second is under 1 km.</summary>
    [Fact]
    public void TheTrackedDaysJoinWithoutAJump()
    {
        var csm = M.CraftFor("csm");
        foreach (string utc in new[] { "1971-07-30 01:00:00", "1971-07-30 19:12:59", "1971-07-30 20:30:00", "1971-08-01 14:30:00" })
        {
            double jd = Jd(utc), second = 1.0 / 86_400;
            var before = From(csm, "301", jd - second);
            var at = From(csm, "301", jd);
            var after = From(csm, "301", jd + second);
            double km = ((after - at) - (at - before)).Length;
            output.WriteLine($"{utc}: {km * 1000:F1} m");
            Assert.InRange(km, 0, 1);
        }
    }

    /// <summary>The solid days are NAIF's file as it is: within 1 km of its places, kept every two hours in the reference by the tool (the final review of stage 3D part 2, I1).</summary>
    [Fact]
    public void TheTrackedDaysAreNaifsFile()
    {
        var csm = M.CraftFor("csm");
        int count = 0;
        foreach (var p in SmallWorldReference.Load(M.Id).GetProperty("tracked").EnumerateArray())
        {
            double jd = p.GetProperty("jdTdb").GetDouble();
            var want = new AstroCore.Astronomy.Vector3d(p.GetProperty("xKm").GetDouble(), p.GetProperty("yKm").GetDouble(), p.GetProperty("zKm").GetDouble());
            double km = (From(csm, "301", jd) - want).Length;
            output.WriteLine($"{AstroTime.FromJulianDayUtc(jd):yyyy-MM-dd HH:mm}: {km * 1000:F0} m");
            Assert.InRange(km, 0, 1);
            count++;
        }
        Assert.InRange(count, 20, 40);
    }

    /// <summary>SP-4029: "74 lunar orbits lasting 145 hours 12 minutes 41.68 seconds", from lunar orbit insertion to transearth injection.</summary>
    [Fact]
    public void EndeavourGoes74TimesRoundTheMoon()
    {
        double turns = Turns(M.CraftFor("csm"), Get(RangeZero, "78:31:46.7"), Get(RangeZero, "223:51:06.8"));
        output.WriteLine($"{turns:F2} turns");
        Assert.InRange(turns, 73.5, 74.6);
    }

    [Fact]
    public void ItsEventsAreAsTheReportGives()
    {
        Assert.Equal(["Launch", "Toward the Moon", "Into orbit", "A lower orbit", "Tracked", "Falcon separates", "The way down", "Landing", "Lift-off", "Docking", "Impact on the Moon",
                      "A small satellite", "Toward home", "Into the air", "Home"], M.Events.Select(e => e.Name));
        Assert.Equal(LandingSites.Falcon.TouchdownUtc, M.Events.Single(e => e.Name == "Landing").Utc);
        foreach (string text in new[] { "apollo 15", "scott", "worden", "irwin", "hadley", "falcon", "endeavour" })
            Assert.Contains(M, MissionCatalog.Search(text));
    }
}
