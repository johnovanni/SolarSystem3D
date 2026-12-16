using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.Tests;

/// <summary>What the panel says about the spacecraft.</summary>
public class MissionFactsTests
{
    private const double AuKm = 149_597_870.7;
    private static readonly Mission Voyager1 = MissionCatalog.All[0], Voyager2 = MissionCatalog.All[1];

    /// <summary>The bodies are never moved to the dates asked for: the facts must not depend on that.</summary>
    private static readonly SolarSystem System = new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D.no-such-folder"))).Create(out _);

    private static DateTime Utc(int year, int month, int day, int hour = 0) => new(year, month, day, hour, 0, 0, DateTimeKind.Utc);

    private static MissionFacts At(Mission m, DateTime utc) => MissionFacts.At(Spacecraft.For(m, System), System, utc)!;

    private static DateTime Event(Mission m, string name) => m.Events.Single(e => e.Name == name).Utc;

    /// <summary>The planet and the nearest of its main moons, side by side: at both Jupiter events a moon is nearer than Jupiter.</summary>
    [Fact]
    public void AtEachFlybyTheBodyPassedIsNamed()
    {
        foreach (var m in MissionCatalog.All)
            foreach (var e in m.Events.Where(e => e.LookAtBodyId is not null))
            {
                var facts = At(m, e.Utc);
                Assert.Contains(e.LookAtBodyId, new[] { facts.Nearest.Body.Id, facts.Moon?.Body.Id });
                Assert.True(facts.Nearest.Body is Planet);
                Assert.Same(facts.Nearest.Body, facts.Moon!.Body.Parent);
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
        var below = globe.Rotation.ToBodyFixed(Spacecraft.For(MissionCatalog.All[mission], System).PositionAt(jd) - moon.PositionAt(jd), utc);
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
        var m = MissionCatalog.All[mission];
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
        foreach (var m in MissionCatalog.All)
            for (var utc = m.Events[0].Utc.AddDays(5); utc.Year < 2050; utc = utc.AddDays(20))
            {
                var facts = At(m, utc);
                bool passing = PathData.Default.Track(m.NaifId).CenterIdAt(AstroTime.ToJulianDayTT(utc)) == facts.Nearest.Body.Id;
                if (passing) Assert.NotNull(facts.Moon);
                else Assert.True(facts.Moon is null || facts.Moon.Body.Name == "Moon" || utc.Year is 1979 or 1980 or 1981 or 1986 or 1989);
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
            var craft = Spacecraft.For(m, moved);
            for (var utc = m.Events[0].Utc.AddDays(1); utc.Year < 2050; utc = utc.AddDays(31))
            {
                moved.Update(AstroTime.ToJulianDayTT(utc));
                craft.UpdatePosition(moved.JulianDateTT);
                var nearest = all.MinBy(b => (b.Position - craft.Position).Length)!;
                var facts = At(m, utc);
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
        var m = MissionCatalog.All[mission];
        var near = Event(m, name);
        var track = PathData.Default.Track(m.NaifId);
        double CenterKm(DateTime t) => track.RelativeAt(AstroTime.ToJulianDayTT(t)).Length * AuKm;
        var planet = System.MajorBodies.Single(b => b.Id == m.Events.Single(e => e.Name == name).LookAtBodyId);
        double Speed(DateTime t) => MissionFacts.SpeedRelativeTo(Spacecraft.For(m, System), planet, t);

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
        Assert.InRange(At(MissionCatalog.All[mission], Utc(2026, 1, 1)).SunSpeed * 365.25 * 86400 / kmAYear, 0.95, 1.05);

    [Fact]
    public void TheFirstAndLastMomentOfThePathHaveFactsAndOutsideItThereAreNone()
    {
        foreach (var m in MissionCatalog.All)
        {
            var first = At(m, m.Events[0].Utc);
            Assert.Equal("Earth", first.Nearest.Body.Name);
            Assert.InRange(first.Nearest.Speed, 14, 15);
            Assert.InRange(At(m, MissionPace.PathEnd.AddMinutes(-2)).SunSpeed, 14, 18);
            var craft = Spacecraft.For(m, System);
            Assert.Null(MissionFacts.At(craft, System, m.LaunchUtc));
            Assert.Null(MissionFacts.At(craft, System, MissionPace.PathEnd.AddDays(1)));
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
                var labels = At(m, utc).Rows.Select(r => r.Label).ToList();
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
}
