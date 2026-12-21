using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// Chandrayaan-3: India's lander Vikram comes down near the Moon's south pole; its propulsion module, which carried it, stays in orbit and later goes back to an orbit around
/// Earth. Both from ISRO's and JPL's navigation in JPL Horizons, seen from Earth, and from the Moon near it.
/// </summary>
public class ChandrayaanThreeTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "chandrayaan3");
    private static Spacecraft Vikram => Spacecraft.For(M.Main, Sky);
    private static Spacecraft Module => Spacecraft.For(M.CraftFor("module"), Sky);
    private const double AuKm = 149_597_870.7;

    [Fact]
    public void ChandrayaanThreeMatchesItsSource() => PathsMatch("chandrayaan3", output);

    /// <summary>Vikram's path ends at its touchdown within a kilometer of the place in Horizons' notes, on the app's turning Moon.</summary>
    [Fact]
    public void VikramLandsWithinAKilometerOfItsSite()
    {
        var site = LandingSites.Vikram;
        Assert.Same(site, M.Main.Landing);
        Assert.Equal("301", site.BodyId);
        Assert.DoesNotContain(site, LandingSites.All); // those are the Mars landers
        var track = Vikram.Track;
        double end = site.LandedFromJd(track);
        Assert.Equal("301", track.CenterIdAt(end));
        double km = (track.RelativeAt(end) - site.FromCenterAt(end)).Length * AuKm;
        output.WriteLine($"{km:F3} km from the site");
        Assert.InRange(km, 0, 0.1); // the tool eases its last two minutes onto the site
    }

    /// <summary>For two weeks after the touchdown the marker stays at the same place on the Moon, which turns and sways as seen from Earth.</summary>
    [Fact]
    public void VikramStaysOnTheGroundForTwoWeeks()
    {
        var site = LandingSites.Vikram;
        var moon = Sky.Body("301");
        double start = site.LandedFromJd(Vikram.Track);
        var first = site.AxesAt(start).Transpose() * (Vikram.PositionAt(start) - moon.PositionAt(start));
        for (double jd = start; jd < start + 14; jd += 1 / 24.0)
        {
            Assert.True(Vikram.IsLandedAt(jd));
            var there = site.AxesAt(jd).Transpose() * (Vikram.PositionAt(jd) - moon.PositionAt(jd));
            Assert.InRange((there - first).Length * AuKm, 0, 0.001);
        }
    }

    /// <summary>
    /// Seen from the Moon, the line ends at Vikram on its site from the touchdown on, as the Moon turns; none of it is lost. Seen from Earth (the whole path), it goes on
    /// from the touchdown along the site, carried round Earth by the Moon, to Vikram (final review, I2: it ended where the site was, 90,000 km away a day later).
    /// </summary>
    [Fact]
    public void TheFlownPathStaysAfterTheLanding()
    {
        var craft = Vikram;
        var site = LandingSites.Vikram;
        var line = new MissionLine(craft, new LandingView(M, craft));
        double landed = AstroTime.ToJulianDayTT(site.TouchdownUtc);
        var moon = Sky.Body("301");
        var earth = Sky.Body("399");
        bool Update(double jd, PathFrame frame) => line.Update(jd, frame, Vector3d.Zero,
            new PathView(frame == PathFrame.Sun ? earth.PositionAt(jd) + new Vector3d(0.003, 0.003, 0.003) : moon.PositionAt(jd) + new Vector3d(1e-4, 0, 0), 1400));
        Assert.True(Update(landed - 1 / 1440.0, PathFrame.Flyby));
        Assert.True((line.InScene(line.Past).Last() - craft.RelativePositionAt(landed - 1 / 1440.0)).Length * AuKm < 0.1);
        double longest = line.Past.Max(p => p.Length);
        foreach (double days in new[] { 0, 0.25, 0.7, 10 })
        {
            Assert.True(Update(landed + days, PathFrame.Flyby));
            Assert.Equal("301", line.FrameBodyId);
            Assert.Empty(line.Future);
            var end = line.InScene(line.Past).Last();
            var there = moon.PositionAt(landed + days) + site.FromCenterAt(landed + days);
            Assert.True((end - there).Length * AuKm < 0.1, $"{(end - there).Length * AuKm:F2} km from the landing place after {days} days");
            Assert.Equal(1, line.Past.Max(p => p.Length) / longest, 0.05);
        }
        Assert.True(Update(landed + 10, PathFrame.Sun));
        Assert.Equal("399", line.FrameBodyId);
        Assert.Empty(line.Future);
        var now = moon.PositionAt(landed + 10) + site.FromCenterAt(landed + 10);
        Assert.True((line.InScene(line.Past).Last() - now).Length * AuKm < 1, $"{(line.InScene(line.Past).Last() - now).Length * AuKm:F1} km from Vikram");
    }

    /// <summary>
    /// Seen from Earth, a long stay around Earth is a run of its own: Vikram's three weeks of orbits there have a current orbit, as at any planet; and the module's whole path,
    /// which has holes, is all of it (final review, I1).
    /// </summary>
    [Fact]
    public void SeenFromEarthTheStaysAndTheWholePathAreRight()
    {
        Assert.NotNull(PathLines.OrbitAt(Vikram.Track, "399", Jd("2023-07-20")));
        var (from, to) = PathLines.Span(Vikram.Track, "399", Jd("2023-07-20"));
        Assert.True(to - from < 10, $"{to - from:F1} days: the orbit it is on and the one before");
        Assert.Equal((Module.Track.StartJd, Module.Track.EndJd), PathLines.Span(Module.Track, "399", Jd("2023-10-05")));
        Assert.Equal((Vikram.Track.StartJd, Vikram.Track.EndJd), PathLines.Span(Vikram.Track, "399", Jd("2023-08-10")));
    }

    /// <summary>On the Moon the clock stops a day after the landing, not a lunar day (29.5 days) after it.</summary>
    [Fact]
    public void TheClockStopsADayAfterTheLanding()
    {
        var landing = LandingSites.Vikram.TouchdownUtc;
        Assert.Equal(landing.AddDays(1), MissionPace.StopAfter(M, M.Main, landing.AddHours(-1)));
        Assert.Equal(29.530589 * 86_400, GroundFacts.For("301").SolarDaySeconds, 1e-6);
    }

    /// <summary>The way down begins with the event "The way down", 30 km up by ISRO and within the Moon's descent height by the path; it lasts 19 minutes.</summary>
    [Fact]
    public void TheWayDownBeginsAboutThirtyKilometersUp()
    {
        var e = M.Events.Single(x => x.Name == "The way down");
        double jd = AstroTime.ToJulianDayTT(e.Utc);
        double km = Vikram.Track.RelativeAt(jd).Length * AuKm - 1737.4;
        output.WriteLine($"{km:F2} km up");
        Assert.InRange(km, 29, GroundFacts.For("301").AtmosphereTopKm);
        Assert.InRange((LandingSites.Vikram.TouchdownUtc - e.Utc).TotalMinutes, 19, 20);
    }

    /// <summary>The two part about 160 km above the Moon, by the path, as the message says; the module rides on Vikram before.</summary>
    [Fact]
    public void TheyPartAsTheMessageSays()
    {
        var e = M.Events.Single(x => x.Name == "The two part");
        double jd = AstroTime.ToJulianDayTT(e.Utc) + 2 / 1440.0;
        double km = Module.Track.RelativeAt(jd).Length * AuKm - 1737.4;
        output.WriteLine($"{km:F1} km up");
        Assert.InRange(km / 160, 0.99, 1.01);
        Assert.Contains("160 km", e.Message);
        Assert.Equal("vikram", M.CraftFor("module").CarriedById);
        Assert.True(Module.Track.StartJd > AstroTime.ToJulianDayTT(e.Utc) - 1 / 1440.0);
    }

    /// <summary>
    /// Around the Moon in September and October 2023 the teams' solutions for the module meet up to 2,213 km apart: forecasts that drifted. There the path has holes, and the
    /// module is "in orbit, orbit not drawn". At its end it has left the Moon's pull, toward an orbit around Earth.
    /// </summary>
    [Fact]
    public void TheModuleHasHolesAndGoesBackToEarth()
    {
        var track = Module.Track;
        Assert.True(track.IsInGap(Jd("2023-09-25")));
        Assert.Equal("301", track.GapCenterIdAt(Jd("2023-09-25")));
        Assert.False(track.IsInGap(Jd("2023-08-25")));
        double end = track.EndJd, fromMoon = (Module.PositionAt(end) - Sky.Body("301").PositionAt(end)).Length * AuKm;
        output.WriteLine($"{fromMoon:N0} km from the Moon at the end");
        Assert.InRange(fromMoon, 60_000, 70_000); // the edge of the Moon's pull, where the path is no longer counted from it
        Assert.Equal(PathLines.EarthId, track.WholeFrameId);
    }

    [Fact]
    public void ItIsInTheGroupTheMoon()
    {
        Assert.Equal("The Moon", M.Group);
        Assert.Equal(-158, M.NaifId);
        Assert.Equal("India (ISRO)", M.Operator);
        Assert.Equal(["Launch", "Toward the Moon", "Into orbit", "The two part", "The way down", "Landing", "Toward Earth", "Leaves the Moon"], M.Events.Select(e => e.Name));
        Assert.Equal(["vikram", "module"], M.Craft.Select(c => c.Id));
        Assert.True(M.StaysNearEarth);
    }

    [Theory]
    [InlineData("chandrayaan")]
    [InlineData("vikram")]
    [InlineData("india")]
    [InlineData("shiv shakti")]
    [InlineData("south pole")]
    public void SearchFindsIt(string text) => Assert.Contains(MissionCatalog.Search(text), m => m.Id == "chandrayaan3");
}
