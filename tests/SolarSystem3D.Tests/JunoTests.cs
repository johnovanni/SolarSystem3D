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
/// Juno, which is still flying: its path against JPL Horizons and NASA's own list of its passes (tools/missions/build_juno_paths.py reference), the events and their
/// texts, and today's date, which is in the forecast.
/// </summary>
public class JunoTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7, Second = 1 / 86_400.0;
    private const string Jupiter = "599";

    private static readonly SolarSystem Bodies =
        new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _);

    private static readonly JsonElement Reference =
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Missions", "juno-reference.json"))).RootElement;

    private static Mission M => MissionCatalog.All.Single(m => m.Id == "juno");
    private static MissionEvent E(string name) => M.Events.Single(e => e.Name == name);
    private static PathTrack Track => PathData.Default.Track(-61);
    private static Spacecraft Ship => Spacecraft.For(M.Main, Bodies);

    private static DateTime Utc(string date) =>
        DateTime.Parse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    private static double Tt(DateTime utc) => AstroTime.ToJulianDayTT(utc);

    private static DateTime UtcOf(double jdTT)
    {
        var utc = AstroTime.FromJulianDayUtc(jdTT);
        return utc.AddSeconds(-AstroTime.TtMinusUtcSeconds(utc));
    }

    private static double DistanceKm(string bodyId, DateTime utc) => (Ship.PositionAt(Tt(utc)) - Bodies.PositionAt(bodyId, Tt(utc))).Length * AuKm;
    private static double HeightKm(string bodyId, DateTime utc) => SurfaceHeight.Km(Bodies.Body(bodyId), Ship.PositionAt(Tt(utc)), utc);

    private static MissionSession Session()
    {
        var session = new MissionSession();
        session.Start(M, () => new BeforeMission(Utc("2026-12-18"), false, false, "", null, null));
        return session;
    }

    private static (int Id, double Jd, Vector3d Km) Row(JsonElement r) => (r.GetProperty("id").GetInt32(), r.GetProperty("jdTdb").GetDouble(),
        new Vector3d(r.GetProperty("xKm").GetDouble(), r.GetProperty("yKm").GetDouble(), r.GetProperty("zKm").GetDouble()));

    // ------------------------------------------------------------------ the path

    /// <summary>
    /// The path against Horizons, asked again: within the limits of the fit (10 km in cruise, 1 km at Jupiter, 0.1 km near Earth), beyond the recorded moves. And Jupiter's
    /// moons where the navigation team had them.
    /// </summary>
    [Fact]
    public void JunosPathMatchesItsSources()
    {
        var worst = new SortedDictionary<string, (int Count, double Off)>(StringComparer.Ordinal);
        foreach (var r in Reference.GetProperty("rows").EnumerateArray())
        {
            var (_, jd, km) = Row(r);
            string center = r.GetProperty("center").GetInt32().ToString(CultureInfo.InvariantCulture), label = r.GetProperty("label").GetString()!;
            Assert.Equal((center, label), (Track.CenterIdAt(jd), Track.LabelAt(jd).Text()));
            double off = (Track.RelativeAt(jd) * AuKm - km).Length, moved = r.GetProperty("movedKm").GetDouble(), limit = center switch { "10" => 10, Jupiter => 1, _ => 0.1 };
            Assert.True(Math.Abs(off - moved) <= 1.5 * limit, $"{jd}: {off:N3} km off, moved {moved:N3} km");
            // The plan's limits: 100 km within a million km of a body that is passed, 10,000 km in cruise.
            Assert.True(off < (center != "10" && km.Length < 1e6 ? 100 : 10_000), $"{jd}: {off:N1} km off");
            string group = $"{label}, from {center}";
            var (count, most) = worst.GetValueOrDefault(group);
            worst[group] = (count + 1, Math.Max(most, off));
        }
        Assert.Equal(new[] { "Predicted, from 599", "Tracked, from 10", "Tracked, from 399", "Tracked, from 599" }, worst.Keys);
        foreach (var (group, (count, off)) in worst) output.WriteLine($"{group}: {count} dates, at most {off:N2} km off");
        foreach (var (id, jd, km) in Reference.GetProperty("moons").EnumerateArray().Select(Row))
        {
            double off = (PathData.Default.Track(id).RelativeAt(jd) * AuKm - km).Length;
            Assert.True(off < 1.5, $"{id} at {jd}: {off:N3} km off");
        }
    }

    /// <summary>Solid to November 30, 2026, where the tracking ended that JPL had used, then dashed to the end of JPL's plan. From Jupiter's center since a month before the arrival.</summary>
    [Fact]
    public void JunoIsSolidUntilTheTrackingEnds()
    {
        Assert.Equal(new[]
        {
            ("399", PathLabel.Tracked), ("10", PathLabel.Tracked), ("399", PathLabel.Tracked), ("10", PathLabel.Tracked), (Jupiter, PathLabel.Tracked), (Jupiter, PathLabel.Predicted),
        }, Track.Stretches.Select(s => (s.CenterId, s.Label)));
        Assert.Equal(Utc("2026-11-30T23:03:51Z"), UtcOf(Track.Stretches[^1].Start), TimeSpan.FromSeconds(0.5));
        Assert.Equal(0, (UtcOf(Track.Stretches[^1].Start) - Utc(Reference.GetProperty("trackingEndUtc").GetString()!)).TotalSeconds, 0.01);
        Assert.Equal(0, (UtcOf(Track.EndJd) - Utc(Reference.GetProperty("endUtc").GetString()!)).TotalSeconds, 0.01);
        Assert.All(Track.Stretches.Zip(Track.Stretches.Skip(1)), p => Assert.Equal(p.First.End, p.Second.Start));
    }

    /// <summary>
    /// NASA's own list has the time of every pass of Jupiter, and the height of the farthest point before it: the 89 that were flown and tracked, three of the forecast and
    /// 17 of the plan. The path has them within a second or so, and 1 km.
    /// </summary>
    [Fact]
    public void EveryPassIsWhereNasaHasIt()
    {
        double late = 0, high = 0;
        int count = 0, tracked = 0;
        foreach (var p in Reference.GetProperty("passes").EnumerateArray())
        {
            Assert.Equal(++count, p.GetProperty("number").GetInt32());
            double near = p.GetProperty("jdTdb").GetDouble();
            late = Math.Max(late, Math.Abs(Extreme(near, -1) - near) * 86_400);
            if (Track.LabelAt(near) == PathLabel.Tracked) tracked++;
            if (p.GetProperty("farthestJdTdb").ValueKind == JsonValueKind.Null) continue;
            var far = UtcOf(Extreme(p.GetProperty("farthestJdTdb").GetDouble(), 1));
            high = Math.Max(high, Math.Abs(HeightKm(Jupiter, far) - p.GetProperty("farthestHeightKm").GetDouble()));
        }
        output.WriteLine($"{count} passes, {tracked} tracked: at most {late:F2} s off, and {high:F2} km in the height of the farthest point");
        Assert.Equal((109, 89), (count, tracked));
        Assert.True(late < 1.5, $"{late:F2} s");
        Assert.True(high < 1.5, $"{high:F2} km");
    }

    /// <summary>The date within a few minutes at which the distance from Jupiter is greatest (1) or least (-1).</summary>
    private static double Extreme(double around, int way)
    {
        double low = around - 300 * Second, high = around + 300 * Second;
        while (high - low > 0.01 * Second)
        {
            double a = low + (high - low) / 3, b = high - (high - low) / 3;
            if (way * (Track.RelativeAt(a).Length - Track.RelativeAt(b).Length) > 0) high = b;
            else low = a;
        }
        return (low + high) / 2;
    }

    [Fact]
    public void JunoDoesNotJump()
    {
        foreach (var (before, after) in Track.Stretches.Zip(Track.Stretches.Skip(1)))
        {
            double h = 2 * Second;
            Vector3d a = Ship.PositionAt(after.Start - 3 * h), b = Ship.PositionAt(after.Start - h), c = Ship.PositionAt(after.Start + h);
            double jump = (c - b - (b - a)).Length * AuKm; // beyond going on at the speed it had
            output.WriteLine($"{UtcOf(after.Start):u}, {before.CenterId} to {after.CenterId}: {jump:N3} km");
            Assert.True(jump < 5, $"Juno jumps {jump:N1} km at {UtcOf(after.Start):u}");
        }
    }

    // ------------------------------------------------------------------ the mission and its events

    [Fact]
    public void JunoIsTheLastThatHasArrivedAtAnOuterPlanet()
    {
        var outer = MissionCatalog.All.Where(m => m.Group == "Outer planets").ToList();
        Assert.Equal(["juno", "juice", "europa-clipper"], outer.OrderBy(m => m.LaunchUtc).Select(m => m.Id).TakeLast(3)); // the last two are on their way
        Assert.Equal(("Juno", "NASA", -61, Utc("2011-08-05 16:25Z"), "NASA, launched 2011"), (M.Name, M.Operator, M.NaifId, M.LaunchUtc, M.FlownBy));
        Assert.Single(M.Craft);
        Assert.Null(M.Main.Landing);
        Assert.Equal(M.EndUtc, M.Main.EndUtc);
        Assert.InRange((UtcOf(Track.EndJd) - M.EndUtc).TotalSeconds, 0, 1); // the last whole second of the path
    }

    [Fact]
    public void JunoHasItsEventsOnTheRightDates()
    {
        Assert.Equal(new[]
        {
            "Launch | 2011-08-05 17:19:00 | August 5, 2011 UTC | 399 | launch",
            "Earth | 2013-10-09 19:21:25 | October 9, 2013 UTC | 399 | Earth",
            "Arrival at Jupiter | 2016-07-05 02:30:00 | July 5, 2016 UTC | 599 | the burn into orbit",
            "First science pass | 2016-08-27 12:50:44 | August 27, 2016 UTC | 599 | the first science pass",
            "Ganymede | 2021-06-07 16:56:09 | June 7, 2021 UTC | 503 | Ganymede",
            "Europa | 2022-09-29 09:36:29 | September 29, 2022 UTC | 502 | Europa",
            "Io | 2023-12-30 08:36:01 | December 30, 2023 UTC | 501 | Io",
            "Io again | 2024-02-03 17:48:35 | February 3, 2024 UTC | 501 | Io",
            "Latest pass in the tracking | 2026-11-13 14:51:17 | November 13, 2026 UTC | 599 | the latest pass",
        }, M.Events.Select(e => $"{e.Name} | {e.Utc:yyyy-MM-dd HH:mm:ss} | {e.DateText} | {e.LookAtBodyId} | {e.SlowedFor}"));
        var session = Session();
        Assert.All(M.Events, e => Assert.Equal(MissionState.Flying, session.StateAt(e.Utc)));
    }

    /// <summary>
    /// Each closest approach is Horizons' own within 0.3 km from the center and a second, and within 1% of the first figure published for it. The exception is the
    /// arrival: NASA's figure was written before it, and no message gives a distance. Thebe, on December 16, 2026, has no event.
    /// </summary>
    [Fact]
    public void JunosClosestApproachesMatchThePublished()
    {
        foreach (var r in Reference.GetProperty("events").EnumerateArray())
        {
            string body = r.GetProperty("body").GetInt32().ToString(CultureInfo.InvariantCulture), name = r.GetProperty("name").GetString()!;
            var near = Utc(r.GetProperty("utc").GetString()!);
            var closest = Enumerable.Range(-100, 201).Select(k => near.AddSeconds(0.1 * k)).MinBy(t => DistanceKm(body, t));
            double km = DistanceKm(body, closest), height = HeightKm(body, closest);
            output.WriteLine($"{name} {closest:yyyy-MM-dd HH:mm:ss.f}: {km:N1} km from the center, {height:N1} km up");
            Assert.Equal(r.GetProperty("centerKm").GetDouble(), km, 0.3);
            Assert.Equal(near, closest, TimeSpan.FromSeconds(1));
            if (body == "514") continue;
            Assert.Equal(r.GetProperty("heightKm").GetDouble(), height, 0.5);
            if (near.Date == new DateTime(2016, 7, 5)) continue;
            var first = r.GetProperty("published")[0];
            Assert.True(first.GetProperty("isHeight").GetBoolean());
            Assert.InRange(height / first.GetProperty("km").GetDouble(), 0.99, 1.01);
            Assert.Contains(M.Events, e => e.LookAtBodyId == body && (e.Utc - closest).Duration() < TimeSpan.FromSeconds(1));
        }
    }

    /// <summary>
    /// Every number in a message is worked out again from the path in the app, or is one of the published facts named here (JUNO-CREDITS.md, "Event sources"). The height is
    /// that at the event itself, as in the facts beside the message.
    /// </summary>
    [Fact]
    public void JunosMessagesAgreeWithThePath()
    {
        var said = new Dictionary<string, List<string>>();
        void Says(string name, string text)
        {
            Assert.Contains(text, E(name).Message);
            (said.TryGetValue(name, out var list) ? list : said[name] = []).Add(text);
        }
        Says("Launch", "at 16:25 UTC");
        Says("Launch", "53 minutes later");
        Assert.Equal(53, (UtcOf(Track.StartJd) - M.LaunchUtc).TotalMinutes, 0.5);
        foreach (var (name, km, unit) in new[]
        {
            ("Earth", 561, 1), ("First science pass", 4_160, 10), ("Ganymede", 1_050, 10), ("Europa", 354, 1), ("Io", 1_500, 10), ("Io again", 1_510, 10), ("Latest pass in the tracking", 12_900, 100),
        })
        {
            var e = E(name);
            Says(name, string.Create(CultureInfo.InvariantCulture, $"about {km:N0} km"));
            double height = HeightKm(e.LookAtBodyId!, e.Utc);
            output.WriteLine($"{name}: {km:N0} km said, {height:N1} km at the event");
            Assert.Equal(km, Math.Round(height / unit) * unit); // three figures of the path's own height
        }
        Says("Arrival at Jupiter", "35 minutes"); // TheBurnIntoOrbitIsInThePath
        Says("Arrival at Jupiter", "48 minutes later");
        Assert.Equal(48, DistanceKm("399", E("Arrival at Jupiter").Utc) / 299_792.458 / 60, 0.5); // the time that light takes

        Says("Ganymede", "2000");
        Says("Europa", "2000");
        Assert.Equal(2000, MissionCatalog.All.Single(m => m.Id == "galileo").Events.Single(e => e.Name == "Europa").Utc.Year);
        Says("Io", "20 years");
        Says("Io again", "from 35 days to 33");
        var passes = Reference.GetProperty("passes").EnumerateArray().ToDictionary(p => p.GetProperty("number").GetInt32(), p => p.GetProperty("jdTdb").GetDouble());
        Assert.Equal(passes[57], Tt(E("Io").Utc), 0.5); // Io is passed on the way to passes 57 and 58 of Jupiter
        Assert.Equal((35, 33), (Math.Round(passes[58] - passes[57]), Math.Round(passes[59] - passes[58])));
        Says("Latest pass in the tracking", "Pass 89");
        Assert.Equal(passes[89], Tt(E("Latest pass in the tracking").Utc), Second);
        Assert.True(passes[89] < Track.Stretches[^1].Start && passes[90] > Track.Stretches[^1].Start); // and it is the last one tracked
        Says("Latest pass in the tracking", "JPL updated its path on December 8, 2026"); // the date of the last file (JUNO-CREDITS.md)
        Assert.True(HeightKm("599", Enumerable.Range(0, 480).Select(k => E("Arrival at Jupiter").Utc.AddSeconds(30 * k)).MinBy(t => HeightKm("599", t))) is > 4_160 and < 5_000); // so no "first close pass" in August

        foreach (var e in M.Events)
            foreach (Match n in Regex.Matches(e.Message, @"\d[\d,.:]*\d|\d"))
                Assert.True(said.TryGetValue(e.Name, out var texts) && texts.Any(t => t.Contains(n.Value, StringComparison.Ordinal)), $"{e.Name}: \"{n.Value}\" is not checked");
    }

    /// <summary>
    /// The burn into orbit can be found in the path itself. Around Jupiter, with the pull of its flattened shape, the energy of a craft stays the same in free flight: it falls from 02:30 UTC on
    /// for 35 minutes, and then stays. Before it Juno would have flown past; after it, it is on an orbit of about 53 days, as NASA says.
    /// </summary>
    [Fact]
    public void TheBurnIntoOrbitIsInThePath()
    {
        const double gm = 126_686_531.9, flattening = 0.0147; // the second number is Jupiter's J2, for its radius of 71,492 km
        double Energy(DateTime utc)
        {
            double jd = Tt(utc), h = 20 * Second;
            var speed = (Track.RelativeAt(jd + h) - Track.RelativeAt(jd - h)) * AuKm / 40;
            var at = Track.RelativeAt(jd) * AuKm;
            double sin = Math.Sin(BodyRotations.Jupiter.ToBodyFixed(at, utc).LatitudeDeg * Math.PI / 180), near = 71_492 / at.Length;
            return speed.LengthSquared / 2 - gm / at.Length * (1 - flattening * near * near * (3 * sin * sin - 1) / 2);
        }
        var burn = E("Arrival at Jupiter").Utc;
        double before = Energy(burn.AddHours(-5)), after = Energy(burn.AddHours(5));
        double Done(double minutes) => (Energy(burn.AddMinutes(minutes)) - before) / (after - before); // how much of the burn is done
        var far = Track.ApoapsesIn(Stay());
        output.WriteLine($"Energy {before:F2} to {after:F2} (km/s)²; done {Done(-2):P1} at -2 minutes, {Done(17):P1} at 17, {Done(37):P1} at 37; an orbit of {far[1] - far[0]:F1} days");
        Assert.True(before > 0 && after < 0);
        Assert.InRange(Done(-2), -0.1, 0.1);
        Assert.InRange(Done(17), 0.3, 0.7);
        Assert.InRange(Done(37), 0.9, 1.1);
        Assert.Equal(53, far[1] - far[0], 1.0);
    }

    private static (double, double) Stay()
    {
        var stay = Assert.Single(MissionPace.LongStays(Track));
        return (stay.Start, stay.End);
    }

    [Theory]
    [InlineData("juno")]
    [InlineData("JunoCam")]
    [InlineData("first science pass")]
    public void SearchFindsJuno(string text) => Assert.Equal("juno", Assert.Single(MissionCatalog.Search(text)).Id);

    // ------------------------------------------------------------------ today, and after the end

    /// <summary>Pressing Now with Juno on, today and until the end of the plan: it flies around Jupiter, inside its orbit, and the facts say that it is JPL's forecast.</summary>
    [Theory]
    [InlineData("2026-12-17T12:00Z", "Predicted")]
    [InlineData("2026-12-18T08:00Z", "Predicted")]
    [InlineData("2027-06-01T00:00Z", "Predicted")]
    [InlineData("2028-09-01T00:00Z", "Predicted")]
    [InlineData("2026-11-29T00:00Z", "Tracked")]
    public void NowShowsJunoInItsOrbit(string date, string label)
    {
        var now = Utc(date);
        Assert.Equal(MissionState.Flying, Session().StateAt(now));
        var craft = Ship;
        craft.UpdatePosition(Tt(now));
        Assert.True(craft.HasPosition);
        Assert.InRange(DistanceKm(Jupiter, now), 75_000, 6_500_000);
        var facts = MissionFacts.At(craft, Bodies, now)!;
        foreach (var (name, value) in facts.Rows) output.WriteLine($"{name}: {value}");
        Assert.Equal("Jupiter", facts.Nearest.Body.Name);
        Assert.Contains(("Path", label), facts.Rows);
        Assert.Contains(("Accuracy", label == "Tracked" ? "Fitted to radio tracking of the spacecraft during the flight."
            : "JPL's forecast of November 23, 2026, and after February 2027 its plan for the mission."), facts.Rows);
    }

    /// <summary>After JPL's plan ends Juno is not shown, and the message says why, at once and years later.</summary>
    [Fact]
    public void AfterSeptember2028TheMessageSaysWhy()
    {
        var session = Session();
        Assert.Equal(MissionState.Flying, session.StateAt(M.EndUtc.AddSeconds(-1)));
        foreach (var utc in new[] { M.EndUtc, M.EndUtc.AddSeconds(1), Utc("2028-09-03Z"), Utc("2040-01-01Z") }) Assert.Equal(MissionState.AfterEnd, session.StateAt(utc));
        Assert.Equal(new DateTime(2028, 9, 2), M.EndUtc.Date);
        Assert.Equal("JPL's plan for Juno ends here, on September 2, 2028. The app has no path for it after that.", MissionMessages.Hidden(M, M.Main, MissionState.AfterEnd).Text);
        Assert.StartsWith("Juno is not shown on this date. Its path starts on August 5, 2011, at 17:19 UTC", MissionMessages.Hidden(M, M.Main, MissionState.BeforeLaunch).Text);
    }

    // ------------------------------------------------------------------ the line and the speed

    /// <summary>
    /// Riding along, the line is the orbit that Juno is on and the one before, also where the tracking ends and in the forecast. There it is in dashes, and the tracked part has
    /// no gap.
    /// </summary>
    [Theory]
    [InlineData("2020-03-01Z", 0)]
    [InlineData("2026-12-18T08:00Z", 10)]
    [InlineData("2027-06-01Z", 20)]
    [InlineData("2028-09-01Z", 20)]
    public void TheLongOrbitLineShowsTwoOrbits(string date, int leastGaps)
    {
        double now = Tt(Utc(date));
        var apoapses = Track.ApoapsesIn(Stay());
        int k = apoapses.Count(a => a <= now);
        var (from, to) = PathLines.Span(Track, Jupiter, now);
        Assert.Equal((apoapses[k - 2], k < apoapses.Count ? apoapses[k] : Track.EndJd), (from, to));
        var craft = Track.RelativeAt(now);
        var view = new PathView(craft + new Vector3d(0.6, -0.64, 0.48) * (10_000_000 / AuKm), 1_400);
        var (past, future, _) = PathLines.BuildDated(Track, Jupiter, now, from, to, Bodies.PositionAt, view);
        Assert.Equal(craft, past[^1].At);
        Assert.Equal(craft, future[0].At);
        var all = past.Concat(future).ToList();
        var gaps = Enumerable.Range(0, all.Count / 2 - 1).Select(i => (From: all[2 * i + 1].Jd, To: all[2 * i + 2].Jd)).Where(g => g.To > g.From).ToList();
        output.WriteLine($"{date}: {to - from:F1} days, {all.Count / 2} pieces, {gaps.Count} gaps");
        Assert.All(gaps, g => Assert.True(g.To > Track.Stretches[^1].Start, "a gap in the tracked part"));
        Assert.True(leastGaps == 0 ? gaps.Count == 0 : gaps.Count >= leastGaps);
    }

    /// <summary>
    /// The whole path at Jupiter is seen from the side of the orbits, where they open like a fan and the dashed ones lie beside the solid ones. From the usual direction, which is kept for the
    /// way there, they would be one bundle, seen from the edge. Cassini's and Galileo's views are the usual ones on every date.
    /// </summary>
    [Fact]
    public void TheOrbitsAreSeenFromTheSide()
    {
        PathExtent Extent(int id) => new(PathData.Default.Track(id), Bodies.PositionAt);
        double FromTheirPlane(Vector3d look) => Enumerable.Range(0, 100).Select(k => Tt(E("First science pass").Utc) + 40 * k).Max(jd =>
            Math.Abs(90 - Math.Acos(Math.Abs(Vector3d.Dot(look, Vector3d.Cross(Track.RelativeAt(jd), Track.RelativeAt(jd + 0.01)).Normalized()))) * 180 / Math.PI));
        var juno = Extent(-61);
        double now = Tt(Utc("2026-12-18Z"));
        output.WriteLine($"the usual view is at most {FromTheirPlane(juno.ViewDirection):F0} degrees out of the plane of an orbit");
        Assert.True(juno.TurnsForOrbits);
        Assert.Equal(juno.ViewDirection, juno.ViewDirectionAt(Tt(Utc("2015-01-01Z"))));
        var look = juno.ViewDirectionAt(now);
        Assert.True(look.Z < 0); // down on the planets, as always
        Assert.Equal(1, look.Length, 1e-12);
        foreach (var e in M.Events.Skip(3))
        {
            double jd = Tt(e.Utc);
            var square = Vector3d.Cross(Track.RelativeAt(jd), Track.RelativeAt(jd + 0.01)).Normalized();
            Assert.True(Math.Abs(Vector3d.Dot(look, square)) > Math.Cos(20 * Math.PI / 180), e.Name);
            Assert.Equal(look, juno.ViewDirectionAt(jd));
        }
        foreach (int id in new[] { -82, -77, -31 })
        {
            var extent = Extent(id);
            Assert.False(extent.TurnsForOrbits);
            var track = PathData.Default.Track(id);
            for (double jd = track.StartJd; jd < track.EndJd; jd += 200) Assert.Equal(extent.ViewDirection, extent.ViewDirectionAt(jd));
        }
    }

    private const double Step = 0.01;

    private static List<(DateTime Utc, double Rate)> Fly(DateTime from, DateTime to)
    {
        var flown = new List<(DateTime, double)>();
        for (var utc = from; to > from ? utc < to : utc > to;)
        {
            double rate = MissionPace.At(M, M.Main, utc).Rate;
            flown.Add((utc, rate));
            Assert.True(flown.Count < 4_000 / Step, "It does not end.");
            utc = utc.AddSeconds((to > from ? Step : -Step) * rate);
        }
        return flown;
    }

    /// <summary>On Auto: some minutes to Jupiter, and then at most 5 days a second, so that every orbit can be seen. The speed never changes more than 3 times in half a second, either way.</summary>
    [Fact]
    public void JunoTakesAQuarterOfAnHourOrMore()
    {
        var flown = Fly(M.Events[0].Utc, M.EndUtc);
        foreach (var (a, b) in M.Events.Select(e => e.Utc).Zip(M.Events.Skip(1).Select(e => e.Utc).Append(M.EndUtc)))
            output.WriteLine($"  {a:yyyy-MM-dd} to {b:yyyy-MM-dd}: {flown.Count(f => f.Utc >= a && f.Utc < b) * Step:F1} s");
        double all = flown.Count * Step / 60, coming = flown.Count(f => f.Utc < E("Arrival at Jupiter").Utc) * Step / 60;
        output.WriteLine($"Launch to arrival {coming:F1} minutes, arrival to the end {all - coming:F1}, whole {all:F1}");
        Assert.InRange(coming, 1, 5);
        Assert.InRange(all - coming, 12, 25);
        foreach (var rates in new[] { flown, Fly(M.EndUtc, M.Events[0].Utc) }.Select(f => f.ConvertAll(x => x.Rate)))
        {
            double most = rates.Zip(rates.Skip(50)).Max(p => Math.Max(p.First / p.Second, p.Second / p.First));
            output.WriteLine($"largest change in half a second {most:F2} times");
            Assert.True(most <= 3);
        }
        for (var utc = E("Arrival at Jupiter").Utc; utc < M.EndUtc; utc = utc.AddHours(7)) Assert.True(MissionPace.At(M, M.Main, utc).Rate <= MissionPace.OrbitRate);
    }
}
