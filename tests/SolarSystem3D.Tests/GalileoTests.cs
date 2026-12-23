using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using AstroCore.Astronomy;
using AstroCore.Bodies;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>
/// Galileo and its probe: the paths against their sources (tools/missions/build_galileo_paths.py reference), the events and their texts, and a craft that sinks
/// into a planet with no ground.
/// </summary>
public class GalileoTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7, Second = 1 / 86_400.0;
    private const string Jupiter = "599", Gaspra = "20000951", Ida = "20000243";

    private static readonly SolarSystem Bodies =
        new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _);

    private static readonly JsonElement Reference =
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Missions", "galileo-reference.json"))).RootElement;

    private static Mission M => MissionCatalog.All.Single(m => m.Id == "galileo");
    private static MissionCraft Galileo => M.CraftFor("galileo");
    private static MissionCraft Probe => M.CraftFor("galileo-probe");
    private static MissionEvent E(string name) => M.Events.Single(e => e.Name == name);
    private static PathTrack Track(int id) => PathData.Default.Track(id);

    private static DateTime Utc(string date) =>
        DateTime.Parse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    private static double Tt(DateTime utc) => AstroTime.ToJulianDayTT(utc);

    private static DateTime UtcOf(double jdTT)
    {
        var utc = AstroTime.FromJulianDayUtc(jdTT);
        return utc.AddSeconds(-AstroTime.TtMinusUtcSeconds(utc));
    }

    private static Vector3d At(MissionCraft craft, DateTime utc) => Spacecraft.For(craft, Bodies).PositionAt(Tt(utc));

    private static double DistanceKm(MissionCraft craft, string bodyId, DateTime utc) => (At(craft, utc) - Bodies.PositionAt(bodyId, Tt(utc))).Length * AuKm;

    private static double HeightKm(MissionCraft craft, string bodyId, DateTime utc) => SurfaceHeight.Km(Bodies.Body(bodyId), At(craft, utc), utc);

    private static MissionSession Session()
    {
        var session = new MissionSession();
        session.Start(M, () => new BeforeMission(Utc("2026-12-18"), false, false, "", null, null));
        return session;
    }

    private static (int Id, double Jd, Vector3d Km) Row(JsonElement r) => (r.GetProperty("id").GetInt32(), r.GetProperty("jdTdb").GetDouble(),
        new Vector3d(r.GetProperty("xKm").GetDouble(), r.GetProperty("yKm").GetDouble(), r.GetProperty("zKm").GetDouble()));

    // ------------------------------------------------------------------ the paths

    /// <summary>
    /// Both paths against NASA's files: within the limits of the fit (10 km in cruise, 1 km at Jupiter, 0.1 km near Earth, Venus and the asteroids), beyond the
    /// recorded moves. And Jupiter's moons and the two asteroids against JPL Horizons.
    /// </summary>
    [Fact]
    public void GalileoPathsMatchTheirSources()
    {
        var worst = new SortedDictionary<string, (int Count, double Off, double Beyond)>(StringComparer.Ordinal);
        foreach (var r in Reference.GetProperty("rows").EnumerateArray())
        {
            var (id, jd, km) = Row(r);
            string center = r.GetProperty("center").GetInt32().ToString(CultureInfo.InvariantCulture);
            var track = Track(id);
            Assert.Equal(center, track.CenterIdAt(jd));
            Assert.Equal(r.GetProperty("label").GetString(), track.LabelAt(jd).Text());
            double off = (track.RelativeAt(jd) * AuKm - km).Length, moved = r.GetProperty("movedKm").GetDouble(), limit = center switch { "10" => 10, Jupiter => 1, _ => 0.1 };
            Assert.True(Math.Abs(off - moved) <= 1.5 * limit, $"{id} at {jd}: {off:N3} km off, moved {moved:N3} km");
            // The plan's limits: 100 km within a million km of a body that is passed, 10,000 km in cruise.
            Assert.True(off < (center != "10" && km.Length < 1e6 ? 100 : 10_000), $"{id} at {jd}: {off:N1} km off");
            string group = $"{id} from {center}, {r.GetProperty("source").GetString()}";
            var (count, most, beyond) = worst.GetValueOrDefault(group);
            worst[group] = (count + 1, Math.Max(most, off), Math.Max(beyond, Math.Abs(off - moved)));
        }
        foreach (var (id, jd, km) in Reference.GetProperty("moons").EnumerateArray().Select(Row))
        {
            double off = (Track(id).RelativeAt(jd) * AuKm - km).Length;
            Assert.True(off < (id > 1000 ? 15 : 1.5), $"{id} at {jd}: {off:N3} km from Horizons");
        }
        foreach (var (group, (count, off, beyond)) in worst) output.WriteLine($"{group}: {count} dates, at most {off:N2} km off, {beyond:N2} km beyond the moves");
    }

    /// <summary>
    /// Solid to September 13, 2003, 13:58:56 UTC, where the navigation team's own file goes over to its forecast, and dashed for the last eight days. The probe is
    /// solid all the way.
    /// </summary>
    [Fact]
    public void GalileoIsSolidUntilItsForecast()
    {
        var track = Track(-77);
        var labels = track.Stretches.Select(s => s.Label).ToList();
        int dashed = labels.IndexOf(PathLabel.Predicted);
        Assert.All(labels.Take(dashed), l => Assert.Equal(PathLabel.Tracked, l));
        Assert.All(labels.Skip(dashed), l => Assert.Equal(PathLabel.Predicted, l));
        Assert.Equal(0, (UtcOf(track.Stretches[dashed].Start) - Utc("2003-09-13T13:58:55.816Z")).TotalSeconds, 0.01);
        Assert.Equal(0, (UtcOf(track.EndJd) - Utc("2003-09-21T18:57:00Z")).TotalSeconds, 0.01);
        Assert.Equal(new[] { "399", "10", "299", "10", "399", "10", Gaspra, "10", "399", "10", Ida, "10", Jupiter, Jupiter }, track.Stretches.Select(s => s.CenterId));
        Assert.All(Track(-344).Stretches, s => Assert.Equal(PathLabel.Tracked, s.Label));
        Assert.Equal(new[] { "10", Jupiter }, Track(-344).Stretches.Select(s => s.CenterId));
    }

    /// <summary>Where a piece ends and the next begins, with the planets, moons and asteroids of the app, neither craft jumps.</summary>
    [Fact]
    public void NeitherCraftJumpsWhereTheCenterChanges()
    {
        foreach (var craft in M.Craft)
        {
            var (track, ship) = (Track(craft.NaifId), Spacecraft.For(craft, Bodies));
            foreach (var (before, after) in track.Stretches.Zip(track.Stretches.Skip(1)))
            {
                Assert.Equal(before.End, after.Start);
                double h = 2 * Second;
                Vector3d a = ship.PositionAt(after.Start - 3 * h), b = ship.PositionAt(after.Start - h), c = ship.PositionAt(after.Start + h);
                double jump = (c - b - (b - a)).Length * AuKm; // beyond going on at the speed it had
                output.WriteLine($"{craft.Name}, {UtcOf(after.Start):u}, {before.CenterId} to {after.CenterId}: {jump:N3} km");
                Assert.True(jump < 5, $"{craft.Name} jumps {jump:N1} km at {UtcOf(after.Start):u}");
            }
        }
    }

    /// <summary>
    /// Every 10 seconds of the fall: the height is the one that the probe's sensors give (NASA's Planetary Data System), and the place over Jupiter that of the path
    /// worked out from its tracked entry, carried east by the wind that its signal showed; each within 1 km. In the 19 seconds between the sensors' two tables there
    /// is no height to compare with.
    /// </summary>
    [Fact]
    public void TheProbeIsWhereItsSensorsHadIt()
    {
        var track = Track(-344);
        double height = 0, place = 0, wind = 0;
        int heights = 0, rows = 0;
        foreach (var r in Reference.GetProperty("descents").EnumerateArray())
        {
            double jd = r.GetProperty("jdTdb").GetDouble();
            var utc = UtcOf(jd);
            rows++;
            if (r.GetProperty("sensorsKm").ValueKind != JsonValueKind.Null)
            {
                heights++;
                height = Math.Max(height, Math.Abs(HeightKm(Probe, Jupiter, utc) - r.GetProperty("sensorsKm").GetDouble()));
            }
            var at = BodyRotations.Jupiter.ToBodyFixed(track.RelativeAt(jd), utc);
            double north = (at.LatitudeDeg - r.GetProperty("latitudeDeg").GetDouble()) * Math.PI / 180 * 71_400;
            double east = ((at.LongitudeDeg + r.GetProperty("westLongitudeDeg").GetDouble() + 540) % 360 - 180) * Math.PI / 180 * 71_000;
            place = Math.Max(place, Math.Sqrt(north * north + east * east));
            Assert.True(r.GetProperty("windKm").GetDouble() >= wind); // it blows one way
            wind = r.GetProperty("windKm").GetDouble();
        }
        output.WriteLine($"{rows} rows, {heights} with a height: at most {height:N3} km off in height and {place:N3} km over Jupiter; the wind carried it {wind:N0} km");
        Assert.True(rows > 360 && heights >= rows - 2);
        Assert.True(height < 1, $"{height:N3} km");
        Assert.True(place < 1, $"{place:N3} km");
        Assert.InRange(wind, 500, 650);

        // The last place in the app is the end of that path.
        var (site, probe) = (LandingSites.GalileoProbe, Reference.GetProperty("probe"));
        Assert.Equal(probe.GetProperty("lastLatitudeDeg").GetDouble(), site.LatitudeDeg, 0.0006);
        Assert.Equal(360 - probe.GetProperty("lastWestLongitudeDeg").GetDouble(), site.EastLongitudeDeg, 0.0006);
        Assert.Equal(Utc(probe.GetProperty("lastDataUtc").GetString()!), site.TouchdownUtc, TimeSpan.FromMilliseconds(2));
        Assert.Equal(0, (UtcOf(track.EndJd) - site.TouchdownUtc).TotalSeconds, 0.005);
    }

    /// <summary>
    /// At the release the probe is beside Galileo, and at the entry its path goes on from the tracked coast into the fall without a step: less than 1 km each.
    /// </summary>
    [Fact]
    public void TheProbeDoesNotJumpAtReleaseOrEntry()
    {
        var (galileo, probe) = (Spacecraft.For(Galileo, Bodies), Spacecraft.For(Probe, Bodies));
        double start = Track(-344).StartJd;
        double apart = (probe.PositionAt(start) - galileo.PositionAt(start)).Length * AuKm;
        output.WriteLine($"The probe leaves Galileo {apart:N3} km from it, at {UtcOf(start):HH:mm:ss.fff}");
        Assert.True(apart < 1, $"{apart:N3} km");

        double entry = Tt(Utc(Reference.GetProperty("probe").GetProperty("entryUtc").GetString()!)), h = 0.5 * Second;
        Vector3d a = probe.PositionAt(entry - 3 * h), b = probe.PositionAt(entry - h), c = probe.PositionAt(entry + h);
        double step = (c - b - (b - a)).Length * AuKm;
        output.WriteLine($"At the entry it goes on within {step:N3} km");
        Assert.True(step < 1, $"{step:N3} km");
        Assert.Equal(450, HeightKm(Probe, Jupiter, UtcOf(entry)), 1.0);
    }

    // ------------------------------------------------------------------ the mission and its events

    [Fact]
    public void GalileoHasTwoCraftAndItsPlaceInTheList()
    {
        var outer = MissionCatalog.All.Where(m => m.Group == "Outer planets").Select(m => m.Id).ToList();
        Assert.Equal("galileo", outer[outer.IndexOf("cassini-huygens") - 1]);
        Assert.Equal("galileo", outer[outer.IndexOf("voyager-2") + 1]);
        Assert.Equal(("Galileo", "NASA", -77, Utc("1989-10-18 16:53Z")), (M.Name, M.Operator, M.NaifId, M.LaunchUtc));
        Assert.Same(Galileo, M.Main);
        Assert.Equal(("Galileo", -77, null as LandingSite, null as string), (Galileo.Name, Galileo.NaifId, Galileo.Landing, Galileo.CarriedById));
        Assert.Equal(("Galileo probe", -344, "galileo"), (Probe.Name, Probe.NaifId, Probe.CarriedById));
        Assert.False(Probe.Landing!.HasGround);
        Assert.Equal(Probe.Landing.TouchdownUtc, Probe.EndUtc);
        Assert.Equal((Utc("2003-09-21 18:57Z"), Utc("2003-09-21 18:57Z")), (Galileo.EndUtc, M.EndUtc));
        Assert.Equal("NASA, launched 1989", M.FlownBy);
        Assert.All(LandingSites.All.Append(LandingSites.Huygens), s => Assert.True(s.HasGround));
    }

    [Fact]
    public void GalileoHasItsEventsOnTheRightDates()
    {
        string Show(MissionEvent e) => $"{e.CraftId ?? "galileo"} | {e.Name} | {e.Utc:yyyy-MM-dd HH:mm:ss.f} | {e.DateText} | {e.LookAtBodyId ?? "-"} | {e.SlowedFor}";
        Assert.Equal(new[]
        {
            "galileo | Launch | 1989-10-19 01:29:00.0 | October 19, 1989 UTC | 399 | launch",
            "galileo | Venus | 1990-02-10 05:58:48.0 | February 10, 1990 UTC | 299 | Venus",
            "galileo | Earth | 1990-12-08 20:34:34.0 | December 8, 1990 UTC | 399 | Earth",
            "galileo | Gaspra | 1991-10-29 22:36:46.0 | October 29, 1991 UTC | 20000951 | Gaspra",
            "galileo | Earth again | 1992-12-08 15:09:25.0 | December 8, 1992 UTC | 399 | Earth",
            "galileo | Ida | 1993-08-28 16:52:05.0 | August 28, 1993 UTC | 20000243 | Ida",
            "galileo | Comet hits Jupiter | 1994-07-22 07:36:00.0 | July 22, 1994 UTC | 599 | the comet",
            "galileo-probe | Release | 1995-07-13 05:30:01.4 | July 13, 1995 UTC | 599 | the release",
            "galileo-probe | Entering the atmosphere | 1995-12-07 22:04:44.0 | December 7, 1995 UTC | 599 | entry into the atmosphere",
            "galileo-probe | Parachute | 1995-12-07 22:07:30.0 | December 7, 1995 UTC | 599 | the parachute",
            "galileo-probe | Last data | 1995-12-07 23:06:09.0 | December 7, 1995 UTC | 599 | the last data",
            "galileo | Arrival at Jupiter | 1995-12-08 00:27:00.0 | December 8, 1995 UTC | 599 | the burn into orbit",
            "galileo | Ganymede | 1996-06-27 06:29:07.0 | June 27, 1996 UTC | 503 | Ganymede",
            "galileo | Europa | 2000-01-03 17:59:43.0 | January 3, 2000 UTC | 502 | Europa",
            "galileo | Callisto | 2001-05-25 11:23:58.0 | May 25, 2001 UTC | 504 | Callisto",
            "galileo | Io | 2002-01-17 14:08:28.0 | January 17, 2002 UTC | 501 | Io",
            "galileo | Amalthea | 2002-11-05 06:18:40.0 | November 5, 2002 UTC | 505 | Amalthea",
            "galileo | The end | 2003-09-21 18:56:00.0 | September 21, 2003 UTC | 599 | the end",
        }, M.Events.Select(Show));
        var session = Session();
        Assert.All(M.Events, e => Assert.Equal(MissionState.Flying, session.StateAt(M.CraftFor(e.CraftId), e.Utc)));
    }

    /// <summary>
    /// Each closest approach in the app is the one in the files within 0.3 km from the center, and the event is within a second of it. It is within 1% of the first
    /// published figure, the navigation team's own, or for Amalthea within the uncertainty given with it, 11.7 km.
    /// </summary>
    [Fact]
    public void GalileosClosestApproachesMatchThePublished()
    {
        foreach (var r in Reference.GetProperty("events").EnumerateArray())
        {
            string body = r.GetProperty("body").GetInt32().ToString(CultureInfo.InvariantCulture), name = r.GetProperty("name").GetString()!;
            var near = Utc(r.GetProperty("utc").GetString()!);
            var closest = Enumerable.Range(-100, 201).Select(k => near.AddSeconds(0.1 * k)).MinBy(t => DistanceKm(Galileo, body, t));
            double km = DistanceKm(Galileo, body, closest);
            var first = r.GetProperty("published")[0];
            // The team's heights above the moons are counted from radii of their own, so those are compared from the center.
            double radius = first.GetProperty("aboveRadiusKm").ValueKind == JsonValueKind.Number ? first.GetProperty("aboveRadiusKm").GetDouble() : 0;
            double ours = first.GetProperty("isHeight").GetBoolean() && radius == 0 ? HeightKm(Galileo, body, closest) : km, theirs = first.GetProperty("km").GetDouble() + radius;
            output.WriteLine($"{name} {closest:yyyy-MM-dd HH:mm:ss.f}: {km:N2} km from the center, {HeightKm(Galileo, body, closest):N1} km up; compared {ours:N2} with {theirs:N2}");
            Assert.Equal(r.GetProperty("centerKm").GetDouble(), km, 0.3);
            Assert.True(Math.Abs(ours - theirs) < (body == "505" ? 11.7 : 0.01 * theirs), $"{name}: {ours:N1} and {theirs:N1} km");
            if (near.Date == Utc("1995-12-07Z").Date) continue; // Io on the day of the arrival has no event of its own
            Assert.Contains(M.Events, e => e.LookAtBodyId == body && (e.Utc - closest).Duration() < TimeSpan.FromSeconds(1));
        }
    }

    /// <summary>
    /// Every number in a message is worked out again from the path in the app, or is one of the published facts named here (GALILEO-CREDITS.md, "Event sources").
    /// </summary>
    [Fact]
    public void GalileosMessagesAgreeWithThePath()
    {
        var said = new Dictionary<string, List<string>>();
        void Says(string name, string text)
        {
            Assert.Contains(text, E(name).Message);
            (said.TryGetValue(name, out var list) ? list : said[name] = []).Add(text);
        }
        void Measures(string name, string text, double value, double within = 0.01)
        {
            Says(name, text);
            var number = Regex.Match(text, @"(\d[\d,]*(?:\.\d+)?)( million)?");
            double stated = double.Parse(number.Groups[1].Value, NumberStyles.Number, CultureInfo.InvariantCulture) * (number.Groups[2].Success ? 1e6 : 1);
            output.WriteLine($"{name}: \"{text}\", measured {value:N1}");
            Assert.InRange(stated / value, 1 - within, 1 + within);
        }
        Says("Launch", "October 18, at 16:53 UTC");
        Measures("Launch", "8.6 hours later", (UtcOf(Track(-77).StartJd) - M.LaunchUtc).TotalHours);
        foreach (var (name, km) in new[] { ("Venus", 16_100), ("Earth", 960), ("Earth again", 303), ("Ganymede", 838), ("Europa", 356), ("Callisto", 131), ("Io", 103), ("Amalthea", 169) })
        {
            var e = E(name);
            var closest = Enumerable.Range(-600, 1201).Select(k => e.Utc.AddSeconds(0.1 * k)).MinBy(t => DistanceKm(Galileo, e.LookAtBodyId!, t));
            double height = HeightKm(Galileo, e.LookAtBodyId!, closest), unit = height > 1_000 ? 100 : 1;
            Measures(name, string.Create(CultureInfo.InvariantCulture, $"about {km:N0} km"), height);
            Assert.Equal(km, Math.Round(height / unit) * unit); // three figures of the path's own height
            Assert.Equal(km, HeightKm(Galileo, e.LookAtBodyId!, e.Utc), Math.Max(1, 0.005 * km)); // and the facts beside the message have it too, at the event itself
        }
        Measures("Gaspra", "about 1,600 km from the center", DistanceKm(Galileo, Gaspra, E("Gaspra").Utc));
        Says("Gaspra", "18 km long");
        Measures("Ida", "about 2,390 km from the center", DistanceKm(Galileo, Ida, E("Ida").Utc));
        Measures("Comet hits Jupiter", "238 million km", DistanceKm(Galileo, Jupiter, E("Comet hits Jupiter").Utc));
        Says("Comet hits Jupiter", "Shoemaker–Levy 9");
        Measures("Release", "81.5 million km", DistanceKm(Probe, Jupiter, E("Release").Utc), 0.0007);
        Assert.Contains("coasts to Jupiter for five months", E("Release").Message);
        Assert.Equal(5, (E("Entering the atmosphere").Utc - E("Release").Utc).TotalDays / 30.4, 0.5);

        var (entry, opens, last) = (E("Entering the atmosphere").Utc, E("Parachute").Utc, E("Last data").Utc);
        Measures("Entering the atmosphere", "450 km", HeightKm(Probe, Jupiter, entry));
        Measures("Entering the atmosphere", "47 km/s", MissionFacts.SpeedOverTheGround(Spacecraft.For(Probe, Bodies), LandingSites.GalileoProbe, entry));
        Says("Entering the atmosphere", "228 times");
        Measures("Parachute", "23 km", HeightKm(Probe, Jupiter, opens), 0.02);
        Says("Parachute", "53 seconds late");
        Measures("Last data", "132 km", -HeightKm(Probe, Jupiter, last));
        Says("Last data", "22 times");

        var io = Enumerable.Range(0, 3600).Select(k => Utc("1995-12-07 17:15Z").AddSeconds(k)).MinBy(t => DistanceKm(Galileo, "501", t));
        Assert.Equal(6.7, (E("Arrival at Jupiter").Utc - io).TotalHours, 0.05);
        Says("Arrival at Jupiter", "nearly 7 hours after passing Io");
        Says("Arrival at Jupiter", "49 minutes"); // TheBurnIntoOrbitIsInThePath
        Says("The end", $"{Galileo.EndUtc:HH:mm} UTC");

        foreach (var e in M.Events)
            foreach (Match n in Regex.Matches(e.Message, @"\d[\d,.:]*\d|\d"))
                Assert.True(said.TryGetValue(e.Name, out var texts) && texts.Any(t => t.Contains(n.Value, StringComparison.Ordinal)), $"{e.Name}: \"{n.Value}\" is not checked");
    }

    /// <summary>
    /// The comet's event is at Galileo's own time. NASA has 08:06:10 for the first picture, as seen from Earth. Light from Jupiter took longer to Earth than to Galileo, by the
    /// distances in the app, and the event is at the minute nearest the difference.
    /// </summary>
    [Fact]
    public void TheCometIsOnGalileosClock()
    {
        double Minutes(Vector3d a, Vector3d b) => (a - b).Length * AuKm / 299_792.458 / 60;
        var seenFromEarth = Utc("1994-07-22 08:06:10Z");
        var left = seenFromEarth; // when the light left Jupiter
        for (int k = 0; k < 5; k++) left = seenFromEarth.AddMinutes(-Minutes(Bodies.PositionAt("399", Tt(seenFromEarth)), Bodies.PositionAt(Jupiter, Tt(left))));
        var at = left;
        for (int k = 0; k < 5; k++) at = left.AddMinutes(Minutes(At(Galileo, at), Bodies.PositionAt(Jupiter, Tt(left))));
        output.WriteLine($"The light left Jupiter at {left:HH:mm:ss}, came to Galileo at {at:HH:mm:ss} after {(at - left).TotalMinutes:F2} minutes, and to Earth after {(seenFromEarth - left).TotalMinutes:F2}");
        Assert.Equal(43.4, (seenFromEarth - left).TotalMinutes, 0.05);
        Assert.Equal(13.2, (at - left).TotalMinutes, 0.05);
        Assert.True((E("Comet hits Jupiter").Utc - at).Duration() <= TimeSpan.FromSeconds(30), $"{at:HH:mm:ss}");
    }

    /// <summary>The probe comes in by day, and it is night where it is at its last data, as the message says: the Sun is far below the horizon.</summary>
    [Fact]
    public void ItIsNightAtTheProbesLastData()
    {
        double SunHeight(DateTime utc) // in degrees, above the plane of the 1-bar level there
        {
            var (probe, jupiter) = (At(Probe, utc), Bodies.PositionAt(Jupiter, Tt(utc)));
            double h = HeightKm(Probe, Jupiter, utc), step = 10 / AuKm;
            double Slope(Vector3d along) => (SurfaceHeight.Km(Bodies.Body(Jupiter), probe + along * step, utc) - h) / 10;
            var up = new Vector3d(Slope(new(1, 0, 0)), Slope(new(0, 1, 0)), Slope(new(0, 0, 1))).Normalized();
            Assert.True(Vector3d.Dot(up, (probe - jupiter).Normalized()) > 0.99);
            return Math.Asin(Vector3d.Dot(up, (Bodies.PositionAt("10", Tt(utc)) - probe).Normalized())) * 180 / Math.PI;
        }
        var (entry, last) = (E("Entering the atmosphere").Utc, E("Last data").Utc);
        var sunset = Enumerable.Range(0, 3_680).Select(k => entry.AddSeconds(k)).First(t => SunHeight(t) < 0);
        output.WriteLine($"The Sun is {SunHeight(entry):F1} degrees up at the entry, sets at {sunset:HH:mm:ss}, and is {SunHeight(last):F1} degrees up at the last data");
        Assert.True(SunHeight(entry) > 5);
        Assert.InRange(sunset, last.AddMinutes(-25), last.AddMinutes(-15));
        Assert.True(SunHeight(last) < -5);
        Assert.Contains("It is night there by now.", E("Last data").Message);
    }

    /// <summary>
    /// The burn into orbit can be found in the path itself. Around Jupiter the energy of a craft stays the same in free flight: it falls from 00:27 UTC on for 49 minutes,
    /// and then stays. Before it Galileo would have flown past; after it, it is on an orbit of some 200 days.
    /// </summary>
    [Fact]
    public void TheBurnIntoOrbitIsInThePath()
    {
        const double gm = 126_686_531.9;
        double Energy(DateTime utc)
        {
            double jd = Tt(utc), h = 60 * Second;
            var speed = (Track(-77).RelativeAt(jd + h) - Track(-77).RelativeAt(jd - h)) * AuKm / 120;
            return speed.LengthSquared / 2 - gm / (Track(-77).RelativeAt(jd).Length * AuKm);
        }
        var burn = E("Arrival at Jupiter").Utc;
        double before = Energy(burn.AddMinutes(-20)), start = Energy(burn.AddMinutes(-3)), end = Energy(burn.AddMinutes(53)), after = Energy(burn.AddMinutes(70));
        double days = Math.Tau * Math.Sqrt(Math.Pow(-gm / (2 * after), 3) / gm) / 86_400;
        output.WriteLine($"Energy {before:F2}, {start:F2} three minutes before, {end:F2} after 53 minutes, {after:F2} later (km/s)²; an orbit of {days:N0} days");
        Assert.True(before > 0 && after < 0);
        Assert.True(Math.Abs(start - before) < 0.1 * (before - after));
        Assert.True(Math.Abs(after - end) < 0.1 * (before - after));
        Assert.InRange(days, 150, 250);
    }

    [Theory]
    [InlineData("dactyl")]
    [InlineData("galileo probe")]
    [InlineData("gaspra")]
    [InlineData("amalthea")]
    public void SearchFindsGalileo(string text) => Assert.Equal("galileo", Assert.Single(MissionCatalog.Search(text)).Id);

    // ------------------------------------------------------------------ a craft that sinks into a planet with no ground

    /// <summary>
    /// The probe is carried until its release, flies until its last data, and then its path has ended: it never counts as landed. The same with the clock running
    /// backwards, as the state depends on the date only.
    /// </summary>
    [Fact]
    public void RunningBackwardsOverBoth()
    {
        var session = Session();
        var ship = Spacecraft.For(Probe, Bodies);
        var (release, entry, end) = (E("Release").Utc, E("Entering the atmosphere").Utc, Probe.EndUtc);
        var dates = new (DateTime Utc, MissionState State)[]
        {
            (Utc("1960-01-01Z"), MissionState.BeforeLaunch), (Utc("1994-06-01Z"), MissionState.Carried), (release.AddSeconds(-1), MissionState.Carried), (release, MissionState.Flying),
            (entry.AddSeconds(-1), MissionState.Flying), (entry.AddSeconds(1), MissionState.Flying), (end.AddMilliseconds(-20), MissionState.Flying),
            (end.AddMilliseconds(20), MissionState.AfterEnd), (end.AddDays(1), MissionState.AfterEnd), (Utc("2020-01-01Z"), MissionState.AfterEnd),
        };
        foreach (var order in new[] { dates, dates.Reverse().ToArray() })
            foreach (var (utc, state) in order)
            {
                Assert.True(state == session.StateAt(Probe, utc), $"{utc:o}: {session.StateAt(Probe, utc)}");
                ship.UpdatePosition(Tt(utc));
                Assert.Equal(state == MissionState.Flying, ship.HasPosition);
                Assert.False(ship.IsLanded);
            }
        Assert.Equal("The probe rides on Galileo until July 13, 1995.", MissionMessages.Hidden(M, Probe, MissionState.Carried).Text);
        Assert.Equal("Carried by Galileo", MissionMessages.Hidden(M, Probe, MissionState.Carried).Title);
        Assert.Equal("The Galileo probe sent data for about an hour as it sank into Jupiter, until heat and pressure silenced it.",
            MissionMessages.Hidden(M, Probe, MissionState.AfterEnd).Text);
        Assert.StartsWith("Galileo burned up in Jupiter on September 21, 2003", MissionMessages.Hidden(M, Galileo, MissionState.AfterEnd).Text);
        Assert.EndsWith("at 01:29 UTC, 8.6 hours after launch.", MissionMessages.Hidden(M, Galileo, MissionState.BeforeLaunch).Text);
    }

    /// <summary>
    /// After its last data the probe is not shown, but a view centered on it must have something to see: its place goes on beside Jupiter, where it was then, also years
    /// later. It does not jump at the end, and does not turn round with Jupiter, which would spin the view.
    /// </summary>
    [Fact]
    public void AfterItsLastDataItsPlaceStaysBesideJupiter()
    {
        var ship = Spacecraft.For(Probe, Bodies);
        Vector3d Beside(DateTime utc) => (ship.PositionAt(Tt(utc)) - Bodies.PositionAt(Jupiter, Tt(utc))) * AuKm;
        var last = Beside(Probe.EndUtc.AddMilliseconds(-5));
        Assert.True((Beside(Probe.EndUtc.AddMilliseconds(5)) - last).Length < 1);
        foreach (var utc in new[] { Probe.EndUtc.AddHours(5), Utc("2001-01-01Z"), Utc("2040-01-01Z") })
            Assert.True((Beside(utc) - last).Length < 1, $"{utc:u}: {(Beside(utc) - last).Length:N0} km from where it was beside Jupiter");
    }

    /// <summary>Nothing of a landing without ground: the clock has no stop, and there are no facts of a craft on the ground.</summary>
    [Fact]
    public void NoStopWithoutGround()
    {
        foreach (var utc in new[] { E("Release").Utc, E("Parachute").Utc, Probe.EndUtc.AddSeconds(-1), Probe.EndUtc.AddHours(1) })
            foreach (var craft in M.Craft) Assert.Null(MissionPace.StopAfter(M, craft, utc));
        Assert.Null(MissionFacts.At(Spacecraft.For(Probe, Bodies), Bodies, Probe.EndUtc.AddHours(1)));
        var jupiter = GroundFacts.For(Jupiter);
        Assert.Equal(("Jupiter", 450.5, 1_500.0), (jupiter.Name, jupiter.AtmosphereTopKm, jupiter.NearGroundKm));
        Assert.Equal(9.925, jupiter.SolarDaySeconds / 3600, 0.002);
    }

    /// <summary>
    /// Following the probe after its end, the speed is Galileo's, at most 5 days a second in orbit, as Jupiter is what there is to see. And it never changes more than 3
    /// times in half a second, following either craft, either way.
    /// </summary>
    [Fact]
    public void FollowingTheProbeAfterItsEndKeepsGalileosPace()
    {
        for (var utc = Probe.EndUtc.AddSeconds(1); utc < Galileo.EndUtc; utc = utc.AddDays(3.1))
        {
            Assert.True(MissionPace.At(M, Probe, utc).Rate <= MissionPace.OrbitRate, $"{MissionPace.At(M, Probe, utc).Rate / 86_400:F1} days a second at {utc:u}");
            Assert.Equal(MissionPace.At(M, Galileo, utc).Rate, MissionPace.At(M, Probe, utc).Rate);
        }
        foreach (var (craft, from, to) in new[] { (Galileo, M.Events[0].Utc, Galileo.EndUtc), (Probe, E("Release").Utc, E("Arrival at Jupiter").Utc) })
            foreach (bool back in new[] { false, true })
            {
                var rates = Fly(craft, back ? to : from, back ? from : to).Select(f => f.Rate).ToList();
                double worst = rates.Zip(rates.Skip(50)).Max(p => Math.Max(p.First / p.Second, p.Second / p.First));
                output.WriteLine($"{craft.Name}{(back ? ", backwards" : "")}: {rates.Count * Step:F0} s, largest change in half a second {worst:F2} times");
                Assert.True(worst <= 3, $"{craft.Name}: {worst:F2} times");
            }
    }

    private const double Step = 0.01;

    private static List<(DateTime Utc, double Rate)> Fly(MissionCraft craft, DateTime from, DateTime to)
    {
        var flown = new List<(DateTime, double)>();
        for (var utc = from; to > from ? utc < to : utc > to;)
        {
            double rate = MissionPace.At(M, craft, utc).Rate;
            flown.Add((utc, rate));
            Assert.True(flown.Count < 4_000 / Step, "It does not end.");
            utc = utc.AddSeconds((to > from ? Step : -Step) * rate);
        }
        return flown;
    }

    /// <summary>On Auto: about 11 minutes to Jupiter, with the planets, the asteroids and the probe on the way, and 14 in orbit.</summary>
    [Fact]
    public void GalileoTakesAQuarterToHalfAnHour()
    {
        var flown = Fly(Galileo, M.Events[0].Utc, Galileo.EndUtc);
        foreach (var (a, b) in M.Events.Zip(M.Events.Skip(1))) output.WriteLine($"  {a.Name} to {b.Name}: {flown.Count(f => f.Utc >= a.Utc && f.Utc < b.Utc) * Step:F1} s");
        double all = flown.Count * Step, coming = flown.Count(f => f.Utc < E("Arrival at Jupiter").Utc) * Step;
        output.WriteLine($"Launch to arrival {coming / 60:F1} minutes, arrival to the end {(all - coming) / 60:F1}, whole {all / 60:F1}");
        Assert.InRange(coming / 60, 8, 13);
        Assert.InRange((all - coming) / 60, 10, 25);
        for (var utc = Utc("1995-12-09Z"); utc < Galileo.EndUtc; utc = utc.AddHours(5)) Assert.True(MissionPace.At(M, Galileo, utc).Rate <= MissionPace.OrbitRate);
    }

    // ------------------------------------------------------------------ the facts

    /// <summary>In the fall the facts say how high the probe is above the cloud tops, and below them how deep, with no landing place.</summary>
    [Fact]
    public void TheFactsOfTheFall()
    {
        var ship = Spacecraft.For(Probe, Bodies);
        IReadOnlyList<(string Label, string Value)> Rows(DateTime utc)
        {
            var facts = MissionFacts.At(ship, Bodies, utc)!;
            Assert.Equal(MissionFactsKind.Descending, facts.Kind);
            foreach (var (label, value) in facts.Rows) output.WriteLine($"{utc:HH:mm:ss} {label}: {value}");
            return facts.Rows;
        }
        var entry = E("Entering the atmosphere").Utc;
        var (high, low) = (Rows(entry), Rows(E("Last data").Utc));
        Assert.Equal(("Nearest planet", "Jupiter"), high[0]);
        Assert.Matches("^4(48|49|50) km above the cloud tops \\(the 1-bar level\\)$", high[1].Value);
        Assert.Equal(("Height", "Speed over the turning planet"), (high[1].Label, high[2].Label));
        Assert.StartsWith("47.", high[2].Value);
        Assert.Equal(("Height", "132 km below the cloud tops (the 1-bar level)"), low[1]);
        foreach (var rows in new[] { high, low })
        {
            Assert.DoesNotContain(rows, r => (r.Label + r.Value).Contains("landing", StringComparison.OrdinalIgnoreCase) || (r.Label + r.Value).Contains("ground", StringComparison.Ordinal));
            Assert.Contains(("Path", "Tracked"), rows);
        }
        // Before that, it is a craft in space.
        Assert.Equal(MissionFactsKind.Flying, MissionFacts.At(ship, Bodies, entry.AddMinutes(-10))!.Kind);
    }

    [Fact]
    public void BothCraftHaveTheirOwnSentencesOnAccuracy()
    {
        string Accuracy(MissionCraft craft, DateTime utc) => MissionFacts.At(Spacecraft.For(craft, Bodies), Bodies, utc)!.Rows.Single(r => r.Label == "Accuracy").Value;
        Assert.Equal("Fitted to radio tracking of the spacecraft during the flight.", Accuracy(Galileo, Utc("1997-01-01Z")));
        Assert.Equal("The navigation team's forecast for the last eight days, carried on from its path fitted to tracking until September 13, 2003.", Accuracy(Galileo, Utc("2003-09-20Z")));
        const string probe = "Fitted to radio tracking until the entry. In the fall, the height is from the probe's own sensors, and the place over Jupiter is worked out from its tracked " +
                             "entry and the winds that its signal showed.";
        Assert.Equal(probe, Accuracy(Probe, Utc("1995-10-01Z")));
        Assert.Equal(probe, Accuracy(Probe, E("Last data").Utc));
    }

    // ------------------------------------------------------------------ the lines

    /// <summary>
    /// Seen from Jupiter, the probe's fall is drawn over the turning planet, so it ends at its last place over the clouds. Among the stars it would be some 45,000 km long,
    /// as Jupiter turns by 37 degrees in that hour. Once the path has ended it stays as it was then: there is no ground for it to turn with.
    /// </summary>
    [Fact]
    public void TheProbesPathTurnsWithJupiter()
    {
        var ship = Spacecraft.For(Probe, Bodies);
        var line = new MissionLine(ship, new LandingView(M, ship));
        var site = LandingSites.GalileoProbe;
        foreach (var utc in new[] { E("Entering the atmosphere").Utc, E("Parachute").Utc, Utc("1995-12-07 22:40Z"), E("Last data").Utc })
        {
            double jd = Tt(utc);
            Vector3d craft = ship.PositionAt(jd), center = Bodies.PositionAt(Jupiter, jd);
            line.Update(jd, PathFrame.Flyby, craft, new PathView(new Vector3d(0.6, -0.64, 0.48) * (1_500 / AuKm), 1_400));
            Assert.Equal(Jupiter, line.FrameBodyId);
            Assert.True(line.TurnsWithTheGround);
            var end = line.InScene(line.Future).Last() + craft - center;
            Assert.True((end.Normalized() - site.FromCenterAt(jd).Normalized()).Length * 71_400 < 2, $"{utc:u}");
            // From the parachute on, all of what is left is within the wind's 575 km and the depth.
            if (utc >= E("Parachute").Utc) Assert.All(line.InScene(line.Future), p => Assert.True(p.Length * AuKm < 700, $"{utc:u}: {p.Length * AuKm:N0} km"));
        }
        foreach (var utc in new[] { Probe.EndUtc.AddSeconds(1), Probe.EndUtc.AddHours(3), Probe.EndUtc.AddDays(1) })
        {
            double jd = Tt(utc);
            line.Update(jd, PathFrame.Flyby, Vector3d.Zero, new PathView(new Vector3d(1, 1, 1), 1_400));
            Assert.Equal(Jupiter, line.FrameBodyId);
            Assert.Empty(line.Future);
            var end = line.InScene(line.Past).Last() - Bodies.PositionAt(Jupiter, jd);
            double off = (end.Normalized() - site.FromCenterAt(Tt(Probe.EndUtc)).Normalized()).Length * 71_400;
            Assert.True(off < 2, $"{utc:u}: {off:F1} km from its last place");
        }
    }

    /// <summary>
    /// The thin line of the craft that is not followed is drawn over the dates of the followed one's line only. So Galileo's eight years at Jupiter cost nothing while the
    /// probe is followed, and the probe's path nothing while Galileo is: a few thousand points at most.
    /// </summary>
    [Fact]
    public void TheOtherCraftsLongStayCostsNothing()
    {
        foreach (var (followed, other) in new[] { (Probe, Galileo), (Galileo, Probe) })
        {
            var (ship, thin) = (Spacecraft.For(followed, Bodies), Spacecraft.For(other, Bodies));
            Assert.True(ship.FindStays().Wait(60_000));
            foreach (var utc in new[] { Utc("1995-09-01Z"), Utc("1995-12-01Z"), E("Parachute").Utc, Utc("1999-03-01Z") })
            {
                if (utc >= followed.EndUtc) continue;
                double jd = Tt(utc);
                var view = new PathView(new Vector3d(0.6, -0.64, 0.48) * (3_000 / AuKm), 1_400);
                var line = new MissionLine(ship, ship.Landing is null ? null : new LandingView(M, ship));
                line.Update(jd, PathFrame.Flyby, ship.PositionAt(jd), view);
                var plain = new PlainLine(thin.Track, thin.BodyPositionAt);
                var watch = Stopwatch.StartNew();
                plain.Update(jd, line.FrameBodyId, line.Span, ship.PositionAt(jd), view, line.Placed, line.Ground);
                output.WriteLine($"Following {followed.Name}, {utc:yyyy-MM-dd}: {plain.Points.Count} points of {other.Name} in {watch.Elapsed.TotalMilliseconds:F1} ms");
                Assert.True(plain.Points.Count < 8_000, $"{plain.Points.Count} points");
            }
        }
    }

    // ------------------------------------------------------------------ the camera

    /// <summary>From ten minutes before the entry the probe is seen from the side, from above the cloud tops. After its path there is no such view.</summary>
    [Fact]
    public void TheFallIsSeenFromTheSide()
    {
        var ship = Spacecraft.For(Probe, Bodies);
        var landing = new LandingView(M, ship);
        double entry = Tt(E("Entering the atmosphere").Utc), end = Tt(Probe.EndUtc), radius = 71_492 / AuKm, nearest = double.PositiveInfinity;
        Assert.Equal(entry - 10 / 1440.0, landing.FromJd, 1e-6);
        for (double jd = entry - 9.9 / 1440; jd < end; jd += 20 * Second)
        {
            var craft = ship.PositionAt(jd) - Bodies.PositionAt(Jupiter, jd);
            var view = landing.At(jd, craft, radius, 1);
            Assert.NotNull(view);
            double eye = (craft + view!.Value.Position).Length * AuKm;
            nearest = Math.Min(nearest, view.Value.Look.Length * AuKm);
            Assert.True(eye > 71_492, $"the camera is {eye - 71_492:N0} km up at {UtcOf(jd):HH:mm:ss}");
        }
        output.WriteLine($"The camera comes to {nearest:N0} km");
        Assert.InRange(nearest, 400, 800);
        Assert.Null(landing.At(end + Second, ship.PositionAt(end) - Bodies.PositionAt(Jupiter, end), radius, 1));
        Assert.Null(landing.GroundTurn(end - 1, end + 1));
    }
}
