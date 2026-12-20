using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>Hayabusa2 on its way, at Ryugu with its two touches, home again and past Torifune, and MASCOT's fall and bounces.</summary>
public class Hayabusa2Tests(ITestOutputHelper output)
{
    private const string Ryugu = "20162173", Torifune = "20098943";
    private static Mission Hayabusa2 => MissionCatalog.All.Single(m => m.Id == "hayabusa2");
    private static Spacecraft Craft => Spacecraft.For(Hayabusa2.Main, Sky);
    private static Spacecraft Mascot => Spacecraft.For(Hayabusa2.CraftFor("mascot"), Sky);
    private static double Height(Spacecraft craft, DateTime utc) => 1000 * SurfaceHeight.Km(Sky.Body(Ryugu), craft.PositionAt(AstroTime.ToJulianDayTT(utc)), utc);
    private static double Away(Spacecraft craft, string body, DateTime utc) => AstroTime.ToJulianDayTT(utc) is var jd ? (craft.PositionAt(jd) - Sky.Body(body).PositionAt(jd)).Length * AuKm : 0;

    [Fact]
    public void Hayabusa2MatchesItsSources() => PathsMatch("hayabusa2", output, 0.0005);

    [Fact]
    public void EarthIsPassedAsPublished() => output.WriteLine($"{ClosestApproach(Hayabusa2, "Earth", 3_090, true):F1} km");

    /// <summary>Both touches reach the ground of the app's own Ryugu at the time of the event, and the craft does not stay: a quarter of an hour before and after it is above it.</summary>
    [Theory]
    [InlineData("First touch", "2019-02-21 22:29:10", 4.3, 207.3)]
    [InlineData("Second touch", "2019-07-11 01:06:20", 10.2, 301.0)]
    public void BothTouchesReachTheGround(string name, string at, double latitude, double longitude)
    {
        var utc = Utc(at);
        Assert.Equal(utc, Hayabusa2.Events.Single(e => e.Name == name).Utc);
        Assert.InRange(Height(Craft, utc), -0.5, 1);
        foreach (int s in new[] { -900, -60, -5, 5, 60, 900 }) Assert.True(Height(Craft, utc.AddSeconds(s)) > (Math.Abs(s) > 800 ? 4 : 0), $"{s} s: {Height(Craft, utc.AddSeconds(s)):F1} m");
        Assert.True(Height(Craft, utc.AddMinutes(15)) > 200);
        var place = LandingSites.Mascot.ToBodyFixedKm(Craft.Track.RelativeAt(AstroTime.ToJulianDayTT(utc)), AstroTime.ToJulianDayTT(utc));
        Assert.Equal(latitude, Math.Asin(place.Z / place.Length) * 180 / Math.PI, 0.2);
        Assert.Equal(longitude, (Math.Atan2(place.Y, place.X) * 180 / Math.PI + 360) % 360, 0.2);
        Assert.Null(Hayabusa2.Main.Landing); // it flies on
    }

    /// <summary>In its sixteen months at Ryugu the craft is never under the ground, and never leaps, though its path is made from five kinds of files.</summary>
    [Fact]
    public void TheStayAtRyuguHasNoLeap()
    {
        var craft = Craft;
        double lowest = double.MaxValue;
        for (var utc = Utc("2018-06-27"); utc < Utc("2019-11-15"); utc = utc.AddMinutes(47))
            if (Away(craft, Ryugu, utc) < 1.5) lowest = Math.Min(lowest, Height(craft, utc));
        output.WriteLine($"{lowest:F1} m at the lowest");
        Assert.True(lowest > 0);
        foreach (var (a, b) in new[] { ("2018-10-02 20:00", "2018-10-03 06:00"), ("2019-02-21 20:00", "2019-02-22 04:00"), ("2019-07-11 00:00", "2019-07-11 06:00"), ("2019-03-08 00:00", "2019-03-08 08:00") })
        {
            Vector3d Place(DateTime utc) => AstroTime.ToJulianDayTT(utc) is var jd ? craft.PositionAt(jd) - Sky.Body(Ryugu).PositionAt(jd) : default;
            var last = Place(Utc(a));
            for (var utc = Utc(a).AddSeconds(10); utc < Utc(b); utc = utc.AddSeconds(10))
            {
                var now = Place(utc);
                Assert.True((now - last).Length * AuKm < 0.02, $"{utc:u}: {(now - last).Length * AuKm * 1000:F0} m in 10 s");
                last = now;
            }
        }
    }

    [Fact]
    public void MascotRestsOnRyugu()
    {
        var mascot = Mascot;
        var reference = Load("hayabusa2").GetProperty("mascot");
        Assert.InRange((Km(reference.GetProperty("km")) - LandingSites.Mascot.BodyFixedKm!.Value).Length, 0, 2e-6);
        foreach (var r in reference.GetProperty("rows").EnumerateArray())
        {
            double jd = r.GetProperty("jdTdb").GetDouble();
            if (jd > Jd("2018-10-03 02:12")) continue; // the last two minutes are moved onto the ground
            Assert.InRange((LandingSites.Mascot.ToBodyFixedKm(mascot.Track.RelativeAt(jd), jd) - Km(r.GetProperty("km"))).Length * 1000, 0, 2); // meters
        }
        Assert.InRange(Height(mascot, Utc("2018-10-03 01:57:24")), 35, 45);
        Assert.InRange(Height(mascot, Utc("2018-10-03 02:03:14")), 0, 4); // the first touch
        foreach (double hours in new[] { 0.001, 1, 10, 1000 }) Assert.InRange(Height(mascot, LandingSites.Mascot.TouchdownUtc.AddHours(hours)), -0.1, 0.1);
        Assert.InRange((mascot.PositionAt(Jd("2018-10-03 01:57:24")) - Craft.PositionAt(Jd("2018-10-03 01:57:24"))).Length * AuKm * 1000, 0, 30); // it starts at Hayabusa2
        Assert.Equal(PathLabel.Tracked, mascot.Track.LabelAt(Jd("2018-10-03 02:00")));
    }

    /// <summary>JAXA measured the pass from the craft: 744 m from the center at 09:30:00.31 UTC.</summary>
    [Fact]
    public void TorifuneIsPassedOnJuly5()
    {
        var e = Hayabusa2.Events.Single(x => x.Name == "Torifune");
        Assert.Equal(Utc("2026-07-05 09:30:00.31"), e.Utc); // at 5 km/s a third of a second counts
        Assert.Contains("744 m", e.Message);
        var closest = Enumerable.Range(-3000, 6001).Select(k => Utc("2026-07-05 09:30:00.31").AddMilliseconds(k)).MinBy(t => Away(Craft, Torifune, t));
        output.WriteLine($"{closest:HH:mm:ss.fff}: {1000 * Away(Craft, Torifune, closest):F0} m");
        Assert.InRange((closest - Utc("2026-07-05 09:30:00.31")).TotalSeconds, -0.05, 0.05);
        Assert.Equal(0.744, Away(Craft, Torifune, closest), 0.01);
    }

    /// <summary>In December 2026 the path goes over from tracking to forecast. After March 2027 the app has none.</summary>
    [Fact]
    public void NowShowsHayabusa2WithTheRightLabel()
    {
        string Row(string utc, string label) => MissionFacts.At(Craft, Sky, Utc(utc))!.Rows.Single(r => r.Label == label).Value;
        Assert.Equal("Tracked", Row("2026-11-30", "Path"));
        Assert.Equal("Predicted", Row("2026-12-20", "Path"));
        Assert.Contains("December 2026", Row("2026-12-20", "Accuracy"));
        Assert.Null(MissionFacts.At(Craft, Sky, Utc("2027-03-10")));
        Assert.Equal("Calculated", Row("2018-12-11", "Path"));
        Assert.Contains("known places", Row("2018-12-11", "Accuracy"));
        Assert.InRange(Away(Craft, Ryugu, Utc("2018-12-11")), 95, 120); // JAXA's plan was 110 km: the bridge over the two weeks behind the Sun knows nothing of it
    }

    [Fact]
    public void MascotRidesOnHayabusa2UntilItsRelease()
    {
        Assert.Equal("hayabusa2", Hayabusa2.CraftFor("mascot").CarriedById);
        Assert.False(Mascot.Track.Covers(Jd("2018-10-03 01:57:20")));
    }
}
