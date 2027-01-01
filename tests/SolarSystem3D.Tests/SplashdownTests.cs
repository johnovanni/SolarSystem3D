using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// The Apollo capsules come down on Earth, and are shown as any other landing (the owner, 2026-12-28: "I don't actually see many of the Apollo landings on Earth. They often happen on the far side of
/// Earth's globe, from the camera's point of view"). The places are those of the mission reports (Apollo 14: NASA SP-4029), as in <see cref="ApolloOnEarthTests"/>.
/// </summary>
public class SplashdownTests
{
    public static IEnumerable<object[]> Splashdowns =>
    [
        ["apollo8", "1968-12-27 15:37:13", "1968-12-27 15:51:42", 8.125, -165.02],
        ["apollo10", "1969-05-26 16:37:54", "1969-05-26 16:52:23", -15.03, -164.65],
        ["apollo11", "1969-07-24 16:35:06", "1969-07-24 16:50:35", 13.30, -169.15],
        ["apollo12", "1969-11-24 20:44:19", "1969-11-24 20:58:25", -15.86667, -165.16667],
        ["apollo13", "1970-04-17 17:53:46", "1970-04-17 18:07:41", -21.64, -165.36167],
        ["apollo14", "1971-02-09 20:50:47", "1971-02-09 21:05:00", -27.02, -172.67],
        ["apollo15", "1971-08-07 20:32:55", "1971-08-07 20:45:53", 26.13, -158.14],
        ["apollo16", "1972-04-27 19:31:31", "1972-04-27 19:45:05", -0.70, -156.2167],
        ["apollo17", "1972-12-19 19:11:38", "1972-12-19 19:24:59", -17.88, -166.11],
    ];

    private static Mission Get(string id) => MissionCatalog.All.Single(m => m.Id == id);
    private static DateTime Utc(string text) => DateTime.SpecifyKind(DateTime.Parse(text, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc);

    [Theory, MemberData(nameof(Splashdowns))]
    public void TheCapsuleLandsAtItsPublishedPlace(string id, string air, string home, double latitude, double longitude)
    {
        var m = Get(id);
        var site = m.Main.Landing!;
        Assert.Equal(("399", (double?)latitude, longitude, Utc(home)), (site.BodyId, site.MapLatitudeDeg, site.EastLongitudeDeg, site.TouchdownUtc));
        Assert.True(site.IsAtSea);
        Assert.Equal((Utc(air), Utc(home)), (m.Events.Single(e => e.Name == "Into the air").Utc, m.Events.Single(e => e.Name == "Home").Utc));
        Assert.Equal(m.Events[^1], m.Events.Single(e => e.Name == "Home"));
        Assert.Contains("splashes down", m.Events[^1].Message);
        Assert.Contains("USS", m.Events[^1].Message);
        // The mark stays for a day, where the clock stops, and turns with Earth.
        Assert.Equal((Utc(home).AddDays(1), Utc(home).AddDays(1)), (m.Main.EndUtc, m.EndUtc));
        var craft = Spacecraft.For(m.Main, Sky);
        double landed = AstroTime.ToJulianDayTT(site.TouchdownUtc);
        Assert.True((craft.RelativePositionAt(landed - 0.5 / 86_400) - craft.RelativePositionAt(landed + 0.5 / 86_400)).Length * 149_597_870.7 < 40, "the capsule jumps"); // Earth itself goes 30 km in a second
    }

    /// <summary>From ten minutes before the air until the clock stops, the camera is over the horizon of the splashdown place, and so has it in view.</summary>
    [Theory, MemberData(nameof(Splashdowns))]
    public void TheCameraIsOnTheSideOfEarthWhereItComesDown(string id, string air, string home, double latitude, double longitude)
    {
        _ = (latitude, longitude);
        var m = Get(id);
        var craft = Spacecraft.For(m.Main, Sky);
        var view = new LandingView(m, craft);
        foreach (var utc in new[] { Utc(air).AddMinutes(-9), Utc(air), Utc(air).AddMinutes(5), Utc(home).AddSeconds(-1), Utc(home), Utc(home).AddMinutes(10), Utc(home).AddHours(12), Utc(home).AddHours(24) })
        {
            double jd = AstroTime.ToJulianDayTT(utc);
            var at = craft.RelativePositionAt(jd) - Sky.PositionAt("399", jd);
            var pose = view.At(jd, at, 6378.137 / 149_597_870.7, 1)!.Value;
            var (eye, site) = (at - pose.Look, craft.Landing!.FromCenterAt(jd));
            double up = 90 - Math.Acos(Vector3d.Dot((eye - site).Normalized(), site.Normalized())) * 180 / Math.PI;
            Assert.True(up > (utc < Utc(air) ? 0 : 5), $"{m.Name} {utc:u}: the camera is {up:F0} degrees above the horizon of the splashdown place");
        }
    }

    [Fact]
    public void ThePanelSaysThatItSplashedDown()
    {
        var m = Get("apollo8");
        var craft = Spacecraft.For(m.Main, Sky);
        var rows = MissionFacts.At(craft, Sky, Utc("1968-12-27 20:00:00"))!.Rows;
        Assert.Contains(rows, r => r is { Label: "Splashdown place" } && r.Value == "the Pacific, southwest of Hawaii, 8.125° N, 165.020° W");
        Assert.Contains(rows, r => r is ("Splashed down", "December 27, 1968, 15:51 UTC"));
        Assert.Contains(rows, r => r.Label == "Accuracy" && r.Value.StartsWith("The marker is within 1 km of the published splashdown place, and it turns with Earth.", StringComparison.Ordinal));
        Assert.DoesNotContain(rows, r => r.Label.Contains("surface", StringComparison.Ordinal) || r.Label.Contains("anding", StringComparison.Ordinal));
        var down = MissionFacts.At(craft, Sky, Utc("1968-12-27 15:45:00"))!.Rows;
        Assert.Contains(down, r => r.Label == "Height above the sea");
        Assert.Contains(down, r => r.Label == "Distance to the splashdown place");
        // West of the prime meridian is not "-23.4 degrees east".
        var moon = Get("apollo12");
        Assert.Contains(MissionFacts.At(Spacecraft.For(moon.CraftFor("lm"), Sky), Sky, Utc("1969-11-19 12:00:00"))!.Rows, r => r.Label == "Landing place" && r.Value.EndsWith("3.013° S, 23.422° W", StringComparison.Ordinal));
    }

    /// <summary>The view of a launch is for the launch: on the way home the camera once looked at the capsule from where it had left Earth days before, and so at the far side of Earth.
    /// A craft that passes Earth on its way, as Juno does, is seen as before.</summary>
    [Fact]
    public void TheLaunchViewIsNotForTheWayHome()
    {
        foreach (var m in MissionCatalog.All)
        {
            var session = new MissionSession();
            session.Start(m, () => new BeforeMission(DateTime.UtcNow, false, false, "", null, null));
            var track = PathData.Default.Track(m.Main.NaifId);
            var launch = m.Events[0];
            if (launch.LookAtBodyId is not { } body || m.Main.CarriedById is not null) continue;
            double left = track.Stretches.SkipWhile(s => s.CenterId == body).Select(s => s.Start).FirstOrDefault(double.PositiveInfinity);
            Assert.Equal(track.CenterIdAt(AstroTime.ToJulianDayTT(launch.Utc.AddMinutes(1))) == body, session.LeavingDirection(body, launch.Utc.AddMinutes(1)) is not null);
            foreach (var e in m.Events.Where(e => AstroTime.ToJulianDayTT(e.Utc) > left))
            {
                session.FollowFor(m.Events[0]);
                bool comesHome = track.CenterIdAt(track.EndJd) == body, isThere = track.Covers(AstroTime.ToJulianDayTT(e.Utc)) && track.CenterIdAt(AstroTime.ToJulianDayTT(e.Utc)) == body;
                bool expected = isThere && !comesHome && track.CenterIdAt(AstroTime.ToJulianDayTT(launch.Utc + launch.SlowHalfWidth)) == body;
                Assert.True(session.LeavingDirection(body, e.Utc) is not null == expected, $"{m.Name}, {e.Name}");
            }
        }
    }
}
