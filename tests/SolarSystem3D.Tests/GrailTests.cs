using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// GRAIL: the twins Ebb and Flow, by way of the Sun-Earth L1 point to the Moon, a year one behind the other in orbits about 50 km up and later lower, and into a mountain near the north pole.
/// JPL's navigation in JPL Horizons; the year at the Moon is a long stay, with its time lapse and its thousands of orbits drawn every n-th.
/// </summary>
public class GrailTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "grail");
    private static Spacecraft Ebb => Spacecraft.For(M.Main, Sky);
    private static Spacecraft Flow => Spacecraft.For(M.CraftFor("flow"), Sky);
    private const double AuKm = 149_597_870.7;

    [Fact]
    public void GrailMatchesItsSource() => PathsMatch("grail", output);

    /// <summary>
    /// Horizons' notes give the impacts in the Moon's mean-Earth frame: Ebb at 75.609 N, 333.413 E, 0.749 km up; Flow at 75.654 N, 333.157 E, 1.034 km up. Each path ends there, within a km, on
    /// the app's Moon (NASA's catalog: 75.6088 N, 26.5940 W and 75.6508 N, 26.8341 W).
    /// </summary>
    [Theory]
    [InlineData("ebb", 75.60944540632815, 333.4129271225229, 0.74873630705)]
    [InlineData("flow", 75.65420233410117, 333.1571429566540, 1.0344947629)]
    public void TheyStrikeWhereJplSays(string craft, double latitude, double longitude, double heightKm)
    {
        var track = Spacecraft.For(M.CraftFor(craft), Sky).Track;
        double end = track.EndJd;
        Assert.Equal("301", track.CenterIdAt(end));
        var site = new LandingSite("301", latitude, longitude, DateTime.UnixEpoch, "impact");
        var there = site.FromCenterAt(end) * ((1737.4 + heightKm) / 1737.4);
        double km = (track.RelativeAt(end) - there).Length * AuKm;
        output.WriteLine($"{craft}: {km:F3} km from the place of impact");
        Assert.InRange(km, 0, 1);
    }

    /// <summary>A year in orbit is a long stay at the Moon, kept close (tight): about 4,400 orbits of about two hours, some 20 to 100 km up.</summary>

    /// <summary>The first orbit after the insertion takes about 11.4 hours by the path, as the message says (NSSDC: "eight-hour"; scientific-inconsistencies list, 92).</summary>
    [Fact]
    public void TheFirstOrbitTakesAsTheMessageSays()
    {
        var lows = new List<double>();
        double last = double.MaxValue, prev = double.MaxValue;
        for (double jd = Jd("2012-01-01 00:00"); jd < Jd("2012-01-03 00:00"); jd += 1 / 1440.0)
        {
            double r = Ebb.Track.RelativeAt(jd).Length;
            if (prev != double.MaxValue && last < prev && last <= r) lows.Add(jd - 1 / 1440.0); // not the first sample, which has nothing before it
            (prev, last) = (last, r);
        }
        double hours = (lows[1] - lows[0]) * 24;
        output.WriteLine($"{hours:F2} hours");
        Assert.InRange(hours, 11.3, 11.5);
        Assert.Contains("11.4 hours", M.Events.Single(e => e.Name == "Into orbit").Message);
    }
    [Fact]
    public void TheYearAtTheMoonIsALongStay()
    {
        foreach (var craft in new[] { Ebb, Flow })
        {
            Assert.Equal("301", craft.LongStayAt(Jd("2012-06-01")));
            var stay = MissionPace.LongStays(craft.Track).Single();
            Assert.Equal("301", stay.CenterId);
            Assert.Contains(stay, MissionPace.TightStays(craft.Track));
            int orbits = craft.Track.ApoapsesIn((stay.Start, stay.End)).Count;
            output.WriteLine($"{craft.Name}: {orbits} orbits");
            Assert.InRange(orbits, 4_000, 4_700);
            Assert.Null(craft.LongStayAt(Jd("2011-11-01"))); // on the way, by the L1 point
        }
    }

    /// <summary>The whole path at the Moon draws every n-th orbit, as for MESSENGER's thousands at Mercury.</summary>
    [Fact]
    public void TheWholePathDrawsEveryNthOrbit()
    {
        var extent = new PathExtent(Ebb.Track, Ebb.BodyPositionAt);
        var frame = extent.OrbitsAt(Jd("2012-06-01"));
        Assert.NotNull(frame);
        Assert.Equal("301", frame!.BodyId);
        output.WriteLine($"every {frame.DrawnEvery}");
        Assert.InRange(frame.DrawnEvery, 10, 20);
    }

    [Fact]
    public void ItIsInTheGroupTheMoon()
    {
        Assert.Equal("The Moon", M.Group);
        Assert.Equal(-177, M.NaifId);
        Assert.Equal(new DateTime(2011, 9, 10, 13, 8, 52, DateTimeKind.Utc), M.LaunchUtc);
        Assert.Equal(["Launch", "Into orbit", "Both in orbit", "The end"], M.Events.Select(e => e.Name));
        Assert.Equal(["ebb", "flow"], M.Craft.Select(c => c.Id));
        Assert.True(M.StaysNearEarth);
        // Seen from Earth, the way out passes the Sun-Earth L1 point, about 1.5 million km out.
        double far = 0;
        for (double jd = Ebb.Track.StartJd; jd < Jd("2011-12-30"); jd += 1) far = Math.Max(far, Ebb.Track.RelativeAt(jd).Length * AuKm);
        output.WriteLine($"{far:N0} km from Earth at most");
        Assert.InRange(far, 1_200_000, 1_800_000);
    }

    [Theory]
    [InlineData("grail")]
    [InlineData("ebb")]
    [InlineData("flow")]
    [InlineData("gravity")]
    public void SearchFindsIt(string text) => Assert.Contains(MissionCatalog.Search(text), m => m.Id == "grail");
}
