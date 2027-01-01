using System.Globalization;
using AstroCore.Astronomy;
using AstroCore.Bodies;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.SmallWorlds;
using SolarSystem3D.Core.Orbits;

namespace SolarSystem3D.Tests;

/// <summary>What the panel says about the spacecraft.</summary>
public class MissionFactsTests(Xunit.Abstractions.ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;
    private static readonly Mission Voyager1 = NumberedMissions.Numbered(0), Voyager2 = NumberedMissions.Numbered(1);

    /// <summary>The bodies are never moved to the dates asked for: the facts must not depend on that.</summary>
    private static readonly SolarSystem System = new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D.no-such-folder"))).Create(out _);

    private static DateTime Utc(int year, int month, int day, int hour = 0) => new(year, month, day, hour, 0, 0, DateTimeKind.Utc);

    private static MissionFacts At(Mission m, DateTime utc) => MissionFacts.At(Spacecraft.For(m.Main, System), System, utc)!;

    private static DateTime Event(Mission m, string name) => m.Events.Single(e => e.Name == name).Utc;

    /// <summary>The planet and the nearest of its main moons, side by side: at both Jupiter events a moon is nearer than Jupiter.</summary>
    [Fact]
    public void AtEachFlybyTheBodyPassedIsNamed()
    {
        foreach (var m in MissionCatalog.All)
            foreach (var e in m.Events.Where(e => e.LookAtBodyId is not null))
            {
                // Halley's Comet is where the Vegas pass it only while they fly, so in a system of its own.
                var System = e.LookAtBodyId == "1000036" ? HalleyTests.System() : MissionFactsTests.System;
                var craft = Spacecraft.For(m.Group == "Asteroids and comets" ? m.CraftFor(e.CraftId) : m.Main, System);
                if (e.LookAtBodyId == "1000036") System.Craft = craft;
                var facts = MissionFacts.At(craft, System, e.Utc)!;
                Assert.True(facts is not null, $"{m.Name}, {e.Name}: no facts");
                // Of two that go round each other, as Patroclus and Menoetius, the nearer one is named.
                static string? Pair(string? id) => SmallWorldCatalog.All.FirstOrDefault(w => w.Id == id)?.Beside?.LeadId ?? id;
                Assert.Contains(Pair(e.LookAtBodyId), new[] { facts.Nearest.Body.Id, facts.Moon?.Body.Id, Pair(facts.Asteroid?.Body.Id) });
                // Pluto, a dwarf planet, and it is the nearest one at Arrokoth too. In the asteroid belt Ceres can be nearest, as at Gaspra.
                Assert.True(facts.Nearest.Body is Planet || m.Id is "new-horizons" or "dawn" || facts.Asteroid is not null || facts.Kind is MissionFactsKind.OnTheGround or MissionFactsKind.Descending);
                // A planet without moons (Venus, passed twice by Cassini) has none to name (controller's ruling on Task 3). The app names a moon only
                // where it has the moon's tracked position, so Cassini's Jupiter, 9.7 million km away, and its events in orbit around Saturn may name
                // none: the moon is required for a flyby within 5 million km on a path with no long stay in orbit, the limits of the other two rulings.
                bool hasMoons = facts.Nearest.Body.Id == "499" ? e.LookAtBodyId == "402" : System.MajorBodies.Any(b => b.Parent == facts.Nearest.Body); // of the two of Mars only Deimos is tracked, while Hera passes it
                bool inOrbit = MissionPace.LongStays(PathData.Default.Track(m.NaifId)).Any(stay => AstroTime.ToJulianDayTT(e.Utc) >= stay.Start);
                // JUICE's forecast ends where its engine is to stop it at Jupiter, and there are no tracked places of the moons for that day.
                if (m.Id == "juice" && e.Name == "At Jupiter") continue;
                if (!hasMoons) Assert.Null(facts.Moon);
                else if (facts.Nearest.HeightKm < 5e6 && !inOrbit && facts.Kind is not (MissionFactsKind.OnTheGround or MissionFactsKind.Descending))
                {
                    Assert.True(facts.Moon is not null, $"{m.Name}, {e.Name}: {facts.Nearest.Body.Name} {facts.Nearest.HeightKm:F0} km, and no moon");
                    Assert.Same(facts.Nearest.Body, facts.Moon!.Body.Parent);
                }
                else if (facts.Moon is { } moon) Assert.Same(facts.Nearest.Body, moon.Body.Parent);
            }
        Assert.Equal(("Jupiter", "Io"), Near(Voyager1, Event(Voyager1, "Jupiter")));
        Assert.Equal(("Jupiter", "Io"), Near(Voyager1, Event(Voyager1, "Io")));
        Assert.Equal(("Uranus", "Miranda"), Near(Voyager2, new DateTime(1986, 1, 24, 17, 3, 0, DateTimeKind.Utc)));
        Assert.Equal(("Jupiter", "Ganymede"), Near(Voyager2, new DateTime(1979, 7, 9, 7, 14, 0, DateTimeKind.Utc)));
        Assert.Equal(("Earth", "Moon"), Near(Voyager1, Utc(1977, 9, 8))); // the Moon is already nearer than Earth
    }

    private static (string, string?) Near(Mission m, DateTime utc) => At(m, utc) is var f ? (f.Nearest.Body.Name, f.Moon?.Body.Name) : default;

    /// <summary>
    /// Which side of a moon the craft saw: the point below it, for real photos, as NASA's Planetary Data System worked it out (Ring-Moon Systems Node,
    /// moon summary tables of VGISS_5xxx and VGISS_8xxx; planetocentric latitude, east longitude, at the middle of the exposure). It tests the path, the moon's place and its rotation together.
    /// </summary>
    [Theory]
    [InlineData(0, "Io", "1979-03-04T22:46:12", -1.119, 168.869)] // C1637246
    [InlineData(0, "Callisto", "1979-03-05T20:20:36", 0.506, 8.879)] // C1639944
    [InlineData(1, "Callisto", "1979-07-07T09:31:59", 11.150, 190.028)] // C2058317
    [InlineData(1, "Ganymede", "1979-07-08T05:27:11", 4.890, 220.533)] // C2060811
    [InlineData(1, "Triton", "1989-08-25T01:01:33", -14.500, 358.098)] // C1138639
    public void TheCraftSeesTheSideInItsPhotos(int mission, string name, string date, double latitude, double longitude)
    {
        var utc = DateTime.Parse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        double jd = AstroTime.ToJulianDayTT(utc);
        var moon = System.Find(name)!;
        Assert.True(GlobeCatalog.TryGet(moon.Id, out var globe));
        var below = globe.Rotation.ToBodyFixed(Spacecraft.For(NumberedMissions.Numbered(mission).Main, System).PositionAt(jd) - moon.PositionAt(jd), utc);
        Assert.Equal(latitude, below.LatitudeDeg, 0.1);
        Assert.Equal(0, Math.IEEERemainder(below.LongitudeDeg - longitude, 360), 0.1);
    }

    /// <summary>The same heights as the messages give, which are checked against NASA's.</summary>
    [Theory]
    [InlineData(0, "Jupiter", 277_445)]
    [InlineData(0, "Io", 18_753)]
    [InlineData(0, "Titan", 3_924)]
    [InlineData(0, "Saturn", 126_295)]
    [InlineData(1, "Ganymede", 59_496)]
    [InlineData(1, "Jupiter", 650_292)]
    [InlineData(1, "Saturn", 101_155)]
    [InlineData(1, "Uranus", 81_686)]
    [InlineData(1, "Neptune", 4_881)]
    [InlineData(1, "Triton", 38_381)]
    public void TheDistanceToItIsTheHeightAboveItsSurface(int mission, string name, double km)
    {
        var m = NumberedMissions.Numbered(mission);
        var facts = At(m, Event(m, name));
        double height = new[] { facts.Nearest, facts.Moon }.Single(b => b?.Body.Name == name)!.HeightKm;
        Assert.InRange(height, km - 5, km + Math.Max(50, 0.015 * km)); // the events are to the minute
    }

    /// <summary>Between the flybys there is no moon, as their positions are only approximate then.</summary>
    [Fact]
    public void BetweenFlybysThereIsNoMoon()
    {
        Assert.Equal(("Mars", null), Near(Voyager1, Utc(1978, 2, 15)));
        Assert.Equal(("Jupiter", null), Near(Voyager2, Utc(1978, 12, 1)));
        Assert.Equal(("Uranus", null), Near(Voyager2, Utc(1985, 7, 1)));
        // The missions with no long stay in orbit: the Mars missions have no moons of Mars on the path, so these are the Voyagers. Cassini, in orbit
        // around Saturn for 13 years, is left out (controller's ruling on Task 3).
        foreach (var m in MissionCatalog.All.Where(m => !m.LandsFarFromHome() && !m.Craft.Any(c => MissionPace.LongStays(PathData.Default.Track(c.NaifId)).Count > 0)))
            for (var utc = m.Events[0].Utc.AddDays(5); utc.Year < 2050; utc = utc.AddDays(20))
            {
                var facts = At(m, utc);
                if (facts is null) break; // Hayabusa2's forecast ends in 2027
                if (facts.Kind == MissionFactsKind.InOrbit) continue; // Dawn, silent around Ceres: that is all that is said
                bool passing = PathData.Default.Track(m.NaifId).CenterIdAt(AstroTime.ToJulianDayTT(utc)) == facts.Nearest.Body.Id;
                if (passing && facts.Nearest.Body.Id is "299" or "199") continue; // Venus and Mercury have no moons
                if (passing && facts.Nearest.Body.Id is "499" or "20000001") continue; // Dawn: the app has no tracked places of the two moons of Mars, and Ceres has none
                if (passing) Assert.True(facts.Moon is not null, $"{m.Name}, {utc:u}: no moon of {facts.Nearest.Body.Name}");
                else Assert.True(facts.Moon is null || facts.Moon.Body.Name == "Moon" || utc.Year is 1974 or 1979 or 1980 or 1981 or 1986 or 1989 or (>= 2030 and <= 2034), // in the last ones Europa Clipper has them placed
                    $"{m.Name}, {utc:u}: {facts.Moon?.Body.Name}"); // 1974: Pioneer 11 passes while Jupiter is still nearest to Pioneer 10
            }
    }

    /// <summary>
    /// The nearest of the eight planets and the five recognized dwarf planets, worked out here from where an update puts them. Others, such as Quaoar,
    /// are only candidates, and the app draws more candidates as asteroids, so to count some of them would not be true.
    /// </summary>
    [Fact]
    public void TheNearestIsTheNearestOfAllPlanetsAndDwarfPlanets()
    {
        var moved = new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D.no-such-folder"))).Create(out _);
        string[] counted = ["Mercury", "Venus", "Earth", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune", "Pluto", "Ceres", "Eris", "Haumea", "Makemake"];
        var all = counted.Select(name => moved.Find(name)!).ToList();
        var named = new HashSet<string>();
        foreach (var m in MissionCatalog.All)
        {
            var craft = Spacecraft.For(m.Main, moved);
            for (var utc = m.Events[0].Utc.AddDays(1); utc.Year < 2050 && utc < m.Main.EndUtc; utc = utc.AddDays(31)) // to the craft's own end
            {
                moved.Update(AstroTime.ToJulianDayTT(utc));
                craft.UpdatePosition(moved.JulianDateTT);
                var nearest = all.MinBy(b => (b.Position - craft.Position).Length)!;
                var facts = At(m, utc);
                if (facts.Kind != MissionFactsKind.Flying) continue; // coming down, in orbit or on the ground, the rows are others (tested below)
                Assert.True(nearest.Name == facts.Nearest.Body.Name, $"{m.Name}, {utc:u}: {nearest.Name}, not {facts.Nearest.Body.Name}");
                var (label, value) = facts.Rows[0];
                Assert.Equal(nearest is Planet ? "Nearest planet" : "Nearest planet or dwarf planet", label);
                Assert.Equal(nearest is Planet ? nearest.Name : $"{nearest.Name}, a dwarf planet", value);
                Assert.DoesNotContain(facts.Rows, r => r.Label.Contains("body"));
                named.Add($"{m.Name}: {nearest.Name}");
            }
        }
        Assert.Contains("Voyager 1: Haumea", named);
        Assert.Contains("Voyager 1: Pluto", named);
        Assert.Contains("Voyager 2: Pluto", named);
    }

    /// <summary>The review worked these out separately: Haumea at 136.1 AU, Quaoar at 139.9, Makemake at 148.6 and Pluto at 157.4.</summary>
    [Fact]
    public void OneLightDayAwayHaumeaIsNearest()
    {
        var facts = At(Voyager1, Event(Voyager1, "One light-day from Earth"));
        Assert.Equal(("Nearest planet or dwarf planet", "Haumea, a dwarf planet"), facts.Rows[0]);
        Assert.Equal(136.1, facts.Nearest.HeightKm / AuKm, 0.1);
        Assert.Equal("Distance to Haumea", facts.Rows[1].Label);
    }

    [Fact]
    public void DistancesFromTheSunAndEarth()
    {
        // NASA gives 25,902,068,356 km from Earth at 10:16:07.
        Assert.InRange(At(Voyager1, Event(Voyager1, "One light-day from Earth")).EarthKm, 25_902_060_000, 25_902_080_000);
        Assert.InRange(At(Voyager1, Event(Voyager1, "Interstellar space")).SunKm / AuKm, 121, 122);
        Assert.InRange(At(Voyager1, Event(Voyager1, "Pale Blue Dot photo")).EarthKm, 6.0e9, 6.1e9);
    }

    /// <summary>
    /// The speed gained in falling toward a planet depends only on its mass and on how far it fell. The masses (as GM, km³/s²) are JPL's, and
    /// have no part in working out the speeds.
    /// </summary>
    [Theory]
    [InlineData(0, "Jupiter", 126_712_764, 0.01)]
    [InlineData(1, "Uranus", 5_794_556, 0.01)]
    [InlineData(1, "Neptune", 6_836_527, 0.01)]
    public void SpeedsRelativeToAPlanetAgreeWithItsGravity(int mission, string name, double gm, double tolerance)
    {
        var m = NumberedMissions.Numbered(mission);
        var near = Event(m, name);
        var track = PathData.Default.Track(m.NaifId);
        double CenterKm(DateTime t) => track.RelativeAt(AstroTime.ToJulianDayTT(t)).Length * AuKm;
        var planet = System.MajorBodies.Single(b => b.Id == m.Events.Single(e => e.Name == name).LookAtBodyId);
        double Speed(DateTime t) => MissionFacts.SpeedRelativeTo(Spacecraft.For(m.Main, System), planet, t);

        var far = near.AddHours(-10);
        double gained = Speed(near) * Speed(near) - Speed(far) * Speed(far), expected = 2 * gm * (1 / CenterKm(near) - 1 / CenterKm(far));
        Assert.InRange(gained / expected, 1 - tolerance, 1 + tolerance);
        Assert.Equal(Speed(near), At(m, near).Nearest.Speed, 1e-9);
    }

    /// <summary>
    /// NASA's fact sheet (https://science.nasa.gov/mission/voyager/fact-sheet/, read 2026-12-15) says they leave the solar system at about 520 and
    /// 470 million km a year.
    /// </summary>
    [Theory]
    [InlineData(0, 520e6)]
    [InlineData(1, 470e6)]
    public void SpeedsRelativeToTheSunAreNearThePublishedOnes(int mission, double kmAYear) =>
        Assert.InRange(At(NumberedMissions.Numbered(mission), Utc(2026, 1, 1)).SunSpeed * 365.25 * 86400 / kmAYear, 0.95, 1.05);

    [Fact]
    public void TheFirstAndLastMomentOfThePathHaveFactsAndOutsideItThereAreNone()
    {
        // Each craft's own path start and end; the speeds are the Voyagers' (controller's ruling on Task 3).
        foreach (var m in MissionCatalog.All.Where(m => !m.LandsFarFromHome()))
        {
            bool voyager = m.Id.StartsWith("voyager", StringComparison.Ordinal);
            var first = At(m, m.Events[0].Utc);
            Assert.Equal("Earth", first.Nearest.Body.Name);
            if (voyager) Assert.InRange(first.Nearest.Speed, 14, 15);
            var end = m.Main.EndUtc;
            var last = At(m, end.AddMinutes(-2));
            if (voyager) Assert.InRange(last.SunSpeed, 14, 18);
            var craft = Spacecraft.For(m.Main, System);
            // (Chang'e's paths start at the lift-off itself, worked out from the launch pad: none a minute before)
            Assert.Null(MissionFacts.At(craft, System, m.Id.StartsWith("change", StringComparison.Ordinal) ? m.LaunchUtc.AddMinutes(-1) : m.LaunchUtc));
            Assert.Null(MissionFacts.At(craft, System, end.AddDays(1)));
        }
    }

    // ------------------------------------------------------------------ the text

    [Theory]
    [InlineData(9_999_999, "9,999,999 km")]
    [InlineData(778_600_000, "778.6 million km (5.20\u00A0AU)")]
    [InlineData(25_902_068_194, "25.90 billion km (173.14\u00A0AU)")]
    public void DistancesArePlain(double km, string text) => Assert.Equal(text, MissionFacts.Distance(km));

    [Theory]
    [InlineData(0.0265, "Less than 1 second")]
    [InlineData(45, "45 seconds")]
    [InlineData(91, "1.5 minutes")]
    [InlineData(5 * 60, "5.0 minutes")]
    [InlineData(86 * 60 + 31, "1 hour 27 minutes")]
    [InlineData(86_399, "24 hours 0 minutes")]
    [InlineData(2 * 3600 + 60, "2 hours 1 minute")]
    public void LightTimesArePlain(double seconds, string text) => Assert.Equal(text, MissionFacts.LightTime(seconds));

    [Fact]
    public void TheRowsAtSaturn()
    {
        var rows = At(Voyager1, Event(Voyager1, "Saturn")).Rows;
        Assert.Equal(["Nearest planet", "Distance to Saturn", "Nearest main moon", "Distance to Mimas", "Distance from the Sun", "Distance from Earth",
            "Light time from Earth", "Speed relative to the Sun", "Speed relative to Saturn", "Speed relative to Mimas", "Path", "Accuracy", "Source"],
            rows.Select(r => r.Label));
        Assert.Equal(("Saturn", "Mimas"), (rows[0].Value, rows[2].Value));
        Assert.Matches("^About 126,000 km above the cloud tops$", rows[1].Value);
        Assert.Matches("^\\d{3},\\d{3} km above the surface$", rows[3].Value);
        var values = rows.Skip(4).ToDictionary(r => r.Label, r => r.Value);
        Assert.Equal("1 hour 25 minutes", values["Light time from Earth"]);
        Assert.Matches("^\\d\\d\\.\\d km/s$", values["Speed relative to Saturn"]);
        Assert.Equal("Tracked", values["Path"]);
        Assert.Equal("NASA/JPL, Voyager path files (NAIF archive)", values["Source"]);
    }

    /// <summary>
    /// A height above cloud tops is never exact, as clouds have no sharp top. On a path that is not tracked, two figures are all that its error
    /// leaves near a planet.
    /// </summary>
    [Fact]
    public void DistancesNearbySayWhatTheyAreToAndHowExactTheyAre()
    {
        static string Row(Mission m, DateTime utc, string label) => At(m, utc).Rows.Single(r => r.Label == label).Value;
        Assert.Equal("About 277,000 km above the cloud tops", Row(Voyager1, Event(Voyager1, "Jupiter"), "Distance to Jupiter"));
        Assert.Equal("About 4,880 km above the cloud tops", Row(Voyager2, Event(Voyager2, "Neptune"), "Distance to Neptune"));
        Assert.Matches("^3,9\\d\\d km above the surface$", Row(Voyager1, Event(Voyager1, "Titan"), "Distance to Titan"));

        var launch = Voyager1.Events[0].Utc;
        Assert.Equal("About 1,300 km above the surface", Row(Voyager1, launch, "Height above Earth")); // not a second "Distance to Earth"
        Assert.Equal("About 7,600 km from its center", Row(Voyager1, launch, "Distance from Earth"));
        Assert.Equal("About 400,000 km above the surface", Row(Voyager1, launch, "Distance to the Moon"));
        Assert.Equal("The Moon", Row(Voyager1, Utc(1977, 9, 8), "Nearest main moon"));
        // Farther off, the figures shown are already coarser than the path's error.
        Assert.Equal("25.90 billion km (173.14\u00A0AU)", Row(Voyager1, Event(Voyager1, "One light-day from Earth"), "Distance from Earth"));
        Assert.DoesNotContain(At(Voyager1, Utc(2026, 12, 15)).Rows, r => r.Label.Contains("moon"));
    }

    [Fact]
    public void EveryRowHasItsOwnName()
    {
        foreach (var m in MissionCatalog.All)
            for (var utc = m.Events[0].Utc; utc.Year < 1990; utc = utc.AddDays(9))
            {
                if (At(m, utc) is null) break; // Mariner 2's path ends in 1962
                var labels = At(m, utc)!.Rows.Select(r => r.Label).ToList();
                Assert.Equal(labels.Distinct(), labels);
            }
    }

    /// <summary>
    /// CREDITS.md: the files for the two Jupiter flybys say nothing about how they were made. That they were fitted to tracking is taken from
    /// their author's description of the work, so the app must not say it as firmly as for the others.
    /// </summary>
    [Fact]
    public void TheJupiterFlybysSayThatTrackingIsInferred()
    {
        static string Accuracy(Mission m, DateTime utc) => At(m, utc).Rows.Single(r => r.Label == "Accuracy").Value;
        const string inferred = "JPL's file does not say how this part was made, but its author describes fitting such paths to radio tracking from the flight.";
        foreach (var (m, from, to) in new[] { (Voyager1, Utc(1979, 2, 2), Utc(1979, 3, 18)), (Voyager2, Utc(1979, 6, 5), Utc(1979, 7, 20)) })
            for (var utc = from; utc <= to; utc = utc.AddDays(1)) Assert.Equal(inferred, Accuracy(m, utc));
        foreach (var (m, name) in new[] { (Voyager1, "Titan"), (Voyager1, "Saturn"), (Voyager2, "Saturn"), (Voyager2, "Uranus"), (Voyager2, "Triton"), (Voyager1, "Pale Blue Dot photo") })
            Assert.Equal(PathLabel.Tracked.Accuracy(), Accuracy(m, Event(m, name)));
    }

    [Fact]
    public void EachLabelHasOnePlainSentenceOnAccuracy()
    {
        foreach (var label in Enum.GetValues<PathLabel>())
        {
            string text = label.Accuracy();
            Assert.EndsWith(".", text);
            Assert.DoesNotContain(". ", text);
        }
        Assert.Contains("JPL's design path", PathLabel.Approximate.Accuracy());
        Assert.Contains("15,000 km", PathLabel.Approximate.Accuracy());
        Assert.Contains("65,000 km", PathLabel.Approximate.Accuracy());
        Assert.Contains("1992", PathLabel.Predicted.Accuracy());
        Assert.Equal("Approximate (JPL design path)", At(Voyager1, Utc(1978, 6, 1)).Rows.Single(r => r.Label == "Path").Value);
        Assert.Equal(PathLabel.Predicted.Accuracy(), At(Voyager1, Utc(2026, 12, 15)).Rows.Single(r => r.Label == "Accuracy").Value);
    }

    /// <summary>
    /// A craft's own sentence for a label takes the place of the usual one, and its note still follows it. For the other labels the usual sentences stay. It
    /// comes from the craft, or from a mission with one craft.
    /// </summary>
    [Fact]
    public void ACraftsOwnSentenceReplacesTheUsualOne()
    {
        const string own = "Carried on from 1990 by calculation. The craft was heard until 2003.";
        var sentences = new Dictionary<PathLabel, string> { [PathLabel.Predicted] = own };
        var mission = Voyager1 with { AccuracyOf = sentences, AccuracyNote = "A note." };
        Assert.Same(sentences, mission.Main.AccuracyOf);
        string Accuracy(MissionCraft craft, DateTime utc) => Value(MissionFacts.At(Spacecraft.For(craft, System), System, utc)!.Rows, "Accuracy");
        Assert.Equal(own + " A note.", Accuracy(mission.Main, Utc(2026, 12, 15)));
        Assert.Equal(PathLabel.Approximate.Accuracy() + " A note.", Accuracy(mission.Main, Utc(1978, 6, 1)));
        Assert.Equal(own, Accuracy(new MissionCraft("made-up", "Made up", -31) { AccuracyOf = sentences }, Utc(2026, 12, 15)));
        Assert.Null(Voyager1.AccuracyOf);

        // Before the sentences for special cases too: the inferred tracking at Jupiter, and Pathfinder's calculated start.
        var tracked = new Dictionary<PathLabel, string> { [PathLabel.Tracked] = "Its own.", [PathLabel.Calculated] = "Also its own." };
        Assert.Equal("Its own.", Accuracy(Voyager1.Main with { AccuracyOf = tracked }, Utc(1979, 3, 5)));
        var pathfinder = Get("pathfinder").Main;
        Assert.Equal("Also its own.", Accuracy(pathfinder with { AccuracyOf = tracked, AccuracyNote = null }, Utc(1997, 1, 15)));
    }

    /// <summary>
    /// No moon is named far from its planet. Pioneer 10's nearest planet is Saturn from far beyond the planets, and Cassini passes Titan there every few weeks
    /// from 2004 on, so the rows would come and go. The farthest a Voyager names one is 2.75 AU, as the other one passes, and that stays.
    /// </summary>
    [Fact]
    public void AMoonIsNotNamedFromFarBeyondItsPlanet()
    {
        var ten = Get("pioneer-10");
        foreach (var utc in new[] { Utc(2004, 10, 26, 2), Utc(2005, 12, 27), Utc(1979, 3, 5) })
        {
            var facts = At(ten, utc);
            Assert.True(facts.Nearest.HeightKm / AuKm > 10 && facts.Moon is null, $"{utc:u}: {facts.Moon?.Body.Name}");
            Assert.DoesNotContain(facts.Rows, r => r.Label.Contains("moon"));
        }
        Assert.Equal("Titan", Near(Get("cassini-huygens"), Utc(2004, 10, 26, 16)).Item2);
        var voyager = At(Voyager1, Utc(1981, 9, 22));
        Assert.True(voyager.Moon is not null && voyager.Nearest.HeightKm / AuKm is > 2.7 and < 2.8);
    }

    /// <summary>The Pioneers' own words for each part of their paths: not those of the Voyagers, Tianwen-1 or Pathfinder.</summary>
    [Fact]
    public void ThePioneersHaveTheirOwnSentences()
    {
        static string Row(Mission m, DateTime utc, string label) => Value(At(m, utc).Rows, label);
        const string old = "NASA rebuilt this path from old files for its archive, and says how they were made is not well known.";
        var (ten, eleven) = (Get("pioneer-10"), Get("pioneer-11"));
        Assert.Equal(old + " Where its pieces met, they were up to 127,000 km apart.", Row(ten, Utc(1973, 12, 4), "Accuracy"));
        Assert.Equal(old + " Where its pieces met, they were up to 459,000 km apart.", Row(eleven, Utc(1974, 12, 3), "Accuracy"));
        Assert.Equal("Approximate (old NASA files)", Row(eleven, Utc(1979, 8, 19), "Path"));
        Assert.Equal(("Tracked", "Fitted to radio tracking of the spacecraft during the flight."),
            (Row(eleven, Event(eleven, "Saturn"), "Path"), Row(eleven, Event(eleven, "Saturn"), "Accuracy")));
        Assert.Equal("Approximate (old NASA files)", Row(eleven, Utc(1979, 9, 6), "Path"));
        foreach (var utc in new[] { Utc(1990, 1, 3), Utc(2026, 12, 17), Utc(2049, 12, 31) })
        {
            Assert.Equal(("Predicted", "Carried on from 1990 by calculation. The craft was heard until 2003."), (Row(ten, utc, "Path"), Row(ten, utc, "Accuracy")));
            Assert.Equal(("Predicted", "Carried on from 1990 by calculation. The craft was heard until 1995."), (Row(eleven, utc, "Path"), Row(eleven, utc, "Accuracy")));
        }
        // The largest gap between two pieces, from the tool's own record, rounded to 1,000 km.
        var doc = global::System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Missions", "pioneer-reference.json"))).RootElement;
        foreach (var m in new[] { ten, eleven })
        {
            double most = doc.GetProperty("corrections").EnumerateArray().Where(c => c.GetProperty("craft").GetInt32() == m.NaifId).Max(c => c.GetProperty("km").GetDouble());
            Assert.Contains(string.Create(CultureInfo.InvariantCulture, $"up to {Math.Round(most / 1000) * 1000:N0} km apart"), m.AccuracyOf![PathLabel.OldArchive]);
        }
        Assert.Equal("NASA/JPL, old Pioneer files (JPL Horizons)", ten.Source);
        Assert.Equal("NASA/JPL, old Pioneer files (JPL Horizons); at Saturn, a JPL path fitted in 2010 (NAIF archive)", eleven.Source);
    }

    /// <summary>New Horizons' forecast has its own sentence, not the Voyagers' or Tianwen-1's. Its tracked part has the usual one.</summary>
    [Fact]
    public void NewHorizonsHasItsOwnSentenceForTheForecast()
    {
        var m = Get("new-horizons");
        static string Row(Mission m, DateTime utc, string label) => Value(At(m, utc).Rows, label);
        foreach (var utc in new[] { Utc(2006, 1, 20), Event(m, "Jupiter"), Event(m, "Pluto"), Event(m, "Arrokoth"), Utc(2026, 7, 20, 19) })
            Assert.Equal(("Tracked", "Fitted to radio tracking of the spacecraft during the flight."), (Row(m, utc, "Path"), Row(m, utc, "Accuracy")));
        foreach (var utc in new[] { Event(m, "Forecast begins"), Utc(2026, 12, 18), Utc(2049, 12, 31) })
            Assert.Equal(("Predicted", "JPL's forecast, carried on from the last tracking used for this path, on July 20, 2026."), (Row(m, utc, "Path"), Row(m, utc, "Accuracy")));
        Assert.Equal("NASA path files (Planetary Data System) to January 2024, then JPL Horizons", m.Source);
    }

    /// <summary>
    /// At Pluto the main moon is Charon all the time. The other four are under 40 km across in the app: Nix is nearer for a while, but it is only a dot, and the rows
    /// would go over to it and back.
    /// </summary>
    [Fact]
    public void CharonIsPlutosMainMoon()
    {
        var m = Get("new-horizons");
        for (var utc = Utc(2015, 7, 4); utc < Utc(2015, 7, 25); utc = utc.AddHours(1)) Assert.Equal(("Pluto", "Charon"), Near(m, utc));
        var pluto = At(m, Event(m, "Pluto"));
        Assert.Equal(("Pluto, a dwarf planet", "Charon"), (Value(pluto.Rows, "Nearest planet or dwarf planet"), Value(pluto.Rows, "Nearest main moon")));
        Assert.InRange(pluto.Nearest.HeightKm, 12_480, 12_530);
        var arrokoth = At(m, Event(m, "Arrokoth"));
        Assert.Equal("486958 Arrokoth", arrokoth.NearestBody.Body.Name);
        Assert.InRange(arrokoth.Asteroid!.HeightKm, 3_520, 3_550);
    }

    /// <summary>
    /// No mission shows words about another. The usual sentences for every label but Tracked were written for the missions named here, as the first that had such a part: Predicted names the
    /// Voyagers' last tracking, or China's. So each craft of any other mission has a sentence of its own for each such label on its path, and shows it there.
    /// </summary>
    [Fact]
    public void NoMissionShowsAnothersWordsAboutAccuracy()
    {
        var writtenFor = new Dictionary<string, PathLabel[]>
        {
            ["voyager-1"] = [PathLabel.Approximate, PathLabel.Predicted], ["voyager-2"] = [PathLabel.Approximate, PathLabel.Predicted],
            ["tianwen-1"] = [PathLabel.TrackedByVolunteers, PathLabel.Predicted, PathLabel.Calculated], ["pathfinder"] = [PathLabel.Calculated],
        };
        var wrong = new List<string>();
        var shown = new Dictionary<string, string>(); // each sentence, and the mission that shows it
        foreach (var m in MissionCatalog.All)
            foreach (var craft in m.Craft)
            {
                var spacecraft = Spacecraft.For(craft, System);
                foreach (var t in spacecraft.Track.Stretches.Where(t => t.Label != PathLabel.Tracked))
                {
                    string where = $"{craft.Name}, {t.Label} from {AstroTime.FromJulianDayUtc(t.Start):yyyy-MM-dd}";
                    bool isWrittenFor = writtenFor.TryGetValue(m.Id, out var labels) && labels.Contains(t.Label);
                    string? own = craft.AccuracyOf?.GetValueOrDefault(t.Label);
                    if (own is null && !isWrittenFor) wrong.Add($"{where}: no sentence of its own");
                    if (MissionFacts.At(spacecraft, System, AstroTime.FromJulianDayUtc((t.Start + t.End) / 2)) is not { } facts) continue;
                    string text = Value(facts.Rows, "Accuracy");
                    if (own is not null && !text.StartsWith(own, StringComparison.Ordinal)) wrong.Add($"{where}: shows \"{text}\"");
                    if (!isWrittenFor && shown.TryGetValue(text, out var other) && other != m.Id) wrong.Add($"{where}: shows the words of {other}");
                    shown.TryAdd(text, m.Id);
                }
            }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
        Assert.True(shown.Count >= 8, string.Join("\n", shown.Keys));
    }

    /// <summary>The sentences that the Voyagers and the Mars missions had before a craft could have its own, word for word.</summary>
    [Fact]
    public void VoyagerAndMarsSentencesAreUnchanged()
    {
        foreach (string id in new[] { "voyager-1", "voyager-2", "cassini-huygens" }.Concat(MarsIds.Where(id => id != "tianwen-1"))) Assert.All(Get(id).Craft, c => Assert.Null(c.AccuracyOf));
        static string Accuracy(Mission m, DateTime utc) => Value(At(m, utc).Rows, "Accuracy");
        Assert.Equal("Predicted from the last tracking used for this path, in 1992.", Accuracy(Voyager1, Utc(2026, 12, 15)));
        Assert.Equal("This is JPL's design path: where it meets tracked parts it was mostly within 15,000 km of them, at worst about 65,000 km, and in between its error is not known.",
            Accuracy(Voyager2, Utc(1978, 6, 1)));
        Assert.Equal("Fitted to radio tracking of the spacecraft during the flight.", Accuracy(Voyager1, Event(Voyager1, "Saturn")));
        Assert.StartsWith("Predicted from the last positions that the probe radioed. No official path from China was found. ", Accuracy(Get("tianwen-1"), Utc(2020, 12, 15)));
        Assert.StartsWith("Volunteers fitted it to their own sightings until August 1, 2020, and then worked it out", Accuracy(Get("tianwen-1"), Utc(2020, 9, 1)));
        Assert.StartsWith("Worked out from the known dates and the Sun's gravity, not tracked. ", Accuracy(Get("pathfinder"), Utc(1997, 1, 15)));
        Assert.Equal("Fitted to radio tracking of the spacecraft during the flight. " + Get("curiosity").AccuracyNote, Accuracy(Get("curiosity"), Utc(2012, 3, 1)));
    }

    [Fact]
    public void WhoFlewItAndWhen() => Assert.Equal("NASA, launched 1977", Voyager1.FlownBy);

    [Fact]
    public void ABodysPositionAtADateNeedsNoUpdate()
    {
        double jd = AstroTime.ToJulianDayTT(Utc(1990, 3, 1));
        var moved = new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D.no-such-folder"))).Create(out _);
        moved.Update(jd);
        foreach (var body in new[] { moved.Sun, moved.Find("Saturn")!, moved.Find("Titan")!, moved.Find("Moon")!, moved.Asteroids.First(), moved.Comets.First(), moved.Find("Charon")! })
            Assert.Equal(body.Position, System.AllBodies.Append(System.Sun).First(b => b.Id == body.Id && b.Kind == body.Kind).PositionAt(jd));
    }

    // ------------------------------------------------------------------ the Mars missions

    private static readonly string[] MarsIds = ["pathfinder", "spirit", "opportunity", "phoenix", "curiosity", "insight", "tianwen-1", "perseverance"];
    public static TheoryData<string> MarsMissions
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var id in MarsIds) data.Add(id);
            return data;
        }
    }
    private static Mission Get(string id) => MissionCatalog.All.Single(m => m.Id == id);
    private static string Value(IEnumerable<(string Label, string Value)> rows, string label) => rows.Single(r => r.Label == label).Value;
    private static DateTime Day(string text) => DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    /// <summary>On the way to Mars the rows are the ones of the Voyagers, with the mission's own source.</summary>
    [Theory]
    [MemberData(nameof(MarsMissions))]
    public void InCruiseTheRowsAreTheUsualOnesWithTheMissionsSource(string id)
    {
        var m = Get(id);
        var utc = m.Events[0].Utc.AddDays(40);
        var rows = At(m, utc).Rows;
        Assert.Equal(MissionFactsKind.Flying, At(m, utc).Kind);
        Assert.All(new[] { "Nearest planet", "Distance from the Sun", "Distance from Earth", "Light time from Earth", "Speed relative to the Sun", "Path", "Accuracy", "Source" },
            label => Assert.Contains(rows, r => r.Label == label));
        Assert.Equal(["Path", "Accuracy", "Source"], rows.TakeLast(3).Select(r => r.Label));
        Assert.Equal(m.Source, Value(rows, "Source"));
        Assert.DoesNotContain("Voyager", Value(rows, "Source"));
        Assert.DoesNotContain("Jupiter", Value(rows, "Accuracy"));
        if (id != "pathfinder") Assert.StartsWith(At(m, utc).Label.Accuracy(), Value(rows, "Accuracy")); // its calculated start has a text of its own
    }

    [Fact]
    public void TheFirstAndLastMomentsOfAMarsPathHaveFactsAndOutsideThemThereAreNone()
    {
        foreach (var m in MarsIds.Select(Get))
        {
            var craft = Spacecraft.For(m.Main, System);
            var first = At(m, m.Events[0].Utc);
            Assert.Equal(MissionFactsKind.Flying, first.Kind);
            Assert.Equal("Earth", first.Nearest.Body.Name);
            Assert.Equal(MissionFactsKind.OnTheGround, At(m, m.EndUtc.AddMinutes(-2)).Kind);
            Assert.Null(MissionFacts.At(craft, System, m.Events[0].Utc.AddMinutes(-1)));
            Assert.Null(MissionFacts.At(craft, System, m.EndUtc.AddDays(1)));
        }
    }

    /// <summary>The mission's note is added to the sentence of the label, so the label's sentence stays what it was.</summary>
    [Fact]
    public void AMissionsAccuracyNoteIsAddedToTheLabelsSentence()
    {
        var curiosity = Get("curiosity");
        Assert.False(string.IsNullOrWhiteSpace(curiosity.AccuracyNote));
        var rows = At(curiosity, curiosity.Events[0].Utc.AddDays(40)).Rows;
        Assert.Equal(PathLabel.Tracked.Accuracy() + " " + curiosity.AccuracyNote, Value(rows, "Accuracy"));
        // The Voyagers have no note, and their rows are exactly as before.
        Assert.Null(Voyager1.AccuracyNote);
        Assert.Equal(PathLabel.Tracked.Accuracy(), Value(At(Voyager1, Event(Voyager1, "Saturn")).Rows, "Accuracy"));
    }

    /// <summary>The sentence about inferred tracking is for the two Voyager flybys of Jupiter only.</summary>
    [Fact]
    public void InferredTrackingIsSaidOnlyForTheVoyagers()
    {
        Assert.Equal("JPL's file does not say how this part was made, but its author describes fitting such paths to radio tracking from the flight.",
            Value(At(Voyager1, Utc(1979, 3, 5)).Rows, "Accuracy"));
        foreach (var m in MarsIds.Select(Get))
            for (var utc = m.Events[0].Utc.AddDays(3); utc < m.Landing!.TouchdownUtc; utc = utc.AddDays(9))
                Assert.DoesNotContain("how this part was made", Value(At(m, utc).Rows, "Accuracy"));
    }

    /// <summary>Below 1,000 km the craft is coming down: height above the landing place and speed over the ground (Mars's turning taken off).</summary>
    [Theory]
    [MemberData(nameof(MarsMissions))]
    public void InTheDescentTheRowsAreHeightAndSpeedOverTheGround(string id)
    {
        var m = Get(id);
        var entry = m.Events.Single(e => e.Name == "Entering the atmosphere").Utc;
        foreach (var utc in new[] { entry, entry.AddSeconds(60), m.Landing!.TouchdownUtc.AddSeconds(-30), m.Landing.TouchdownUtc.AddSeconds(-1) })
        {
            var facts = At(m, utc);
            Assert.Equal(MissionFactsKind.Descending, facts.Kind);
            Assert.Equal(["Nearest planet", "Height above the landing place", "Distance to the landing place", "Speed over the ground", "Distance from Earth",
                "Light time from Earth", "Path", "Accuracy", "Source"], facts.Rows.Select(r => r.Label));
            Assert.Equal("Mars", facts.Rows[0].Value);
            Assert.DoesNotContain(facts.Rows, r => r.Label.Contains("relative to"));
            output.WriteLine($"{m.Name} at {utc:HH:mm:ss.f}: " + string.Join("; ", facts.Rows.Skip(1).Take(3).Select(r => $"{r.Label} {r.Value}")));
        }
        // At 125 km the height says so, and it falls to nothing at the touchdown.
        Assert.Matches("^(About )?1[23]\\d km$", Value(At(m, entry).Rows, "Height above the landing place"));
        Assert.Matches("^(About )?[0-9.,]+ (m|km)$", Value(At(m, m.Landing.TouchdownUtc.AddSeconds(-1)).Rows, "Height above the landing place"));
        // Tracked, the descent rests on the craft's own sensors, not on radio tracking alone.
        var tracked = At(m, m.Landing.TouchdownUtc.AddSeconds(-30));
        if (tracked.Label == PathLabel.Tracked)
            Assert.StartsWith("Radio tracking as far as Mars, then a descent worked out from the craft's own sensors.", Value(tracked.Rows, "Accuracy"));
        // Before it is down to 1,000 km, and after the 125 km, it is the usual rows with the speed relative to Mars.
        var far = At(m, entry.AddMinutes(-40)); // for Tianwen-1 the hours before are in its gap
        Assert.Equal(MissionFactsKind.Flying, far.Kind);
        Assert.Contains(far.Rows, r => r.Label == "Speed relative to Mars");
    }

    /// <summary>The speed over the ground is worked out here another way: from the speed relative to Mars's center, taking off the turning of Mars.</summary>
    [Theory]
    [MemberData(nameof(MarsMissions))]
    public void TheSpeedOverTheGroundTakesOffTheTurningOfMars(string id)
    {
        var m = Get(id);
        var craft = Spacecraft.For(m.Main, System);
        var mars = System.MajorBodies.Single(b => b.Id == "499");
        var utc = m.Events.Single(e => e.Name == "Entering the atmosphere").Utc.AddSeconds(90);
        double jd = AstroTime.ToJulianDayTT(utc);
        Assert.True(GlobeCatalog.TryGet("499", out var globe));
        var pole = globe.Rotation.BodyFixedToEcliptic(utc) * new Vector3d(0, 0, 1);
        double omega = 2 * Math.PI / 88_642.66; // rad/s, one turn of Mars
        var r = (craft.PositionAt(jd) - mars.PositionAt(jd)) * AuKm;
        double dt = 0.5;
        var v = ((craft.PositionAt(jd + dt / 86400) - mars.PositionAt(jd + dt / 86400)) - (craft.PositionAt(jd - dt / 86400) - mars.PositionAt(jd - dt / 86400))) * AuKm / (2 * dt);
        double expected = (v - Vector3d.Cross(pole * omega, r)).Length, shown = MissionFacts.SpeedOverTheGround(craft, m.Landing!, utc);
        double relative = v.Length;
        output.WriteLine($"{m.Name}: {shown:F3} km/s over the ground, {expected:F3} worked out here, {relative:F3} relative to Mars's center");
        Assert.InRange(shown / expected, 0.98, 1.02);
        Assert.Equal(shown.ToString("F1", CultureInfo.InvariantCulture) + " km/s", Value(At(m, utc).Rows, "Speed over the ground"));
    }

    /// <summary>Tianwen-1's gap: no marker, so the facts are about Mars, rounded as a calculated place is.</summary>
    [Fact]
    public void InOrbitTheRowsAreAboutMarsAndSayThatTheOrbitIsNotDrawn()
    {
        var m = Get("tianwen-1");
        foreach (var utc in new[] { Utc(2021, 2, 10, 13), Utc(2021, 3, 20), Utc(2021, 5, 14, 22) })
        {
            var facts = At(m, utc);
            Assert.Equal(MissionFactsKind.InOrbit, facts.Kind);
            Assert.Equal(["Where", "Distance from the Sun", "Distance from Earth", "Light time from Earth", "Accuracy", "Source"], facts.Rows.Select(r => r.Label));
            Assert.Equal("In orbit around Mars (orbit not drawn)", facts.Rows[0].Value);
            Assert.DoesNotContain("About", string.Join(" ", facts.Rows.Select(r => r.Value))); // Mars itself, exactly
            Assert.Equal(m.Source, Value(facts.Rows, "Source"));
        }
        double jd = AstroTime.ToJulianDayTT(Utc(2021, 3, 20));
        double earthKm = (System.PositionAt("499", jd) - System.PositionAt("399", jd)).Length * AuKm;
        Assert.Equal(MissionFacts.Distance(earthKm), Value(At(m, Utc(2021, 3, 20)).Rows, "Distance from Earth"));
        Assert.Equal(MissionFacts.Distance((System.PositionAt("499", jd)).Length * AuKm), Value(At(m, Utc(2021, 3, 20)).Rows, "Distance from the Sun"));
        Assert.Equal(MissionFacts.LightTime(earthKm / 299_792.458), Value(At(m, Utc(2021, 3, 20)).Rows, "Light time from Earth"));
    }

    /// <summary>Pathfinder's calculated start leaves Earth's pull out, so the speed shown near Earth is far from the real one, and the panel says so.</summary>
    [Fact]
    public void PathfindersCalculatedStartSaysThatItsSpeedIsTooLow()
    {
        var pathfinder = MissionCatalog.All.Single(m => m.Id == "pathfinder");
        string Accuracy(DateTime utc) => At(pathfinder, utc).Rows.Single(r => r.Label == "Accuracy").Value;
        const string text = "Worked out from the known dates and the Sun's gravity, not tracked. Earth's pull is left out, so the speed near Earth is much too low. " +
                            "On other missions this method was up to 130,000 km off.";
        foreach (var utc in new[] { pathfinder.Events[0].Utc, Utc(1996, 12, 6), Utc(1997, 1, 15) }) Assert.Equal(text, Accuracy(utc));
        Assert.DoesNotContain("Earth's pull", Accuracy(Utc(1997, 4, 1))); // tracked
        Assert.DoesNotContain("Earth's pull", Accuracy(pathfinder.Landing!.TouchdownUtc.AddSeconds(-30)));
    }

    /// <summary>Tianwen-1's path from November 2020 to February 2021 is not one of the Voyagers' predictions, and its sentence claims no more than was found.</summary>
    [Fact]
    public void ThePredictedPartOfTianwen1HasItsOwnSentence() => Assert.StartsWith(
        "Predicted from the last positions that the probe radioed. No official path from China was found. ",
        At(MissionCatalog.All.Single(m => m.Id == "tianwen-1"), Utc(2020, 12, 15)).Rows.Single(r => r.Label == "Accuracy").Value);

    /// <summary>All eight at exactly the published touchdown are on the ground (the shared rule), as at any time up to the end of the mission.</summary>
    [Theory]
    [MemberData(nameof(MarsMissions))]
    public void OnTheGroundTheRowsAreThePlaceTheTimeThereAndTheEarth(string id)
    {
        var m = Get(id);
        var site = m.Landing!;
        foreach (var utc in new[] { site.TouchdownUtc, site.TouchdownUtc.AddSeconds(1), site.TouchdownUtc.AddHours(12), site.TouchdownUtc.AddYears(3), m.EndUtc.AddMinutes(-1) })
        {
            var facts = At(m, utc);
            Assert.Equal(MissionFactsKind.OnTheGround, facts.Kind);
            Assert.Equal(["Landing place", "On the surface since", "Local time there", "Distance from Earth", "Light time from Earth", "Accuracy", "Source"],
                facts.Rows.Select(r => r.Label));
            Assert.DoesNotContain(facts.Rows, r => r.Label.Contains("Speed") || r.Label.Contains("Height") || r.Label.Contains("Nearest"));
            Assert.Contains(site.Place, Value(facts.Rows, "Landing place"));
            Assert.Matches("°", Value(facts.Rows, "Landing place"));
            Assert.Contains($"{site.TouchdownUtc:HH:mm} UTC", Value(facts.Rows, "On the surface since"));
            Assert.Contains(site.TouchdownUtc.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture), Value(facts.Rows, "On the surface since"));
            Assert.Equal(m.Source, Value(facts.Rows, "Source"));
        }
        Assert.Null(MissionFacts.At(Spacecraft.For(m.Main, System), System, m.EndUtc.AddMinutes(1)));
        Assert.Null(MissionFacts.At(Spacecraft.For(m.Main, System), System, m.Events[0].Utc.AddDays(-1)));
        // A moment earlier it was still coming down.
        Assert.Equal(MissionFactsKind.Descending, At(m, site.TouchdownUtc.AddSeconds(-1)).Kind);
    }

    /// <summary>A real example: Curiosity in Gale Crater, at touchdown.</summary>
    [Fact]
    public void CuriosityOnTheGround()
    {
        var m = Get("curiosity");
        var rows = At(m, m.Landing!.TouchdownUtc).Rows;
        Assert.Equal("Gale Crater, 4.59° S, 137.44° E", Value(rows, "Landing place"));
        Assert.Equal("August 6, 2012, 05:17 UTC", Value(rows, "On the surface since"));
        Assert.Equal("15:03, local mean solar time", Value(rows, "Local time there"));
        Assert.Matches("^[0-9.]+ million km \\([0-9.]+\u00A0AU\\)$", Value(rows, "Distance from Earth"));
        Assert.Contains("The marker is within 1 km of the published landing place", Value(rows, "Accuracy"));
        Assert.Contains(m.AccuracyNote!, Value(rows, "Accuracy"));
        // Half a Mars day later it is the middle of the night.
        string night = Value(At(m, m.Landing.TouchdownUtc.AddSeconds(44_387.622)).Rows, "Local time there");
        Assert.Equal("03:03, local mean solar time", night);
    }

    /// <summary>
    /// The local mean solar time at a published moment, against the page that gives it. NASA's mission pages and press kit use it: Curiosity landed at
    /// 15:03 (https://an.rsl.wustl.edu/help/Content/About%20the%20mission/MSL/MSL%20mission.htm), Perseverance was to land at 3:53 p.m.
    /// (JPL's press kit, https://www.jpl.nasa.gov/news/press_kits/mars_2020/landing/mission/), and Ingenuity first became airborne at 12:33
    /// (https://www.jpl.nasa.gov/news/nasas-ingenuity-mars-helicopter-succeeds-in-historic-first-flight/).
    /// </summary>
    [Theory]
    [InlineData("Curiosity landing", "2012-08-06 05:17:57", 137.4417, 15.0, 15.08)]
    [InlineData("Perseverance landing", "2021-02-18 20:43:49", 77.4509, 15.87, 15.90)]
    [InlineData("Ingenuity's first flight", "2021-04-19 07:34:00", 77.4509, 12.5, 12.58)]
    public void LocalMeanSolarTimeAgreesWithNasasPages(string what, string utc, double longitude, double from, double to)
    {
        double hours = MissionFacts.LocalMeanSolarHours(longitude, AstroTime.ToJulianDayTT(Day(utc)));
        output.WriteLine($"{what}: {hours:F3} h = {(int)hours:00}:{(int)(hours % 1 * 60):00}");
        Assert.InRange(hours, from, to);
    }

    /// <summary>
    /// Pathfinder landed "before dawn", at 2:58 true local time (PDS mission description), and Spirit at about 2:25 p.m. true local time (NSSDCA). Mean
    /// time is within the equation of time of true time, which on Mars is up to about 50 minutes.
    /// </summary>
    [Theory]
    [InlineData("pathfinder", 2.0, 3.0)]
    [InlineData("spirit", 14.4, 15.5)]
    [InlineData("phoenix", 16.0, 16.8)]
    public void LocalMeanSolarTimeIsWithinTheEquationOfTimeOfThePublishedTrueTime(string id, double from, double to)
    {
        var site = Get(id).Landing!;
        double hours = MissionFacts.LocalMeanSolarHours(site.EastLongitudeDeg, AstroTime.ToJulianDayTT(site.TouchdownUtc));
        output.WriteLine($"{id}: {hours:F2} h");
        Assert.InRange(hours, from, to);
    }

    [Fact]
    public void LocalTimeGoesRoundOnceAMarsDayAndIsEastOfThePrimeMeridianLater()
    {
        double jd = AstroTime.ToJulianDayTT(Utc(2021, 4, 1));
        double h = MissionFacts.LocalMeanSolarHours(10, jd);
        Assert.Equal(h, MissionFacts.LocalMeanSolarHours(10, jd + 88_775.244 / 86400), 1e-4);
        Assert.Equal((h + 90 / 15.0) % 24, MissionFacts.LocalMeanSolarHours(100, jd), 1e-9);
        Assert.InRange(MissionFacts.LocalMeanSolarHours(-30, jd), 0, 24);
    }

    /// <summary>Tianwen-1 is as near Mars and as low in the minutes before its gap, three months before it lands: that is not a descent.</summary>
    [Fact]
    public void TheMinutesBeforeTianwensGapAreNotADescent()
    {
        var m = Get("tianwen-1");
        var orbit = m.Events.Single(e => e.Name == "Orbit around Mars").Utc;
        foreach (var utc in new[] { Utc(2021, 2, 10, 11).AddMinutes(51), orbit, orbit.AddMinutes(5), orbit.AddMinutes(7.9) })
        {
            var facts = At(m, utc);
            Assert.Equal(MissionFactsKind.Flying, facts.Kind);
            Assert.Contains(facts.Rows, r => r.Label == "Distance to Mars");
            Assert.DoesNotContain(facts.Rows, r => r.Label.Contains("landing place"));
        }
    }

    /// <summary>The label's own sentence, "worked out from the known dates and gravity", is not true of a descent. Each calculated part says how it was made.</summary>
    [Fact]
    public void ACalculatedDescentSaysHowItWasWorkedOut()
    {
        const string coasting = "Worked out from one position and gravity, not tracked.";
        const string flightData = "Height and speed are read from China's published flight data; the positions are worked out from them, not tracked.";
        const string straight = "A straight line to the landing place from where its sensors' record ends, slowing down as under a parachute; not measured.";
        string Accuracy(string id, DateTime utc)
        {
            var facts = At(Get(id), utc);
            Assert.Equal((MissionFactsKind.Descending, PathLabel.Calculated), (facts.Kind, facts.Label));
            return Value(facts.Rows, "Accuracy");
        }

        var tianwen = Get("tianwen-1");
        var entry = tianwen.Events.Single(e => e.Name == "Entering the atmosphere").Utc;
        Assert.Equal(coasting, Accuracy("tianwen-1", entry.AddSeconds(-60)));
        foreach (var utc in new[] { entry, entry.AddSeconds(60), tianwen.Landing!.TouchdownUtc.AddSeconds(-1) }) Assert.Equal(flightData, Accuracy("tianwen-1", utc));

        Assert.Equal(coasting, Accuracy("pathfinder", Utc(1997, 7, 4, 16).AddMinutes(51).AddSeconds(20)));
        foreach (int before in new[] { 120, 1 }) Assert.Equal(straight, Accuracy("pathfinder", Get("pathfinder").Landing!.TouchdownUtc.AddSeconds(-before)));
        Assert.Contains("descent from China's published flight data", tianwen.Source);

        // Far from the ground too, Tianwen-1's calculated parts start from a position it radioed. Pathfinder's first two months start from the launch.
        foreach (var utc in new[] { Utc(2021, 2, 5, 6), Utc(2021, 2, 8), Utc(2021, 2, 10, 11), Utc(2021, 5, 14, 22).AddMinutes(20) })
        {
            var facts = At(tianwen, utc);
            Assert.Equal((MissionFactsKind.Flying, PathLabel.Calculated), (facts.Kind, facts.Label));
            Assert.Equal(coasting + " " + tianwen.AccuracyNote, Value(facts.Rows, "Accuracy"));
        }
        Assert.StartsWith("Worked out from the known dates and gravity", PathLabel.Calculated.Accuracy());
    }

    /// <summary>A calculated descent is good to about 1 km, so from 100 km up, with no upper limit, the height and the distance have three figures: "About 125 km" stands beside a message that says 125 km, and not "About 130 km", and "About 3,220 km", not "3,215". Below that, whole kilometers. Starts 1,000 km up.</summary>
    [Fact]
    public void ACalculatedDescentHasThreeFiguresAboveAHundredKm()
    {
        int above = 0, below = 0, high = 0;
        foreach (var m in MissionCatalog.All.Where(m => m.LandsFarFromHome() && m.Landing is { BodyFixedKm: null }))
            for (var utc = m.Events.Single(e => e.Name == "Entering the atmosphere").Utc.AddMinutes(-30); utc < m.Landing!.TouchdownUtc; utc = utc.AddSeconds(utc < m.Events.Single(e => e.Name == "Entering the atmosphere").Utc ? 20 : 2))
            {
                var facts = At(m, utc);
                if (facts.Kind != MissionFactsKind.Descending || facts.Label == PathLabel.Tracked) continue;
                foreach (var (label, km) in new[] { ("Height above the landing place", facts.Nearest.HeightKm), ("Distance to the landing place", facts.SiteKm) })
                {
                    string shown = Value(facts.Rows, label), whole = "About " + Math.Round(km).ToString("N0", CultureInfo.InvariantCulture) + " km";
                    double step = km >= 100 ? Math.Pow(10, Math.Floor(Math.Log10(km)) - 2) : 1;
                    string threeFigures = "About " + (Math.Round(km / step, MidpointRounding.AwayFromZero) * step).ToString("N0", CultureInfo.InvariantCulture) + " km";
                    if (km >= 100) { Assert.Equal(threeFigures, shown); above++; if (km >= 1000) high++; }
                    else if (km is >= 10 and < 99.5) { Assert.Equal(whole, shown); below++; }
                }
            }
        Assert.True(above > 50 && below > 50 && high > 10, $"{above}, {below}, {high}");
    }

    [Fact]
    public void ACalculatedHeightHasNoFalseDecimals()
    {
        foreach (var id in new[] { "tianwen-1", "pathfinder" })
        {
            var m = Get(id);
            for (var utc = m.Landing!.TouchdownUtc.AddMinutes(-9); utc < m.Landing.TouchdownUtc; utc = utc.AddSeconds(3))
            {
                var facts = At(m, utc);
                if (facts.Kind != MissionFactsKind.Descending || facts.Label == PathLabel.Tracked) continue;
                foreach (var label in new[] { "Height above the landing place", "Distance to the landing place" })
                    Assert.DoesNotMatch("^About [0-9,]+\\.0 ", Value(facts.Rows, label));
            }
        }
    }

    // ------------------------------------------------------------------ at Saturn and on Titan

    /// <summary>At Cassini's first close pass of Titan (Ta) the nearest body is the moon, 1,174 km below, and the planet is given too.</summary>
    [Fact]
    public void NearestBodyIsTitanAtTa()
    {
        var utc = new DateTime(2004, 10, 26, 15, 30, 0, DateTimeKind.Utc);
        var facts = MissionFacts.At(Spacecraft.For(TwoCraftMission.Cassini, System), System, utc)!;
        output.WriteLine($"{facts.NearestBody.Body.Name} {facts.NearestBody.HeightKm:N1} km; planet {facts.Nearest.Body.Name}");
        Assert.Equal("606", facts.NearestBody.Body.Id);
        Assert.InRange(facts.NearestBody.HeightKm, 1_174 - 12, 1_174 + 12);
        Assert.Equal("699", facts.Nearest.Body.Id);
        Assert.Same(facts.Moon, facts.NearestBody);
        Assert.Contains(("Nearest planet", "Saturn"), facts.Rows);
        Assert.Contains(("Nearest main moon", "Titan"), facts.Rows);

        // Far from every moon, the planet is the nearest body.
        var cruise = MissionFacts.At(Spacecraft.For(TwoCraftMission.Cassini, System), System, new DateTime(2002, 6, 1, 0, 0, 0, DateTimeKind.Utc))!;
        Assert.Same(cruise.Nearest, cruise.NearestBody);
    }

    /// <summary>
    /// Huygens coming down and on the ground: the body is Titan, a moon, with its planet; the sentence on the source names Titan; the local time is the
    /// Sun's place in Titan's sky, in 24 hours of a Titan day.
    /// </summary>
    [Fact]
    public void HuygensFactsAreAboutTitan()
    {
        var craft = Spacecraft.For(TwoCraftMission.Huygens, System);
        var down = MissionFacts.At(craft, System, new DateTime(2005, 1, 14, 10, 30, 0, DateTimeKind.Utc))!;
        foreach (var (label, value) in down.Rows) output.WriteLine($"{label}: {value}");
        Assert.Equal(MissionFactsKind.Descending, down.Kind);
        Assert.Equal(LandingSites.Huygens, down.Site);
        Assert.Equal(("Nearest moon", "Titan, a moon of Saturn"), down.Rows[0]);
        Assert.Equal("Height above the landing place", down.Rows[1].Label);
        Assert.Contains(down.Rows, r => r.Label == "Accuracy" && r.Value.StartsWith("Radio tracking as far as Titan, ", StringComparison.Ordinal));
        Assert.DoesNotContain(down.Rows, r => r.Value.Contains("Mars", StringComparison.Ordinal) || r.Value.Contains("planet", StringComparison.Ordinal));

        // 1,600 km up it is not coming down yet; 1,400 km up it is (Titan's thick air begins about 1,270 km up).
        Assert.Equal(MissionFactsKind.Flying, MissionFacts.At(craft, System, HeightCrossing(craft, 1_600))!.Kind);
        Assert.Equal(MissionFactsKind.Descending, MissionFacts.At(craft, System, HeightCrossing(craft, 1_400))!.Kind);

        foreach (var utc in new[] { LandingSites.Huygens.TouchdownUtc, new DateTime(2005, 1, 20, 0, 0, 0, DateTimeKind.Utc), new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc) })
        {
            var ground = MissionFacts.At(craft, System, utc)!;
            Assert.Equal(MissionFactsKind.OnTheGround, ground.Kind);
            Assert.Equal("606", ground.Nearest.Body.Id);
            var sun = BodySubPoints.SubSolarPoint(jd => System.PositionAt("606", jd), AstroCore.Bodies.BodyRotations.Titan, utc);
            double expected = ((12 + (LandingSites.Huygens.EastLongitudeDeg - sun.LongitudeDeg) / 15) % 24 + 24) % 24;
            output.WriteLine($"{utc:u}: {ground.LocalHours:F3} h on Titan; Sun over {sun.LatitudeDeg:F1}, {sun.LongitudeDeg:F1}");
            Assert.Equal(expected, ground.LocalHours, 0.01);
            Assert.Equal(("Where", "Landed on Titan, a moon of Saturn"), ground.Rows[0]); // the plan's words (Task 5)
            var time = ground.Rows.Single(r => r.Label == "Local time there (a Titan day is 16 Earth days)").Value;
            Assert.EndsWith(", by the Sun, a Titan day in 24 hours", time);
            Assert.Contains(ground.Rows, r => r.Label == "Accuracy" && r.Value.Contains("it turns with Titan.", StringComparison.Ordinal));
        }

        // A quarter of a Titan day later, the Sun has moved six Titan hours.
        var start = new DateTime(2005, 1, 20, 0, 0, 0, DateTimeKind.Utc);
        double later = MissionFacts.At(craft, System, start.AddSeconds(GroundFacts.For("606").SolarDaySeconds / 4))!.LocalHours;
        Assert.Equal(6, ((later - MissionFacts.At(craft, System, start)!.LocalHours) % 24 + 24) % 24, 0.05);
    }

    /// <summary>
    /// The app's Moon is a smooth ball of the average radius, and the real landing places are up to 6 km below that. So the row says what its height counts from: Chang'e 3's descent began 14.8 km
    /// above the ground of its landing place, as its message says, and that is 12.2 km above the average surface (SS-024).
    /// </summary>
    [Fact]
    public void OnTheMoonTheHeightSaysWhatItCountsFrom()
    {
        int landers = 0;
        foreach (var m in MissionCatalog.All)
            foreach (var craft in m.Craft.Where(c => c.Landing?.BodyId == "301"))
            {
                landers++;
                var down = MissionFacts.At(Spacecraft.For(craft, System), System, craft.Landing!.TouchdownUtc.AddMinutes(-3))!.Rows;
                Assert.Equal(["Nearest moon", "Height above the Moon's average surface", "Distance to the landing place"], down.Take(3).Select(r => r.Label));
            }
        Assert.Equal(11, landers);
        var change3 = MissionCatalog.All.Single(m => m.Id == "change3");
        Assert.Matches("^(About )?12(\\.\\d)? km$", Value(At(change3, change3.Events.Single(e => e.Name == "The way down").Utc).Rows, "Height above the Moon's average surface"));
    }

    /// <summary>
    /// Passing an asteroid that the missions go to, the facts name it and it is the nearest body: from a million km in, and only where JPL has it. The planets'
    /// rows stay. With a moon beside it too, the nearest of them all counts. Made up: a craft that passes Gaspra's track at 1,600 km from its center.
    /// </summary>
    [Fact]
    public void TheNearestBodyCanBeAnAsteroid()
    {
        double Jd(int year, int month, int day) => AstroTime.ToJulianDayUtc(Utc(year, month, day));
        double start = Jd(1949, 1, 1), end = Jd(2051, 1, 1), pass = AstroTime.ToJulianDayTT(Utc(1991, 10, 29, 22)), day = 1;
        var place = new Vector3d(2.2, 0.3, 0.1) * AuKm;
        var gaspra = new PathTrack([new(start, end, PathLabel.Calculated, "10", [place.X, place.Y, place.Z])]);
        // It goes by at 8 km/s: 691,200 km a day, 1,600 km to the side.
        Vector3d Flight(double jd) => place + new Vector3d((jd - pass) * 691_200, 1_600, 0);
        var track = new PathTrack([MadeUpTracks.Piece(pass - 5 * day, pass + 5 * day, PathLabel.Tracked, "10", Flight, degree: 2)]);

        var system = MajorBodyCatalog.CreateSkeleton();
        var own = KeplerOrbit.FromMeanAnomaly(2.21, 0.17, 4.1, 253, 130, 113, 2461200.5);
        Asteroid Rock(string id, AstroCore.Orbits.IOrbitModel orbit) => new(id, "951 Gaspra", 6.1, orbit, 11.49, "MBA", false);
        MissionFacts Facts(DateTime utc) => MissionFacts.At(new Spacecraft("-77", "Made up", track, system.PositionAt), system, utc)!;
        system.ReplaceSmallBodies([Rock("20000951", new FlybyMoonOrbit(gaspra, own, 365))]);

        var near = Facts(Utc(1991, 10, 29, 22));
        Assert.Equal("951 Gaspra", near.NearestBody.Body.Name);
        Assert.Equal((MissionFactsKind.Flying, "Earth"), (near.Kind, near.Nearest.Body.Name));
        Assert.InRange(near.Asteroid!.HeightKm, 1_600 - 10.8, 1_600 - 4); // above the nearest place of its shape, which is 4 to 11 km from its middle
        string shown = near.Asteroid.HeightKm.ToString("N0", CultureInfo.InvariantCulture);
        Assert.Equal(8.0, near.Asteroid.Speed, 0.01);
        Assert.Equal("951 Gaspra", Value(near.Rows, "Asteroid nearby"));
        Assert.Equal($"{shown} km above the surface", Value(near.Rows, "Distance to 951 Gaspra"));
        Assert.Equal("8.0 km/s", Value(near.Rows, "Speed relative to 951 Gaspra"));
        Assert.Equal("Earth", Value(near.Rows, "Nearest planet"));
        Assert.Equal(near.Rows.Count, near.Rows.Select(r => r.Label).Distinct().Count());

        Assert.NotNull(Facts(Utc(1991, 10, 28, 12)).Asteroid); // 980,000 km
        var far = Facts(Utc(1991, 10, 28, 10)); // 1,040,000 km
        Assert.Null(far.Asteroid);
        Assert.Equal("Earth", far.NearestBody.Body.Name);
        Assert.DoesNotContain(far.Rows, r => r.Label.Contains("steroid"));

        // Not another asteroid, though it is at the same place, nor one that is only on the app's own orbit.
        system.ReplaceSmallBodies([Rock("20000952", new FlybyMoonOrbit(gaspra, own, 365))]);
        Assert.Null(Facts(Utc(1991, 10, 29, 22)).Asteroid);
        system.ReplaceSmallBodies([Rock("20000951", own)]);
        Assert.Null(Facts(Utc(1991, 10, 29, 22)).Asteroid);
    }

    /// <summary>The date on the way down at which Huygens is this high above Titan.</summary>
    private static DateTime HeightCrossing(Spacecraft craft, double km)
    {
        var titan = System.MajorBodies.Single(b => b.Id == "606");
        DateTime low = new(2005, 1, 14, 8, 0, 0, DateTimeKind.Utc), high = LandingSites.Huygens.TouchdownUtc;
        double Height(DateTime utc) => SurfaceHeight.Km(titan, craft.PositionAt(AstroTime.ToJulianDayTT(utc)), utc);
        while ((high - low).TotalSeconds > 1)
        {
            var middle = low + (high - low) / 2;
            if (Height(middle) > km) low = middle;
            else high = middle;
        }
        return low;
    }
}
