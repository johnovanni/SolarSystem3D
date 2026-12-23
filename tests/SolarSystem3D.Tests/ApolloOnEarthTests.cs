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

    /// <summary>The four whose reports print the way up to orbit start at their launch pads (39A, and 39B for Apollo 10): within 1 km.</summary>
    [Theory]
    [InlineData("apollo8", "1968-12-21T12:51:00", "0:00:00.7", 28.60839, -80.60433)]
    [InlineData("apollo10", "1969-05-18T16:49:00", "0:00:00.6", 28.62728, -80.62072)]
    [InlineData("apollo11", "1969-07-16T13:32:00", "0:00:00.6", 28.60839, -80.60433)]
    [InlineData("apollo13", "1970-04-11T19:13:00", "0:00:00.65", 28.60839, -80.60433)]
    public void LiftsOffFromItsPad(string mission, string rangeZero, string get, double latitude, double longitude)
    {
        double off = KmFrom(mission, rangeZero, get, latitude, longitude);
        output.WriteLine($"{mission} {off:F3} km from its pad");
        Assert.InRange(off, 0, 1);
    }

    /// <summary>The departure for the Moon, a midcourse correction and the entry, over the places that the reports print: within 0.01 degrees, their last digit.</summary>
    [Theory]
    [InlineData("apollo8", "1968-12-21T12:51:00", "2:56:05.5", 21.48, -143.02)]
    [InlineData("apollo8", "1968-12-21T12:51:00", "104:00:08", -5.67, -57.33)]
    [InlineData("apollo8", "1968-12-21T12:51:00", "146:46:12.8", 20.83, -179.89)]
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
    [InlineData("apollo16", "1972-04-16T17:54:00", "214:35:25", -3.76667, 74.50)]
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
