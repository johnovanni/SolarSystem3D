using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>OSIRIS-REx at Bennu, its capsule's way down to Utah, and its plan for Apophis.</summary>
public class OsirisRexTests(ITestOutputHelper output)
{
    private const string Bennu = "20101955", Apophis = "20099942", Earth = "399";
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "osiris-rex");
    private static Spacecraft Craft => Spacecraft.For(M.Main, Sky);
    private static Spacecraft Capsule => Spacecraft.For(M.CraftFor("capsule"), Sky);
    private static double Km(Spacecraft craft, string body, DateTime utc) => SurfaceHeight.Km(Sky.Body(body), craft.PositionAt(AstroTime.ToJulianDayTT(utc)), utc);
    private static double Away(Spacecraft craft, string body, DateTime utc) => AstroTime.ToJulianDayTT(utc) is var jd ? (craft.PositionAt(jd) - Sky.Body(body).PositionAt(jd)).Length * AuKm : 0;
    private static string Row(Spacecraft craft, string utc, string label) => MissionFacts.At(craft, Sky, Utc(utc))!.Rows.Single(r => r.Label == label).Value;

    [Fact]
    public void OsirisRexMatchesItsSources() => PathsMatch("osirisrex", output);

    [Theory]
    [InlineData("Earth", 17_237)]
    [InlineData("Earth again", 3_438)]
    public void EarthIsPassedAsPublished(string name, double km) => output.WriteLine($"{name}: {ClosestApproach(M, name, km, true, name == "Earth again" ? 6_378.14 : null):F1} km");

    /// <summary>The arm is 3.4 m long. The craft's middle is as high as that at the touch, by its own navigation and by the laser's shape of Bennu, and it backs away at once.</summary>
    [Fact]
    public void TheTouchReachesBennu()
    {
        var e = M.Events.Single(x => x.Name == "The touch");
        Assert.Equal(Utc("2020-10-20 21:49:50"), e.Utc);
        foreach (int s in new[] { -600, -60, 0, 10, 60, 600 }) output.WriteLine($"{s} s: {1000 * Km(Craft, Bennu, e.Utc.AddSeconds(s)):F1} m");
        Assert.InRange(1000 * Km(Craft, Bennu, e.Utc), 3, 5);
        Assert.InRange(1000 * Km(Craft, Bennu, e.Utc.AddSeconds(8)), 2.5, 4.5);
        Assert.True(Km(Craft, Bennu, e.Utc.AddMinutes(-10)) > 0.04 && Km(Craft, Bennu, e.Utc.AddMinutes(10)) > 0.15);
        Assert.Contains("surface", Row(Craft, "2020-10-20 21:49:50", "Distance to 101955 Bennu"));
    }

    [Fact]
    public void ItOrbitsBennuAsPublished()
    {
        Assert.InRange(Away(Craft, Bennu, Utc("2018-12-31 19:43:55")), 1.7, 2.2);
        Assert.Contains(Enumerable.Range(0, 100).Select(h => Away(Craft, Bennu, Utc("2019-01-10").AddHours(h))), km => km is > 1.6 and < 1.8); // published: 1.75 km from the center
        Assert.Equal(PathLabel.Tracked, Craft.Track.LabelAt(Jd("2019-08-01")));
        Assert.InRange(Craft.Track.TripAt(Jd("2019-07-01"))!.Value.Trip.TurnDays * 24, 15, 40); // about a day around in the second low orbit
    }

    /// <summary>The first landing on Earth in the app. NASA's simulation brings the capsule down in the Utah Test and Training Range.</summary>
    [Fact]
    public void TheCapsuleLandsInUtah()
    {
        var site = LandingSites.Capsule;
        var reference = Load("osirisrex").GetProperty("capsule");
        double jd = AstroTime.ToJulianDayTT(site.TouchdownUtc);
        var own = site.ToBodyFixedKm(SmallWorldReference.Km(reference.GetProperty("fromEarthKm")) / AuKm, jd);
        double latitude = Math.Asin(own.Z / own.Length) * 180 / Math.PI, longitude = (Math.Atan2(own.Y, own.X) * 180 / Math.PI + 360) % 360;
        output.WriteLine($"planetocentric {latitude:F4}, {longitude:F4}");
        Assert.Equal(reference.GetProperty("utc").GetString(), site.TouchdownUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"));
        Assert.Equal(site.LatitudeDeg, latitude, 0.0006);
        Assert.Equal(site.EastLongitudeDeg, longitude, 0.0006);
        Assert.InRange(latitude, 39.9, 40.4); // the range is from 39.9 to 41.2 degrees north on a map, which is 0.19 more
        Assert.InRange(longitude, 246, 247.3);

        Assert.InRange(Km(Capsule, Earth, Utc("2023-09-24 14:42")), 100, 150);
        double last = double.MaxValue;
        for (var utc = Utc("2023-09-24 14:42"); utc < site.TouchdownUtc; utc = utc.AddSeconds(5))
        {
            double km = Km(Capsule, Earth, utc);
            Assert.True(km > -0.005 && km < last, $"{utc:T}: {km:F3} km");
            last = km;
        }
        Assert.InRange(last, 0, 0.1);
        Assert.True(Capsule.IsLandedAt(jd + 1));
        Assert.Equal(PathLabel.Tracked, Capsule.Track.LabelAt(Jd("2023-09-24 14:00")));
        Assert.Equal(PathLabel.Calculated, Capsule.Track.LabelAt(Jd("2023-09-24 14:45")));
    }

    /// <summary>On Earth the facts do not say how far Earth is.</summary>
    [Fact]
    public void TheFactsOnEarthAreAboutTheGround()
    {
        foreach (string utc in new[] { "2023-09-24 14:50", "2023-09-25" })
        {
            var rows = MissionFacts.At(Capsule, Sky, Utc(utc))!.Rows;
            Assert.DoesNotContain(rows, r => r.Label.Contains("from Earth"));
            foreach (var (label, value) in rows) output.WriteLine($"{label}: {value}");
        }
        Assert.StartsWith("Utah", Row(Capsule, "2023-09-25", "Landing place"));
        Assert.DoesNotContain("published landing place", Row(Capsule, "2023-09-25", "Accuracy"));
        Assert.Contains("Local time there", MissionFacts.At(Capsule, Sky, Utc("2023-09-25"))!.Rows.Select(r => r.Label));
        Assert.Equal(0, ViewLimits.For(Earth, 7_000).NearGroundKm); // the launches keep their views
    }

    /// <summary>Each solution says how far its tracking went. Between the last tracking of one and the first of the next the path is a forecast.</summary>
    [Fact]
    public void AfterTheTrackingItIsDashed()
    {
        PathLabel At(string utc) => Craft.Track.LabelAt(Jd(utc));
        foreach (string utc in new[] { "2016-10-01", "2018-01-01", "2022-06-01", "2023-09-30", "2023-10-10", "2024-03-01", "2024-12-01", "2025-09-23 17:00", "2026-01-01", "2026-10-19" }) Assert.Equal(PathLabel.Tracked, At(utc));
        foreach (string utc in new[] { "2023-11-01", "2024-08-01", "2025-04-01", "2026-05-01", "2026-10-21", "2027-06-01", "2029-04-13", "2030-03-01" }) Assert.Equal(PathLabel.Predicted, At(utc));
        Assert.Equal("Predicted", Row(Craft, "2026-12-20", "Path"));
        Assert.Contains("plan", Row(Craft, "2026-12-20", "Accuracy"));
    }

    [Fact]
    public void ApophisPassesEarthInApril2029()
    {
        var e = M.Events.Single(x => x.Name == "Apophis passes Earth");
        double Between(DateTime utc) => AstroTime.ToJulianDayTT(utc) is var jd ? (Sky.Body(Apophis).PositionAt(jd) - Sky.Body(Earth).PositionAt(jd)).Length * AuKm : 0;
        var closest = Enumerable.Range(-120, 241).Select(k => e.Utc.AddMinutes(k)).MinBy(Between);
        output.WriteLine($"{closest:u}: {Between(closest):N0} km from the center");
        Assert.InRange((closest - e.Utc).Duration(), TimeSpan.Zero, TimeSpan.FromMinutes(2));
        Assert.InRange(Between(closest) - 6_371, 31_000, 32_500);
        Assert.Contains("planned", M.Events.Single(x => x.Name == "At Apophis").Message, StringComparison.OrdinalIgnoreCase);
        Assert.InRange(Away(Craft, Apophis, M.Events.Single(x => x.Name == "At Apophis").Utc), 1, 40);
    }
}
