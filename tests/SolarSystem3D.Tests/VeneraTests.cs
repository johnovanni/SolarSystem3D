using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// Venera 7, 9, 10, 13 and 14: five landers on Venus, and the two orbiters of 1975. No path of theirs was ever published, so all of it is worked out (tools/missions/build_early_paths.py), from the
/// published times and places, and for the orbiters from the orbits their flight controllers printed (NASA TM-75120).
/// </summary>
public class VeneraTests(ITestOutputHelper output)
{
    public static TheoryData<int> All => new() { 7, 9, 10, 13, 14 };

    private static Mission M(int n) => MissionCatalog.All.Single(m => m.Id == $"venera-{n}");
    private static MissionCraft LanderOf(int n) => n is 9 or 10 ? M(n).CraftFor("lander") : M(n).Main;
    private static Spacecraft Lander(int n) => Spacecraft.For(LanderOf(n), Sky);
    private static Spacecraft Orbiter(int n) => Spacecraft.For(M(n).Main, Sky);
    private static LandingSite Site(int n) => LanderOf(n).Landing!;
    private static MissionEvent Event(int n, string name) => M(n).Events.Single(e => e.Name == name);
    private static Vector3d FromVenus(Spacecraft craft, double jd) => (craft.PositionAt(jd) - Sky.Body("299").PositionAt(jd)) * AuKm;
    private static double Height(int n, DateTime utc) => SurfaceHeight.Km(Sky.Body("299"), Lander(n).PositionAt(AstroTime.ToJulianDayTT(utc)), utc);

    /// <summary>How high the Sun stands at a landing place, in degrees.</summary>
    private static double SunHeight(LandingSite site, double jd)
    {
        var up = site.FromCenterAt(jd).Normalized();
        var sun = (Vector3d.Zero - Sky.Body("299").PositionAt(jd)).Normalized();
        return Math.Asin(Vector3d.Dot(up, sun)) * 180 / Math.PI;
    }

    [Theory]
    [MemberData(nameof(All))]
    public void TheyMatchTheirSource(int n) => PathsMatch($"venera{n}", output);

    /// <summary>The published places (NASA's history of 2018) and times. For Venera 9 and 10 the time is the one at Venus: NASA's are later by the time the signal took.</summary>
    [Theory]
    [InlineData(7, "1970-12-15 05:34:10", -5, 351)]
    [InlineData(9, "1975-10-22 05:08:23", 31.01, 290.64)]
    [InlineData(10, "1975-10-25 05:12:11", 15.42, 291.51)]
    [InlineData(13, "1982-03-01 03:57:21", -7.55, 303.69)]
    [InlineData(14, "1982-03-05 07:00:11", -13.055, 310.19)]
    public void EachLandsAtItsPlaceAndTime(int n, string utc, double latitude, double east)
    {
        Assert.Equal(("299", latitude, east, Utc(utc)), (Site(n).BodyId, Site(n).LatitudeDeg, Site(n).EastLongitudeDeg, Site(n).TouchdownUtc));
        Assert.Equal(Utc(utc), Event(n, "Landing").Utc);
        var craft = Lander(n);
        double end = Site(n).LandedFromJd(craft.Track);
        Assert.InRange((craft.Track.RelativeAt(end) - Site(n).FromCenterAt(end)).Length * AuKm, 0, 0.15);
    }

    /// <summary>NASA's times for Venera 9 and 10 are when the signal came: later than ours by just the time light takes from Venus to Earth.</summary>
    [Theory]
    [InlineData(9, "1975-10-22 05:13:07")]
    [InlineData(10, "1975-10-25 05:17:06")]
    public void NasasTimesAreLaterByTheLightTime(int n, string nasa)
    {
        double jd = AstroTime.ToJulianDayTT(Site(n).TouchdownUtc);
        double light = (Sky.Body("299").PositionAt(jd) - Sky.Body("399").PositionAt(jd)).Length * AuKm / 299_792.458;
        output.WriteLine($"light takes {light:F1} s; the times differ by {(Utc(nasa) - Site(n).TouchdownUtc).TotalSeconds} s");
        Assert.InRange((Utc(nasa) - Site(n).TouchdownUtc).TotalSeconds - light, -2, 2);
    }

    /// <summary>
    /// Venus turns backward, once in 243 days, and its day from noon to noon is 116.75 Earth days. For a year the marker stays on its place, and the hour of the day runs on evenly and agrees with
    /// where the Sun is: lowest at 0, highest at 12, up between 6 and 18, and it comes up in the west.
    /// </summary>
    [Theory]
    [MemberData(nameof(All))]
    public void TheLanderStaysOnItsPlaceAsVenusTurnsBackward(int n)
    {
        var (craft, site, ground) = (Lander(n), Site(n), GroundFacts.For("299"));
        double start = site.LandedFromJd(craft.Track), hours = double.NaN, passed = 0;
        for (double jd = start; jd < start + 365; jd += 1)
        {
            var there = FromVenus(craft, jd);
            Assert.InRange((there - site.FromCenterAt(jd) * AuKm).Length, 0, 0.01);
            double now = ground.LocalHours(site, Sky.Body("299").PositionAt(jd), jd), high = SunHeight(site, jd);
            if (!double.IsNaN(hours))
            {
                double step = (now - hours + 24) % 24;
                Assert.InRange(step, 0.19, 0.22); // 24 hours in 116.75 days
                passed += step;
            }
            hours = now;
            if (now is > 6.3 and < 17.7) Assert.True(high > 0, $"{now:F1} h, but the Sun is {high:F0} degrees high");
            if (now is < 5.7 or > 18.3) Assert.True(high < 0, $"{now:F1} h, but the Sun is {high:F0} degrees high");
            if (Math.Abs(now - 6) < 0.15)
            {
                var up = site.FromCenterAt(jd).Normalized();
                var north = site.AxesAt(jd) * new Vector3d(0, 0, 1);
                var east = Vector3d.Cross(north, up).Normalized();
                Assert.True(Vector3d.Dot(east, Vector3d.Zero - Sky.Body("299").PositionAt(jd)) < 0, "the Sun comes up in the west");
            }
        }
        output.WriteLine($"{passed / 24:F3} days of Venus in 364 Earth days");
        Assert.InRange(364 / (passed / 24), 116.4, 117.1);
        Assert.InRange(ground.SolarDaySeconds / 86_400, 116.7, 116.8);
    }

    /// <summary>
    /// The pictures were taken by daylight, with the Sun 54 degrees high at Venera 9 (published, and used nowhere). Venera 7 came down in the dark, about 2,000 km, or 19
    /// degrees, from where the morning began (NASA's history). No height was found for Venera 10, 13 and 14: theirs are the app's own, kept as they are.
    /// </summary>
    [Theory]
    [InlineData(9, 54, 1)]
    [InlineData(10, 59.4, 1)]
    [InlineData(13, 55.9, 1)]
    [InlineData(14, 60.6, 1)]
    [InlineData(7, -19, 5)]
    public void TheSunIsWhereItWasAtTheLanding(int n, double published, double within)
    {
        double high = SunHeight(Site(n), AstroTime.ToJulianDayTT(Site(n).TouchdownUtc));
        output.WriteLine($"{high:F1} degrees; expected {published}");
        Assert.InRange(high - published, -within, within);
    }

    /// <summary>How each met the air, against the published speed and angle, which were not used. Venera 7's angle, 60 to 70 degrees, does not fit its uncertain place (no. 145 of the scientific inconsistencies): 49.6 is the app's own.</summary>
    [Theory]
    [InlineData(9, 125, 10.7, 20.5, 0.5)] // without the wind that they measured they would be 0.8 and 0.9 off
    [InlineData(10, 125, 10.7, 22.2, 0.5)]
    [InlineData(13, 125, 11.2, 19.5, 1.5)]
    [InlineData(14, 125, 11.2, 19.5, 1.5)]
    [InlineData(7, 135, 11.5, 49.6, 1)]
    public void EntersAsPublished(int n, double km, double speed, double degrees, double within)
    {
        var e = Event(n, "Entering the atmosphere");
        Assert.InRange(Height(n, e.Utc) - km, -1, 1);
        Assert.True(Height(n, e.Utc.AddSeconds(-1)) > Height(n, e.Utc));
        const double second = 1 / 86_400.0;
        double jd = AstroTime.ToJulianDayTT(e.Utc) - 2 * second;
        var r = FromVenus(Lander(n), jd);
        var v = FromVenus(Lander(n), jd + second) - FromVenus(Lander(n), jd - second);
        double kms = v.Length / 2, angle = -Math.Asin(Vector3d.Dot(r.Normalized(), v.Normalized())) * 180 / Math.PI;
        output.WriteLine($"{kms:F2} km/s, {angle:F1} degrees");
        Assert.InRange(kms - speed, -0.25, 0.25);
        Assert.InRange(angle - degrees, -within, within);
    }

    /// <summary>From the top of the air it only goes down, slows to 250 m/s some 65 km up within a minute, and is never in the ground. Venera 7 was
    /// much heavier for its size and came down more steeply: here it is slow 57 km up, and it was at about 60 (NASA's history).</summary>
    [Theory]
    [MemberData(nameof(All))]
    public void TheAirSlowsItBeforeTheParachute(int n)
    {
        var from = Event(n, "Entering the atmosphere").Utc;
        double last = 1e9;
        for (var t = from; t < Site(n).TouchdownUtc; t = t.AddSeconds(1))
        {
            double km = Height(n, t);
            Assert.InRange(km, -0.05, last + 0.02);
            last = km;
        }
        Assert.InRange(last, -0.05, 0.1);
        Assert.InRange(Height(n, from.AddSeconds(60)), n == 7 ? 52 : 61.5, 66);
        double slow = Height(n, from.AddSeconds(90)) - Height(n, from.AddSeconds(91));
        Assert.InRange(slow, 0, 0.26);
    }

    /// <summary>
    /// On the parachute and after it the wind of Venus carries the lander, west and along its line of latitude, as Venera 9, 10 and 12 measured it (NASA TM-75726): the owner saw that they came down
    /// "almost vertically" for 65 km, and that was wrong. Venera 7 hardly had any wind where it was slow.
    /// </summary>
    [Theory]
    [InlineData(9, 129, 45, 56)]
    [InlineData(10, 135, 45, 56)]
    [InlineData(13, 96, 40, 47)]
    [InlineData(14, 96, 40, 47)]
    [InlineData(7, 1, 30, 0)]
    public void TheWindCarriesItWest(int n, double driftKm, double atKm, double blows)
    {
        var site = Site(n);
        (double Latitude, double East) Over(DateTime utc)
        {
            double jd = AstroTime.ToJulianDayTT(utc);
            var r = site.AxesAt(jd).Transpose() * FromVenus(Lander(n), jd);
            return (Math.Asin(r.Z / r.Length) * 180 / Math.PI, Math.Atan2(r.Y, r.X) * 180 / Math.PI);
        }
        double East(DateTime utc) => ((Over(utc).East - site.EastLongitudeDeg) % 360 + 540) % 360 - 180;
        double kmADegree = 6_051.8 * Math.PI / 180 * Math.Cos(site.LatitudeDeg * Math.PI / 180);
        var slow = Event(n, "Entering the atmosphere").Utc.AddSeconds(90);
        output.WriteLine($"{East(slow) * kmADegree:F1} km east of its place, 90 s after the entry; {Over(slow).Latitude - site.LatitudeDeg:F3} degrees north of it");
        Assert.InRange(Over(slow).Latitude - site.LatitudeDeg, -0.01, 0.01);
        Assert.InRange(East(slow) * kmADegree - driftKm, -5, 5);
        var at = slow;
        while (Height(n, at) > atKm) at = at.AddSeconds(1);
        double west = (East(at.AddSeconds(-10)) - East(at.AddSeconds(10))) * kmADegree * 1000 / 20;
        output.WriteLine($"{west:F1} m/s to the west {atKm} km up");
        Assert.InRange(west - blows, -3, 3);
        Assert.InRange(East(site.TouchdownUtc.AddSeconds(-1)) * kmADegree, -0.1, 0.1);
    }

    /// <summary>Nothing of theirs was ever published as tracked: every part is dashed, with a sentence of its own that says how it was worked out.</summary>
    [Theory]
    [MemberData(nameof(All))]
    public void EverythingIsDashed(int n) => Assert.All(M(n).Craft, c =>
    {
        Assert.All(PathData.Default.Track(c.NaifId).Stretches, s => Assert.Equal(PathLabel.Calculated, s.Label));
        Assert.Contains("orked out", c.AccuracyOf![PathLabel.Calculated]);
        Assert.Contains("300,000 km", c.AccuracyOf![PathLabel.Calculated]); // as measured on three known craft: 22,000 to 283,000 km
    });

    [Theory]
    [InlineData(7, "uncertain")]
    [InlineData(9, "approximate")]
    [InlineData(10, "approximate")]
    [InlineData(13, "approximate")]
    [InlineData(14, "approximate")]
    public void ThePlaceIsCalledApproximate(int n, string word)
    {
        var rows = MissionFacts.At(Lander(n), Sky, Site(n).TouchdownUtc.AddMinutes(5))!.Rows;
        foreach (var (label, value) in rows) output.WriteLine($"{label}: {value}");
        Assert.EndsWith($"({word})", rows.Single(r => r.Label == "Landing place").Value);
        string accuracy = rows.Single(r => r.Label == "Accuracy").Value;
        Assert.Contains(n == 7 ? "at least 1,500 km away" : "about 150 km", accuracy);
        Assert.Contains("turns with Venus", accuracy);
        Assert.DoesNotContain("within 1 km", accuracy);
        Assert.Contains(rows, r => r.Label.Contains("a Venus day is 117 Earth days", StringComparison.Ordinal));
    }

    /// <summary>The orbits printed in the paper, back out of the path soon after the burn, and the heights that NASA has for them.</summary>
    [Theory]
    [InlineData(9, "1975-10-22 03:20", 62_894, 0.8792, 34.17)]
    [InlineData(10, "1975-10-25 03:20", 63_825, 0.8791, 29.5)]
    public void TheOrbitsAreAsPrinted(int n, string utc, double a, double e, double tilt)
    {
        const double gm = 324_858.592, half = 5 / 86_400.0;
        double jd = Jd(utc);
        var r = FromVenus(Orbiter(n), jd);
        var v = (FromVenus(Orbiter(n), jd + half) - FromVenus(Orbiter(n), jd - half)) * (1 / (2 * half * 86_400));
        var h = Vector3d.Cross(r, v);
        double size = 1 / (2 / r.Length - v.Length * v.Length / gm), shape = (Vector3d.Cross(v, h) * (1 / gm) - r.Normalized()).Length;
        double lean = Math.Acos((Site(n).AxesAt(jd).Transpose() * h).Z / h.Length) * 180 / Math.PI;
        output.WriteLine($"a {size:F0} km, e {shape:F4}, {lean:F2} degrees to today's equator, {2 * Math.PI * Math.Sqrt(size * size * size / gm) / 3600:F2} h");
        Assert.InRange(size - a, -a * 0.003, a * 0.003);
        Assert.InRange(shape - e, -0.001, 0.001);
        Assert.InRange(lean - tilt, -1.3, 1.3); // the paper counts from the equator of 1970, 1.1 degrees from today's
        double low = double.MaxValue, high = 0;
        for (double t = jd + 1; t < jd + 5; t += 1 / 1440.0) (low, high) = (Math.Min(low, FromVenus(Orbiter(n), t).Length), Math.Max(high, FromVenus(Orbiter(n), t).Length));
        Assert.InRange(low - 6_051.8, 1_400, 1_800); // NASA: 1,510 and 1,620 km
        Assert.InRange(high - 6_051.8, 111_000, 114_500); // 112,200 and 113,000
    }

    /// <summary>The lander rides on the orbiter until two days before Venus, and both go on from one place. Then the orbiter turns away and goes round Venus before the lander meets the air.</summary>
    [Theory]
    [InlineData(9)]
    [InlineData(10)]
    public void TheLanderIsLetGoTwoDaysBefore(int n)
    {
        var parts = Event(n, "The lander separates").Utc;
        var session = new MissionSession();
        session.Start(M(n), () => new BeforeMission(default, false, false, "", null, null));
        MissionState At(DateTime t) => session.StateAt(LanderOf(n), t);
        Assert.Equal(MissionState.Carried, At(parts.AddDays(-30)));
        Assert.Equal(MissionState.Flying, At(parts.AddMinutes(2)));
        Assert.Equal(MissionState.Landed, At(Site(n).TouchdownUtc.AddMinutes(2)));
        Assert.InRange((Event(n, "Entering the atmosphere").Utc - parts).TotalDays, 1.99, 2.01);
        double jd = Lander(n).Track.StartJd + 1 / 86_400.0;
        Assert.InRange((Lander(n).PositionAt(jd) - Orbiter(n).PositionAt(jd)).Length * AuKm, 0, 0.3);
        Assert.InRange(FromVenus(Orbiter(n), AstroTime.ToJulianDayTT(Site(n).TouchdownUtc)).Length, 20_000, 60_000);
        Assert.True(Event(n, "Into orbit").Utc < Event(n, "Entering the atmosphere").Utc);
        Assert.Null(M(n).Main.Landing);
    }

    /// <summary>The distance that Venera 14's message gives is the one between the two places in the app.</summary>
    [Fact]
    public void TheDistanceBetweenTheTwinsIsTheMessages()
    {
        double jd = AstroTime.ToJulianDayTT(Site(14).TouchdownUtc);
        Vector3d a = Site(13).FromCenterAt(jd).Normalized(), b = Site(14).FromCenterAt(jd).Normalized();
        double km = 6_051.8 * Math.Acos(Vector3d.Dot(a, b));
        double said = double.Parse(System.Text.RegularExpressions.Regex.Match(Event(14, "Landing").Message, @"about ([\d,]+) km").Groups[1].Value, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(1, said / km, 0.01);
    }

    /// <summary>What the burns come out as, against the paper (design values): not used to make the path.</summary>
    [Theory]
    [InlineData(9, 247.3, 922.7)]
    [InlineData(10, 242.2, 976.5)]
    public void TheBurnsAreNearThePapers(int n, double turn, double orbit)
    {
        // An hour after the lander is let go it is as far away as the orbiter's burn takes it in that time: Venus, 700,000 km off, pulls both alike.
        const double second = 1 / 86_400.0;
        double parts = AstroTime.ToJulianDayTT(Event(n, "The lander separates").Utc) + 3_600 * second;
        double turned = 1_000 * (Lander(n).PositionAt(parts) - Orbiter(n).PositionAt(parts)).Length * AuKm / 3_600;

        // The burn into orbit: what the speed changes by, less what the pull of Venus does to it in the same minutes.
        double middle = AstroTime.ToJulianDayTT(Event(n, "Into orbit").Utc);
        Vector3d At(double s) => FromVenus(Orbiter(n), middle + s * second);
        Vector3d Speed(double s) => (At(s + 5) - At(s - 5)) * 0.1;
        var pushed = Speed(150) - Speed(-150);
        for (double s = -149; s < 150; s += 2) pushed += At(s) * (2 * 324_858.6 / Math.Pow(At(s).Length, 3));
        output.WriteLine($"turned away by {turned:F1} m/s ({turn}), into orbit by {1_000 * pushed.Length:F0} m/s ({orbit})");
        Assert.InRange(turned - turn, -3, 3);
        Assert.InRange(1_000 * pushed.Length - orbit, -80, 80);
        Assert.Equal(Load($"venera{n}").GetProperty("burns").GetProperty("orbitMps").GetDouble(), 1_000 * pushed.Length, 5.0);
    }

    /// <summary>The path starts beside Earth, low over the ground, as the last stage has fired.</summary>
    [Theory]
    [MemberData(nameof(All))]
    public void StartsAtEarth(int n)
    {
        var start = Event(n, "Launch").Utc;
        var craft = Orbiter(n);
        double jd = AstroTime.ToJulianDayTT(start), km = (craft.PositionAt(jd) - Sky.Body("399").PositionAt(jd)).Length * AuKm - 6_378;
        output.WriteLine($"{km:F0} km up at {start:HH:mm:ss}");
        Assert.InRange(km, 150, 300);
        Assert.InRange((start - M(n).LaunchUtc).TotalMinutes, 80, 100);
    }

    [Fact]
    public void TheirEventsAreInOrder()
    {
        string[] alone = ["Launch", "The lander separates", "Entering the atmosphere", "Landing", "Last signal"];
        string[] both = ["Launch", "The lander separates", "Into orbit", "Entering the atmosphere", "Landing", "Last signal", "The orbiter's last months"];
        Assert.Equal(alone.Where(name => name != "The lander separates"), M(7).Events.Select(e => e.Name));
        foreach (int n in new[] { 13, 14 }) Assert.Equal(alone, M(n).Events.Select(e => e.Name));
        foreach (int n in new[] { 9, 10 }) Assert.Equal(both, M(n).Events.Select(e => e.Name));
        foreach (int n in new[] { 7, 9, 10, 13, 14 })
        {
            Assert.Equal("USSR", M(n).Operator);
            Assert.Equal(M(n).Events.OrderBy(e => e.Utc), M(n).Events);
            Assert.All(M(n).Events, e => Assert.InRange(e.Message.Length, 20, 138));
            Assert.Single(M(n).Events, e => e.Message.Contains("\"Feature names\"", StringComparison.Ordinal)); // the radar map of the ground, which the clouds hide
        }
        foreach (int n in new[] { 9, 10 })
            Assert.All(M(n).Events, e => Assert.Equal(e.Name is "Launch" or "Into orbit" or "The orbiter's last months" ? null : "lander", e.CraftId));
    }

    /// <summary>How long each was heard from the ground (NASA's history): 23, 53, 65, 127 and 57 minutes.</summary>
    [Theory]
    [InlineData(7, 23)]
    [InlineData(9, 53)]
    [InlineData(10, 65)]
    [InlineData(13, 127)]
    [InlineData(14, 57)]
    public void TheLastSignalIsAfterItsPublishedTime(int n, int minutes)
    {
        Assert.InRange((Event(n, "Last signal").Utc - Site(n).TouchdownUtc).TotalMinutes, minutes - 0.05, minutes + 0.05);
        Assert.Contains($"{minutes} minutes", Event(n, "Last signal").Message);
    }

    /// <summary>The mother ships of Venera 13 and 14 flew past Venus; the message says so, and that they are not drawn.</summary>
    [Theory]
    [InlineData(13)]
    [InlineData(14)]
    public void TheMotherShipIsNotDrawnAndSaysSo(int n)
    {
        string message = Event(n, "The lander separates").Message;
        Assert.Contains("mother ship", message);
        Assert.Contains("flies past Venus", message);
        Assert.Contains("not drawn", message);
        Assert.Single(M(n).Craft);
    }

    [Theory]
    [InlineData("venera", "venera-7 venera-9 venera-10 venera-13 venera-14 vega-1 vega-2")]
    [InlineData("venera 13", "venera-13")]
    [InlineData("soviet", "venera-7 venera-9 venera-10 venera-13 venera-14 vega-1 vega-2")]
    [InlineData("ussr", "venera-7 venera-9 venera-10 venera-13 venera-14 vega-1 vega-2")]
    [InlineData("russia", "venera-7 venera-9 venera-10 venera-13 venera-14 vega-1 vega-2")]
    [InlineData("color", "venera-13 venera-14")]
    [InlineData("1982", "venera-13 venera-14")]
    [InlineData("beta regio", "venera-9 venera-10")]
    public void SearchFindsThem(string text, string ids) => Assert.Equal(ids, string.Join(' ', MissionCatalog.Search(text).Select(m => m.Id)));

    [Theory]
    [InlineData("venus", 7, 9, 10, 13, 14)]
    [InlineData("1975", 9, 10)]
    [InlineData("first landing", 7)]
    public void SearchFindsThemAmongOthers(string text, params int[] found) =>
        Assert.Equal(found.Select(n => $"venera-{n}"), MissionCatalog.Search(text).Select(m => m.Id).Where(id => id.StartsWith("venera", StringComparison.Ordinal)));

    /// <summary>On the Moon and on Venus the clock stops one Earth day after a landing, as a local day there lasts a month or four: the message must not say that it was a local day.</summary>
    [Theory]
    [InlineData("299")]
    [InlineData("301")]
    public void TheMessageOfTheStoppedClockSaysHowLongItWas(string bodyId)
    {
        Assert.Equal(86_400, GroundFacts.For(bodyId).ClockStopSeconds);
        Assert.Equal("Stopped one Earth day after landing. Press Play (space bar) to go on.", MissionMessages.StoppedAfterLanding(GroundFacts.For(bodyId), false).Text);
    }

    /// <summary>From the day before the arrival on, each orbiter's months at Venus are one long stay, so that its orbits do not flicker by.</summary>
    [Theory]
    [InlineData(9, 2442704.7, 2442860.0)]
    [InlineData(10, 2442707.7, 2442931.0)]
    public void TheMonthsInOrbitAreOneLongStay(int n, double from, double to)
    {
        var stay = Assert.Single(MissionPace.LongStays(PathData.Default.Track(M(n).Main.NaifId)));
        Assert.Equal(("299", from, to), (stay.CenterId, Math.Round(stay.Start, 1), Math.Round(stay.End, 1)));
    }

    /// <summary>The way down is drawn from beside it, and after the landing the view rises over the place, for every lander.</summary>
    [Theory]
    [MemberData(nameof(All))]
    public void TheLandingIsSeenFromTheSide(int n)
    {
        var craft = Lander(n);
        var view = new LandingView(M(n), craft);
        Assert.Equal("299", view.BodyId);
        Assert.InRange((AstroTime.ToJulianDayTT(Event(n, "Entering the atmosphere").Utc) - view.FromJd) * 1440, 9.9, 10.1);
        foreach (double minutes in new[] { -9.0, -1, 0.5, 5, 30, 62, 200 })
        {
            double jd = AstroTime.ToJulianDayTT(Event(n, "Entering the atmosphere").Utc) + minutes / 1440;
            var at = craft.PositionAt(jd) - Sky.Body("299").PositionAt(jd);
            Assert.NotNull(view.At(jd, at, view.GroundRadiusKm / AuKm, 1));
        }
    }
}
