using System.Globalization;
using System.Text.Json;
using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.SmallWorlds;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>Riding along at a small world: how close the view comes, and NEAR's year at Eros and its landing.</summary>
public class SmallWorldRideTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;

    private static readonly Lazy<SolarSystem> System = new(() =>
        new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _));

    private static readonly Lazy<JsonElement> Reference = new(() =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Missions", "near-reference.json"))).RootElement);

    private static Mission Near => MissionCatalog.All.Single(m => m.Id == "near");
    private static Spacecraft Craft => Spacecraft.For(Near.Main, System.Value);
    private static double Jd(string utc) => AstroTime.ToJulianDayTT(Utc(utc));
    private static DateTime Utc(string utc) => DateTime.Parse(utc, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    /// <summary>For every body that the missions before went to, the numbers are those of the app until now, at any distance.</summary>
    [Fact]
    public void TodaysLimitsForEveryOldBody()
    {
        string?[] old = [null, "10", "199", "299", "399", "301", "499", "401", "402", "599", "501", "699", "602", "799", "899", "999", "20000951", "20000243", "20486958"];
        foreach (string? id in old)
            foreach (double km in new[] { 1, 100, 5_000, 1e7 })
                Assert.Equal((2_000, 300), (ViewLimits.For(id, km).ClosestKm, ViewLimits.For(id, km).ClosestNearGroundKm));
        Assert.Equal(1_000, ViewLimits.For("499", 1e4).NearGroundKm);
        Assert.Equal(1_500, ViewLimits.For("606", 1e4).NearGroundKm);
        Assert.Equal(0, ViewLimits.For("399", 1e4).NearGroundKm);
    }

    [Theory]
    [InlineData("1000012", 2.64)]
    [InlineData("20101955", 0.289)]
    [InlineData("20000433", 17.6)]
    [InlineData("20000001", 482.1)]
    public void TheCameraComesAsCloseAsTheWorldIsSmall(string id, double radius)
    {
        var near = ViewLimits.For(id, 5 * radius);
        Assert.Equal(4 * radius, near.ClosestKm, 0.01 * radius);
        Assert.Equal(0.3, near.ClosestNearGroundKm);
        Assert.Equal(2 * radius, near.NearGroundKm, 0.01 * radius);
        Assert.Equal(2_000, ViewLimits.For(id, 401 * radius).ClosestKm, 0.01);
        // In between it goes up without a jump, so that a craft coming in has the camera come in with it.
        double last = near.ClosestKm;
        for (double km = 90 * radius; km < 410 * radius; km *= 1.01)
        {
            double now = ViewLimits.For(id, km).ClosestKm;
            Assert.InRange(now / last, 0.999, 1.12);
            last = now;
        }
    }

    /// <summary>Worlds of a km across that are passed at hundreds of km: Lucy at Dinkinesh, DART coming in, Giotto at its second comet. By their sizes alone the camera would stay 2,000 km off.</summary>
    [Theory]
    [InlineData("20152830", 430)]
    [InlineData("20065803", 1_000)]
    [InlineData("120065803", 1_000)]
    [InlineData("1000034", 200)]
    public void TheCameraIsNearWhenATinyWorldIsPassed(string id, double km)
    {
        Assert.InRange(ViewLimits.For(id, km).ClosestKm, 0, 0.25 * km); // so the distance to the world sets that of the camera
        Assert.Equal(2_000, ViewLimits.For(id, 4_001).ClosestKm, 0.01);
        double last = ViewLimits.For(id, 900).ClosestKm;
        for (double far = 909; far < 4_100; far *= 1.01)
        {
            double now = ViewLimits.For(id, far).ClosestKm;
            Assert.InRange(now / last, 0.999, 1.12);
            last = now;
        }
    }

    /// <summary>The path in the file is that of NASA's files: 10 m within 100 km of Eros, and as for the other missions elsewhere.</summary>
    [Fact]
    public void NearMatchesItsSource() => SmallWorldReference.PathsMatch("near", output);

    [Theory]
    [InlineData("Mathilde", 1_212, false)]
    [InlineData("Earth", 540, true)]
    [InlineData("Past Eros", 3_827, false)]
    public void ClosestApproachesMatchThePublished(string name, double publishedKm, bool surface) =>
        output.WriteLine($"{name}: {SmallWorldReference.ClosestApproach(Near, name, publishedKm, surface):F1} km");

    /// <summary>The path comes down to the ground of the app's own Eros, never below it, at a walking pace, and the craft stays there as Eros turns.</summary>
    [Fact]
    public void ALandingOnAShapeEndsOnIt()
    {
        var craft = Craft;
        var eros = System.Value.Body("20000433");
        var down = LandingSites.Near.TouchdownUtc;
        double last = double.MaxValue;
        for (double s = 3600; s > 0.5; s *= 0.97)
        {
            double height = SurfaceHeight.Km(eros, craft.PositionAt(AstroTime.ToJulianDayTT(down.AddSeconds(-s))), down.AddSeconds(-s));
            Assert.True(height > 0 && (s > 900 || height < last), // before that it flies over hills and valleys
                $"{s:F0} s before: {1000 * height:F1} m");
            last = height;
        }
        foreach (double hours in new[] { 0, 1, 3, 24, 24 * 365 })
        {
            var utc = down.AddHours(hours);
            double jd = AstroTime.ToJulianDayTT(utc);
            Assert.True(craft.IsLandedAt(jd));
            Assert.InRange(Math.Abs(SurfaceHeight.Km(eros, craft.PositionAt(jd), utc)), 0, 0.005);
        }
        double before = AstroTime.ToJulianDayTT(down.AddMilliseconds(-5)), after = AstroTime.ToJulianDayTT(down);
        Assert.InRange((craft.PositionAt(after) - eros.PositionAt(after) - (craft.PositionAt(before) - eros.PositionAt(before))).Length * AuKm, 0, 0.002); // no jump
        Assert.InRange(1000 * MissionFacts.SpeedOverTheGround(craft, LandingSites.Near, down.AddSeconds(-5)), 1.2, 2.2); // published: 1.5 to 1.9 m/s
        Assert.Equal(Reference.Value.GetProperty("landing").GetProperty("utc").GetString(), down.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"));
    }

    [Fact]
    public void TheFactsAtErosAreInMeters()
    {
        IReadOnlyList<(string Label, string Value)> Rows(string utc) => MissionFacts.At(Craft, System.Value, Utc(utc))!.Rows;
        string Value(string utc, string label) => Rows(utc).Single(r => r.Label == label).Value;
        Assert.Equal("433 Eros", Value("2000-07-25 12:00", "Asteroid nearby"));
        Assert.Equal("41.3 km above the surface", Value("2000-07-25 12:00", "Distance to 433 Eros"));
        Assert.Equal("2.82 m/s", Value("2000-07-25 12:00", "Speed relative to 433 Eros"));
        Assert.DoesNotContain("75 m", Value("2000-07-25 12:00", "Accuracy")); // of the ground, so only there
        Assert.Equal("433 Eros", Value("2001-02-12 19:20", "Coming down on"));
        Assert.Equal("2.4 km", Value("2001-02-12 19:20", "Height above the ground"));
        Assert.Equal("On 433 Eros", Value("2001-02-13 06:00", "Where"));
        Assert.Equal("Eros, 39.80° S, 80.50° E", Value("2001-02-13 06:00", "Landing place"));
        Assert.Contains("75 m", Value("2001-02-13 06:00", "Accuracy"));
        Assert.Contains("5.3 hours", Rows("2001-02-13 06:00").Single(r => r.Label.StartsWith("Local time")).Label);
        // At the launch of Gaspra's and Arrokoth's missions nothing changed.
        Assert.Contains("km/s", MissionFacts.At(Spacecraft.For(MissionCatalog.All.Single(m => m.Id == "new-horizons").Main, System.Value), System.Value, Utc("2019-01-01 05:33"))!
            .Rows.Single(r => r.Label == "Speed relative to 486958 Arrokoth").Value);
    }

    /// <summary>The view of the landing: above the ground all the time, with nothing between the camera and the craft, coming closer, and never turning about at once.</summary>
    [Fact]
    public void TheViewOfTheLandingIsAboveTheGround()
    {
        var craft = Craft;
        var landing = new LandingView(Near, craft);
        var eros = System.Value.Body("20000433");
        SmallWorldCatalog.TryGet("20000433", out var world);
        var down = LandingSites.Near.TouchdownUtc;
        Assert.Equal(5, (landing.LandedJd - landing.FromJd) * 24, 0.001);
        double nearest = double.MaxValue;
        for (double minutes = 299; minutes > -3; minutes -= minutes > 20 ? 5 : 0.5)
        {
            var utc = down.AddMinutes(-minutes);
            double jd = AstroTime.ToJulianDayTT(utc);
            var at = craft.PositionAt(jd) - eros.PositionAt(jd);
            var view = landing.At(jd, at, world!.Shape!.GreatestRadiusKm / AuKm, 1)!.Value;
            Vector3d Own(Vector3d v) => LandingSites.Near.ToBodyFixedKm(v, jd);
            var (eye, there) = (Own(at + view.Position), Own(at));
            Assert.True(world.Shape.HeightKm(eye) > 0.03, $"{minutes} min before: {world.Shape.HeightKm(eye):F3} km up");
            Assert.False(world.Shape.IsBetween(eye, there, 0.03 * (eye - there).Length), $"{minutes} min before, the ground is in the way");
            nearest = Math.Min(nearest, view.Look.Length * AuKm);
        }
        Assert.Equal(0.3, nearest, 0.001);
    }

    /// <summary>Seen from the Sun, the year at Eros is drawn as Eros's own path: a few hundred pieces, not millions.</summary>
    [Fact]
    public void TheWholePathIsQuickToDraw()
    {
        var craft = Craft;
        var line = new MissionLine(craft, new LandingView(Near, craft));
        var clock = global::System.Diagnostics.Stopwatch.StartNew();
        line.Update(Jd("2000-07-25 12:00"), PathFrame.Sun, Vector3d.Zero, new PathView(new(0, -5, 3), 1500));
        output.WriteLine($"{line.Past.Count + line.Future.Count} points in {clock.ElapsedMilliseconds} ms");
        Assert.InRange(line.Past.Count + line.Future.Count, 100, 10_000);
        Assert.Equal(craft.PositionAt(Jd("2000-07-25 12:00")), line.Past[^1]);
    }

    /// <summary>
    /// In the cruise the line is made again in nearly every frame. These craft go round the Sun up to nine times, so it must not have too many pieces, and still no corner that shows: as seen from the
    /// camera beside the craft, the path is hardly a pixel off the line anywhere.
    /// </summary>
    [Theory]
    [InlineData("hayabusa2", "2016-10-01")]
    [InlineData("hayabusa2", "2022-06-01")]
    [InlineData("hayabusa2", "2024-06-01")]
    [InlineData("hayabusa2", "2020-12-12")] // a week after Earth
    [InlineData("osiris-rex", "2022-01-01")]
    [InlineData("osiris-rex", "2023-09-29")] // two days after the window of the third pass of Earth
    [InlineData("osiris-rex", "2028-06-01")]
    [InlineData("near", "1998-06-01")]
    [InlineData("dawn", "2013-10-01")]
    public void TheCruiseHasFewPiecesAndNoCorners(string mission, string utc)
    {
        var craft = Spacecraft.For(MissionCatalog.All.Single(m => m.Id == mission).Main, SmallWorldReference.Sky);
        double now = SmallWorldReference.Jd(utc);
        var eye = craft.PositionAt(now) * 1.25;
        var (past, future, _) = PathLines.BuildDated(craft.Track, PathLines.SunId, now, craft.Track.StartJd, craft.Track.EndJd, craft.BodyPositionAt, new PathView(eye, 900));
        double most = 0;
        foreach (var side in new[] { past, future })
            for (int k = 0; k < side.Count; k += 2)
            {
                var (a, b) = (side[k], side[k + 1]);
                Vector3d way = b.At - a.At, middle = PathLines.PositionIn(craft.Track, PathLines.SunId, (a.Jd + b.Jd) / 2, craft.BodyPositionAt);
                double off = Vector3d.Cross(middle - a.At, way).Length / way.Length;
                most = Math.Max(most, off / (middle - eye).Length * 900);
            }
        output.WriteLine($"{past.Count + future.Count} points, at most {most:F2} pixels off");
        Assert.InRange(past.Count + future.Count, 500, 6_500);
        Assert.InRange(most, 0, 1.2); // 1.1 in 2028, where the camera stands right beside the path: there it is cut as finely as that of every mission
    }

    /// <summary>On Auto, NEAR's year at Eros passes at no more than 5 days a second, and around the landing and after it slowly enough to see Eros turn.</summary>
    [Fact]
    public void ThePaceAtEros()
    {
        double Rate(string utc) => MissionPace.At(Near, Near.Main, Utc(utc)).Rate;
        Assert.Equal(MissionPace.OrbitRate, Rate("2000-08-01"), 1);
        Assert.True(Rate("1999-06-01") > MissionPace.OrbitRate);
        Assert.Equal(40, Rate("2001-02-12 19:44:15"), 0.01);
        double turn = 5.27 * 3600;
        Assert.InRange(turn / Rate("2000-02-14 15:33"), TimeLapse.SlowAgainSeconds, 30);
        // On the way down, and for a turn before it, Eros is not held, and can make up for having been.
        foreach (string utc in new[] { "2001-02-12 09:00", "2001-02-12 14:44", "2001-02-12 17:00" }) Assert.InRange(turn / Rate(utc), 7.9, 60);
        Assert.InRange(turn / Rate("2001-02-13 00:30"), TimeLapse.SlowAgainSeconds, 60); // for the first day on the ground
        Assert.InRange(turn / Rate("2001-03-02"), TimeLapse.SlowAgainSeconds, 60); // and after the last event
        Assert.Equal(LandingSites.Near.TouchdownUtc.AddSeconds(GroundFacts.For("20000433").SolarDaySeconds), MissionPace.StopAfter(Near, Near.Main, Utc("2001-02-12 20:00")));
    }
}
