using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>
/// Apollo's places over Earth, as its reports print them, on Earth as the app turns it (SS-023). The paths were first made with the simple Earth of NASA's planet file, which is 0.07 degrees
/// behind the true one: the splashdowns were 7.3 to 8.6 km off, to the west, and so were the launch pads and every row given over Earth. The places here are written out from the reports, and Earth
/// is AstroCore's: nothing comes from the tool that makes the paths.
/// </summary>
public class ApolloOnEarthTests(ITestOutputHelper output)
{
    private const double Flattening = 1 / 298.257223563;

    /// <summary>Where the splashdowns were, from the mission reports (Apollo 14: NASA SP-4029), as on a map: within 1 km.</summary>
    [Theory]
    [InlineData("apollo8", "1968-12-21T12:51:00", "147:00:42", 8.125, -165.02)]
    [InlineData("apollo10", "1969-05-18T16:49:00", "192:03:23", -15.03, -164.65)]
    [InlineData("apollo11", "1969-07-16T13:32:00", "195:18:35", 13.30, -169.15)]
    [InlineData("apollo12", "1969-11-14T16:22:00", "244:36:25", -15.86667, -165.16667)]
    [InlineData("apollo13", "1970-04-11T19:13:00", "142:54:41", -21.64, -165.36167)]
    [InlineData("apollo14", "1971-01-31T21:03:02", "216:01:58.1", -27.02, -172.67)]
    [InlineData("apollo15", "1971-07-26T13:34:00", "295:11:53.0", 26.13, -158.14)]
    [InlineData("apollo16", "1972-04-16T17:54:00", "265:51:05", -0.70, -156.2167)]
    [InlineData("apollo17", "1972-12-07T05:33:00", "301:51:59", -17.88, -166.11)]
    public void SplashesDownWhereItDid(string mission, string rangeZero, string get, double latitude, double longitude)
    {
        double off = KmFrom(mission, rangeZero, get, latitude, longitude);
        output.WriteLine($"{mission} {off:F3} km from its splashdown place");
        Assert.InRange(off, 0, 1);
    }

    /// <summary>
    /// When each opened its parachutes, by the mission reports (Apollo 12: NASA SP-4029): the drogues at 24,000 feet and the main ones at 11,000, over the splashdown place (SS-095). The paths once
    /// came down on one smooth curve, and slid over the sea for the last five to seven minutes. Apollo 11's and 14's main parachutes and all of Apollo 13's have no time printed: theirs are as on the
    /// other missions.
    /// </summary>
    [Theory]
    [InlineData("apollo8", "1968-12-21T12:51:00", "146:54:47.8", "146:55:38.9")]
    [InlineData("apollo10", "1969-05-18T16:49:00", "191:57:18", "191:58:05")]
    [InlineData("apollo11", "1969-07-16T13:32:00", "195:12:06.9", null)]
    [InlineData("apollo12", "1969-11-14T16:22:00", "244:30:39.7", "244:31:30.2")]
    [InlineData("apollo13", "1970-04-11T19:13:00", null, null)]
    [InlineData("apollo14", "1971-01-31T21:03:02", "215:56:08", null)]
    [InlineData("apollo15", "1971-07-26T13:34:00", "295:06:46", "295:07:34")]
    [InlineData("apollo16", "1972-04-16T17:54:00", "265:45:26", "265:46:16")]
    [InlineData("apollo17", "1972-12-07T05:33:00", "301:46:22", "301:47:13")]
    public void ComesDownOnItsParachutes(string mission, string rangeZero, string? drogues, string? mains)
    {
        const double foot = 0.0003048;
        var craft = MissionCatalog.All.Single(m => m.Id == mission).Main;
        var site = craft.Landing!;
        double end = PathData.Default.Track(craft.NaifId).EndJd;
        if (drogues is not null) Assert.InRange(Height(mission, rangeZero, drogues), 24_000 * foot - 0.1, 24_000 * foot + 0.1);
        if (mains is not null) Assert.InRange(Height(mission, rangeZero, mains), 11_000 * foot - 0.1, 11_000 * foot + 0.1);
        double before = double.MaxValue, mostOff = 0;
        for (double seconds = 300; seconds >= 0.5; seconds -= 0.5)
        {
            double jd = end - seconds / 86_400;
            var place = ApolloChecks.From(craft, "399", jd);
            double height = HeightOf(place, jd);
            Assert.True(height < before, $"{mission} is {height:F4} km up {seconds} s before the splashdown, and was {before:F4} km up half a second earlier");
            Assert.InRange(height, seconds * 0.007, seconds * 0.025);   // it meets the sea at about 30 feet a second, and not before
            mostOff = Math.Max(mostOff, (place - site.FromCenterAt(jd) * GlobeGeometry.AuKm).Length - height);
            before = height;
        }
        output.WriteLine($"{mission} up to {mostOff:F3} km from over its splashdown place on its parachutes");
        Assert.InRange(mostOff, -0.1, 0.1);
    }

    /// <summary>The most it was slowed on the way down, in g, as NASA SP-4029 prints it: the way down goes through the air as a capsule does. The calculated way has the printed peak (7.19 g for Apollo 16); stored to some meters, as the paths are, its few seconds are rounded off by up to 0.9 g.</summary>
    [Theory]
    [InlineData("apollo8", 6.84), InlineData("apollo10", 6.78), InlineData("apollo11", 6.56), InlineData("apollo12", 6.57), InlineData("apollo13", 5.56)]
    [InlineData("apollo14", 6.76), InlineData("apollo15", 6.23), InlineData("apollo16", 7.19), InlineData("apollo17", 6.49)]
    public void IsSlowedAsMuchAsPrinted(string mission, double most)
    {
        var craft = MissionCatalog.All.Single(m => m.Id == mission).Main;
        double end = PathData.Default.Track(craft.NaifId).EndJd, second = 1 / 86_400.0, found = 0, lowest = double.MaxValue;
        for (double before = 840; before >= 400; before -= 1)
        {
            double jd = end - before * second, step = 4 * second;
            Vector3d at(double t) => ApolloChecks.From(craft, "399", t);
            var (a, b, c) = (at(jd - step), at(jd), at(jd + step));
            var pull = b * (-398_600.44 / Math.Pow(b.Length, 3));
            found = Math.Max(found, ((a + c - b * 2) * (1 / 16.0) - pull).Length / 0.00980665);
            lowest = Math.Min(lowest, HeightOf(b, jd));
        }
        output.WriteLine($"{mission} {found:F2} g, {most} printed; {lowest:F1} km up at the least");
        Assert.InRange(found, most - 1, most + 0.3);
    }

    /// <summary>
    /// Just before the touchdown every craft's own path is at the place that is marked, within 200 m. The pins of all nine Apollo splashdowns were 0.5 to 17 km off, as their latitudes are
    /// printed as on a map and were read as from Earth's center: "Apollo 8 overshoots its landing place" (the owner, 2026-12-31, SS-094).
    /// </summary>
    [Fact]
    public void EveryPathEndsAtThePlaceMarked()
    {
        var wrong = new List<string>();
        int count = 0;
        foreach (var mission in MissionCatalog.All)
            foreach (var craft in mission.Craft.Where(c => LandingSite.IsOnTheGround(c.Landing)))
            {
                count++;
                var site = craft.Landing!;
                double jd = site.LandedFromJd(PathData.Default.Track(craft.NaifId)) - 0.02 / 86_400;
                double off = (ApolloChecks.From(craft, site.BodyId, jd) - site.FromCenterAt(jd) * GlobeGeometry.AuKm).Length;
                if (off > 0.2) wrong.Add($"{mission.Id}/{craft.Id} {off:F3} km");
            }
        Assert.InRange(count, 40, 200);
        Assert.True(wrong.Count == 0, string.Join(", ", wrong));
    }

    /// <summary>The panel gives the latitude of a place on Earth as a map does, and as it was printed.</summary>
    [Theory]
    [InlineData("apollo8", "8.125\u00B0 N"), InlineData("apollo14", "27.02\u00B0 S"), InlineData("apollo15", "26.13\u00B0 N"), InlineData("change5", "42.34\u00B0 N"), InlineData("osiris-rex", "40.39\u00B0 N")]
    public void TheLatitudeShownIsAMaps(string mission, string latitude)
    {
        var craft = MissionCatalog.All.Single(m => m.Id == mission).Craft.Single(c => c.Landing?.BodyId == GroundFacts.EarthId);
        Assert.Equal(latitude, craft.Landing!.LatitudeText);
    }

    /// <summary>
    /// Every one starts at its launch pad (39A, and 39B for Apollo 10), at its lift-off: within 1 km. The mission reports of Apollo 12 and 14 to 17 do not print the way up to orbit, and their
    /// paths once began with the burn toward the Moon: "Apollo 17 appears to launch from South America" (the owner, 2026-12-22).
    /// </summary>
    [Theory]
    [InlineData("apollo8", "1968-12-21T12:51:00", "0:00:00.7", 28.60839, -80.60433)]
    [InlineData("apollo10", "1969-05-18T16:49:00", "0:00:00.6", 28.62728, -80.62072)]
    [InlineData("apollo11", "1969-07-16T13:32:00", "0:00:00.6", 28.60839, -80.60433)]
    [InlineData("apollo13", "1970-04-11T19:13:00", "0:00:00.65", 28.60839, -80.60433)]
    [InlineData("apollo12", "1969-11-14T16:22:00", "0:00:00.7", 28.60839, -80.60433)]
    [InlineData("apollo14", "1971-01-31T21:03:02", "0:00:00.6", 28.60839, -80.60433)]
    [InlineData("apollo15", "1971-07-26T13:34:00", "0:00:00.6", 28.60839, -80.60433)]
    [InlineData("apollo16", "1972-04-16T17:54:00", "0:00:00.6", 28.60839, -80.60433)]
    [InlineData("apollo17", "1972-12-07T05:33:00", "0:00:00.6", 28.60839, -80.60433)]
    public void LiftsOffFromItsPad(string mission, string rangeZero, string get, double latitude, double longitude)
    {
        double off = KmFrom(mission, rangeZero, get, latitude, longitude);
        output.WriteLine($"{mission} {off:F3} km from its pad");
        Assert.InRange(off, 0, 1);
    }

    /// <summary>
    /// The launches whose mission reports have none, by the Saturn V flight evaluation reports: where the first and the second stage were let go, and where each came into orbit, over the
    /// place printed (0.01 degrees) and at the height printed (0.2 km).
    /// </summary>
    [Theory]
    [InlineData("apollo12", "1969-11-14T16:22:00", "0:02:42.40", 28.871, -79.677, 68.7)]
    [InlineData("apollo12", "1969-11-14T16:22:00", "0:09:13.20", 31.925, -63.934, 190.4)]
    [InlineData("apollo12", "1969-11-14T16:22:00", "0:11:43.91", 32.682, -53.131, 190.9)]
    [InlineData("apollo14", "1971-01-31T21:03:02", "0:02:44.80", 28.815, -79.649, 67.9)]
    [InlineData("apollo14", "1971-01-31T21:03:02", "0:09:20.00", 31.030, -63.681, 188.2)]
    [InlineData("apollo14", "1971-01-31T21:03:02", "0:11:50.56", 31.246, -52.983, 190.9)]
    [InlineData("apollo15", "1971-07-26T13:34:00", "0:02:41.20", 28.748, -79.661, 70.1)]
    [InlineData("apollo15", "1971-07-26T13:34:00", "0:09:10.10", 29.843, -63.922, 176.3)]
    [InlineData("apollo15", "1971-07-26T13:34:00", "0:11:44.67", 29.365, -53.081, 172.6)]
    [InlineData("apollo16", "1972-04-16T17:54:00", "0:02:43.50", 28.872, -79.667, 67.7)]
    [InlineData("apollo16", "1972-04-16T17:54:00", "0:09:20.50", 31.949, -63.746, 173.0)]
    [InlineData("apollo16", "1972-04-16T17:54:00", "0:11:56.21", 32.695, -52.530, 172.9)]
    [InlineData("apollo17", "1972-12-07T05:33:00", "0:02:42.90", 28.580, -79.637, 68.1)]
    [InlineData("apollo17", "1972-12-07T05:33:00", "0:09:20.60", 26.865, -63.831, 172.6)]
    [InlineData("apollo17", "1972-12-07T05:33:00", "0:11:52.66", 24.680, -53.810, 170.5)]
    public void ClimbsAsTheSaturnReportsPrint(string mission, string rangeZero, string get, double latitude, double longitude, double heightKm)
    {
        PassesOverThePlacesPrinted(mission, rangeZero, get, latitude, longitude);
        double height = Height(mission, rangeZero, get);
        output.WriteLine($"{height:F2} km up, {heightKm} printed");
        Assert.InRange(height, heightKm - 0.2, heightKm + 0.2);
    }

    /// <summary>Between those rows the climb is a smooth curve. The height printed for the second stage's center engine cutoff, which the paths do not use, says how good it is: within 6 km.</summary>
    [Theory]
    [InlineData("apollo12", "1969-11-14T16:22:00", "0:07:40.75", 186.1)]
    [InlineData("apollo14", "1971-01-31T21:03:02", "0:07:43.09", 181.7)]
    [InlineData("apollo15", "1971-07-26T13:34:00", "0:07:39.56", 178.2)]
    [InlineData("apollo16", "1972-04-16T17:54:00", "0:07:41.77", 171.1)]
    [InlineData("apollo17", "1972-12-07T05:33:00", "0:07:41.21", 173.0)]
    public void TheMiddleOfTheClimbIsNearTheHeightPrinted(string mission, string rangeZero, string get, double heightKm)
    {
        double height = Height(mission, rangeZero, get);
        output.WriteLine($"{mission} {height:F1} km up, {heightKm} printed");
        Assert.InRange(height, heightKm - 6, heightKm + 6);
    }

    /// <summary>From the insertion to the burn toward the Moon each goes round Earth in its parking orbit, 160 to 205 km up over the ellipsoid.</summary>
    [Theory]
    [InlineData("apollo12", "1969-11-14T16:22:00", "0:11:43.91", "2:47:22.7")]
    [InlineData("apollo14", "1971-01-31T21:03:02", "0:11:50.56", "2:28:32.4")]
    [InlineData("apollo15", "1971-07-26T13:34:00", "0:11:44.67", "2:50:02.9")]
    [InlineData("apollo16", "1972-04-16T17:54:00", "0:11:56.21", "2:33:36.5")]
    [InlineData("apollo17", "1972-12-07T05:33:00", "0:11:52.66", "3:12:36.6")]
    public void GoesRoundEarthUntilTheBurn(string mission, string rangeZero, string insertion, string ignition)
    {
        var zero = DateTime.SpecifyKind(DateTime.Parse(rangeZero, CultureInfo.InvariantCulture), DateTimeKind.Utc);
        double from = AstroTime.ToJulianDayTT(ApolloChecks.Get(zero, insertion)), to = AstroTime.ToJulianDayTT(ApolloChecks.Get(zero, ignition));
        var craft = MissionCatalog.All.Single(m => m.Id == mission).Main;
        double least = double.MaxValue, most = 0;
        for (double jd = from; jd <= to; jd += 20.0 / 86_400)
        {
            double height = HeightOf(ApolloChecks.From(craft, "399", jd), jd);
            (least, most) = (Math.Min(least, height), Math.Max(most, height));
        }
        output.WriteLine($"{mission} {least:F1} to {most:F1} km up for {(to - from) * 24:F2} hours");
        Assert.InRange(least, 160, 205);
        Assert.InRange(most, 160, 205);
    }

    /// <summary>The launch is at the lift-off, on the pad, and the burn toward the Moon is an event of its own, when the third stage fires again: within a second.</summary>
    [Theory]
    [InlineData("apollo8", "1968-12-21T12:51:00", "0:00:00.7", "2:50:37.1")]
    [InlineData("apollo10", "1969-05-18T16:49:00", "0:00:00.6", "2:33:27.6")]
    [InlineData("apollo11", "1969-07-16T13:32:00", "0:00:00.6", "2:44:16.2")]
    [InlineData("apollo12", "1969-11-14T16:22:00", "0:00:00.7", "2:47:22.7")]
    [InlineData("apollo13", "1970-04-11T19:13:00", "0:00:00.65", "2:35:46.4")]
    [InlineData("apollo14", "1971-01-31T21:03:02", "0:00:00.6", "2:28:32.4")]
    [InlineData("apollo15", "1971-07-26T13:34:00", "0:00:00.6", "2:50:02.9")]
    [InlineData("apollo16", "1972-04-16T17:54:00", "0:00:00.6", "2:33:36.5")]
    [InlineData("apollo17", "1972-12-07T05:33:00", "0:00:00.6", "3:12:36.6")]
    public void LaunchesAndLeavesForTheMoonAtTheTimesPrinted(string mission, string rangeZero, string liftOff, string ignition)
    {
        var m = MissionCatalog.All.Single(m => m.Id == mission);
        var zero = DateTime.SpecifyKind(DateTime.Parse(rangeZero, CultureInfo.InvariantCulture), DateTimeKind.Utc);
        Assert.Equal(["Launch", "Toward the Moon"], m.Events.Take(2).Select(e => e.Name));
        Assert.InRange((m.Events[0].Utc - ApolloChecks.Get(zero, liftOff)).TotalSeconds, 0, 1);
        Assert.InRange((m.Events[1].Utc - ApolloChecks.Get(zero, ignition)).TotalSeconds, -1, 1);
        Assert.DoesNotContain("path starts", m.Events[0].Message, StringComparison.Ordinal);
    }

    /// <summary>The departure for the Moon, a midcourse correction and the entry, over the places that the reports print: within 0.01 degrees, their last digit.</summary>
    [Theory]
    [InlineData("apollo8", "1968-12-21T12:51:00", "2:56:05.5", 21.48, -143.92)]
    [InlineData("apollo8", "1968-12-21T12:51:00", "104:00:08", -5.67, -57.33)]
    [InlineData("apollo8", "1968-12-21T12:51:00", "146:46:12.8", 20.83, 176.89)]
    [InlineData("apollo10", "1969-05-18T16:49:00", "2:39:20.5", -13.63, 159.92)]
    [InlineData("apollo10", "1969-05-18T16:49:00", "26:33:03.9", 26.34, -49.85)]
    [InlineData("apollo10", "1969-05-18T16:49:00", "191:48:54.5", -23.60, 174.39)]
    [InlineData("apollo11", "1969-07-16T13:32:00", "2:50:13.2", 9.98, -164.84)]
    [InlineData("apollo11", "1969-07-16T13:32:00", "150:30:07.4", -13.16, -37.83)]
    [InlineData("apollo11", "1969-07-16T13:32:00", "195:03:05.7", -3.19, 171.96)]
    [InlineData("apollo12", "1969-11-14T16:22:00", "2:53:03.9", 15.83, -154.98)]
    [InlineData("apollo12", "1969-11-14T16:22:00", "188:27:20.2", 15.88, 137.78)]
    [InlineData("apollo12", "1969-11-14T16:22:00", "244:22:19.1", -13.80, 173.52)]
    [InlineData("apollo13", "1970-04-11T19:13:00", "2:41:47.2", -8.92, 167.21)]
    [InlineData("apollo13", "1970-04-11T19:13:00", "105:18:42.0", 19.50, -136.90)]
    [InlineData("apollo13", "1970-04-11T19:13:00", "142:40:45.7", -28.23, 173.44)]
    [InlineData("apollo14", "1971-01-31T21:03:02", "2:34:31.9", -19.53, 141.72)]
    [InlineData("apollo14", "1971-01-31T21:03:02", "30:36:18.1", 28.87, -130.37)]
    [InlineData("apollo14", "1971-01-31T21:03:02", "215:47:45.3", -36.36, 165.80)]
    [InlineData("apollo15", "1971-07-26T13:34:00", "2:56:03.6", 24.97, -142.13)]
    [InlineData("apollo15", "1971-07-26T13:34:00", "291:57:12.2", -38.44, 102.58)]
    [InlineData("apollo15", "1971-07-26T13:34:00", "294:58:54.7", 14.23, -175.02)]
    [InlineData("apollo16", "1972-04-16T17:54:00", "2:39:28", -11.98333, 162.48333)]
    [InlineData("apollo16", "1972-04-16T17:54:00", "214:35:03", -3.76667, 74.53333)] // the burn's start: its end, 22 s later, is printed 353 km aside (inconsistency 125)
    [InlineData("apollo16", "1972-04-16T17:54:00", "265:37:31", -19.86667, -162.13333)]
    [InlineData("apollo17", "1972-12-07T05:33:00", "3:18:28", 5.14, -53.86)]
    [InlineData("apollo17", "1972-12-07T05:33:00", "35:30:02", -17.04, -22.82)]
    [InlineData("apollo17", "1972-12-07T05:33:00", "301:38:38", 0.71, -173.34)]
    public void PassesOverThePlacesPrinted(string mission, string rangeZero, string get, double latitude, double longitude)
    {
        var (km, jd) = Place(mission, rangeZero, get);
        var fixedKm = Earth.ToBodyFixedKm(km / GlobeGeometry.AuKm, jd);
        double east = Math.Atan2(fixedKm.Y, fixedKm.X) / Frames.Deg;
        double north = MapLatitude(fixedKm);
        double eastOff = Math.IEEERemainder(east - longitude, 360) * Math.Cos(latitude * Frames.Deg);
        output.WriteLine($"{mission} {get,-12} {fixedKm.Length,10:N0} km out: {eastOff,8:F4} degrees east, {north - latitude,8:F4} north of the place printed");
        Assert.InRange(eastOff, -0.01, 0.01);
        Assert.InRange(north - latitude, -0.01, 0.01);
    }

    private static double Height(string mission, string rangeZero, string get)
    {
        var (km, jd) = Place(mission, rangeZero, get);
        return HeightOf(km, jd);
    }

    /// <summary>The height over the ellipsoid of a place from Earth's center.</summary>
    private static double HeightOf(Vector3d km, double jd)
    {
        var own = Earth.ToBodyFixedKm(km / GlobeGeometry.AuKm, jd);
        double e2 = Flattening * (2 - Flattening), latitude = MapLatitude(own) * Frames.Deg, sin = Math.Sin(latitude);
        return Math.Sqrt(own.X * own.X + own.Y * own.Y) * Math.Cos(latitude) + own.Z * sin - 6378.137 * Math.Sqrt(1 - e2 * sin * sin);
    }

    private static readonly LandingSite Earth = new(GroundFacts.EarthId, 0, 0, DateTime.UnixEpoch, "Earth");

    private static (Vector3d Km, double Jd) Place(string mission, string rangeZero, string get)
    {
        var craft = MissionCatalog.All.Single(m => m.Id == mission).Main;
        var utc = ApolloChecks.Get(DateTime.SpecifyKind(DateTime.Parse(rangeZero, CultureInfo.InvariantCulture), DateTimeKind.Utc), get);
        var track = PathData.Default.Track(craft.NaifId);
        double jd = Math.Clamp(AstroTime.ToJulianDayTT(utc), track.StartJd, track.EndJd);   // the path begins and ends then, to a few hundredths of a second
        Assert.Equal(AstroTime.ToJulianDayTT(utc), jd, 0.1 / 86_400);
        return (ApolloChecks.From(craft, "399", jd), jd);
    }

    private static double KmFrom(string mission, string rangeZero, string get, double latitude, double longitude)
    {
        var (km, jd) = Place(mission, rangeZero, get);
        double centric = Math.Atan(Math.Tan(latitude * Frames.Deg) * Math.Pow(1 - Flattening, 2)) / Frames.Deg;   // from a map's latitude to that from Earth's center
        var site = new LandingSite(GroundFacts.EarthId, centric, longitude, DateTime.UnixEpoch, "");
        return (km - site.FromCenterAt(jd) * GlobeGeometry.AuKm).Length;
    }

    /// <summary>The latitude as on a map, square to the ellipsoid, of a place in the axes that turn with Earth.</summary>
    private static double MapLatitude(Vector3d km)
    {
        double e2 = Flattening * (2 - Flattening), p = Math.Sqrt(km.X * km.X + km.Y * km.Y), latitude = Math.Atan2(km.Z, p * (1 - e2));
        for (int k = 0; k < 6; k++)
        {
            double sin = Math.Sin(latitude);
            latitude = Math.Atan2(km.Z + e2 * 6378.137 / Math.Sqrt(1 - e2 * sin * sin) * sin, p);
        }
        return latitude / Frames.Deg;
    }
}
