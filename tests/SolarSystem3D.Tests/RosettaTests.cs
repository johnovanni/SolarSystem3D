using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.SmallWorlds;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>Rosetta on its way and at comet 67P, and Philae's fall, bounces and resting place.</summary>
public class RosettaTests(ITestOutputHelper output)
{
    private const string Comet = "1000012";
    private static Mission Rosetta => MissionCatalog.All.Single(m => m.Id == "rosetta");
    private static Spacecraft Orbiter => Spacecraft.For(Rosetta.Main, Sky);
    private static Spacecraft Philae => Spacecraft.For(Rosetta.CraftFor("philae"), Sky);
    private static double Height(Spacecraft craft, DateTime utc) => SurfaceHeight.Km(Sky.Body(Comet), craft.PositionAt(AstroTime.ToJulianDayTT(utc)), utc);

    [Fact]
    public void RosettaAndPhilaeMatchTheirSources() => PathsMatch("rosetta", output, 0.001);

    [Theory]
    [InlineData("Earth", 1_954.74, true, 6_378.14)]
    [InlineData("Mars", 250.6, true, 3_396.19)] // ESA: above the equator's radius
    [InlineData("Earth again", 5_301, true, 6_378.14)]
    [InlineData("Steins", 800, false)]
    [InlineData("Earth, the third time", 2_480, true, 6_378.14)]
    [InlineData("Lutetia", 3_162, false)]
    public void ClosestApproachesMatchThePublished(string name, double publishedKm, bool fromSurface, double? aboveRadiusKm = null) =>
        output.WriteLine($"{name}: {ClosestApproach(Rosetta, name, publishedKm, fromSurface, aboveRadiusKm):F1} km");

    /// <summary>
    /// With the whole path, seen from the Sun, the hours of a lander at a small world are a short piece of its way along with it. Cut as finely as seen from the world, 262,144 pieces were made anew for
    /// each picture, and the app stood still for most of a minute.
    /// </summary>
    [Theory]
    [InlineData("rosetta", "philae")]
    [InlineData("hayabusa2", "mascot")]
    public void SeenFromTheSunALanderAtASmallWorldTakesFewPieces(string mission, string id)
    {
        var craft = Spacecraft.For(MissionCatalog.All.Single(m => m.Id == mission).CraftFor(id), Sky);
        var track = craft.Track;
        foreach (double part in new[] { 0, 0.3, 0.99 })
        {
            double now = track.StartJd + part * (track.EndJd - track.StartJd);
            var at = PathLines.PositionIn(track, PathLines.SunId, now, craft.BodyPositionAt);
            var (past, future, _) = PathLines.BuildDated(track, PathLines.SunId, now, track.StartJd, track.EndJd, craft.BodyPositionAt, new(at + new Vector3d(0, 0, 5), 1500), shortestAu: PathLines.ShortestToTheGroundAu);
            output.WriteLine($"{id} at {part}: {(past.Count + future.Count) / 2} pieces");
            Assert.InRange((past.Count + future.Count) / 2, 1, 200);
            // The line still goes where the craft went: from each piece's middle to the path is less than the world is large.
            var line = past.Concat(future).ToList();
            for (int k = 0; k + 1 < line.Count; k += 2)
                Assert.InRange(((line[k].At + line[k + 1].At) * 0.5 - PathLines.PositionIn(track, PathLines.SunId, (line[k].Jd + line[k + 1].Jd) / 2, craft.BodyPositionAt)).Length * 149_597_870.7, 0, 100);
        }
    }

    /// <summary>What the pictures leave out is said where it matters: a comet's tail and most comets' haze, and Hayabusa2's hopping robots. Both apps say the same, so it has to be true in both:
    /// only the new one draws shadows, and Halley's haze. The Shape row of the facts has what each draws.</summary>
    [Fact]
    public void TheMessagesSayWhatIsNotShown()
    {
        string Message(string mission, string name) => MissionCatalog.All.Single(m => m.Id == mission).Events.Single(e => e.Name == name).Message;
        Assert.DoesNotContain("shadow", Message("rosetta", "Philae comes to rest"));
        Assert.EndsWith("Its haze and tail are not shown.", Message("rosetta", "At the comet"));
        Assert.EndsWith("From here the comet's haze and tail are not shown.", Message("vega-1", "Halley's Comet"));
        Assert.DoesNotContain(MissionCatalog.All.SelectMany(m => m.Events), e => e.Message.Contains("no shadows"));
        Assert.Contains("robots", Message("hayabusa2", "MASCOT is released"));
        Assert.DoesNotContain("no engine", Message("rosetta", "Philae is released")); // it had a small thruster to press it down, which failed
    }

    /// <summary>A day after a landing on a small world Auto may run on quickly, as the time lapse holds the ground. At the ground's own pace the way to the next event would take hours.</summary>
    [Theory]
    [InlineData("rosetta", "philae", "2015-08-01")]
    [InlineData("hayabusa2", "mascot", "2019-02-20")]
    public void AfterALandingItDoesNotTakeHoursToTheNextEvent(string mission, string craft, string until)
    {
        var m = MissionCatalog.All.Single(x => x.Id == mission);
        var following = m.CraftFor(craft);
        var utc = following.Landing!.TouchdownUtc;
        double seconds = 0, last = MissionPace.At(m, following, utc).Rate, steepest = 1;
        for (; utc < Utc(until) && seconds < 3_600; seconds += 0.05)
        {
            double rate = MissionPace.At(m, following, utc).Rate;
            steepest = Math.Max(steepest, Math.Max(rate / last, last / rate));
            (last, utc) = (rate, utc.AddSeconds(0.05 * rate));
        }
        output.WriteLine($"{seconds:F0} s, the speed changes by a factor of {steepest:F2} in a twentieth of a second at most");
        Assert.InRange(seconds, 20, 240);
        Assert.InRange(steepest, 1, 1.25); // no step
    }

    /// <summary>Solid only where ESA says that a file is made from tracking. The bounces are held to pictures; the fall is worked out from the release.</summary>
    [Fact]
    public void TheBouncesAreSolidAndTheFallIsDashed()
    {
        PathLabel At(Spacecraft craft, string utc) => craft.Track.LabelAt(Jd(utc));
        Assert.Equal(PathLabel.Calculated, At(Philae, "2014-11-12 12:00"));
        Assert.False(At(Philae, "2014-11-12 15:34:03").IsSolid());
        foreach (string utc in new[] { "2014-11-12 15:34:05", "2014-11-12 16:20", "2014-11-12 17:31:16" }) Assert.Equal(PathLabel.Tracked, At(Philae, utc));
        foreach (string utc in new[] { "2005-03-04 22:09", "2007-02-25 01:58", "2014-01-02", "2014-08-06", "2016-09-30 10:39" }) Assert.Equal(PathLabel.Tracked, At(Orbiter, utc));
        foreach (string utc in new[] { "2004-06-01", "2007-03-02", "2007-11-13", "2008-09-05", "2010-07-10" }) Assert.Equal(PathLabel.Approximate, At(Orbiter, utc));
        foreach (string utc in new[] { "2011-03-02", "2013-12-31" }) Assert.Equal(PathLabel.Predicted, At(Orbiter, utc));

        string Row(Spacecraft craft, string utc, string label) => MissionFacts.At(craft, Sky, Utc(utc))!.Rows.Single(r => r.Label == label).Value;
        Assert.Equal("Approximate (ESA's mission file)", Row(Orbiter, "2008-09-05", "Path"));
        Assert.Contains("570 km", Row(Orbiter, "2008-09-05", "Accuracy"));
        Assert.Equal("Predicted", Row(Orbiter, "2012-06-01", "Path"));
        Assert.Contains("900 km", Row(Orbiter, "2012-06-01", "Accuracy"));
        Assert.Equal("Tracked", Row(Orbiter, "2015-01-01", "Path"));
        Assert.Contains("the release", Row(Philae, "2014-11-12 12:00", "Accuracy"));
        Assert.Contains("shadow", Row(Philae, "2014-11-12 16:00", "Accuracy"));
    }

    /// <summary>By ESA's reconstruction and the app's own shape, two independent things, each touch is at the ground, and between them Philae is above it.</summary>
    [Fact]
    public void PhilaeTouchesTheGroundAndNeverGoesThroughIt()
    {
        var philae = Philae;
        double M(string utc) => 1000 * Height(philae, Utc(utc));
        foreach (string touch in new[] { "2014-11-12 15:34:04", "2014-11-12 16:20:00", "2014-11-12 17:25:26", "2014-11-12 17:31:17" })
        {
            output.WriteLine($"{touch}: {M(touch):F1} m");
            Assert.InRange(M(touch), -5, 5);
        }
        Assert.InRange(M("2014-11-12 15:58"), 100, 150);
        Assert.InRange(M("2014-11-12 16:59"), 100, 150);
        for (var utc = Utc("2014-11-12 08:35:01"); utc < Utc("2014-11-12 17:31:17"); utc = utc.AddSeconds(7)) Assert.True(1000 * Height(philae, utc) > -5, $"{utc:u}");
        foreach (double days in new[] { 0.1, 1, 300, 2000 }) Assert.InRange(1000 * Height(philae, Utc("2014-11-12 17:31:17").AddDays(days)), -0.5, 0.5);

        // Straight from ESA's file, which counts from the comet in the axes that turn with it.
        foreach (var b in Load("rosetta").GetProperty("bounces").EnumerateArray())
        {
            double jd = b.GetProperty("jdTdb").GetDouble();
            if (jd > Jd("2014-11-12 17:26")) continue; // the last five minutes are moved onto the ground
            var here = LandingSites.Philae.ToBodyFixedKm(philae.Track.RelativeAt(jd), jd);
            Assert.InRange((here - Km(b.GetProperty("km"))).Length, 0, 0.003);
        }
    }

    /// <summary>Over the touches the path turns sharply but has no jump, whichever way the clock runs, and it goes on from the fall into the bounces.</summary>
    [Fact]
    public void RunningBackwardsOverTheBouncesJumpsNowhere()
    {
        var philae = Philae;
        Vector3d Place(DateTime utc) => AstroTime.ToJulianDayTT(utc) is var jd ? philae.PositionAt(jd) - Sky.Body(Comet).PositionAt(jd) : default;
        var utc = Utc("2014-11-12 18:00");
        var last = Place(utc);
        while (utc > Utc("2014-11-12 15:20"))
        {
            utc = utc.AddSeconds(-1);
            var now = Place(utc);
            Assert.InRange((now - last).Length * AuKm * 1000, 0, 2); // the comet's own turning is 0.35 m/s there
            last = now;
        }
        foreach (string at in new[] { "2014-11-12 08:35:02", "2014-11-12 15:34:04", "2014-11-12 17:31:17" })
            Assert.InRange((Place(Utc(at).AddMilliseconds(1)) - Place(Utc(at).AddMilliseconds(-1))).Length * AuKm * 1000, 0, 0.5);
        Assert.InRange((philae.PositionAt(Jd("2014-11-12 08:35:01")) - Orbiter.PositionAt(Jd("2014-11-12 08:35:01"))).Length * AuKm, 0, 0.02); // it starts at Rosetta
    }

    [Fact]
    public void PhilaeRidesOnRosettaUntilItsRelease()
    {
        Assert.Equal("rosetta", Rosetta.CraftFor("philae").CarriedById);
        Assert.Equal(Utc("2014-11-12 08:35:01"), Rosetta.Events.First(e => e.CraftId == "philae").Utc);
        Assert.Equal(MissionPace.At(Rosetta, Rosetta.Main, Utc("2014-09-20")).Rate, MissionPace.At(Rosetta, Rosetta.CraftFor("philae"), Utc("2014-09-20")).Rate);
        Assert.False(Philae.Track.Covers(Jd("2014-11-12 08:34")));
    }

    /// <summary>Rosetta came down on the comet at a walking pace and rests there.</summary>
    [Fact]
    public void RosettaEndsOnTheComet()
    {
        var down = LandingSites.Rosetta.TouchdownUtc;
        Assert.Equal(Utc("2016-09-30 10:39:34"), down);
        Assert.InRange(1000 * Height(Orbiter, down.AddMinutes(-10)), 300, 700);
        Assert.InRange(1000 * Height(Orbiter, down.AddDays(100)), -0.5, 0.5);
        Assert.InRange(1000 * MissionFacts.SpeedOverTheGround(Orbiter, LandingSites.Rosetta, down.AddSeconds(-60)), 0.8, 1.0); // ESA: about 0.9 m/s
        foreach (var (name, site) in new[] { ("rosetta", LandingSites.Rosetta), ("philae", LandingSites.Philae) })
        {
            var written = Km(Load("rosetta").GetProperty("sites").GetProperty(name).GetProperty("km"));
            Assert.InRange((written - site.BodyFixedKm!.Value).Length, 0, 2e-5);
            var at = site.BodyFixedKm.Value;
            Assert.Equal(site.LatitudeDeg, Math.Asin(at.Z / at.Length) * 180 / Math.PI, 0.006);
            Assert.Equal(site.EastLongitudeDeg, (Math.Atan2(at.Y, at.X) * 180 / Math.PI + 360) % 360, 0.006);
        }
    }

    /// <summary>The comet is closest to the Sun at the date that was published, within the hour, at 186 million km.</summary>
    [Fact]
    public void TheCometIsClosestToTheSunInAugust2015()
    {
        var e = Rosetta.Events.Single(x => x.Name == "Closest to the Sun");
        double Away(DateTime utc) => Sky.Body(Comet).PositionAt(AstroTime.ToJulianDayTT(utc)).Length;
        var least = Enumerable.Range(-200, 401).Select(k => e.Utc.AddHours(k / 4.0)).MinBy(Away);
        output.WriteLine($"closest {least:u}, {Away(least):F5} AU");
        Assert.InRange((least - e.Utc).Duration(), TimeSpan.Zero, TimeSpan.FromHours(1.5));
        Assert.Equal(186, Away(least) * AuKm / 1e6, 0.5);
    }

    [Theory]
    [InlineData("comet")]
    [InlineData("67p")]
    [InlineData("philae")]
    [InlineData("churyumov")]
    [InlineData("europe")]
    [InlineData("lutetia")]
    public void TheSearchFindsIt(string text) => Assert.Contains(Rosetta, MissionCatalog.Search(text));
}
