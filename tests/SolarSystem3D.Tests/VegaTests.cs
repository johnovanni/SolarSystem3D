using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// Vega 1 and 2: past Venus on JPL's orbit of 1988, a lander and a balloon each there, and on to Halley's Comet by JPL's file of 1994. The rest is worked out (tools/missions/build_early_paths.py).
/// </summary>
public class VegaTests(ITestOutputHelper output)
{
    private const string Venus = "299", Halley = "1000036";
    private const double Second = 1 / 86_400.0;

    private static Mission M(int n) => MissionCatalog.All.Single(m => m.Id == $"vega-{n}");
    private static Spacecraft Craft(int n, string? id = null) => Spacecraft.For(M(n).CraftFor(id), Sky);
    private static LandingSite Site(int n) => M(n).CraftFor("lander").Landing!;
    private static MissionEvent Event(int n, string name) => M(n).Events.Single(e => e.Name == name);
    private static Vector3d From(string body, Spacecraft craft, double jd) => (craft.PositionAt(jd) - Sky.PositionAt(body, jd)) * AuKm;
    private static double Height(int n, string craft, DateTime utc) => SurfaceHeight.Km(Sky.Body(Venus), Craft(n, craft).PositionAt(AstroTime.ToJulianDayTT(utc)), utc);

    private static (double Latitude, double East, double Km) Over(int n, string craft, DateTime utc)
    {
        double jd = AstroTime.ToJulianDayTT(utc);
        var r = Site(n).AxesAt(jd).Transpose() * From(Venus, Craft(n, craft), jd);
        return (Math.Asin(r.Z / r.Length) * 180 / Math.PI, (Math.Atan2(r.Y, r.X) * 180 / Math.PI + 360) % 360, r.Length);
    }

    /// <summary>The moment of least distance near a date, to a tenth of a second, and that distance from the center.</summary>
    private static (DateTime Utc, double Km) Closest(int n, string body, DateTime around)
    {
        var craft = Craft(n);
        double jd = AstroTime.ToJulianDayTT(around), best = jd;
        foreach (double step in new[] { 60, 1, 0.1 })
            best = Enumerable.Range(-100, 201).Select(k => best + k * step * Second).MinBy(t => From(body, craft, t).Length);
        return (around.AddDays(best - jd), From(body, craft, best).Length);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TheyMatchTheirSource(int n) => PathsMatch($"vega{n}", output);

    /// <summary>The height and time follow from the orbit that JPL printed (TDA Progress Report 42-93, Table 3). Its text, which was not put in, has 45,200 and 30,500 km from the center, for the aim.</summary>
    [Theory]
    [InlineData(1, "1985-06-11 02:27:42", 39_117, 45_200)]
    [InlineData(2, "1985-06-15 02:37:41", 24_484, 30_500)]
    public void VenusIsPassedAsMeasured(int n, string utc, double km, double aim)
    {
        var (when, distance) = Closest(n, Venus, Utc(utc));
        output.WriteLine($"{distance - 6_051.8:N0} km up at {when:HH:mm:ss.f}");
        Assert.InRange((distance - 6_051.8) / km, 0.99, 1.01);
        Assert.InRange(distance - aim, -50, 50);
        Assert.InRange((when - Utc(utc)).TotalSeconds, -60, 60);
        Assert.InRange((when - Event(n, "Venus").Utc).TotalSeconds, -1, 1);
    }

    /// <summary>NASA's history: 8,889 km at 07:20:06 on March 6, and 8,030 km at 07:20 on March 9. The path's own distance, which is JPL's of 1994, is in the message.</summary>
    [Theory]
    [InlineData(1, "1986-03-06 07:20:06", 8_889, "8,890 km", 79.2)]
    [InlineData(2, "1986-03-09 07:20:00", 8_030, "8,060 km", 76.8)]
    public void HalleyIsPassedAsPublished(int n, string utc, double published, string said, double speed)
    {
        var (when, km) = Closest(n, Halley, Utc(utc));
        double jd = AstroTime.ToJulianDayTT(when), kms = (From(Halley, Craft(n), jd + 5 * Second) - From(Halley, Craft(n), jd - 5 * Second)).Length / 10;
        output.WriteLine($"{km:N1} km from the center at {when:HH:mm:ss.f}, at {kms:F1} km/s");
        Assert.InRange(km / published, 0.99, 1.01);
        Assert.InRange((when - Utc(utc)).TotalSeconds, -10, 10);
        Assert.InRange(kms - speed, -0.1, 0.1);
        Assert.Contains(said, Event(n, "Halley's Comet").Message);
        Assert.InRange((when - Event(n, "Halley's Comet").Utc).TotalSeconds, -1, 1);
        Assert.Equal(Halley, Event(n, "Halley's Comet").LookAtBodyId);
    }

    /// <summary>
    /// The path between Venus and the comet against the only one that Russia gave out: Vega 1's places from July to November 1985, in the plane of its orbit, in NAIF's archive
    /// (VEGA/misc/ducma/vega1_tr.res). It is not used for the path. Distances from the Sun.
    /// </summary>
    [Theory]
    [InlineData("1985-07-03 00:00", 0.74786)]
    [InlineData("1985-07-12 15:00", 0.76872)]
    [InlineData("1985-07-22 07:00", 0.79509)]
    [InlineData("1985-07-31 22:00", 0.82480)]
    [InlineData("1985-08-10 13:00", 0.85615)]
    [InlineData("1985-09-28 08:00", 0.99495)]
    [InlineData("1985-10-07 23:00", 1.01290)]
    [InlineData("1985-10-17 14:00", 1.02678)]
    [InlineData("1985-10-27 06:00", 1.03642)]
    [InlineData("1985-11-05 21:00", 1.04162)]
    public void VegaOneAgreesWithTheRussianFile(string utc, double au)
    {
        double ours = Craft(1).PositionAt(Jd(utc)).Length;
        output.WriteLine($"{ours:F5} AU, {(ours - au) * AuKm:N0} km apart");
        Assert.InRange(ours - au, -0.002, 0.002);
    }

    /// <summary>The same for Vega 2, and for both after the comet, from another file of that archive (VEGA/misc/ducma/ducma.res), made for the dust counter that both carried. Not used for the path either.</summary>
    [Theory]
    [InlineData(2, "1985-07-18 13:00", 0.76827)]
    [InlineData(2, "1985-08-04 10:00", 0.81902)]
    [InlineData(2, "1985-09-29 10:00", 0.99945)]
    [InlineData(2, "1985-10-16 07:00", 1.03604)]
    [InlineData(2, "1985-11-02 04:00", 1.05990)]
    [InlineData(1, "1986-04-17 00:00", 0.72956)]
    [InlineData(1, "1986-05-03 21:00", 0.74853)]
    [InlineData(1, "1986-05-20 18:00", 0.78914)]
    [InlineData(2, "1986-04-30 03:00", 0.72921)]
    [InlineData(2, "1986-05-17 00:00", 0.74747)]
    [InlineData(2, "1986-06-02 20:00", 0.78937)]
    public void BothAgreeWithTheOtherRussianFile(int n, string utc, double au)
    {
        double ours = Craft(n).PositionAt(Jd(utc)).Length;
        output.WriteLine($"Vega {n} {utc}: {ours:F5} AU, {(ours - au) * AuKm:N0} km apart");
        Assert.InRange((ours - au) * AuKm, -20_000, 20_000);
    }

    /// <summary>Solid from two days before Venus to the burn toward the comet, as fitted to the tracking, and a balloon as long as it was tracked. All the rest is dashed.</summary>
    [Theory]
    [InlineData(1, "1985-06-09 02:00:04", "1985-06-25 12:00")]
    [InlineData(2, "1985-06-13 01:59:42", "1985-06-29 12:00")]
    public void OnlyTheWeeksAtVenusAreSolid(int n, string from, string to)
    {
        var solid = Craft(n).Track.Stretches.Where(s => s.Label == PathLabel.Tracked).ToList();
        Assert.Equal(Jd(from), solid[0].Start, 1e-4);
        Assert.Equal(Jd(to), solid[^1].End, 1e-4);
        Assert.All(solid.Zip(solid.Skip(1)), p => Assert.Equal(p.First.End, p.Second.Start));
        Assert.All(Craft(n).Track.Stretches.Except(solid), s => Assert.Equal(PathLabel.Calculated, s.Label));
        Assert.All(Craft(n, "lander").Track.Stretches, s => Assert.Equal(PathLabel.Calculated, s.Label));
        var balloon = Craft(n, "balloon").Track.Stretches;
        Assert.Equal((PathLabel.Tracked, PathLabel.Calculated), (balloon[0].Label, balloon[^1].Label));
        Assert.InRange((balloon[^1].End - balloon[^1].Start) * 24, 4, 5);
        foreach (var c in M(n).Craft)
            Assert.All(PathData.Default.Track(c.NaifId).Stretches, s => Assert.True(c.AccuracyOf!.ContainsKey(s.Label), $"{c.Name} has no sentence for {s.Label}"));
        Assert.Contains("300,000 km", M(n).Main.AccuracyOf![PathLabel.Calculated]);
    }

    /// <summary>The places of the archive (NASA PDS, vega_5001) and the times of the Soviet report less the time that the signal took. NASA's history has 03:02:54 and 03:00:50.</summary>
    [Theory]
    [InlineData(1, 8.10, 175.85, "1985-06-11 03:02:59", "03:02:54")]
    [InlineData(2, -7.14, 177.67, "1985-06-15 03:00:47", "03:00:50")]
    public void TheLandersComeDownAtNight(int n, double latitude, double east, string utc, string nasa)
    {
        Assert.Equal((Venus, latitude, east, Utc(utc)), (Site(n).BodyId, Site(n).LatitudeDeg, Site(n).EastLongitudeDeg, Site(n).TouchdownUtc));
        Assert.Equal(Utc(utc), Event(n, "Landing").Utc);
        Assert.InRange((Utc(utc[..11] + nasa) - Utc(utc)).TotalSeconds, -6, 6);
        var craft = Craft(n, "lander");
        double end = Site(n).LandedFromJd(craft.Track);
        Assert.InRange((craft.Track.RelativeAt(end) - Site(n).FromCenterAt(end)).Length * AuKm, 0, 0.15);
        double hour = GroundFacts.For(Venus).LocalHours(Site(n), Sky.Body(Venus).PositionAt(end), end);
        output.WriteLine($"{hour:F1} h there");
        Assert.True(hour is < 5 or > 19);
    }

    /// <summary>The entry against a study that was not used for it (NTRS 20120006657): 10.7 and 10.8 km/s, 18.23 and 19.08 degrees.</summary>
    [Theory]
    [InlineData(1, 10.7, 18.23)]
    [InlineData(2, 10.8, 19.08)]
    public void EntersAsPublished(int n, double speed, double degrees)
    {
        var e = Event(n, "Entering the atmosphere");
        Assert.InRange(Height(n, "lander", e.Utc) - 125, -1, 1);
        double jd = AstroTime.ToJulianDayTT(e.Utc) - 2 * Second;
        var craft = Craft(n, "lander");
        Vector3d r = From(Venus, craft, jd), v = From(Venus, craft, jd + Second) - From(Venus, craft, jd - Second);
        double kms = v.Length / 2, angle = -Math.Asin(Vector3d.Dot(r.Normalized(), v.Normalized())) * 180 / Math.PI;
        output.WriteLine($"{kms:F2} km/s, {angle:F1} degrees");
        Assert.InRange(kms - speed, -0.1, 0.1);
        Assert.InRange(angle - degrees, -0.8, 0.8);
    }

    /// <summary>Heights that Vega 2's lander measured (vg2lr.dat: seconds after its parachute opened, km), and that Vega 1's are taken from. It never goes up, nor into the ground.</summary>
    [Theory]
    [InlineData(1, 1.034)]
    [InlineData(2, 0.998)]
    public void TheFallIsTheMeasuredOne(int n, double stretched)
    {
        var opens = Event(n, "Entering the atmosphere").Utc.AddSeconds(38);
        foreach (var (s, km) in new[] { (431.0, 48.9), (860, 36.0), (1504, 23.2), (2148, 14.0), (3007, 4.7) })
        {
            double after = s <= 535 ? s : 535 + (s - 535) * stretched, ours = Height(n, "lander", opens.AddSeconds(after));
            output.WriteLine($"{s} s: {ours:F2} km, measured {km}");
            Assert.InRange(ours - km, -0.25, 0.25);
        }
        double last = 1e9;
        for (var t = opens.AddSeconds(-38); t < Site(n).TouchdownUtc; t = t.AddSeconds(2))
        {
            double km = Height(n, "lander", t);
            Assert.InRange(km, -0.05, last + 0.02);
            last = km;
        }
        Assert.InRange(last, -0.05, 0.1);
    }

    /// <summary>The balloon goes through the places that the radio telescopes had, some 54 km up, a third of the way round Venus to the west.</summary>
    [Theory]
    [InlineData(1, 11_600, 69)]
    [InlineData(2, 11_100, 66)]
    public void TheBalloonsDriftAsTracked(int n, double nasaKm, double speed)
    {
        double worst = 0, tracked = 0, low = 99, high = 0;
        (DateTime Utc, Vector3d Unit)? before = null;
        DateTime first = default, last = default;
        foreach (var p in Load($"vega{n}").GetProperty("balloon").EnumerateArray())
        {
            var utc = Utc(p.GetProperty("utc").GetString()!);
            var (la, lo, km) = Over(n, "balloon", utc);
            double up = p.GetProperty("heightKm").GetDouble();
            Vector3d Unit(double a, double o) => new(Math.Cos(a * Math.PI / 180) * Math.Cos(o * Math.PI / 180), Math.Cos(a * Math.PI / 180) * Math.Sin(o * Math.PI / 180), Math.Sin(a * Math.PI / 180));
            var there = Unit(p.GetProperty("latitudeDeg").GetDouble(), p.GetProperty("eastLongitudeDeg").GetDouble());
            // The first and the last place are at the very ends of the solid line, to a tenth of a second.
            worst = Math.Max(worst, (Unit(la, lo) * km - there * (6_051.8 + up)).Length);
            if (before is { } b) tracked += (there - b.Unit).Length * (6_051.8 + up); else first = utc;
            (before, last, low, high) = ((utc, there), utc, Math.Min(low, up), Math.Max(high, up));
        }
        var track = Craft(n, "balloon").Track;
        double more = (track.RelativeAt(track.EndJd) - track.RelativeAt(track.EndJd - 0.01)).Length * AuKm / 0.01 * (track.EndJd - AstroTime.ToJulianDayTT(last));
        output.WriteLine($"within {worst:F2} km of its places; {tracked:N0} km tracked and about {more:N0} more; {low:F1} to {high:F1} km up; {1000 * tracked / (last - first).TotalSeconds:F1} m/s");
        Assert.InRange(worst, 0, 1);
        Assert.InRange((tracked + more) / nasaKm, 0.98, 1.02);
        Assert.InRange(1000 * tracked / (last - first).TotalSeconds - speed, -1, 1);
        Assert.InRange((last - first).TotalHours, 41.5, 42);
        Assert.True(low > 50 && high < 56);
        // Between its places it does not leave the clouds, nor hurry.
        for (var t = first.AddMinutes(10); t < Event(n, "The balloon's last signal").Utc.AddMinutes(-10); t = t.AddMinutes(10))
        {
            Assert.InRange(Height(n, "balloon", t), 50.5, 56);
            Assert.InRange(Metres(t), 40, 100);
        }
        double Metres(DateTime t)
        {
            var (a, b) = (Over(n, "balloon", t.AddMinutes(-5)), Over(n, "balloon", t.AddMinutes(5)));
            return 1000 * 6_105 * Math.Sqrt(Math.Pow(a.Latitude - b.Latitude, 2) + Math.Pow((a.East - b.East) * Math.Cos(a.Latitude * Math.PI / 180), 2)) * Math.PI / 180 / 600;
        }
    }

    /// <summary>The panel says how far the published landing places are apart: those of NASA's archive (the app's), NASA's history and the Soviet report.</summary>
    [Theory]
    [InlineData(1, 8.1, 176.7, 8.1, 176.9)]
    [InlineData(2, -7.2, 179.4, -7.5, 179.8)]
    public void TheNoteOnThePlaceCoversTheSources(int n, double lat1, double east1, double lat2, double east2)
    {
        var site = n == 1 ? LandingSites.VegaOne : LandingSites.VegaTwo;
        double most = Math.Max(Far(lat1, east1), Far(lat2, east2));
        double said = double.Parse(System.Text.RegularExpressions.Regex.Match(site.PlaceNote!, @"(\d+) km").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        output.WriteLine($"{most:F0} km apart: {site.PlaceNote}");
        Assert.InRange(said, most, most + 10);

        double Far(double lat, double east)
        {
            double r = Math.PI / 180, a = lat * r, b = site.LatitudeDeg * r;
            return 6051.8 * Math.Acos(Math.Sin(a) * Math.Sin(b) + Math.Cos(a) * Math.Cos(b) * Math.Cos((east - site.EastLongitudeDeg) * r));
        }
    }

    /// <summary>
    /// The last correction that the path needs, against JPL's report 42-87: about 18 m/s for Vega 1, and none for Vega 2. Vega 1's is 10 m/s off, which is not explained (no. 157 of the disagreements):
    /// it may not grow. The path itself makes the turn that the tool gives.
    /// </summary>
    [Theory]
    [InlineData(1, 18, 10.5)]
    [InlineData(2, 0, 1.5)]
    public void TheLastCorrectionIsNearJpls(int n, double published, double off)
    {
        double last = Load($"vega{n}").GetProperty("burnsMps")[1].GetDouble();
        Assert.InRange(last - published, -off, off);
        var craft = Craft(n);
        double jd = Jd(n == 1 ? "1986-02-10 12:00" : "1986-03-01 12:00"), day = 0.5;
        // The bend at the burn, less that by the pull of the Sun, which is the same the day before.
        Vector3d Bend(double t) => craft.PositionAt(t + day) - craft.PositionAt(t) * 2 + craft.PositionAt(t - day);
        double burn = ((Bend(jd) - (Bend(jd - 2) + Bend(jd + 2)) * 0.5) * AuKm).Length * 1000 / (day * 86_400);
        output.WriteLine($"{burn:F1} m/s in the path, {last:F1} by the tool");
        Assert.InRange(burn - last, -1.5, 1.5);
    }

    /// <summary>A 16 km long comet is only a dot at 8,900 km, gone by at 79 km/s: the automatic speed gives the close pass some seconds, and goes there and away without a leap.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void ThePassOfTheCometIsSlowEnoughToSee(int n)
    {
        var e = Event(n, "Halley's Comet");
        var craft = Craft(n);
        double seconds = 0, fastest = 0;
        double jd = AstroTime.ToJulianDayTT(e.Utc);
        var at = e.Utc.AddMinutes(-3);
        while (at < e.Utc.AddMinutes(3))
        {
            var (rate, slowedFor) = MissionPace.At(M(n), M(n).Main, at);
            Assert.Equal(e, slowedFor);
            var next = at.AddSeconds(rate / 60);
            Vector3d a = From(Halley, craft, AstroTime.ToJulianDayTT(at)).Normalized(), b = From(Halley, craft, AstroTime.ToJulianDayTT(next)).Normalized();
            fastest = Math.Max(fastest, Math.Acos(Math.Min(1, Vector3d.Dot(a, b))) * 180 / Math.PI * 60);
            (at, seconds) = (next, seconds + 1 / 60.0);
        }
        output.WriteLine($"three minutes before to three after take {seconds:F1} s; the comet goes round by {fastest:F0} degrees a second at most");
        Assert.InRange(seconds, 6, 20);
        Assert.InRange(fastest, 5, 35);
    }

    [Fact]
    public void TheirEventsAreInOrder()
    {
        string[] names = ["Launch", "The lander separates", "Entering the atmosphere", "The balloon drifts", "Venus", "Landing", "Last signal", "The balloon's last signal", "Toward the comet", "Halley's Comet", "Last contact"];
        string?[] craft = [null, "lander", "lander", "balloon", null, "lander", "lander", "balloon", null, null, null];
        foreach (int n in new[] { 1, 2 })
        {
            Assert.Equal(names, M(n).Events.Select(e => e.Name));
            Assert.Equal(craft, M(n).Events.Select(e => e.CraftId));
            Assert.Equal(["vega-" + n, "lander", "balloon"], M(n).Craft.Select(c => c.Id));
            Assert.Equal(M(n).Events.OrderBy(e => e.Utc), M(n).Events);
            Assert.All(M(n).Events, e => Assert.InRange(e.Message.Length, 20, 150));
            Assert.Single(M(n).Events, e => e.Message.Contains("\"Feature names\"", StringComparison.Ordinal));
            Assert.Equal("USSR", M(n).Operator);
        }
    }

    /// <summary>Launch and last contact: NASA's history. The hour of the last contact is not published.</summary>
    [Theory]
    [InlineData(1, "1984-12-15 09:16:24", "1987-01-30")]
    [InlineData(2, "1984-12-21 09:13:52", "1987-03-24")]
    public void StartsAtEarthAndEndsWithTheLastContact(int n, string launch, string end)
    {
        Assert.Equal(Utc(launch), M(n).LaunchUtc);
        var start = Event(n, "Launch").Utc;
        double km = From("399", Craft(n), AstroTime.ToJulianDayTT(start)).Length - 6_378;
        output.WriteLine($"{km:F0} km up at {start:HH:mm:ss}");
        Assert.InRange(km, 150, 300);
        Assert.InRange((start - M(n).LaunchUtc).TotalMinutes, 80, 100);
        Assert.Equal(Utc(end), Event(n, "Last contact").Utc.Date);
        Assert.InRange((M(n).EndUtc - Event(n, "Last contact").Utc).TotalSeconds, 0, 60);
        Assert.Contains("last contact", M(n).Main.EndNote!, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Lander and balloon ride on the craft, and the balloon then in the lander, until each has a path of its own.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void WhoCarriesWhom(int n)
    {
        var session = new MissionSession();
        session.Start(M(n), () => new BeforeMission(default, false, false, "", null, null));
        MissionState At(string craft, DateTime t) => session.StateAt(M(n).CraftFor(craft), t);
        var parts = Event(n, "The lander separates").Utc;
        Assert.InRange((Event(n, "Entering the atmosphere").Utc - parts).TotalDays, 1.99, 2.01);
        Assert.Equal((MissionState.Carried, MissionState.Carried), (At("lander", parts.AddDays(-30)), At("balloon", parts.AddDays(-30))));
        Assert.Equal((MissionState.Flying, MissionState.Carried), (At("lander", parts.AddDays(1)), At("balloon", parts.AddDays(1))));
        Assert.Equal((MissionState.Landed, MissionState.Flying), (At("lander", Site(n).TouchdownUtc.AddHours(1)), At("balloon", Site(n).TouchdownUtc.AddHours(1))));
        Assert.Equal((MissionState.Landed, MissionState.AfterEnd), (At("lander", parts.AddDays(20)), At("balloon", parts.AddDays(20))));
        string said = MissionMessages.Hidden(M(n), M(n).CraftFor("balloon"), MissionState.Carried, parts.AddDays(1)).Text;
        output.WriteLine(said);
        Assert.StartsWith("The balloon rides on the lander until June 1", said);
        double jd = Craft(n, "lander").Track.StartJd + Second;
        Assert.InRange((Craft(n, "lander").PositionAt(jd) - Craft(n).PositionAt(jd)).Length * AuKm, 0, 0.5);
    }

    [Theory]
    [InlineData("vega")]
    [InlineData("halley")]
    [InlineData("comet")]
    [InlineData("balloon")]
    [InlineData("1986")]
    public void TheSearchFindsBoth(string text) => Assert.Superset(new HashSet<Mission> { M(1), M(2) }, MissionCatalog.Search(text).ToHashSet());

    /// <summary>How long each lander was heard: 56 and 57 minutes in NASA's history.</summary>
    [Theory]
    [InlineData(1, 56)]
    [InlineData(2, 57)]
    public void TheLastSignalIsAfterItsPublishedTime(int n, int minutes)
    {
        Assert.InRange((Event(n, "Last signal").Utc - Site(n).TouchdownUtc).TotalMinutes, minutes - 0.05, minutes + 0.05);
        Assert.Contains($"{minutes} minutes", Event(n, "Last signal").Message);
    }
}
