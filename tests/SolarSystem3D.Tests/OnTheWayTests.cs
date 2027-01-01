using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>Europa Clipper, JUICE, Lucy, Psyche, DART and Hera, and Giotto: their paths, those of the first six from JPL Horizons, the worlds that they pass, and where the tracking ends and the forecast begins.</summary>
public class OnTheWayTests(ITestOutputHelper output)
{
    private static Mission Mission(string id) => MissionCatalog.All.Single(m => m.Id == id);

    [Theory]
    [InlineData("clipper")]
    [InlineData("juice")]
    [InlineData("lucy")]
    [InlineData("psyche")]
    [InlineData("dart")]
    [InlineData("hera")]
    [InlineData("giotto")]
    public void ThePathsMatchTheirSources(string id) => PathsMatch(id, output, 0.1);

    /// <summary>Heights above a planet or moon, as published or, for a pass still to come, as in JPL's forecast of December 2026.</summary>
    [Theory]
    [InlineData("europa-clipper", "Mars", 884, null)]
    [InlineData("europa-clipper", "Earth", 3_228, 6_378.14)]
    [InlineData("juice", "The Moon", 750, null)]
    [InlineData("juice", "Earth", 6_840, 6_378.14)]
    [InlineData("juice", "Venus", 5_088, null)]
    [InlineData("juice", "Earth again", 8_640, 6_378.14)]
    [InlineData("juice", "Earth, the third time", 4_633, 6_378.14)]
    [InlineData("lucy", "Earth", 360, null)]
    [InlineData("lucy", "Earth again", 356.4, 6_378.14)]
    [InlineData("lucy", "Earth, the third time", 721, 6_378.14)]
    [InlineData("psyche", "Mars", 4_609, null)]
    [InlineData("hera", "Mars", 5_670, null)]
    [InlineData("giotto", "Earth", 22_730, 6_378.14)]
    public void PlanetsArePassedAsPublished(string id, string name, double km, double? above) => output.WriteLine($"{ClosestApproach(Mission(id), name, km, true, above):F1} km");

    /// <summary>Distances from the center of a small world.</summary>
    [Theory]
    [InlineData("lucy", "Dinkinesh", 430.6)]
    [InlineData("lucy", "Donaldjohanson", 961.4)]
    [InlineData("lucy", "Eurybates", 750)]
    [InlineData("lucy", "Polymele", 434)]
    [InlineData("lucy", "Leucus", 540)]
    [InlineData("lucy", "Orus", 750)]
    [InlineData("lucy", "Patroclus and Menoetius", 1_272)]
    [InlineData("dart", "LICIACube flies past", 58)]
    [InlineData("giotto", "Halley's Comet", 596)]
    [InlineData("giotto", "Comet Grigg-Skjellerup", 200)]
    public void AsteroidsArePassedAsPublished(string id, string name, double km) => output.WriteLine($"{ClosestApproach(Mission(id), name, km, false):F1} km");

    /// <summary>The solid path ends and the dashed one begins at the event "Last tracking".</summary>
    [Theory]
    [InlineData("europa-clipper")]
    [InlineData("juice")]
    [InlineData("lucy")]
    [InlineData("psyche")]
    public void TheForecastBeginsAtTheLastTracking(string id)
    {
        var m = Mission(id);
        double jd = AstroTime.ToJulianDayTT(m.Events.Single(e => e.Name == "Last tracking").Utc);
        var track = PathData.Default.Track(m.NaifId);
        Assert.Equal((PathLabel.Tracked, PathLabel.Predicted), (track.LabelAt(jd - 0.01), track.LabelAt(jd + 0.01)));
        Assert.All(track.Pieces, p => Assert.Equal(p.Label == PathLabel.Predicted, p.Start > jd - 0.01));
    }

    /// <summary>
    /// The plan's passes of Europa and Ganymede: each event is in the minute of the least distance, and as high above the app's moon as its message says. Moons are drawn where the app's own orbits have
    /// them, except near a pass, where they are on the plan's track.
    /// </summary>
    [Theory]
    [InlineData("Ganymede", "501", 203)]
    [InlineData("First pass of Europa", "502", 631)]
    [InlineData("Europa from near", "502", 50)]
    [InlineData("Lowest over Europa", "502", 24)]
    [InlineData("The other side of Europa", "502", 91)]
    public void ClipperPassesTheMoonsAsPlanned(string name, string moon, double upKm)
    {
        var m = Mission("europa-clipper");
        var utc = m.Events.Single(e => e.Name == name).Utc;
        var craft = Spacecraft.For(m.Main, Sky);
        var world = Sky.Body(name == "Ganymede" ? "503" : moon);
        double Up(double seconds) => AstroTime.ToJulianDayTT(utc.AddSeconds(seconds)) is var jd ? (craft.PositionAt(jd) - craft.BodyPositionAt(world.Id, jd)).Length * AuKm - world.RadiusKm : 0;
        var (when, least) = Enumerable.Range(-300, 601).Select(k => (k, Up(k))).MinBy(x => x.Item2);
        output.WriteLine($"{least:F1} km, {when} s from the event");
        Assert.InRange(when, -60, 60);
        Assert.InRange(least, upKm - 3, upKm + 3);
    }

    /// <summary>None of the plan's passes of Europa is lower than the event says, and there are 53 of them.</summary>
    [Fact]
    public void ClipperComesToEuropaFiftyThreeTimes()
    {
        var m = Mission("europa-clipper");
        var craft = Spacecraft.For(m.Main, Sky);
        var europa = Sky.Body("502");
        double Up(double jd) => (craft.PositionAt(jd) - craft.BodyPositionAt("502", jd)).Length * AuKm - europa.RadiusKm;
        const double step = 10 / 1440.0;
        var near = new List<double>();
        double before = double.MaxValue, last = double.MaxValue;
        for (double jd = AstroTime.ToJulianDayTT(Utc("2031-03-01")); jd < craft.Track.EndJd; jd += step)
        {
            double now = Up(jd);
            if (last < before && last <= now && last < 12_000) near.Add(Enumerable.Range(-600, 1201).Min(k => Up(jd - step + k / 86_400.0)));
            (before, last) = (last, now);
        }
        var (passes, low) = (near.Count, near.Min());
        output.WriteLine($"{passes} passes, the lowest {low:F1} km up");
        Assert.Equal(53, passes);
        Assert.InRange(low, 23, 25);
    }

    /// <summary>
    /// JPL's last solution for DART comes in 1.3 degrees beside the one before, as no craft can turn. Here it flies straight on: in the last five minutes it is never off a line by more than a few meters,
    /// and LICIACube, which it had let go, flies beside it in the same direction.
    /// </summary>
    [Fact]
    public void DartFliesStraightAtDimorphos()
    {
        var m = Mission("dart");
        double end = AstroTime.ToJulianDayTT(Utc("2022-09-26T23:14:24"));
        Vector3d At(int craft, double seconds) => PathData.Default.Track(craft).RelativeAt(end + seconds / 86_400) * AuKm;
        var (from, to) = (At(m.NaifId, -300), At(m.NaifId, 0));
        var way = (to - from).Normalized();
        for (int s = -299; s < 0; s++)
        {
            var at = At(m.NaifId, s) - from;
            Assert.InRange((at - way * Vector3d.Dot(at, way)).Length, 0, 0.005);
        }
        var other = (At(-210, 0) - At(-210, -300)).Normalized();
        Assert.InRange(Math.Acos(Math.Min(1, Vector3d.Dot(way, other))) * 180 / Math.PI, 0, 0.05);
    }

    /// <summary>DART meets the ground of Dimorphos in the second of the impact, and LICIACube flies on.</summary>
    [Fact]
    public void DartHitsDimorphos()
    {
        var m = Mission("dart");
        var utc = m.Events.Single(e => e.Name == "Impact").Utc;
        var dart = Spacecraft.For(m.Main, Sky);
        double Up(double seconds) => 1000 * SurfaceHeight.Km(Sky.Body("120065803"), dart.PositionAt(AstroTime.ToJulianDayTT(utc.AddSeconds(seconds))), utc.AddSeconds(seconds));
        output.WriteLine($"{Up(-10):F0} m, {Up(-1):F0} m, {Up(0):F0} m above Dimorphos");
        Assert.InRange(Up(0), -80, 1_500);
        Assert.InRange(Up(-10), 55_000, 65_000);
        Assert.InRange(Up(-1) - Up(0), 5_900, 6_300);
    }

    /// <summary>Hera's weeks beside the pair, without a leap, and never inside one of the two.</summary>
    [Fact]
    public void HeraStaysBesideThePair()
    {
        var hera = Spacecraft.For(Mission("hera").Main, Sky);
        double low = double.MaxValue, fast = 0;
        for (var utc = Utc("2026-11-04"); utc < Utc("2027-01-12 23:00"); utc = utc.AddHours(1))
        {
            Vector3d At(DateTime t) => AstroTime.ToJulianDayTT(t) is var jd ? (hera.PositionAt(jd) - Sky.Body("20065803").PositionAt(jd)) * AuKm : default;
            low = Math.Min(low, At(utc).Length);
            fast = Math.Max(fast, (At(utc.AddMinutes(1)) - At(utc)).Length / 60);
            Assert.InRange(At(utc).Length, 8, 60);
        }
        output.WriteLine($"lowest {low:F1} km, fastest {1000 * fast:F2} m/s");
        Assert.InRange(1000 * fast, 0, 1);
    }

    /// <summary>The craft Psyche's forecast ends near the asteroid: the distance in the message is the path's.</summary>
    [Fact]
    public void PsychesForecastEndsNearTheAsteroid()
    {
        var e = Mission("psyche").Events.Single(x => x.Name == "Near Psyche");
        double jd = AstroTime.ToJulianDayTT(e.Utc), km = (Spacecraft.For(Mission("psyche").Main, Sky).PositionAt(jd) - Sky.Body("20000016").PositionAt(jd)).Length * AuKm;
        output.WriteLine($"{km:N0} km");
        Assert.InRange(km, 35_000, 45_000);
        Assert.Contains("some 40,000 km from the asteroid", e.Message);
    }

    /// <summary>
    /// From Halley's Comet to Earth, Giotto flew the same orbit five times. Seen from afar those lines lie on each other, and only a tracked path may look solid: so the dashes
    /// lie on each other too, and the gaps between them stay open.
    /// </summary>
    [Theory]
    [InlineData(3)]
    [InlineData(6.3)]
    [InlineData(20)]
    public void TheDashesOfTheSameOrbitLieOnEachOther(double eyeAu)
    {
        const int Parts = 3_600;
        var track = PathData.Default.Track(Mission("giotto").NaifId);
        double from = AstroTime.ToJulianDayTT(new DateTime(1986, 4, 1, 0, 0, 0, DateTimeKind.Utc)), to = AstroTime.ToJulianDayTT(new DateTime(1990, 6, 1, 0, 0, 0, DateTimeKind.Utc));
        var view = new PathView(new Vector3d(0.3, -0.6, 0.74) * eyeAu, 1_400);
        var (past, future, _) = PathLines.BuildDated(track, PathLines.SunId, to + 400, track.StartJd, track.EndJd, (id, jd) => Sky.Body(id).PositionAt(jd), view);
        var covered = new bool[Parts];
        int dashes = 0;
        for (int k = 0; k + 1 < past.Count; k += 2)
        {
            if (past[k].Jd < from || past[k + 1].Jd > to) continue;
            dashes++;
            double start = Turn(past[k].At), length = Math.IEEERemainder(Turn(past[k + 1].At) - start, 1);
            for (int n = (int)Math.Ceiling(start * Parts); n <= (start + length) * Parts; n++) covered[(n % Parts + Parts) % Parts] = true;
        }
        double share = covered.Count(c => c) / (double)Parts;
        output.WriteLine($"from {eyeAu} AU: {dashes} pieces, {share:P0} of the way around is covered");
        Assert.InRange(share, 0.3, 0.7);
        static double Turn(Vector3d at) => Math.Atan2(at.Y, at.X) / (2 * Math.PI);
    }

    /// <summary>Deimos has JPL's place on these days. JPL Horizons, asked once a minute, has 400.8 and 394.6 km at 12:09:51 and 12:10:51, at 8.8 km/s: 296 km between them. ESA's forecast was some 300.</summary>
    [Fact]
    public void HeraPassesDeimos()
    {
        var m = Mission("hera");
        var craft = Spacecraft.For(m.Main, Sky);
        var deimos = Sky.Body("402");
        var e = m.Events.Single(e => e.Name == "Deimos");
        double Km(DateTime utc) => (craft.PositionAt(AstroTime.ToJulianDayTT(utc)) - deimos.PositionAt(AstroTime.ToJulianDayTT(utc))).Length * AuKm;
        var nearest = Enumerable.Range(-600, 1_201).Select(s => e.Utc.AddSeconds(s)).MinBy(Km);
        output.WriteLine($"{Km(e.Utc):F0} km at the event; nearest {Km(nearest):F0} km at {nearest:HH:mm:ss}");
        Assert.InRange(Km(nearest), 294, 299);
        Assert.InRange(Math.Abs((nearest - e.Utc).TotalSeconds), 0, 1);
    }
}
