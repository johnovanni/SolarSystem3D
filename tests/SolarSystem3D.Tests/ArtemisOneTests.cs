using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// Artemis I: Orion without crew, out past the Moon into a wide orbit around it, and back. NASA's path "as flown", from JPL Horizons. It stays near Earth, so it is drawn
/// as seen from Earth, and from the Moon where it is within 66,000 km of the Moon.
/// </summary>
public class ArtemisOneTests(ITestOutputHelper output)
{
    private static Mission M => MissionCatalog.All.Single(m => m.Id == "artemis1");
    private static Spacecraft Craft => Spacecraft.For(M.Main, Sky);
    private const double AuKm = 149_597_870.7;

    [Fact]
    public void ArtemisOneMatchesItsSource() => PathsMatch("artemis1", output);

    /// <summary>NASA: "about 81 miles above the surface" on November 21, 2022, and "80.6 miles" on December 5 (Artemis I mission timeline).</summary>
    [Fact]
    public void PassesTheMoonAsMeasured()
    {
        output.WriteLine($"{ClosestApproach(M, "Past the Moon", 81 * 1.609344, true):F1} km");
        output.WriteLine($"{ClosestApproach(M, "Past the Moon again", 80.6 * 1.609344, true):F1} km");
    }

    /// <summary>NASA: 268,563 miles from Earth on November 28, measured from Earth's surface: the path's distance from the center, less Earth's radius.</summary>
    [Fact]
    public void FarthestFromEarthAsPublished()
    {
        var e = M.Events.Single(x => x.Name == "Farthest from Earth");
        double jd = AstroTime.ToJulianDayTT(e.Utc), km = Craft.Track.RelativeAt(jd).Length * AuKm;
        Assert.Equal("399", Craft.Track.CenterIdAt(jd));
        double far(double minutes) => Craft.Track.RelativeAt(jd + minutes / 1440).Length * AuKm;
        Assert.True(km >= far(-10) && km >= far(10), "not at the farthest point");
        Assert.InRange((km - 6_378.137) / (268_563 * 1.609344), 0.999, 1.001);
        Assert.Contains("432,000 km", e.Message);
    }

    /// <summary>Every piece is centered on Earth or the Moon, so the whole path is drawn as seen from Earth, and all of it is within 500,000 km of Earth.</summary>
    [Fact]
    public void IsDrawnAsSeenFromEarth()
    {
        var track = Craft.Track;
        Assert.Equal("399", track.WholeFrameId);
        Assert.True(M.StaysNearEarth);
        var line = new MissionLine(track, Craft.BodyPositionAt);
        double jd = Jd("2022-11-28 21:00");
        Assert.True(line.Update(jd, PathFrame.Sun, Vector3d.Zero, new PathView(new Vector3d(0, 0, 0.01), 1000)));
        Assert.Equal("399", line.FrameBodyId);
        var all = line.Past.Concat(line.Future).ToList();
        Assert.NotEmpty(all);
        Assert.All(all, p => Assert.InRange(p.Length * AuKm, 0, 500_000));
        // Both passes of the Moon are in it: points within 3,000 km of the Moon's center, as seen from Earth.
        var moon = Sky.Body("301");
        Assert.Contains(all, p => (p - (moon.PositionAt(Jd("2022-11-21 12:57")) - Sky.Body("399").PositionAt(Jd("2022-11-21 12:57")))).Length * AuKm < 3_000);
    }

    /// <summary>Where the path changes from Earth's center to the Moon's and back, the craft and the line go on without a jump, as seen from Earth and as seen from the Moon.</summary>
    [Fact]
    public void NoJumpWhereTheCenterChanges()
    {
        var track = Craft.Track;
        var changes = track.Stretches.Zip(track.Stretches.Skip(1)).Where(p => p.First.CenterId != p.Second.CenterId).Select(p => p.First.End).ToList();
        Assert.Equal(4, changes.Count);
        foreach (double jd in changes)
        {
            double step = 1 / 86400.0;
            var earth = Sky.Body("399"); // seen from the Sun Earth itself goes 30 km a second
            var before = Craft.PositionAt(jd - step) - earth.PositionAt(jd - step);
            var after = Craft.PositionAt(jd + step) - earth.PositionAt(jd + step);
            output.WriteLine($"{jd:F5}: {(after - before).Length * AuKm:F3} km in 2 s");
            Assert.InRange((after - before).Length * AuKm, 0, 10);
            foreach (string frame in new[] { "399", "301" })
            {
                var line = new MissionLine(track, Craft.BodyPositionAt);
                line.Update(jd + 30 * step, frame == "399" ? PathFrame.Sun : PathFrame.Flyby, Vector3d.Zero, new PathView(new Vector3d(0, 0, 0.01), 1000));
                var points = line.Past.Concat(line.Future).ToList();
                // Between two dashes there is a space: only where the path is dashed.
                var dashed = (from s in track.Stretches where s.Label != PathLabel.Tracked
                              from n in Enumerable.Range(0, 101) let t = s.Start + (s.End - s.Start) * n / 100
                              select Craft.PositionAt(t) - Sky.Body(line.FrameBodyId!).PositionAt(t)).ToList();
                bool Dashed(Vector3d a, Vector3d b) => new[] { a, b }.All(p => dashed.Any(d => (d - p).Length * AuKm < 100));
                for (int k = 2; k + 1 < points.Count; k += 2)
                    Assert.True((points[k] - points[k - 1]).Length * AuKm <= 10 || Dashed(points[k - 1], points[k]), $"{frame} ({line.FrameBodyId}): {(points[k] - points[k - 1]).Length * AuKm:F1} km between pieces {k / 2 - 1} and {k / 2} of {points.Count / 2}, past {line.Past.Count / 2}");
            }
        }
    }

    [Fact]
    public void ItIsInTheGroupTheMoon()
    {
        Assert.Equal("The Moon", M.Group);
        Assert.Equal(-1023, M.NaifId);
        Assert.Equal(new DateTime(2022, 11, 16, 6, 47, 44, DateTimeKind.Utc), M.LaunchUtc);
        Assert.Equal(["Launch", "Past the Moon", "Farthest from Earth", "Past the Moon again", "Home"], M.Events.Select(e => e.Name));
        Assert.Contains("Baja California", M.Events[^1].Message);
    }

    /// <summary>The missions that go round the Sun are still drawn as seen from it.</summary>
    [Fact]
    public void OtherMissionsAreStillSeenFromTheSun()
    {
        foreach (var mission in MissionCatalog.All.Where(m => m.Group != "The Moon"))
        {
            Assert.False(mission.StaysNearEarth, mission.Name);
            foreach (var c in mission.Craft) Assert.Equal("10", PathData.Default.Track(c.NaifId).WholeFrameId);
        }
    }

    [Theory]
    [InlineData("artemis")]
    [InlineData("moon")]
    [InlineData("orion")]
    [InlineData("nasa")]
    public void SearchFindsIt(string text) => Assert.Contains(MissionCatalog.Search(text), m => m.Id == "artemis1");
}
