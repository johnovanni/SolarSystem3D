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

    private static CelestialBody Body(string id) => LazySystem.Value.Body(id); // an asteroid that a craft passes too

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

    private static MissionState StateOf(Mission m, DateTime utc) => StateOf(m, m.Main, utc);

    private static MissionState StateOf(Mission m, MissionCraft craft, DateTime utc)
    {
        var session = new MissionSession();
        session.Start(m, () => new BeforeMission(utc, false, false, "", null, null));
        return session.StateAt(craft, utc);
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
        var voyagers = MissionCatalog.All.Where(m => m.Group == "Outer planets" && m.Id.StartsWith("voyager")).ToList(); // Cassini and the Mars missions are below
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
                // The craft the event belongs to has a position then: Huygens' events are on Huygens' path, not Cassini's.
                var craft = m.CraftFor(e.CraftId);
                var state = StateOf(m, craft, e.Utc);
                Assert.True(state is MissionState.Flying or MissionState.Landed or MissionState.InOrbit, $"{m.Name}: no position for {craft.Name} at {e.Name} ({state})");
                if (state == MissionState.Flying)
                    Assert.True(PathData.Default.Track(craft.NaifId).Covers(AstroTime.ToJulianDayTT(e.Utc)), $"{m.Name}: no path at {e.Name}");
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
        foreach (var (m, e) in MissionCatalog.All.SelectMany(m => m.Events.Select(e => (m, e))))
        {
            var expected = e.Name switch
            {
                "Launch" when m.Id is "change3" or "change4" or "change5" or "change6" || m.Id.StartsWith("apollo", StringComparison.Ordinal) => TimeSpan.FromMinutes(30), // from the pad itself, round Earth: time to see the climb
                "Jupiter" or "Saturn" or "Uranus" or "Neptune" => TimeSpan.FromDays(1.5),
                "Venus" when m.Id is "vega-1" or "vega-2" => TimeSpan.FromMinutes(10), // after the five minutes of the balloon of Vega 1; passed half an hour after the lander's entry, and half an hour before its landing
                "The balloon drifts" => TimeSpan.FromMinutes(5), // Vega: let go between the entry and that pass
                "The balloon's last signal" => TimeSpan.FromHours(1),
                "Halley's Comet" => TimeSpan.FromMinutes(10), // passed at 79 km/s
                "Venus" or "Venus again" or "Earth" or "Arrival at Saturn" or "First dive inside the rings" => TimeSpan.FromDays(1.5), // Cassini's planets
                "Earth again" or "Mars" or "Earth, the third time" => TimeSpan.FromDays(1.5), // Galileo and Rosetta
                "Europa" or "Callisto" or "Amalthea" => TimeSpan.FromHours(3),
                "Gaspra" or "Ida" => TimeSpan.FromMinutes(30),
                "Comet hits Jupiter" => TimeSpan.FromDays(1),
                "Release" or "Arrival at Jupiter" => TimeSpan.FromHours(1), // Juno's too; Galileo's arrival not longer, or its window would begin before the probe's entry
                "Io" or "Ganymede" or "Titan" or "Triton" => TimeSpan.FromHours(3),
                "Phoebe" or "Enceladus" or "Lakes on Titan" or "Through the plume" or "Last Titan pass" => TimeSpan.FromHours(3), // Cassini's moons
                "First science pass" or "Io again" or "Latest pass in the tracking" => TimeSpan.FromHours(3), // Juno
                "Pluto" => TimeSpan.FromDays(1.5), // New Horizons
                "Mercury" or "Mercury again" or "Mercury, the third time" => TimeSpan.FromDays(1.5), // MESSENGER
                "Into orbit" when m.Id is "venera-9" or "venera-10" => TimeSpan.FromMinutes(20), // 45 minutes before their landers meet the air
                "Into orbit" when e.LookAtBodyId is "199" or "299" or "499" => TimeSpan.FromDays(1.5), // a planet, not a small world: MESSENGER, Akatsuki
                "The first try" => TimeSpan.FromDays(1.5), // Akatsuki at Venus
                "Mercury, the fourth time" or "Mercury, the fifth time" or "Mercury, the sixth time" => TimeSpan.FromDays(1.5), // BepiColombo
                "Mio separates" => TimeSpan.FromHours(1),
                "Past the Moon" or "Past the Moon again" or "Around the far side" => TimeSpan.FromHours(6), // Artemis
                "Farthest from Earth" or "Toward the Moon" or "Toward Earth" => TimeSpan.FromDays(1),
                "The two part" or "Leaves the Moon" => TimeSpan.FromHours(1), // Chandrayaan-3
                "The way down" => TimeSpan.FromMinutes(5),
                "Both in orbit" => TimeSpan.FromHours(12), // GRAIL
                "Earthrise" => TimeSpan.FromHours(1), // Apollo 8
                "Toward home" => TimeSpan.FromHours(3), // Apollo, behind the Moon
                "Eagle undocks" or "First step" or "Lift-off" or "Docking" => TimeSpan.FromHours(1), // Apollo 11
                "Intrepid undocks" or "Impact on the Moon" => TimeSpan.FromHours(1), // Apollo 12
                "An oxygen tank fails" or "Back on course" or "Service module cast off" or "Aquarius cast off" => TimeSpan.FromHours(1), // Apollo 13
                "Around the Moon" => TimeSpan.FromHours(6), // Apollo 13
                "A lower orbit" or "Antares separates" => TimeSpan.FromHours(1), // Apollo 14
                "Snoopy undocks" or "Lowest pass" or "Staging" or "Snoopy leaves" => TimeSpan.FromHours(1), // Apollo 10
                "Falcon separates" or "Orion separates" or "Challenger separates" or "A late burn" or "A small satellite" => TimeSpan.FromHours(1), // Apollo 15 to 17
                "Tracked" => TimeSpan.FromHours(12), // Apollo 15's tracked days begin, in orbit
                "Yutu drives off" or "Yutu-2 drives off" => TimeSpan.FromHours(1), // Chang'e 3 and 4
                "The lander separates" => TimeSpan.FromHours(1), // Chang'e 5 and 6
                "The capsule is let go" => TimeSpan.FromMinutes(20),
                "Into the air" => TimeSpan.FromMinutes(5),
                "Into orbit" when e.LookAtBodyId is null => TimeSpan.Zero, // Magellan: its first days of orbits are not drawn
                "The radar map begins" or "Aerobraking" => TimeSpan.FromDays(1.5), // Magellan, around Venus
                "Charon" => TimeSpan.FromHours(3),
                "Arrokoth" => TimeSpan.FromMinutes(30), // an asteroid, passed much nearer than a moon
                "Mathilde" => TimeSpan.FromMinutes(30), // NEAR
                "Past Eros" => TimeSpan.FromHours(2), // slowly, and at thousands of km
                "Into orbit" or "At the comet" or "Philae falls silent" or "At Ryugu" or "Leaving Ryugu" or "At Bennu" or "Leaving Bennu" or "Apophis passes Earth" or "At Apophis" or "At Vesta" or "Low over Vesta" or "Leaving Vesta" or "At Ceres" or "Low over Ceres" or "The last orbits" or "Dawn falls silent" => TimeSpan.FromHours(12), // at a walking pace
                "The Moon" => TimeSpan.FromHours(6), // JUICE
                "At Jupiter" => TimeSpan.FromDays(1.5),
                "First pass of Europa" or "Europa from near" or "Lowest over Europa" or "The other side of Europa" => TimeSpan.FromHours(3), // Europa Clipper
                "Dinkinesh" or "Donaldjohanson" or "Eurybates" or "Polymele" or "Leucus" or "Orus" => TimeSpan.FromMinutes(30), // Lucy
                "Patroclus and Menoetius" => TimeSpan.FromHours(2),
                "LICIACube is released" => TimeSpan.FromHours(1),
                "DART steers itself" or "Dimorphos in sight" => TimeSpan.FromMinutes(20),
                "Impact" or "LICIACube flies past" => TimeSpan.FromMinutes(10), // at 6 km/s
                "It worked" or "Two points of light" or "At Didymos" or "The crater" => TimeSpan.FromDays(1), // DART and Hera
                "Deimos" => TimeSpan.FromMinutes(30), // 40 minutes before Mars
                "Showing the way" => TimeSpan.FromHours(1), // Giotto
                "Giotto is heard again" => TimeSpan.FromMinutes(10),
                "Comet Grigg-Skjellerup" => TimeSpan.FromMinutes(30),
                "Steins" or "Lutetia" or "Torifune" => TimeSpan.FromMinutes(30), // Rosetta and Hayabusa2
                "Home" when m.Main.Landing is { IsAtSea: true } => TimeSpan.FromMinutes(10), // Apollo: the splashdown
                "Home" => TimeSpan.FromDays(1.5), // Earth
                "Philae is released" or "A new crater" or "The capsule is released" => TimeSpan.FromMinutes(20),
                "First touch" or "Against a cliff" or "Philae comes to rest" or "MASCOT is released" or "MASCOT comes to rest" or "Second touch" or "The touch" => TimeSpan.FromMinutes(5),
                "Rosetta comes down" => TimeSpan.FromMinutes(10),
                "Launch" => TimeSpan.FromHours(6), // Earth falls away in the first hours
                "Entering the atmosphere" or "Parachute" => TimeSpan.FromMinutes(5),
                "Landing" or "Last data" => TimeSpan.FromMinutes(10),
                "Separation" or "The end" => TimeSpan.FromHours(1),
                "Equinox" or "Photo of Earth" => TimeSpan.FromDays(1),
                "Last signal" when m.Id.StartsWith("ve", StringComparison.Ordinal) => TimeSpan.FromMinutes(10),
                "The orbiter's last months" => TimeSpan.FromDays(1),
                "First soil" => TimeSpan.FromDays(1), // Viking
                "The orbiter is shut down" when m.Id == "viking-1" => TimeSpan.Zero, // hidden then: its last 19 months of orbits are not drawn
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
    [InlineData("saturn", "pioneer-11 voyager-1 voyager-2 cassini-huygens")]
    [InlineData("pale blue", "voyager-1")]
    [InlineData("pioneer", "pioneer-10 pioneer-11")]
    [InlineData("belt", "pioneer-10 new-horizons")]
    [InlineData("first", "pioneer-10 pioneer-11 galileo cassini-huygens new-horizons juno europa-clipper mariner-4 viking-1 viking-2 perseverance")]
    [InlineData("pluto", "new-horizons")]
    [InlineData("charon", "new-horizons")]
    [InlineData("jupiter", "pioneer-10 pioneer-11 voyager-1 voyager-2 galileo cassini-huygens new-horizons juno juice europa-clipper")]
    [InlineData("asteroid", "pioneer-10 galileo")]
    [InlineData("comet", "galileo")]
    [InlineData("ganymede", "voyager-2 galileo juno juice europa-clipper")]
    [InlineData("arrokoth", "new-horizons")]
    [InlineData("ultima thule", "new-horizons")]
    [InlineData(" uranus ", "voyager-2")]
    [InlineData("", "pioneer-10 pioneer-11 voyager-1 voyager-2 galileo cassini-huygens new-horizons juno juice europa-clipper mariner-4 viking-1 viking-2 pathfinder spirit opportunity phoenix curiosity insight tianwen-1 perseverance")]
    [InlineData("   ", "pioneer-10 pioneer-11 voyager-1 voyager-2 galileo cassini-huygens new-horizons juno juice europa-clipper mariner-4 viking-1 viking-2 pathfinder spirit opportunity phoenix curiosity insight tianwen-1 perseverance")]
    [InlineData("landing", "cassini-huygens viking-1 viking-2 pathfinder spirit opportunity phoenix curiosity insight tianwen-1 perseverance")]
    [InlineData("Apollo", "")]
    [InlineData("mars", "europa-clipper mariner-4 viking-1 viking-2 pathfinder spirit opportunity phoenix curiosity insight tianwen-1 perseverance")]
    [InlineData("China", "tianwen-1")]
    [InlineData("zhurong", "tianwen-1")]
    [InlineData("Ingenuity", "perseverance")]
    [InlineData("rover", "pathfinder spirit opportunity curiosity tianwen-1 perseverance")]
    [InlineData("lander", "cassini-huygens viking-1 viking-2 pathfinder phoenix insight tianwen-1")]
    [InlineData("titan", "voyager-1 cassini-huygens")]
    [InlineData("huygens", "cassini-huygens")]
    [InlineData("ESA", "cassini-huygens juice")]
    [InlineData("enceladus", "cassini-huygens")]
    [InlineData("probe", "galileo cassini-huygens")]
    [InlineData("cassini", "cassini-huygens")]
    [InlineData("Italy", "cassini-huygens")]
    [InlineData("adiri", "cassini-huygens")] // Huygens' landing place, not the mission's main craft's
    [InlineData("Shangri-La", "cassini-huygens")]
    [InlineData("helicopter", "perseverance")]
    [InlineData("Sojourner", "pathfinder")]
    [InlineData("Gale", "curiosity")]
    [InlineData("Jezero", "perseverance")]
    [InlineData("Gusev", "spirit")]
    [InlineData("Utopia", "viking-2 tianwen-1")]
    public void SearchFindsNamesAndEvents(string text, string ids) =>
        Assert.Equal(ids, string.Join(' ', MissionCatalog.Search(text).Where(m => m.Group is not ("Asteroids and comets" or "Mercury and Venus" or "The Moon")).Select(m => m.Id)));

    /// <summary>The same for the missions to Mercury and Venus, which come last.</summary>
    [Theory]
    [InlineData("mariner", "mariner-2")]
    [InlineData("1962", "mariner-2")]
    [InlineData("first planet", "mariner-2")]
    [InlineData("messenger", "messenger")]
    [InlineData("mercury", "mariner-2 venera-7 venera-9 venera-10 venera-13 venera-14 vega-1 vega-2 magellan messenger akatsuki bepicolombo")] // the group is "Mercury and Venus"
    [InlineData("impact", "messenger")]
    public void SearchFindsTheMissionsToMercuryAndVenus(string text, string ids) =>
        Assert.Equal(ids, string.Join(' ', MissionCatalog.Search(text).Where(m => m.Group == "Mercury and Venus").Select(m => m.Id)));

    /// <summary>The same for the missions to asteroids and comets, which come after the others.</summary>
    [Theory]
    [InlineData("", "giotto near rosetta dawn hayabusa2 osiris-rex lucy dart psyche hera")]
    [InlineData("asteroid", "giotto near rosetta dawn hayabusa2 osiris-rex lucy dart psyche hera")]
    [InlineData("comet", "giotto near rosetta dawn hayabusa2 osiris-rex lucy dart psyche hera")] // by the name of the group
    [InlineData("lander", "near rosetta hayabusa2")]
    [InlineData("landing", "near rosetta osiris-rex")]
    [InlineData("eros", "near")]
    [InlineData("vesta", "dawn")]
    [InlineData("ceres", "dawn")]
    [InlineData("ion", "dawn psyche")]
    [InlineData("67p", "rosetta")]
    [InlineData("philae", "rosetta")]
    [InlineData("abydos", "rosetta")]
    [InlineData("Churyumov", "rosetta")]
    [InlineData("lutetia", "rosetta")]
    [InlineData("ESA", "giotto rosetta hera")]
    [InlineData("ryugu", "hayabusa2")]
    [InlineData("sample", "hayabusa2 osiris-rex")]
    [InlineData("bennu", "osiris-rex")]
    [InlineData("utah", "osiris-rex")]
    [InlineData("apophis", "osiris-rex")]
    [InlineData("japan", "hayabusa2")]
    [InlineData("mascot", "hayabusa2")]
    [InlineData("torifune", "hayabusa2")]
    public void SearchFindsTheMissionsToSmallWorlds(string text, string ids)
    {
        var found = MissionCatalog.Search(text).ToList();
        Assert.Equal(ids, string.Join(' ', found.Where(m => m.Group == "Asteroids and comets").Select(m => m.Id)));
        // They come together, after the others and before those to Mercury and Venus and to the Moon.
        Assert.All(found.SkipWhile(m => m.Group != "Asteroids and comets"), m => Assert.Contains(m.Group, new[] { "Asteroids and comets", "Mercury and Venus", "The Moon" }));
        Assert.All(found.SkipWhile(m => m.Group != "Mercury and Venus"), m => Assert.Contains(m.Group, new[] { "Mercury and Venus", "The Moon" }));
        Assert.All(found.SkipWhile(m => m.Group != "The Moon"), m => Assert.Equal("The Moon", m.Group));
    }

    /// <summary>The same for the missions to the Moon, which come last in the catalog (the app lists their heading first).</summary>
    [Theory]
    [InlineData("", "apollo8 apollo10 apollo11 apollo12 apollo13 apollo14 apollo15 apollo16 apollo17 grail change3 change4 change5 artemis1 chandrayaan3 change6 artemis2")]
    [InlineData("moon", "apollo8 apollo10 apollo11 apollo12 apollo13 apollo14 apollo15 apollo16 apollo17 grail change3 change4 change5 artemis1 chandrayaan3 change6 artemis2")] // the group is "The Moon"
    [InlineData("artemis", "artemis1 artemis2")]
    [InlineData("orion", "apollo16 artemis1 artemis2")] // Apollo 16's lander was Orion too
    [InlineData("india", "chandrayaan3")]
    [InlineData("china", "change3 change4 change5 change6")]
    [InlineData("chang'e", "change3 change4 change5 change6")]
    [InlineData("far side", "change4 change6 artemis2")]
    public void SearchFindsTheMissionsToTheMoon(string text, string ids) =>
        Assert.Equal(ids, string.Join(' ', MissionCatalog.Search(text).Where(m => m.Group == "The Moon").Select(m => m.Id)));

    // ------------------------------------------------------------------ the Pioneers

    private static readonly Lazy<System.Text.Json.JsonElement> PioneerReference = new(() => System.Text.Json.JsonDocument.Parse(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Missions", "pioneer-reference.json"))).RootElement);

    /// <summary>The dates are from NASA's pages, and the times of the closest approaches are the path's, to the minute (PIONEER-CREDITS.md, Event sources).</summary>
    [Fact]
    public void ThePioneersHaveTheirEventsOnTheRightDates()
    {
        Assert.Equal(["pioneer-10", "pioneer-11"], MissionCatalog.All.Take(2).Select(m => m.Id)); // first in the list, as they were launched first
        Assert.Equal([("Pioneer 10", "Outer planets", "NASA", Utc("1972-03-03 01:49"), -23), ("Pioneer 11", "Outer planets", "NASA", Utc("1973-04-06 02:11"), -24)],
            MissionCatalog.All.Take(2).Select(m => (m.Name, m.Group, m.Operator, m.LaunchUtc, m.NaifId)));
        static string[] Rows(string id) => Get(id).Events.Select(e => $"{e.Name} | {e.Utc:yyyy-MM-dd HH:mm} | {e.DateText} | {e.LookAtBodyId ?? "-"} | {e.SlowedFor}").ToArray();
        Assert.Equal([
            "Launch | 1972-03-03 02:05 | March 3, 1972 UTC | 399 | launch",
            "Through the asteroid belt | 1973-02-15 12:00 | February 15, 1973 UTC | - | the asteroid belt",
            "Jupiter | 1973-12-04 02:25 | December 4, 1973 UTC | 599 | Jupiter",
            "Beyond Neptune | 1983-06-13 12:00 | June 13, 1983 UTC | - | Neptune's orbit",
            "Last signal | 2003-01-23 12:00 | January 23, 2003 UTC | - | the last signal"], Rows("pioneer-10"));
        Assert.Equal([
            "Launch | 1973-04-06 02:26 | April 6, 1973 UTC | 399 | launch",
            "Jupiter | 1974-12-03 05:21 | December 3, 1974 UTC | 599 | Jupiter",
            "Saturn | 1979-09-01 16:31 | September 1, 1979 UTC | 699 | Saturn",
            "Last contact | 1995-09-30 12:00 | September 30, 1995 UTC | - | the last contact"], Rows("pioneer-11"));
    }

    /// <summary>
    /// The closest approach of the app's own path, above the planet's flattened shape, is the source's within 100 km and the published one within 1%, and the
    /// message gives it to three figures. The event is within a minute of the closest approach to the center, which is what NAIF's and Horizons' times are.
    /// <para>
    /// Saturn is an exception: for Pioneer 11 there, Horizons and NSSDCA publish 21,000 km, and the path's 20,745 km is 1.2% under that, so not within 1%. The figure compared with
    /// here is the one on NASA's Pioneer 11 page, 20,900 km. The message gives the path's own. PIONEER-CREDITS.md (the table of closest approaches) and
    /// docs/research/scientific-inconsistencies.md record it.
    /// </para>
    /// </summary>
    [Fact]
    public void ThePioneersClosestApproachesMatchThePublished()
    {
        var events = PioneerReference.Value.GetProperty("events").EnumerateArray().ToList();
        Assert.Equal(3, events.Count);
        foreach (var r in events)
        {
            var m = Get(r.GetProperty("craft").GetInt32() == -23 ? "pioneer-10" : "pioneer-11");
            var body = Body(r.GetProperty("body").GetInt32().ToString(CultureInfo.InvariantCulture));
            var e = m.Events.Single(x => x.LookAtBodyId == body.Id);
            double Height(DateTime t) => SurfaceHeight.Km(body, CraftAt(m, t), t);
            var lowest = Enumerable.Range(-240, 481).Select(k => e.Utc.AddSeconds(k)).MinBy(Height);
            double height = Height(lowest), published = r.GetProperty("publishedKm").GetDouble(), step = height > 100_000 ? 1_000 : 100;
            output.WriteLine($"{m.Name} at {body.Name}: {height:N0} km at {lowest:HH:mm:ss}, published {published:N0} km, {(height / published - 1) * 100:+0.00;-0.00} %");
            Assert.Equal(r.GetProperty("heightKm").GetDouble(), height, 100.0);
            Assert.InRange(height / published, 0.99, 1.01);
            var closest = Closest(m, body.Id, e.Utc);
            Assert.InRange((closest - Utc(r.GetProperty("centerUtc").GetString()!)).TotalSeconds, -5, 5);
            Assert.InRange((e.Utc - closest).TotalSeconds, -60, 60);
            Assert.Contains(string.Create(CultureInfo.InvariantCulture, $"about {Math.Round(height / step) * step:N0} km above the cloud tops"), e.Message);
        }
    }

    /// <summary>The figures and firsts in the other messages, worked out from the path: NASA's day beyond Neptune, and the distances of the last signals.</summary>
    [Fact]
    public void ThePioneersOtherMessagesAgreeWithThePath()
    {
        var (ten, eleven) = (Get("pioneer-10"), Get("pioneer-11"));
        double BeyondNeptune(DateTime t) => CraftAt(ten, t).Length - PositionOf(Body("899"), AstroTime.ToJulianDayTT(t)).Length;
        Assert.True(BeyondNeptune(Utc("1983-06-13 00:00")) < 0 && BeyondNeptune(Utc("1983-06-14 00:00")) > 0);
        // In the belt between Mars and Jupiter when it goes in and when it comes out.
        Assert.InRange(CraftAt(ten, Utc("1972-07-15 12:00")).Length, 1.9, 2.2);
        Assert.InRange(CraftAt(ten, Event("pioneer-10", "Through the asteroid belt").Utc).Length, 3.3, 4.0);

        var signal = Event("pioneer-10", "Last signal");
        double km = DistanceKm(ten, "399", signal.Utc), hours = km / 299_792.458 / 3600;
        output.WriteLine($"Pioneer 10's last signal: {km / 1e9:F3} billion km, {hours:F2} hours");
        Assert.Contains($"{Math.Round(km / 1e9, 1).ToString(CultureInfo.InvariantCulture)} billion km", signal.Message);
        Assert.InRange(hours, 11, 12);
        Assert.Contains("more than 11 hours", signal.Message);
        var contact = Event("pioneer-11", "Last contact");
        km = DistanceKm(eleven, "399", contact.Utc);
        output.WriteLine($"Pioneer 11's last contact: {km / 1e9:F3} billion km");
        Assert.Contains($"{Math.Round(km / 1e9, 1).ToString(CultureInfo.InvariantCulture)} billion km", contact.Message);
    }

    // ------------------------------------------------------------------ New Horizons

    private static Mission NewHorizons => Get("new-horizons");

    /// <summary>The dates are from NASA's pages and JPL's notes, and the times of the closest approaches are the path's, to the minute (NEWHORIZONS-CREDITS.md, Event sources).</summary>
    [Fact]
    public void NewHorizonsHasItsEventsOnTheRightDates()
    {
        var m = NewHorizons;
        Assert.Equal(("New Horizons", "Outer planets", "NASA", Utc("2006-01-19 19:00"), -98), (m.Name, m.Group, m.Operator, m.LaunchUtc, m.NaifId));
        Assert.Equal(MissionCatalog.All.ToList().IndexOf(Cassini) + 1, MissionCatalog.All.ToList().IndexOf(m)); // by launch date, after Cassini–Huygens
        Assert.Equal([
            "Launch | 2006-01-19 19:51 | January 19, 2006 UTC | 399 | launch",
            "Jupiter | 2007-02-28 05:44 | February 28, 2007 UTC | 599 | Jupiter",
            "Pluto | 2015-07-14 11:48 | July 14, 2015 UTC | 999 | Pluto",
            "Charon | 2015-07-14 12:02 | July 14, 2015 UTC | 901 | Charon",
            "Arrokoth | 2019-01-01 05:33 | January 1, 2019 UTC | 20486958 | Arrokoth",
            "Forecast begins | 2026-07-20 19:11 | July 20, 2026 UTC | - | the start of the forecast"],
            m.Events.Select(e => $"{e.Name} | {e.Utc:yyyy-MM-dd HH:mm} | {e.DateText} | {e.LookAtBodyId ?? "-"} | {e.SlowedFor}"));
    }

    /// <summary>
    /// The closest approach of the app's own path is the source's within 2 km and 5 seconds, and within 1% of the figures published by the New Horizons team and JPL. The event
    /// is at the minute nearest to it. The message has the distance to three figures at most. The credits list every published figure, those that differ too.
    /// </summary>
    [Theory]
    [InlineData("Jupiter", 2_304_500, "about 2.3 million km from its center")]
    [InlineData("Pluto", 13_691, "about 12,500 km above the surface")]
    [InlineData("Charon", 29_428, "about 28,800 km above the surface")]
    [InlineData("Arrokoth", 3_537.7, "about 3,540 km from the center")]
    public void NewHorizonsClosestApproachesMatchThePublished(string name, double publishedKm, string text)
    {
        var m = NewHorizons;
        var e = Event("new-horizons", name);
        var r = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Missions", "newhorizons-reference.json")))
            .RootElement.GetProperty("events").EnumerateArray().Single(x => x.GetProperty("name").GetString() == name);
        var closest = Closest(m, e.LookAtBodyId!, e.Utc);
        double km = DistanceKm(m, e.LookAtBodyId!, closest), height = SurfaceHeight.Km(Body(e.LookAtBodyId!), CraftAt(m, closest), closest);
        output.WriteLine($"{name}: {km:N1} km from the center, {height:N0} km up, at {closest:u}; published {publishedKm:N1} km, {(km / publishedKm - 1) * 100:+0.00;-0.00} %");
        Assert.Equal(r.GetProperty("centerKm").GetDouble(), km, 2.0);
        Assert.InRange((closest - Utc(r.GetProperty("utc").GetString()!)).TotalSeconds, -5, 5);
        Assert.InRange(km / publishedKm, 0.99, 1.01);
        Assert.InRange((e.Utc - closest).TotalSeconds, -31, 31);
        Assert.Contains(text, e.Message);
        double said = name switch { "Jupiter" => 2_300_000, "Pluto" => 12_500, "Charon" => 28_800, _ => 3_540 }, measured = name is "Pluto" or "Charon" ? height : km;
        Assert.InRange(said / measured, 0.995, 1.005);
    }

    /// <summary>The forecast starts at the end of the tracking, and the distance there is the path's.</summary>
    [Fact]
    public void TheForecastStartsWhereTheMessageSays()
    {
        var e = Event("new-horizons", "Forecast begins");
        var track = PathData.Default.Track(-98);
        double jd = AstroTime.ToJulianDayTT(e.Utc);
        Assert.Equal((PathLabel.Tracked, PathLabel.Predicted), (track.LabelAt(jd - 1 / 1440.0), track.LabelAt(jd)));
        double km = CraftAt(NewHorizons, e.Utc).Length * AuKm;
        output.WriteLine($"{km / 1e9:F3} billion km from the Sun");
        Assert.Contains($"{(km / 1e9).ToString("F1", CultureInfo.InvariantCulture)} billion km from the Sun", e.Message);
    }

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
        Assert.Equal(["mariner-4", "viking-1", "viking-2", .. MarsIds], MissionCatalog.All.Where(m => m.Group == "Mars").Select(m => m.Id));
        Assert.Equal(MarsIds.Length + 3 + 10 + MissionCatalog.All.Count(m => m.Group is "Asteroids and comets" or "Mercury and Venus" or "The Moon"), MissionCatalog.All.Count); // and the Pioneers, the Voyagers, Galileo, Cassini–Huygens, New Horizons and Juno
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
    public void VoyagerWholePathIsUnchanged() => WholePathIsAsInTheBaseline("voyager-extent-baseline.json", 18);

    /// <summary>The Mars missions' view, worked out before Cassini (at f6722c2, before PathExtent learned of orbits), is exactly the same.</summary>
    [Fact]
    public void MarsWholePathIsUnchanged() => WholePathIsAsInTheBaseline("mars-extent-baseline.json", 39);

    private static void WholePathIsAsInTheBaseline(string file, int rows)
    {
        var baseline = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Missions", file))).RootElement;
        Assert.Equal(rows, baseline.GetArrayLength());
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
            // None of them stays in orbit for years, so none is framed by its orbits.
            foreach (int year in new[] { 1977, 1990, 2004, 2012, 2026, 2049 })
                Assert.Null(extent.OrbitsAt(AstroTime.ToJulianDayTT(new DateTime(year, 6, 1, 0, 0, 0, DateTimeKind.Utc))));
        }
    }

    /// <summary>
    /// From the arrival at Saturn on, the whole path is framed by all of Cassini's orbits around Saturn, from Saturn's center, on every date: so the view
    /// does not grow orbit by orbit. Before the arrival it is framed as for the Voyagers. A few hundred points hold every orbit, so fitting the view is quick.
    /// </summary>
    [Fact]
    public void CassiniWholePathAtSaturnFitsItsOrbits()
    {
        var track = PathData.Default.Track(-82);
        var extent = new PathExtent(track, ExtentSystem.PositionAt);
        var arrival = Event("cassini-huygens", "Arrival at Saturn").Utc;
        double Jd(DateTime utc) => AstroTime.ToJulianDayTT(utc);

        // Before the arrival, also on the way in, centered on Saturn since June 1, 2004, it is as now.
        foreach (var utc in new[] { Utc("1999-08-18 03:28"), Utc("2004-06-11 19:34"), arrival.AddMinutes(-2) })
            Assert.Null(extent.OrbitsAt(Jd(utc)));

        var orbits = extent.OrbitsAt(Jd(Utc("2012-03-15 00:00")))!;
        Assert.Equal("699", orbits.BodyId);
        output.WriteLine($"Arrival found at {AstroTime.FromJulianDayUtc(orbits.ArrivalJd):u} TT; {orbits.Points.Count} points");
        Assert.InRange((orbits.ArrivalJd - Jd(arrival)) * 1440, -1, 1); // the closest approach, as the event
        Assert.InRange(orbits.Points.Count, 50, 1000);
        // The same points on every date from the arrival on, also after the end of the path, where the view stays on Saturn.
        foreach (var utc in new[] { arrival.AddMinutes(2), Utc("2005-01-14 11:38"), Utc("2017-09-15 10:31"), Utc("2017-09-16 00:00"), Utc("2030-01-01 00:00") })
            Assert.Same(orbits.Points, extent.OrbitsAt(Jd(utc))!.Points);

        // Every orbit, flown or not: every half hour of the path from the arrival to the end, from Saturn's center.
        var dense = new List<Vector3d>();
        for (double jd = orbits.ArrivalJd; jd <= track.EndJd; jd += 1 / 48.0) dense.Add(track.RelativeAt(jd));
        Assert.All(dense, p => Assert.True(p.Length < 0.2, "Cassini never left Saturn by more than 0.2 AU."));
        double farthest = dense.Max(p => p.Length);
        output.WriteLine($"Farthest from Saturn: {farthest * AuKm:N0} km; held {orbits.Points.Max(p => p.Length) * AuKm:N0} km");
        Assert.InRange(orbits.Points.Max(p => p.Length) / farthest, 0.999, 1 + 1e-9);

        // Seen from any side, the points need the camera as far back as the whole of every orbit does, within 1%.
        var north = new Vector3d(0, 0, 1);
        for (int k = 0; k < 12; k++)
            foreach (double downDeg in new[] { 0.0, 35, 80 })
            {
                var side = new Vector3d(Math.Cos(k * Math.Tau / 12), Math.Sin(k * Math.Tau / 12), 0);
                var direction = (side * Math.Cos(downDeg * Math.PI / 180) - north * Math.Sin(downDeg * Math.PI / 180)).Normalized();
                var up = (north - direction * Vector3d.Dot(north, direction)).Normalized();
                double all = RideCamera.FitDistance(dense, direction, up, 0.41, 0.27), held = RideCamera.FitDistance(orbits.Points, direction, up, 0.41, 0.27);
                Assert.InRange(held / all, 0.99, 1.0001);
            }
    }

    // ------------------------------------------------------------------ Cassini and Huygens

    private static readonly Lazy<System.Text.Json.JsonElement> CassiniReference = new(() => System.Text.Json.JsonDocument.Parse(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Missions", "cassini-reference.json"))).RootElement);

    private static Mission Cassini => Get("cassini-huygens");

    private static Vector3d CraftAt(MissionCraft craft, DateTime utc) =>
        Spacecraft.For(craft, LazySystem.Value).PositionAt(AstroTime.ToJulianDayTT(utc));

    /// <summary>
    /// The least height of Cassini's path in the app above a body, near a date, and when. For a body the app has a shape for (Earth, Jupiter, Saturn,
    /// Titan) it is the height above that shape (<see cref="SurfaceHeight"/>), which is the IAU's. For the others it is the distance from the body's
    /// center, less the radius of its IAU shape (pck00011) at the place below, from cassini-reference.json: Venus is a ball, and the place below at
    /// Phoebe and Enceladus is the same within metres for the app's path.
    /// </summary>
    private static (DateTime Utc, double HeightKm) ClosestApproach(System.Text.Json.JsonElement reference)
    {
        var body = Body(reference.GetProperty("body").GetInt32().ToString(CultureInfo.InvariantCulture));
        var spacecraft = Spacecraft.For(Cassini.Main, LazySystem.Value);
        double radiusBelow = reference.GetProperty("centerKm").GetDouble() - reference.GetProperty("heightKm").GetDouble();
        bool shaped = SolarSystem3D.Core.Globes.GlobeCatalog.TryGet(body.Id, out _);
        double Height(DateTime utc)
        {
            var at = spacecraft.PositionAt(AstroTime.ToJulianDayTT(utc));
            return shaped ? SurfaceHeight.Km(body, at, utc) : (at - PositionOf(body, AstroTime.ToJulianDayTT(utc))).Length * AuKm - radiusBelow;
        }
        var near = Utc(reference.GetProperty("utc").GetString()!);
        var coarse = Enumerable.Range(-240, 481).Select(k => near.AddSeconds(10 * k)).MinBy(Height);
        var closest = Enumerable.Range(-100, 201).Select(k => coarse.AddSeconds(0.1 * k)).MinBy(Height);
        return (closest, Height(closest));
    }

    [Fact]
    public void CassiniHuygensHasTwoCraft()
    {
        var m = Cassini;
        Assert.Equal(new[] { "pioneer-10", "pioneer-11", "voyager-1", "voyager-2", "galileo", "cassini-huygens", "new-horizons", "juno", "juice", "europa-clipper" }, MissionCatalog.All.Where(x => x.Group == "Outer planets").Select(x => x.Id));
        Assert.Equal(5, MissionCatalog.All.ToList().IndexOf(m)); // after the Pioneers, the Voyagers and Galileo
        Assert.Equal(("Cassini–Huygens", "Outer planets", "NASA, ESA and Italy (ASI)", -82), (m.Name, m.Group, m.Operator, m.NaifId));
        Assert.Equal("titan probe lander saturn enceladus rings esa europe italy", m.SearchWords);
        Assert.Equal(Utc("1997-10-15 08:43"), m.LaunchUtc); // NASA; the Planetary Data System has 08:55 (CASSINI-CREDITS.md)

        Assert.Equal(new[] { "cassini", "huygens" }, m.Craft.Select(c => c.Id));
        var (cassini, huygens) = (m.Craft[0], m.Craft[1]);
        Assert.Same(cassini, m.Main);
        Assert.Equal(("Cassini", -82, null as LandingSite, null as string), (cassini.Name, cassini.NaifId, cassini.Landing, cassini.CarriedById));
        Assert.Equal(("Huygens", -150, "cassini"), (huygens.Name, huygens.NaifId, huygens.CarriedById));
        Assert.Equal(LandingSites.Huygens, huygens.Landing);
        Assert.Null(m.Landing); // the main craft's: Cassini does not land
        Assert.Equal("Between Adiri and Shangri-La, Titan", LandingSites.Huygens.Place); // NASA's words (CASSINI-CREDITS.md, Event sources)

        // Cassini's path, and the mission, end at its last signal.
        var end = Utc(CassiniReference.Value.GetProperty("cassiniEndUtc").GetString()!);
        Assert.Equal(end, cassini.EndUtc);
        Assert.Equal(end, m.EndUtc);
        Assert.Equal("Cassini burned up in Saturn's atmosphere on September 15, 2017, so that it could never land on a moon that might have life.", cassini.EndNote);
        Assert.Equal(MissionPace.PathEnd, huygens.EndUtc); // it stays on Titan's ground
        Assert.Null(huygens.EndNote);

        Assert.All(m.Craft, c => Assert.False(string.IsNullOrWhiteSpace(c.Source)));
        Assert.Equal(cassini.Source, m.Source);
        Assert.NotEqual(cassini.Source, huygens.Source);
        // Huygens' accuracy, in the words of its files' own labels.
        // The coast was fitted to Cassini's radio tracking and its pictures of the probe; the descent's heights do not quite match the radar altimeter (README).
        Assert.Contains("Cassini's radio tracking and to pictures of the probe", huygens.AccuracyNote);
        Assert.Contains("2007", huygens.AccuracyNote);
        Assert.Contains("do not quite match the probe's radar", huygens.AccuracyNote);
        Assert.Contains("about 10 km", huygens.AccuracyNote);
    }

    [Fact]
    public void CassiniHuygensHasItsEventsOnTheRightDates()
    {
        string Row(MissionEvent e) => $"{e.CraftId ?? "cassini"} | {e.Name} | {e.Utc:yyyy-MM-dd HH:mm:ss.fff} | {e.DateText} | {e.LookAtBodyId ?? "-"} | {e.SlowedFor}";
        foreach (var e in Cassini.Events) output.WriteLine(Row(e));
        Assert.Equal(new[]
        {
            "cassini | Launch | 1997-10-15 09:27:00.000 | October 15, 1997 UTC | 399 | launch",
            "cassini | Venus | 1998-04-26 13:45:00.000 | April 26, 1998 UTC | 299 | Venus",
            "cassini | Venus again | 1999-06-24 20:30:00.000 | June 24, 1999 UTC | 299 | Venus",
            "cassini | Earth | 1999-08-18 03:28:00.000 | August 18, 1999 UTC | 399 | Earth",
            "cassini | Jupiter | 2000-12-30 10:04:00.000 | December 30, 2000 UTC | 599 | Jupiter",
            "cassini | Phoebe | 2004-06-11 19:34:00.000 | June 11, 2004 UTC | 609 | Phoebe",
            "cassini | Arrival at Saturn | 2004-07-01 02:38:00.000 | July 1, 2004 UTC | 699 | Saturn",
            "cassini | Titan | 2004-10-26 15:30:00.000 | October 26, 2004 UTC | 606 | Titan",
            "huygens | Separation | 2004-12-25 02:00:00.000 | December 25, 2004 UTC | 699 | the separation",
            "huygens | Entering the atmosphere | 2005-01-14 09:05:52.500 | January 14, 2005 UTC | 606 | entry into the atmosphere",
            "huygens | Parachute | 2005-01-14 09:10:21.000 | January 14, 2005 UTC | 606 | the parachute",
            "huygens | Landing | 2005-01-14 11:38:10.769 | January 14, 2005 UTC | - | the landing",
            "huygens | Last data | 2005-01-14 12:50:24.000 | January 14, 2005 UTC | - | the last data",
            "cassini | Enceladus | 2005-07-14 19:55:00.000 | July 14, 2005 UTC | 602 | Enceladus",
            "cassini | Lakes on Titan | 2006-07-22 00:25:00.000 | July 22, 2006 UTC | 606 | Titan",
            "cassini | Equinox | 2009-08-11 12:00:00.000 | August 11, 2009 UTC | 699 | the equinox",
            "cassini | Photo of Earth | 2013-07-19 21:27:00.000 | July 19, 2013 UTC | 699 | the photo of Earth",
            "cassini | Through the plume | 2015-10-28 15:23:00.000 | October 28, 2015 UTC | 602 | Enceladus",
            "cassini | Last Titan pass | 2017-04-22 06:08:00.000 | April 22, 2017 UTC | 606 | Titan",
            "cassini | First dive inside the rings | 2017-04-26 09:03:00.000 | April 26, 2017 UTC | 699 | the first dive",
            "cassini | The end | 2017-09-15 10:31:00.000 | September 15, 2017 UTC | 699 | the end",
        }, Cassini.Events.Select(Row));
        Assert.Equal(LandingSites.Huygens.TouchdownUtc, Cassini.Events.Single(e => e.Name == "Landing").Utc);
        // The craft of an event is one of the mission's.
        Assert.All(Cassini.Events, e => Assert.Contains(Cassini.CraftFor(e.CraftId), Cassini.Craft));
    }

    /// <summary>
    /// Every closest approach in the owner's events table with a stated distance: the least height of the path in the app is within 1% of the
    /// published one, and within a minute of the event. (Moved here from Task 2, which had no events yet.)
    /// </summary>
    [Fact]
    public void ClosestApproachesMatchThePublished()
    {
        int stated = 0;
        foreach (var reference in CassiniReference.Value.GetProperty("events").EnumerateArray())
        {
            var (utc, height) = ClosestApproach(reference);
            string bodyId = reference.GetProperty("body").GetInt32().ToString(CultureInfo.InvariantCulture);
            var e = Cassini.Events.Where(x => x.LookAtBodyId == bodyId && x.CraftId is null).MinBy(x => (x.Utc - utc).Duration())!;
            double published = reference.GetProperty("publishedKm").GetDouble();
            output.WriteLine($"{e.Name}: {height:N1} km at {utc:HH:mm:ss.f} (event {e.Utc:HH:mm}), published {published:N0} km, {(height / published - 1) * 100:+0.00;-0.00} %");
            Assert.InRange((e.Utc - utc).TotalSeconds, -60, 60);
            if (!reference.GetProperty("statedInEvents").GetBoolean()) continue;
            stated++;
            Assert.InRange(height / published, 0.99, 1.01);
        }
        Assert.Equal(6, stated); // Venus twice, Earth, Jupiter, Titan's first close look and the dive through the plume
    }

    /// <summary>
    /// Every number in a message of Cassini and Huygens is worked out again from the path in the app: heights and distances within 1%, and the
    /// rest exactly. A number not checked here fails the test.
    /// </summary>
    [Fact]
    public void CassiniMessagesAgreeWithThePath()
    {
        var m = Cassini;
        var (cassini, huygens) = (m.Craft[0], m.Craft[1]);
        var titan = Body("606");
        var checkedText = new Dictionary<string, List<string>>();
        MissionEvent E(string name) => m.Events.Single(e => e.Name == name);
        void Says(string name, string text)
        {
            Assert.Contains(text, E(name).Message);
            (checkedText.TryGetValue(name, out var list) ? list : checkedText[name] = []).Add(text);
        }
        void Measures(string name, string text, double value)
        {
            Says(name, text);
            var number = System.Text.RegularExpressions.Regex.Match(text, @"(\d[\d,]*(?:\.\d+)?)( million| billion)?");
            double stated = double.Parse(number.Groups[1].Value, NumberStyles.Number, CultureInfo.InvariantCulture)
                            * (number.Groups[2].Value == " million" ? 1e6 : number.Groups[2].Value == " billion" ? 1e9 : 1);
            output.WriteLine($"{name}: \"{text}\", measured {value:N1}, {(stated / value - 1) * 100:+0.00;-0.00} %");
            Assert.InRange(stated / value, 0.99, 1.01);
        }

        Says("Launch", $"{m.LaunchUtc:HH:mm} UTC");
        // From the launch to the start of the path (09:26:08 UTC), not to the first event, which is at the first whole minute in it (09:27).
        var pathStart = AstroTime.FromJulianDayUtc(PathData.Default.Track(cassini.NaifId).StartJd);
        pathStart = pathStart.AddSeconds(-AstroTime.TtMinusUtcSeconds(pathStart));
        Says("Launch", $"{Math.Floor((pathStart - m.LaunchUtc).TotalMinutes):0} minutes later");
        Assert.Equal(43, Math.Floor((pathStart - m.LaunchUtc).TotalMinutes));

        // The closest approaches, with the height of the path in the app above each body's shape.
        foreach (var reference in CassiniReference.Value.GetProperty("events").EnumerateArray())
        {
            var (utc, height) = ClosestApproach(reference);
            string bodyId = reference.GetProperty("body").GetInt32().ToString(CultureInfo.InvariantCulture);
            var e = m.Events.Where(x => x.LookAtBodyId == bodyId && x.CraftId is null).MinBy(x => (x.Utc - utc).Duration())!;
            var number = System.Text.RegularExpressions.Regex.Match(e.Message, @"\d[\d,]*(?:\.\d+)?( million)? km");
            Assert.True(number.Success, $"{e.Name} gives no height");
            Measures(e.Name, number.Value, height);
        }

        // Huygens' descent: 1,250 km up at entry, rounded to 10 km, coming in at 6 km/s; the parachute 155 km up.
        var probe = Spacecraft.For(huygens, LazySystem.Value);
        double Height(DateTime utc) => SurfaceHeight.Km(titan, probe.PositionAt(AstroTime.ToJulianDayTT(utc)), utc);
        var entry = E("Entering the atmosphere");
        Assert.True(Height(entry.Utc.AddSeconds(-1)) > Height(entry.Utc), "Huygens is going down at entry");
        Says(entry.Name, string.Create(CultureInfo.InvariantCulture, $"about {Math.Round(Height(entry.Utc) / 10) * 10:N0} km up"));
        double Speed(DateTime utc)
        {
            double jd = AstroTime.ToJulianDayTT(utc), dt = 0.5 / 86400;
            var a = probe.PositionAt(jd - dt) - PositionOf(titan, jd - dt);
            var b = probe.PositionAt(jd + dt) - PositionOf(titan, jd + dt);
            return (b - a).Length * AuKm;
        }
        Measures(entry.Name, "6 km/s", Speed(entry.Utc));
        Measures("Parachute", "155 km", Height(E("Parachute").Utc));
        Says("Separation", $"{(entry.Utc - E("Separation").Utc).TotalDays:0} days");

        Says("Last data", $"{(E("Last data").Utc - LandingSites.Huygens.TouchdownUtc).TotalMinutes:0} minutes after the landing");
        Assert.Equal(72, Math.Round((E("Last data").Utc - LandingSites.Huygens.TouchdownUtc).TotalMinutes));

        // The photo of Earth: how far Earth was.
        var photo = E("Photo of Earth");
        Measures(photo.Name, "1.44 billion km", (CraftAt(cassini, photo.Utc) - PositionOf(Body("399"), AstroTime.ToJulianDayTT(photo.Utc))).Length * AuKm);
        Says("The end", $"{cassini.EndUtc:HH:mm} UTC");
        // The last signal's time on the way to Earth, from the path: NASA has it received at 11:55 UTC (7:55 a.m. EDT).
        var last = cassini.EndUtc.AddSeconds(-1);
        double lightMinutes = (CraftAt(cassini, last) - PositionOf(Body("399"), AstroTime.ToJulianDayTT(last))).Length * AuKm / 299_792.458 / 60;
        output.WriteLine($"The last signal takes {lightMinutes:F1} minutes to reach Earth");
        Says("The end", $"{Math.Round(lightMinutes):0} minutes later");
        Assert.Equal(83, Math.Round(lightMinutes));

        // Nothing else in any message is a number that was not checked.
        foreach (var e in m.Events)
            foreach (System.Text.RegularExpressions.Match n in System.Text.RegularExpressions.Regex.Matches(e.Message, @"\d[\d,.:]*\d|\d"))
                Assert.True(checkedText.TryGetValue(e.Name, out var texts) && texts.Any(t => t.Contains(n.Value)), $"{e.Name}: \"{n.Value}\" is not checked");
    }

    /// <summary>
    /// The equinox is when the Sun crosses Saturn's equator, the plane of its rings. NASA gives the day, August 11, 2009, and the event is at its middle.
    /// By the app's Saturn and its IAU pole the crossing is on that day too, inside the event's slow window. (A hundredth of a degree in the pole
    /// moves the crossing by about a day, so no minute is claimed.)
    /// </summary>
    [Fact]
    public void TheEquinoxIsWhenTheSunCrossesTheRings()
    {
        Assert.True(SolarSystem3D.Core.Globes.GlobeCatalog.TryGet("699", out var saturn));
        var saturnBody = Body("699");
        double SunLatitude(DateTime utc) => saturn.Rotation.ToBodyFixed(-PositionOf(saturnBody, AstroTime.ToJulianDayTT(utc)), utc).LatitudeDeg;
        var day = Utc("2009-08-11 00:00");
        Assert.True(SunLatitude(day.AddDays(-1)) * SunLatitude(day.AddDays(2)) < 0);
        var crossing = Enumerable.Range(0, 3 * 1440).Select(k => day.AddDays(-1).AddMinutes(k)).MinBy(t => Math.Abs(SunLatitude(t)));
        var equinox = Cassini.Events.Single(e => e.Name == "Equinox");
        output.WriteLine($"The Sun crosses Saturn's equator at {crossing:u}; the event is at {equinox.Utc:u}");
        Assert.Equal(new DateTime(2009, 8, 11), crossing.Date);
        Assert.Equal(new DateTime(2009, 8, 11, 12, 0, 0, DateTimeKind.Utc), equinox.Utc);
        Assert.True((equinox.Utc - crossing).Duration() <= equinox.SlowHalfWidth);
        Assert.Contains("edge-on", equinox.Message);
    }

    /// <summary>Huygens is carried until its separation, flies from it to the touchdown, and is on the ground from then on; Cassini flies to its end.</summary>
    [Fact]
    public void EachEventIsOnItsOwnCraftsPath()
    {
        var m = Cassini;
        var (cassini, huygens) = (m.Craft[0], m.Craft[1]);
        var separation = m.Events.Single(e => e.Name == "Separation");
        Assert.Equal(Utc(CassiniReference.Value.GetProperty("landing").GetProperty("separationUtc").GetString()!), separation.Utc);
        Assert.Equal(MissionState.Flying, StateOf(m, huygens, separation.Utc)); // at exactly the separation: Huygens can be followed
        Assert.Equal(MissionState.Carried, StateOf(m, huygens, separation.Utc.AddSeconds(-1)));
        foreach (var e in m.Events)
        {
            var expected = e.CraftId == "huygens" ? (e.Utc >= LandingSites.Huygens.TouchdownUtc ? MissionState.Landed : MissionState.Flying) : MissionState.Flying;
            Assert.Equal(expected, StateOf(m, m.CraftFor(e.CraftId), e.Utc));
            Assert.Equal(MissionState.Flying, StateOf(m, cassini, e.Utc)); // Cassini flies through all of them
        }
        Assert.Equal(MissionState.AfterEnd, StateOf(m, cassini, cassini.EndUtc.AddSeconds(1)));
        Assert.Equal(MissionState.Landed, StateOf(m, huygens, cassini.EndUtc.AddYears(10)));
    }

    /// <summary>
    /// The Huygens landing message says where it is and that "Feature names" shows Titan's ground. The plan said "radar map", but the map that shows is Cassini's
    /// infrared mosaic (titan.jpg, Maps/CREDITS.md), and Titan's own caption says so: the message says infrared too (Task 6).
    /// </summary>
    [Fact]
    public void TheHuygensMessagesSayWhatToLookFor()
    {
        var landing = Cassini.Events.Single(e => e.Name == "Landing");
        Assert.Contains("Adiri", landing.Message);
        Assert.Contains("\"Feature names\"", landing.Message);
        Assert.Contains("infrared", landing.Message);
        Assert.DoesNotContain("radar", landing.Message);
        Assert.All(Cassini.Events, e => Assert.DoesNotContain("NASA says", e.Message));
        Assert.Contains("08:43 UTC", Cassini.Events[0].Message); // NASA's launch time, not the Planetary Data System's 08:55
        // The path starts at 09:26:08 UTC, 43 minutes after the launch (the first event is at the first whole minute, 09:27).
        var start = AstroTime.FromJulianDayUtc(PathData.Default.Track(-82).StartJd);
        start = start.AddSeconds(-AstroTime.TtMinusUtcSeconds(start));
        Assert.Equal(43, (int)(start - Cassini.LaunchUtc).TotalMinutes);
        Assert.EndsWith("The path shown here starts 43 minutes later.", Cassini.Events[0].Message);
        // JPL: "most likely methane or a combination of methane and ethane" (a mix, to fit the room kept for a message).
        Assert.EndsWith("most likely of methane or a mix of methane and ethane.", Cassini.Events.Single(e => e.Name == "Lakes on Titan").Message);
        Assert.Contains("Enceladus", Cassini.Events.Single(e => e.Name == "Through the plume").Message);
        Assert.Contains("rings", Cassini.Events.Single(e => e.Name == "First dive inside the rings").Message);
    }
}
