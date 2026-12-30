using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.ApolloChecks;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// Apollo 10: the rehearsal. Charlie Brown, the command module; Snoopy, the lunar module, down to 14 km above the Moon and back without landing; and Snoopy's ascent
/// stage, which docks with Charlie Brown and is then sent off into orbit round the Sun. Worked out from the mission report's table (tools/missions/build_apollo_paths.py,
/// apollo/apollo10.json), dashed, within the limits the owner approved on 2026-12-21. The table counts three ways (two norths, two radii) and three of its launch rows
/// are misprinted, set right from Boeing's postflight trajectory of the Saturn V (the owner's "Try the Moon's north", 2026-12-22).
/// </summary>
public class ApolloTenTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "apollo10");
    private static readonly DateTime RangeZero = new(1969, 5, 18, 16, 49, 0, DateTimeKind.Utc);
    private static MissionCraft CharlieBrown => M.CraftFor("csm");
    private static MissionCraft Snoopy => M.CraftFor("lm");
    private static MissionCraft Ascent => M.CraftFor("ascent");

    private static MissionSession Session()
    {
        var session = new MissionSession();
        session.Start(M, () => new BeforeMission(DateTime.UtcNow, false, false, "", null, null));
        return session;
    }

    [Fact]
    public void NoCraftGoesUnderTheMoon() => StaysAboveTheMoon(M, output);

    [Fact]
    public void PassesThroughEveryRowOfItsTable() => PassesThroughEveryRow(M, output, 40);

    [Fact]
    public void EveryCoastIsWithinTheApprovedLimits() => CoastsAreWithinTheApprovedLimits(M, output);

    /// <summary>
    /// The three launch rows the report misprints are used as Boeing's postflight trajectory (D5-15560-5) sets them right: the S-IC center engine cutoff at 135.16 s,
    /// not 0:01:15.2; the outboard cutoff at 28.88 N, not 22.88 N; and the S-IVB restart preparation in the minute of Boeing's 8,629.26 s, not at 2:07:09.
    /// </summary>
    [Fact]
    public void TheMisprintedLaunchRowsAreUsedAsBoeingSetsThemRight()
    {
        var rows = Load("apollo10").GetProperty("rows").EnumerateArray().Select(r => (Event: r.GetProperty("event").GetString(), Get: r.GetProperty("get").GetString())).ToList();
        Assert.Contains(("S-IC center engine cutoff", "0:02:15.2"), rows);
        Assert.Contains(("S-IC outboard engine cutoff", "0:02:41.6"), rows);
        Assert.Contains(("S-IVB restart preparation", "2:23:38"), rows);
        double boeing = AstroTime.ToJulianDayTT(RangeZero.AddSeconds(8_629.26)), used = AstroTime.ToJulianDayTT(Get(RangeZero, "2:23:38"));
        Assert.InRange((boeing - used) * 86_400, 0, 15);
    }

    /// <summary>
    /// Snoopy's lowest: the report's Figure 6-6 puts its pericynthion 40,411 feet (12.3 km) above the Moon's mean radius at 100:43:00, and the landing radar's lowest
    /// height, 47,400 feet above the ground, at 100:41:43 (the event "Lowest pass"). No row of the table is at that moment, so this checks the reading of the table's
    /// three ways of counting; on 2026-12-22 the path came 12.4 km above 1,738.09 km (the mean radius taken to be the one then used), at 100:43:00.
    /// </summary>
    [Fact]
    public void SnoopyComesDownWhereTheReportPutsItsLowest()
    {
        double from = AstroTime.ToJulianDayTT(Get(RangeZero, "99:47:00")), to = AstroTime.ToJulianDayTT(Get(RangeZero, "100:58:00"));
        double least = double.MaxValue, at = 0;
        for (double jd = from; jd <= to; jd += 1.0 / 86_400 * 10)
        {
            double km = From(Snoopy, "301", jd).Length;
            if (km < least) (least, at) = (km, jd);
        }
        var when = AstroTime.FromJulianDayUtc(at).AddSeconds(-AstroTime.TtMinusUtcSeconds(RangeZero));
        output.WriteLine($"lowest {least - 1738.09:F1} km above the mean radius then used (1,738.09 km), at {when:HH:mm:ss} UTC; the report 12.3 km at 21:32:00");
        Assert.InRange(when - Get(RangeZero, "100:43:00"), TimeSpan.FromMinutes(-2), TimeSpan.FromMinutes(2));
        Assert.InRange(least - 1738.09, 12.3 - 1.5, 12.3 + 1.5);
        var e = M.Events.Single(x => x.Name == "Lowest pass");
        Assert.Equal(Get(RangeZero, "100:41:43"), e.Utc, TimeSpan.FromSeconds(1));
        Assert.Contains("47,400 feet", e.Message);
    }

    /// <summary>SP-4029: "31 lunar orbits", from the lunar orbit insertion to the transearth injection.</summary>
    [Fact]
    public void CharlieBrownGoesThirtyOneTimesRoundTheMoon()
    {
        double turns = Turns(CharlieBrown, Get(RangeZero, "75:55:54.0"), Get(RangeZero, "137:36:28.9"));
        output.WriteLine($"{turns:F2} turns");
        Assert.InRange(turns, 30.5, 31.5);
    }

    /// <summary>
    /// The ascent stage rides in Snoopy until the staging, 102:45:16.9; flies to Charlie Brown and is docked with it from 106:22:02 until it is cast off at 108:24:36;
    /// then flies on, its engine fired until the fuel ran out, away from the Moon into orbit round the Sun (Horizons' path, to May 27).
    /// </summary>
    [Fact]
    public void TheAscentStageDocksAndIsThenSentRoundTheSun()
    {
        var session = Session();
        Assert.Equal(MissionState.Carried, session.StateAt(Ascent, Get(RangeZero, "100:00:00")));
        Assert.Same(Snoopy, M.CarrierAt(Ascent, Get(RangeZero, "100:00:00")));
        Assert.Equal(MissionState.Flying, session.StateAt(Ascent, Get(RangeZero, "104:00:00")));
        Assert.Equal(MissionState.Carried, session.StateAt(Ascent, Get(RangeZero, "107:00:00")));
        Assert.Same(CharlieBrown, M.CarrierAt(Ascent, Get(RangeZero, "107:00:00")));
        Assert.Equal(MissionState.Flying, session.StateAt(Ascent, Get(RangeZero, "110:00:00")));
        Assert.Equal(MissionState.AfterEnd, session.StateAt(Snoopy, Get(RangeZero, "103:00:00")));

        var track = PathData.Default.Track(Ascent.NaifId);
        double day = 1.0;
        double fromMoon(double jd) => From(Ascent, "301", jd).Length;
        output.WriteLine($"ascent stage from the Moon: {fromMoon(track.EndJd - day):N0} km a day before its end, {fromMoon(track.EndJd):N0} km at the end");
        Assert.True(fromMoon(track.EndJd) > fromMoon(track.EndJd - day) + 50_000, "it leaves the Moon");
        Assert.InRange((Ascent.EndUtc - AstroTime.FromJulianDayUtc(track.EndJd).AddSeconds(-AstroTime.TtMinusUtcSeconds(Ascent.EndUtc))).TotalSeconds, -60, 1);
    }

    [Fact]
    public void ItsEventsAreAsTheReportGives()
    {
        Assert.Equal(["Launch", "Toward the Moon", "Into orbit", "Snoopy undocks", "Lowest pass", "Staging", "Docking", "Snoopy leaves", "Toward home", "Into the air", "Home"],
            M.Events.Select(e => e.Name));
        foreach (var (name, get) in new[] { ("Toward the Moon", "2:33:27.6"), ("Into orbit", "75:55:54.0"), ("Snoopy undocks", "98:11:57"), ("Staging", "102:45:16.9"),
                                             ("Docking", "106:22:02"), ("Snoopy leaves", "108:52:05.5"), ("Toward home", "137:36:28.9"), ("Into the air", "191:48:54.5"), ("Home", "192:03:23") })
            Assert.Equal(Get(RangeZero, get), M.Events.Single(e => e.Name == name).Utc, TimeSpan.FromSeconds(1));
        Assert.Equal(M.Events[^1].Utc.AddDays(1), M.EndUtc);
        foreach (string text in new[] { "apollo 10", "stafford", "young", "cernan", "snoopy", "charlie brown" })
            Assert.Contains(M, MissionCatalog.Search(text));
    }
}
