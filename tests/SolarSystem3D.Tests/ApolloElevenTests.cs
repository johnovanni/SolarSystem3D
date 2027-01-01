using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// Apollo 11: the first landing. Columbia, the command module; Eagle, the lunar module, down to Tranquility Base, where its descent stage stays; and Eagle's ascent stage,
/// which lifts off from there and docks with Columbia. Worked out from the mission report's table of places and speeds (tools/missions/build_apollo_paths.py,
/// apollo/apollo11.json), dashed, within the limits the owner approved on 2026-12-21.
/// </summary>
public class ApolloElevenTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "apollo11");
    private const double AuKm = 149_597_870.7;
    private static readonly DateTime RangeZero = new(1969, 7, 16, 13, 32, 0, DateTimeKind.Utc);
    private static MissionCraft Columbia => M.CraftFor("csm");
    private static MissionCraft Eagle => M.CraftFor("lm");
    private static MissionCraft Ascent => M.CraftFor("ascent");

    /// <summary>A time from the launch as the report prints it ("102:45:39.9").</summary>
    private static DateTime Get(string get)
    {
        var parts = get.Split(':');
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        return RangeZero.AddSeconds(int.Parse(parts[0], inv) * 3600 + int.Parse(parts[1], inv) * 60 + double.Parse(parts[2], inv));
    }

    private static Vector3d From(MissionCraft craft, string bodyId, double jd)
    {
        var track = PathData.Default.Track(craft.NaifId);
        return (track.RelativeAt(jd) + Sky.PositionAt(track.CenterIdAt(jd), jd) - Sky.PositionAt(bodyId, jd)) * AuKm;
    }

    private static MissionSession Session()
    {
        var session = new MissionSession();
        session.Start(M, () => new BeforeMission(DateTime.UtcNow, false, false, "", null, null));
        return session;
    }

    /// <summary>Every craft's path goes through the place of every row of the report's table that it uses, and its landing, lift-off and splashdown: within 1 km.</summary>
    [Fact]
    public void NoCraftGoesUnderTheMoon() => ApolloChecks.StaysAboveTheMoon(M, output);

    [Fact]
    public void PassesThroughEveryRowOfItsTable()
    {
        var doc = Load("apollo11");
        int count = 0;
        foreach (var r in doc.GetProperty("rows").EnumerateArray())
        {
            var craft = M.Craft.Single(c => c.NaifId == r.GetProperty("id").GetInt32());
            double jd = r.GetProperty("jdTdb").GetDouble();
            var want = new Vector3d(r.GetProperty("xKm").GetDouble(), r.GetProperty("yKm").GetDouble(), r.GetProperty("zKm").GetDouble());
            double km = (From(craft, r.GetProperty("center").GetInt32().ToString(System.Globalization.CultureInfo.InvariantCulture), jd) - want).Length;
            output.WriteLine($"{craft.Name,-22} {r.GetProperty("event").GetString(),-44} {km,8:F3} km");
            Assert.True(km < 1, $"{craft.Name}, {r.GetProperty("event").GetString()}: {km:F3} km from the row's place");
            count++;
        }
        Assert.True(count >= 35, $"{count} rows"); // 37 since the final review's stricter check left out the undocking and the final separation (2026-12-22)
    }

    /// <summary>Each coast is within the limits the owner approved on 2026-12-21 (as ApolloEightTests).</summary>
    [Fact]
    public void EveryCoastIsWithinTheApprovedLimits()
    {
        foreach (var c in Load("apollo11").GetProperty("coasts").EnumerateArray())
        {
            string way = c.GetProperty("way").GetString()!;
            output.WriteLine($"{c.GetProperty("start").GetString()} -> {c.GetProperty("end").GetString()}: {way}");
            if (way.EndsWith("through both places", StringComparison.Ordinal))
            {
                Assert.InRange(c.GetProperty("startMs").GetDouble(), 0, 30);
                Assert.InRange(c.GetProperty("endMs").GetDouble(), 0, 30);
            }
            else Assert.InRange(c.GetProperty("meetKm").GetDouble(), 0, c.GetProperty("nearMoon").GetBoolean() ? 200 : 800);
        }
    }

    /// <summary>Eagle touches down where LRO found its descent stage, within 1 km, at 102:45:39.9; and stays there to the mission's end.</summary>
    [Fact]
    public void EagleLandsAtTranquilityBaseAndTheDescentStageStays()
    {
        var site = LandingSites.Tranquility;
        Assert.Equal(site, Eagle.Landing);
        var track = PathData.Default.Track(Eagle.NaifId);
        double touchdown = AstroTime.ToJulianDayTT(Get("102:45:39.9"));
        Assert.Equal(touchdown, track.EndJd, 1.0 / 86_400);
        double km = (From(Eagle, "301", track.EndJd) - site.FromCenterAt(track.EndJd) * AuKm).Length;
        output.WriteLine($"Eagle ends {km * 1000:F0} m from Tranquility Base");
        Assert.InRange(km, 0, 1);
        var session = Session();
        foreach (var utc in new[] { Get("102:46:00"), Get("124:22:00.8"), Get("130:00:00"), Get("195:00:00") })
            Assert.Equal(MissionState.Landed, session.StateAt(Eagle, utc));
    }

    /// <summary>The ascent stage's path starts on the ground at Tranquility Base at the lift-off, 124:22:00.8, and rises from there.</summary>
    [Fact]
    public void AnAscentStageLiftsOffFromTheLandersPlace()
    {
        var track = PathData.Default.Track(Ascent.NaifId);
        double liftOff = AstroTime.ToJulianDayTT(Get("124:22:00.8"));
        Assert.Equal(liftOff, track.StartJd, 1.0 / 86_400);
        var site = LandingSites.Tranquility;
        double km = (From(Ascent, "301", track.StartJd) - site.FromCenterAt(track.StartJd) * AuKm).Length;
        output.WriteLine($"lift-off {km * 1000:F0} m from Tranquility Base");
        Assert.InRange(km, 0, 0.1);
        double height(double minutes) => From(Ascent, "301", liftOff + minutes / 1440).Length - 1737.4;
        Assert.True(height(1) > height(0) && height(5) > height(1), "it rises");
    }

    /// <summary>
    /// The ascent stage rides in Eagle until the lift-off, as Huygens did on Cassini; flies to Columbia; and is docked with Columbia from 128:03:00 until it is cast off at
    /// 130:09:31.2. Docked, it is carried by Columbia, whose pace it takes, and the message says so.
    /// </summary>
    [Fact]
    public void TheAscentStageRidesInEagleFliesAndDocksWithColumbia()
    {
        var session = Session();
        Assert.Equal(MissionState.Carried, session.StateAt(Ascent, Get("101:00:00")));   // in Eagle, flying on its own after the undocking
        Assert.Same(Eagle, M.CarrierAt(Ascent, Get("101:00:00")));
        Assert.Same(Eagle, M.CarrierAt(Ascent, Get("110:00:00")));                     // on the ground, in Eagle
        Assert.Equal(MissionState.Carried, session.StateAt(Ascent, Get("110:00:00")));
        Assert.Equal(MissionState.Flying, session.StateAt(Ascent, Get("125:00:00")));
        Assert.Null(M.CarrierAt(Ascent, Get("125:00:00")));
        foreach (string when in new[] { "128:03:30", "129:00:00", "130:09:00" })
        {
            Assert.Equal(MissionState.Carried, session.StateAt(Ascent, Get(when)));
            Assert.Same(Columbia, M.CarrierAt(Ascent, Get(when)));
        }
        var message = MissionMessages.Hidden(M, Ascent, MissionState.Carried, Get("129:00:00"));
        output.WriteLine($"{message.Title}: {message.Text}");
        Assert.Equal("Docked with Columbia", message.Title);
        Assert.Equal("Eagle's ascent stage is docked with Columbia until 23:41 UTC.", message.Text);
        Assert.Equal(MissionState.AfterEnd, session.StateAt(Ascent, Get("131:00:00")));
        Assert.Equal(MissionPace.At(M, Columbia, Get("129:00:00")), MissionPace.At(M, Ascent, Get("129:00:00")));
    }

    /// <summary>SP-4029: "after 30 lunar orbits lasting 59 hours 30 minutes 25.79 seconds", from lunar orbit insertion to transearth injection.</summary>
    [Fact]
    public void ColumbiaGoesThirtyTimesRoundTheMoon()
    {
        double turns = PathData.Default.Track(Columbia.NaifId).TurnsAround(AstroTime.ToJulianDayTT(Get("75:49:50.4")), AstroTime.ToJulianDayTT(Get("135:26:13.7")));
        output.WriteLine($"{turns:F2} turns");
        Assert.InRange(turns, 29.9, 30.6);
    }

    /// <summary>The events, at the report's times, and the words of the landing and the first step.</summary>
    [Fact]
    public void ItsEventsAreAsTheReportGives()
    {
        Assert.Equal(["Launch", "Toward the Moon", "Into orbit", "Eagle undocks", "The way down", "Landing", "First step", "Lift-off", "Docking", "Toward home", "Into the air", "Home"],
            M.Events.Select(e => e.Name));
        Assert.Equal(Get("102:45:39.9"), M.Events.Single(e => e.Name == "Landing").Utc, TimeSpan.FromSeconds(1));
        Assert.Equal(new DateTime(1969, 7, 21, 2, 56, 15, DateTimeKind.Utc), M.Events.Single(e => e.Name == "First step").Utc);
        Assert.Equal(Get("124:22:00.8"), M.Events.Single(e => e.Name == "Lift-off").Utc, TimeSpan.FromSeconds(1));
        Assert.Contains("The Eagle has landed", M.Events.Single(e => e.Name == "Landing").Message);
        Assert.Contains("one small step", M.Events.Single(e => e.Name == "First step").Message);
        Assert.Equal("lm", M.Events.Single(e => e.Name == "Landing").CraftId);
        Assert.Equal("ascent", M.Events.Single(e => e.Name == "Lift-off").CraftId);
        foreach (string text in new[] { "apollo 11", "armstrong", "aldrin", "collins", "tranquility", "eagle", "columbia" })
            Assert.Contains(M, MissionCatalog.Search(text));
    }
}
