using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>The missions and their events. Every number in a message is worked out again here from the path and the planets the app draws.</summary>
public class MissionCatalogTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7, LightDayKm = 299_792.458 * 86_400;

    private static readonly Lazy<SolarSystem> LazySystem = new(() =>
        new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _));

    private static DateTime Utc(string date) =>
        DateTime.Parse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    private static CelestialBody Body(string id) => LazySystem.Value.MajorBodies.Single(b => b.Id == id);

    private static Vector3d PositionOf(CelestialBody body, double jd) =>
        body.RelativePositionAt(jd) + (body.Parent is null ? Vector3d.Zero : PositionOf(body.Parent, jd));

    private static Vector3d CraftAt(Mission m, DateTime utc)
    {
        double jd = AstroTime.ToJulianDayTT(utc);
        return PathData.Default.Track(m.NaifId).HeliocentricAt(jd, id => PositionOf(Body(id), jd));
    }

    private static double DistanceKm(Mission m, string bodyId, DateTime utc) =>
        (CraftAt(m, utc) - PositionOf(Body(bodyId), AstroTime.ToJulianDayTT(utc))).Length * AuKm;

    private static DateTime Closest(Mission m, string bodyId, DateTime near) =>
        Enumerable.Range(-2400, 4801).Select(s => near.AddSeconds(s)).MinBy(t => DistanceKm(m, bodyId, t));

    private static MissionState StateOf(Mission m, DateTime utc)
    {
        var session = new MissionSession();
        session.Start(m, () => new BeforeMission(utc, false, false, "", null, null));
        return session.StateAt(utc);
    }

    private static Mission Get(string id) => MissionCatalog.All.Single(m => m.Id == id);
    private static MissionEvent Event(string mission, string name) => Get(mission).Events.Single(e => e.Name == name);

    public static TheoryData<string, string> Flybys => new()
    {
        { "voyager-1", "Jupiter" }, { "voyager-1", "Io" }, { "voyager-1", "Titan" }, { "voyager-1", "Saturn" },
        { "voyager-2", "Ganymede" }, { "voyager-2", "Jupiter" }, { "voyager-2", "Saturn" }, { "voyager-2", "Uranus" }, { "voyager-2", "Neptune" }, { "voyager-2", "Triton" },
    };

    [Fact]
    public void BothVoyagersHaveTheirEventsOnTheRightDates()
    {
        (string, string, string, DateTime, int)[] missions =
        {
            ("voyager-1", "Voyager 1", "NASA", Utc("1977-09-05 12:56"), -31),
            ("voyager-2", "Voyager 2", "NASA", Utc("1977-08-20 14:29"), -32),
        };
        var voyagers = MissionCatalog.All.Where(m => m.Group == "Outer planets").ToList(); // the Mars missions are listed below
        Assert.Equal(missions, voyagers.Select(m => (m.Id, m.Name, m.Operator, m.LaunchUtc, m.NaifId)));

        static string[] Rows(string id) => Get(id).Events.Select(e => $"{e.Name} | {e.Utc:yyyy-MM-dd HH:mm} | {e.DateText}").ToArray();
        Assert.Equal(new[]
        {
            "Launch | 1977-09-05 13:59 | September 5, 1977 UTC",
            "Jupiter | 1979-03-05 12:04 | March 5, 1979 UTC",
            "Io | 1979-03-05 15:13 | March 5, 1979 UTC",
            "Titan | 1980-11-12 05:40 | November 12, 1980 UTC",
            "Saturn | 1980-11-12 23:46 | November 12, 1980 UTC",
            "Pale Blue Dot photo | 1990-02-14 04:48 | February 14, 1990 UTC",
            "Interstellar space | 2012-08-25 12:00 | August 25, 2012 UTC",
            "One light-day from Earth | 2026-11-18 10:16 | November 18, 2026 UTC",
        }, Rows("voyager-1"));
        Assert.Equal(new[]
        {
            "Launch | 1977-08-20 15:32 | August 20, 1977 UTC",
            "Ganymede | 1979-07-09 07:15 | July 9, 1979 UTC",
            "Jupiter | 1979-07-09 22:29 | July 9, 1979 UTC",
            "Saturn | 1981-08-26 03:24 | August 26, 1981 UTC",
            "Uranus | 1986-01-24 17:59 | January 24, 1986 UTC",
            "Neptune | 1989-08-25 03:56 | August 25, 1989 UTC",
            "Triton | 1989-08-25 09:10 | August 25, 1989 UTC",
            "Interstellar space | 2018-11-05 12:00 | November 5, 2018 UTC",
        }, Rows("voyager-2"));
    }

    [Fact]
    public void EventsAreInOrderOnThePathAndReadable()
    {
        foreach (var m in MissionCatalog.All)
        {
            var track = PathData.Default.Track(m.NaifId);
            Assert.All(m.Events.Zip(m.Events.Skip(1)), p => Assert.True(p.First.Utc < p.Second.Utc));
            foreach (var e in m.Events)
            {
                output.WriteLine($"{m.Name}, {e.Name}, {e.Utc:yyyy-MM-dd HH:mm} ({e.Message.Length}): {e.Message}");
                Assert.Equal(DateTimeKind.Utc, e.Utc.Kind);
                var state = StateOf(m, e.Utc);
                Assert.True(state is MissionState.Flying or MissionState.Landed or MissionState.InOrbit, $"{m.Name}: no position at {e.Name} ({state})");
                if (state == MissionState.Flying) Assert.True(track.Covers(AstroTime.ToJulianDayTT(e.Utc)), $"{m.Name}: no path at {e.Name}");
                Assert.Equal(e.DateText, e.Utc.ToString("MMMM d, yyyy 'UTC'", CultureInfo.InvariantCulture));
                Assert.InRange(e.Message.Length, 20, 159);
                Assert.EndsWith(".", e.Message);
                Assert.False(string.IsNullOrWhiteSpace(e.SlowedFor));
                if (e.LookAtBodyId is string id) Assert.NotNull(Body(id));
            }
            // The path starts with the mission: less than a minute before the first event.
            Assert.InRange(AstroTime.ToJulianDayTT(m.Events[0].Utc) - track.StartJd, 0, 1 / 1440.0);
            Assert.Contains($"{m.LaunchUtc:HH:mm} UTC", m.Events[0].Message);
        }
    }

    [Fact]
    public void SlowWidthsFollowTheKindOfEvent()
    {
        foreach (var e in MissionCatalog.All.SelectMany(m => m.Events))
        {
            var expected = e.Name switch
            {
                "Jupiter" or "Saturn" or "Uranus" or "Neptune" => TimeSpan.FromDays(1.5),
                "Io" or "Ganymede" or "Titan" or "Triton" => TimeSpan.FromHours(3),
                "Launch" => TimeSpan.FromHours(6), // Earth falls away in the first hours
                "Entering the atmosphere" => TimeSpan.FromMinutes(5),
                "Landing" => TimeSpan.FromMinutes(10),
                "Orbit around Mars" => TimeSpan.Zero, // none: the craft is hidden for three months after it
                _ => TimeSpan.FromDays(10),
            };
            Assert.Equal(expected, e.SlowHalfWidth);
        }
    }

    /// <summary>The height in each flyby message: to the nearest 1,000 km above 100,000 km, and to the nearest 100 km below.</summary>
    [Theory]
    [MemberData(nameof(Flybys))]
    public void FlybyMessagesGiveTheMeasuredHeight(string mission, string name)
    {
        var m = Get(mission);
        var e = Event(mission, name);
        var body = Body(e.LookAtBodyId!);
        Assert.Equal(name, body.Name);

        var closest = Closest(m, body.Id, e.Utc);
        Assert.InRange((e.Utc - closest).TotalSeconds, -60, 60);
        double height = SurfaceHeight.Km(body, CraftAt(m, closest), closest), step = height > 100_000 ? 1_000 : 100;
        string text = string.Create(CultureInfo.InvariantCulture, $"about {Math.Round(height / step) * step:N0} km above");
        output.WriteLine($"{m.Name} {name}: {DistanceKm(m, body.Id, closest):N0} km from center, {height:N0} km up, \"{text}\"");
        Assert.Contains(text, e.Message);
        Assert.Contains(body is NaturalSatellite ? "surface" : "cloud tops", e.Message);
    }

    /// <summary>NASA's published distances from the center (Planetary Data System, and NASA's Voyager 2 page for Miranda). See CREDITS.md.</summary>
    [Theory]
    [InlineData("voyager-1", "599", "1979-03-05 12:04", 348_890)]
    [InlineData("voyager-1", "501", "1979-03-05 15:13", 20_570)]
    [InlineData("voyager-1", "606", "1980-11-12 05:40", 6_490)]
    [InlineData("voyager-1", "699", "1980-11-12 23:46", 184_300)]
    [InlineData("voyager-2", "503", "1979-07-09 07:14", 62_130)]
    [InlineData("voyager-2", "599", "1979-07-09 22:29", 721_670)]
    [InlineData("voyager-2", "699", "1981-08-26 03:24", 161_000)]
    [InlineData("voyager-2", "705", "1986-01-24 17:03", 28_260)]
    [InlineData("voyager-2", "799", "1986-01-24 17:59", 107_000)]
    [InlineData("voyager-2", "899", "1989-08-25 03:56", 29_240)]
    [InlineData("voyager-2", "801", "1989-08-25 09:10", 39_790)]
    public void FlybysMatchThePublishedDistances(string mission, string bodyId, string utc, double publishedKm)
    {
        var m = Get(mission);
        double km = DistanceKm(m, bodyId, Closest(m, bodyId, Utc(utc)));
        output.WriteLine($"{m.Name} {Body(bodyId).Name}: {km:N0} km, published {publishedKm:N0}, {(km / publishedKm - 1) * 100:+0.00;-0.00} %");
        Assert.InRange(km / publishedKm, 0.995, 1.005);
    }

    [Fact]
    public void OneLightDayMatchesThePath()
    {
        var m = Get("voyager-1");
        var e = Event("voyager-1", "One light-day from Earth");
        double km = DistanceKm(m, "399", e.Utc);
        Assert.InRange(km, 25.902e9 * 0.998, 25.902e9 * 1.002);
        Assert.Contains("25.9 billion km", e.Message);

        // The first time it is that far from Earth, which NASA puts at 10:16:07 UTC.
        var start = Utc("2025-06-01");
        var reached = Enumerable.Range(0, 24 * 900).Select(h => start.AddHours(h)).First(t => DistanceKm(m, "399", t) >= LightDayKm);
        var minute = Enumerable.Range(-60, 61).Select(k => reached.AddMinutes(k)).First(t => DistanceKm(m, "399", t) >= LightDayKm);
        output.WriteLine($"{km:N0} km at {e.Utc:u}; first a light-day away at {minute:u}");
        Assert.InRange((minute - e.Utc).TotalMinutes, -5, 5);
    }

    /// <summary>The far-away events say how far, in round billions of km.</summary>
    [Theory]
    [InlineData("voyager-1", "Pale Blue Dot photo", false, "about 6 billion km")]
    [InlineData("voyager-1", "Interstellar space", true, "about 18 billion km from the Sun")]
    [InlineData("voyager-2", "Interstellar space", true, "about 18 billion km from the Sun")]
    public void FarEventsGiveTheMeasuredDistance(string mission, string name, bool fromSun, string text)
    {
        var e = Event(mission, name);
        double km = fromSun ? CraftAt(Get(mission), e.Utc).Length * AuKm : DistanceKm(Get(mission), "399", e.Utc);
        output.WriteLine($"{mission} {name}: {km / 1e9:N3} billion km from {(fromSun ? "the Sun" : "Earth")}");
        Assert.StartsWith($"about {Math.Round(km / 1e9)} billion km", text);
        Assert.Contains(text, e.Message);
    }

    [Theory]
    [InlineData("voy", "voyager-1 voyager-2")]
    [InlineData("VOYAGER 2", "voyager-2")]
    [InlineData("saturn", "voyager-1 voyager-2")]
    [InlineData("pale blue", "voyager-1")]
    [InlineData(" uranus ", "voyager-2")]
    [InlineData("", "voyager-1 voyager-2 pathfinder spirit opportunity phoenix curiosity insight tianwen-1 perseverance")]
    [InlineData("   ", "voyager-1 voyager-2 pathfinder spirit opportunity phoenix curiosity insight tianwen-1 perseverance")]
    [InlineData("Apollo", "")]
    [InlineData("mars", "pathfinder spirit opportunity phoenix curiosity insight tianwen-1 perseverance")]
    [InlineData("China", "tianwen-1")]
    [InlineData("zhurong", "tianwen-1")]
    [InlineData("Ingenuity", "perseverance")]
    [InlineData("rover", "pathfinder spirit opportunity curiosity tianwen-1 perseverance")]
    [InlineData("lander", "pathfinder phoenix insight tianwen-1")]
    [InlineData("helicopter", "perseverance")]
    [InlineData("Sojourner", "pathfinder")]
    [InlineData("Gale", "curiosity")]
    [InlineData("Jezero", "perseverance")]
    [InlineData("Gusev", "spirit")]
    [InlineData("Utopia", "tianwen-1")]
    public void SearchFindsNamesAndEvents(string text, string ids) =>
        Assert.Equal(ids, string.Join(' ', MissionCatalog.Search(text).Select(m => m.Id)));

    // ------------------------------------------------------------------ the Mars missions

    private static readonly string[] MarsIds = ["pathfinder", "spirit", "opportunity", "phoenix", "curiosity", "insight", "tianwen-1", "perseverance"];

    private static string Row(MissionEvent e) => $"{e.Name} | {e.Utc:yyyy-MM-dd HH:mm:ss.f} | {e.DateText}";

    /// <summary>
    /// Launch times are from NASA's, JPL's and CNSA-reported pages and the first event is the minute the path starts (MARS-CREDITS.md, Event sources).
    /// They are in order of launch: Tianwen-1 left a week before Perseverance.
    /// </summary>
    [Fact]
    public void TheEightMarsMissionsAreListedWithTheirEvents()
    {
        Assert.Equal(MarsIds, MissionCatalog.All.Where(m => m.Group == "Mars").Select(m => m.Id));
        Assert.Equal(MarsIds.Length + 2, MissionCatalog.All.Count);
        Assert.All(MarsIds.Select(Get), m => Assert.Equal(m.Id == "tianwen-1" ? "China (CNSA)" : "NASA", m.Operator));
        (string Id, string Name, DateTime Launch, int Naif)[] missions =
        [
            ("pathfinder", "Mars Pathfinder", Utc("1996-12-04 06:58"), -530), ("spirit", "Spirit", Utc("2003-06-10 17:58"), -254),
            ("opportunity", "Opportunity", Utc("2003-07-08 03:18"), -253), ("phoenix", "Phoenix", Utc("2007-08-04 09:26:34"), -84),
            ("curiosity", "Curiosity", Utc("2011-11-26 15:02"), -76), ("insight", "InSight", Utc("2018-05-05 11:05"), -189),
            ("tianwen-1", "Tianwen-1", Utc("2020-07-23 04:41"), -9901491), ("perseverance", "Perseverance", Utc("2020-07-30 11:50"), -168),
        ];
        Assert.Equal(missions, MarsIds.Select(Get).Select(m => (m.Id, m.Name, m.LaunchUtc, m.NaifId)));

        static string[] Rows(string id) => Get(id).Events.Select(Row).ToArray();
        Assert.Equal(["Launch | 1996-12-04 06:58:30.0 | December 4, 1996 UTC", "Entering the atmosphere | 1997-07-04 16:51:51.9 | July 4, 1997 UTC",
            "Landing | 1997-07-04 16:56:55.0 | July 4, 1997 UTC", "Last message | 1997-09-27 12:00:00.0 | September 27, 1997 UTC"], Rows("pathfinder"));
        Assert.Equal(["Launch | 2003-06-10 18:31:00.0 | June 10, 2003 UTC", "Entering the atmosphere | 2004-01-04 04:19:54.5 | January 4, 2004 UTC",
            "Landing | 2004-01-04 04:25:32.0 | January 4, 2004 UTC", "Last message | 2010-03-22 12:00:00.0 | March 22, 2010 UTC"], Rows("spirit"));
        Assert.Equal(["Launch | 2003-07-08 04:36:00.0 | July 8, 2003 UTC", "Entering the atmosphere | 2004-01-25 04:48:43.4 | January 25, 2004 UTC",
            "Landing | 2004-01-25 04:54:21.0 | January 25, 2004 UTC", "Last message | 2018-06-10 12:00:00.0 | June 10, 2018 UTC"], Rows("opportunity"));
        Assert.Equal(["Launch | 2007-08-04 10:47:00.0 | August 4, 2007 UTC", "Entering the atmosphere | 2008-05-25 23:31:13.1 | May 25, 2008 UTC",
            "Landing | 2008-05-25 23:38:24.0 | May 25, 2008 UTC", "Last message | 2008-11-02 12:00:00.0 | November 2, 2008 UTC"], Rows("phoenix"));
        Assert.Equal(["Launch | 2011-11-26 15:52:00.0 | November 26, 2011 UTC", "Entering the atmosphere | 2012-08-06 05:10:46.3 | August 6, 2012 UTC",
            "Landing | 2012-08-06 05:17:57.0 | August 6, 2012 UTC"], Rows("curiosity"));
        Assert.Equal(["Launch | 2018-05-05 12:39:00.0 | May 5, 2018 UTC", "Entering the atmosphere | 2018-11-26 19:39:04.4 | November 26, 2018 UTC",
            "Landing | 2018-11-26 19:44:52.0 | November 26, 2018 UTC", "End of mission | 2022-12-21 12:00:00.0 | December 21, 2022 UTC"], Rows("insight"));
        Assert.Equal(["Launch | 2020-07-30 12:52:00.0 | July 30, 2020 UTC", "Entering the atmosphere | 2021-02-18 20:36:52.5 | February 18, 2021 UTC",
            "Landing | 2021-02-18 20:43:49.0 | February 18, 2021 UTC", "First flight of Ingenuity | 2021-04-19 07:34:00.0 | April 19, 2021 UTC"], Rows("perseverance"));
        Assert.Equal(["Launch | 2020-07-23 05:59:00.0 | July 23, 2020 UTC", "Orbit around Mars | 2021-02-10 11:52:00.0 | February 10, 2021 UTC",
            "Entering the atmosphere | 2021-05-14 23:08:54.9 | May 14, 2021 UTC", "Landing | 2021-05-14 23:17:51.0 | May 14, 2021 UTC",
            "Zhurong rover's last activity | 2022-05-18 12:00:00.0 | May 18, 2022 UTC"], Rows("tianwen-1"));
    }

    [Fact]
    public void EachLandingIsAtTheSiteAndTheMissionSaysWhereItsPathComesFrom()
    {
        var landings = MarsIds.Select(Get).Select(m => m.Landing).ToList(); // in the missions' order, not the sites'
        Assert.Equal(LandingSites.All.Count, landings.Count);
        Assert.All(LandingSites.All, site => Assert.Contains(site, landings));
        Assert.All(MarsIds.Select(Get), m =>
        {
            Assert.False(string.IsNullOrWhiteSpace(m.Source));
            Assert.NotEqual(Get("voyager-1").Source, m.Source);
            Assert.Equal(m.Landing!.TouchdownUtc, m.Events.Single(e => e.Name == "Landing").Utc);
            Assert.Equal(MissionState.Landed, StateOf(m, m.Landing.TouchdownUtc)); // at exactly the published time
        });
        Assert.All(new[] { "voyager-1", "voyager-2" }.Select(Get), m => Assert.Null(m.Landing));
        Assert.Equal("NASA/JPL, Voyager path files (NAIF archive)", Get("voyager-2").Source);
    }

    /// <summary>The craft is 125 km above Mars's smooth shape, going down, at "Entering the atmosphere", within 1 km.</summary>
    [Fact]
    public void EntryIsAt125Km()
    {
        foreach (var m in MarsIds.Select(Get))
        {
            var entry = m.Events.Single(e => e.Name == "Entering the atmosphere");
            var craft = Spacecraft.For(m.Main, LazySystem.Value);
            double Height(DateTime utc) => SurfaceHeight.Km(Body("499"), craft.PositionAt(AstroTime.ToJulianDayTT(utc)), utc);
            output.WriteLine($"{m.Name}: {Height(entry.Utc):F2} km at {entry.Utc:HH:mm:ss.f}, {Height(entry.Utc.AddSeconds(-1)):F2} km a second before");
            Assert.InRange(Height(entry.Utc), 124, 126);
            Assert.True(Height(entry.Utc.AddSeconds(-1)) > Height(entry.Utc), $"{m.Name} is not going down");
            Assert.Equal(MissionState.Flying, StateOf(m, entry.Utc));
            Assert.Contains("125 km", entry.Message);
        }
    }

    /// <summary>
    /// Tianwen-1's orbit event is placed on purpose at the burn that put it into orbit, 11:52 UTC, which is Flying: eight minutes before the gap,
    /// where the marker is shown on the calculated path. The message says that the marker disappears after it.
    /// </summary>
    [Fact]
    public void TheOrbitEventIsFlyingJustBeforeTheGap()
    {
        var m = Get("tianwen-1");
        var orbit = Event("tianwen-1", "Orbit around Mars");
        var track = PathData.Default.Track(m.NaifId);
        double jd = AstroTime.ToJulianDayTT(orbit.Utc);
        Assert.Equal(MissionState.Flying, StateOf(m, orbit.Utc));
        Assert.False(track.IsInGap(jd));
        Assert.True(track.IsInGap(AstroTime.ToJulianDayTT(orbit.Utc.AddMinutes(10))), "The gap starts at 12:00 UTC.");
        Assert.Equal(MissionState.InOrbit, StateOf(m, orbit.Utc.AddMinutes(10)));
        Assert.Contains("not drawn", orbit.Message);
    }

    [Fact]
    public void MessagesAgreeWithThePathAndThePublishedDates()
    {
        foreach (var m in MarsIds.Select(Get))
        {
            var landing = m.Events.Single(e => e.Name == "Landing");
            Assert.Contains(m.Landing!.Place.Split(',')[0], landing.Message);
            bool rover = m.Id is "spirit" or "opportunity" or "curiosity" or "perseverance" or "tianwen-1";
            Assert.Contains(rover ? "The marker stays there; the rover's drives are not drawn." : "The marker stays at the landing place", landing.Message);
            Assert.Equal(rover, landing.Message.Contains("drives are not drawn"));
            Assert.Contains("heat shield", m.Id == "tianwen-1" ? "heat shield" : m.Events.Single(e => e.Name == "Entering the atmosphere").Message);
            Assert.All(m.Events, e => Assert.DoesNotContain("NASA says", e.Message));
            Assert.Contains($"{m.LaunchUtc:HH:mm} UTC", m.Events[0].Message);
        }
        // Tianwen-1's descent has the shape of China's published flight data, but its positions are calculated. Nothing may suggest that they were measured.
        var tianwen = Get("tianwen-1");
        Assert.Equal("The Zhurong lander reaches 125 km above the ground. The shape of its descent is from China's flight data, but the path is calculated.",
            Event("tianwen-1", "Entering the atmosphere").Message);
        Assert.DoesNotContain("not published", Event("tianwen-1", "Entering the atmosphere").Message);
        Assert.Equal("The shape of its descent comes from China's published flight data, but it is not a measured path. The rover's drives are not drawn.",
            tianwen.AccuracyNote);
        Assert.Equal("Its first two months, the 49 seconds before its sensors' record begins, and the last two minutes of its descent are calculated.", Get("pathfinder").AccuracyNote);
        Assert.Equal("Phoenix sends its last message, after more than five months on Mars. Summer is ending there, and the Sun is too low to charge it.",
            Event("phoenix", "Last message").Message);
        Assert.Contains("about 80 minutes later", Event("phoenix", "Launch").Message);
        Assert.Equal("Ingenuity, a helicopter carried by Perseverance, makes the first powered, controlled flight on another planet. It lasts 39 seconds.",
            Event("perseverance", "First flight of Ingenuity").Message);
        Assert.All(new[] { "Entering the atmosphere", "Landing" }, name => Assert.DoesNotContain("measured", Event("tianwen-1", name).Message));

        static double Years(DateTime from, DateTime to) => (to - from).TotalDays / 365.2422;
        Assert.Contains("six years", Event("spirit", "Last message").Message);
        Assert.InRange(Years(LandingSites.Spirit.TouchdownUtc, Event("spirit", "Last message").Utc), 6, 7);
        Assert.Contains("14 years", Event("opportunity", "Last message").Message);
        Assert.InRange(Years(LandingSites.Opportunity.TouchdownUtc, Event("opportunity", "Last message").Utc), 14, 15);
        Assert.Contains("five months", Event("phoenix", "Last message").Message);
        Assert.InRange(Years(LandingSites.Phoenix.TouchdownUtc, Event("phoenix", "Last message").Utc) * 12, 5, 6);
        Assert.Contains("three months", Event("pathfinder", "Last message").Message);
        Assert.InRange(Years(LandingSites.Pathfinder.TouchdownUtc, Event("pathfinder", "Last message").Utc) * 12, 2.5, 3);
        Assert.Contains("December 15", Event("insight", "End of mission").Message); // its last message; NASA declared the end on the 21st
        Assert.Contains("39 seconds", Event("perseverance", "First flight of Ingenuity").Message);
        Assert.Contains("15 minutes", Event("tianwen-1", "Orbit around Mars").Message);
    }

    // ------------------------------------------------------------------ the view of the whole path

    private static readonly SolarSystem ExtentSystem =
        new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D.no-such-folder"))).Create(out _);

    private static double OrbitRadiusAu(PathExtent extent, double jdTT) =>
        extent.FlownBy(jdTT).Take(48).Max(p => p.Length); // the orbit's points come first

    /// <summary>Mars's greatest distance from the Sun is 1.666 AU: a mission that stays inside Jupiter's orbit is framed by it, not by Jupiter's 5.46.</summary>
    [Fact]
    public void MarsWholePathFitsMarsOrbit()
    {
        foreach (var m in MarsIds.Select(Get))
        {
            var track = PathData.Default.Track(m.NaifId);
            var extent = new PathExtent(track, ExtentSystem.PositionAt);
            double now = AstroTime.ToJulianDayTT(m.Events[^1].Utc);
            Assert.InRange(OrbitRadiusAu(extent, now), 1.66, 1.67);
            Assert.Equal(48, extent.FlownBy(now).Take(48).Count(p => Math.Abs(p.Z) < 1e-12 && Math.Abs(p.Length - 1.666) < 0.01));

            // Every point of the path flown is held, and the farthest from the Sun is within Mars's orbit.
            var held = extent.FlownBy(now).Skip(48).ToList();
            Assert.True(held.Count > 5);
            Assert.All(held, p => Assert.True(p.Length < 1.7, $"{m.Name}: {p.Length:F2} AU"));
            // The last point is the landing place on Mars, and the first the launch.
            var last = held[^1];
            Assert.True((last - PathData.Default.Track(m.NaifId).HeliocentricAt(track.EndJd, id => ExtentSystem.PositionAt(id, track.EndJd))).Length < 1e-9);
        }
    }

    /// <summary>
    /// A sample every 30 days can miss the edges of a gap. Tianwen-1's path ends at 12:00 UTC on February 10, 2021, three months from the next piece.
    /// The view must hold the last point before the gap once the clock is in it or past it, and the first point after it.
    /// </summary>
    [Fact]
    public void TheViewHoldsTheEdgesOfAGap()
    {
        var track = PathData.Default.Track(Get("tianwen-1").NaifId);
        var extent = new PathExtent(track, ExtentSystem.PositionAt);
        var stretches = track.Stretches;
        var gap = stretches.Zip(stretches.Skip(1)).Single(p => p.First.End != p.Second.Start);
        Vector3d At(double jd) => track.HeliocentricAt(jd, id => ExtentSystem.PositionAt(id, jd));
        var before = At(gap.First.End);
        var after = At(gap.Second.Start);

        bool Has(double now, Vector3d point) => extent.FlownBy(now).Any(p => (p - point).Length < 1e-9);
        double inGap = (gap.First.End + gap.Second.Start) / 2;
        Assert.True(Has(inGap, before), "In the gap, the point where it begins is held.");
        Assert.False(Has(inGap, after), "The point after it has not been flown.");
        Assert.True(Has(gap.Second.Start + 0.01, before) && Has(gap.Second.Start + 0.01, after));
        Assert.True(Has(track.EndJd + 100, At(track.EndJd)), "After the landing, the landing place is held.");
    }

    /// <summary>The Voyagers' view was worked out before the Mars missions, and must be exactly the same: the same number of points and the same sums.</summary>
    [Fact]
    public void VoyagerWholePathIsUnchanged()
    {
        var baseline = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Missions", "voyager-extent-baseline.json"))).RootElement;
        Assert.Equal(18, baseline.GetArrayLength());
        foreach (var row in baseline.EnumerateArray())
        {
            var extent = new PathExtent(PathData.Default.Track(row.GetProperty("naif").GetInt32()), ExtentSystem.PositionAt);
            var points = extent.FlownBy(AstroTime.ToJulianDayTT(new DateTime(row.GetProperty("year").GetInt32(), 12, 1, 0, 0, 0, DateTimeKind.Utc))).ToList();
            string at = $"{row.GetProperty("naif").GetInt32()} {row.GetProperty("year").GetInt32()}";
            Assert.True(row.GetProperty("count").GetInt32() == points.Count, $"{at}: {points.Count} points");
            Assert.Equal(row.GetProperty("x").GetDouble(), points.Sum(p => p.X), 1e-9);
            Assert.Equal(row.GetProperty("y").GetDouble(), points.Sum(p => p.Y), 1e-9);
            Assert.Equal(row.GetProperty("z").GetDouble(), points.Sum(p => p.Z), 1e-9);
            Assert.Equal(row.GetProperty("sq").GetDouble(), points.Sum(p => p.X * p.X + 2 * p.Y * p.Y + 3 * p.Z * p.Z), 1e-9);
            Assert.Equal(row.GetProperty("dx").GetDouble(), extent.ViewDirection.X, 1e-12);
            Assert.Equal(row.GetProperty("dy").GetDouble(), extent.ViewDirection.Y, 1e-12);
            Assert.Equal(row.GetProperty("dz").GetDouble(), extent.ViewDirection.Z, 1e-12);
        }
    }
}
