using System.Diagnostics;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using static SolarSystem3D.Tests.SmallWorldReference;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>
/// A long stay at the Moon is tight (<see cref="MissionPace.TightStays"/>) without finding the farthest points of its orbits: the paths are stored from the Moon only within
/// 66,000 km of it (tools/missions/build_moon_paths.py, MOON_KM), far inside 500,000 km. Finding GRAIL's 4,277 farthest points took 0.84 s when the mission was started.
/// </summary>
public class MoonStayTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;

    private static PathTrack Fresh(string file, int naifId)
    {
        var assembly = typeof(PathData).Assembly;
        using var stream = assembly.GetManifestResourceStream(assembly.GetManifestResourceNames().Single(n => n.EndsWith($".{file}.paths", StringComparison.Ordinal)))!;
        return PathData.Load(stream, file).Track(naifId);
    }

    [Theory]
    [InlineData(-177)]
    [InlineData(-181)]
    public void GrailsYearIsTightAtOnce(int naifId)
    {
        var track = Fresh("grail", naifId);
        var stays = MissionPace.LongStays(track);
        var watch = Stopwatch.StartNew();
        var tight = MissionPace.TightStays(track);
        output.WriteLine($"{naifId}: {watch.Elapsed.TotalMilliseconds:F1} ms");
        Assert.Equal(stays, tight);
        Assert.Equal("301", Assert.Single(tight).CenterId);
        Assert.InRange(watch.Elapsed.TotalMilliseconds, 0, 50);
    }

    /// <summary>
    /// Seen from Earth, GRAIL's line at the launch is cut the same while its orbits are still being found on another thread as after: the year at the Moon is drawn along with the
    /// Moon from the first frame. The cut waited for them, and the first 6 seconds of GRAIL took 10 ms a frame instead of 4.
    /// </summary>
    [Fact]
    public void GrailsLineFromEarthDoesNotWaitForItsOrbits()
    {
        var track = Fresh("grail", -177);
        double launch = track.StartJd + 0.01;
        var view = new PathView(Sky.PositionAt("399", launch) + new Vector3d(0.003, 0.003, 0.003), 1400);
        var (from, to) = PathLines.Span(track, "399", launch);
        int Points() => PathLines.Build(track, "399", launch, from, to, Sky.PositionAt, view) is var (past, future) ? past.Count + future.Count : 0;
        Assert.False(PathExtent.HasOrbitsReady(track));
        int before = Points();
        track.FindOrbits();
        PathExtent.FindOrbits(track);
        Assert.True(PathExtent.HasOrbitsReady(track));
        int after = Points();
        output.WriteLine($"{before:N0} points before the orbits are found, {after:N0} after");
        Assert.Equal(after, before);
    }

    /// <summary>Every piece of every mission that stays near Earth, and is stored from the Moon, is within 66,000 km of it, by the hour and a second from its ends (at the very end the next piece is read), where it is 66,000 km to a second: less than 67,000.</summary>
    [Fact]
    public void EveryPieceFromTheMoonIsNearIt()
    {
        double farthest = 0;
        foreach (var craft in MissionCatalog.All.Where(m => m.StaysNearEarth).SelectMany(m => m.Craft)) // JUICE, which goes past, is stored so for 8 hours before and after
        {
            var track = PathData.Default.Track(craft.NaifId);
            foreach (var (start, last) in track.Stretches.Where(s => s.CenterId == "301").Select(s => (s.Start + 1 / 86_400.0, s.End - 1 / 86_400.0)))
                for (double jd = start; ; jd = Math.Min(last, jd + 1 / 24.0))
                {
                    double km = track.RelativeAt(jd).Length * AuKm;
                    farthest = Math.Max(farthest, km);
                    Assert.True(km < 67_000, $"{craft.Name} {km:F0} km from the Moon at JD {jd:F5}");
                    if (jd >= last) break;
                }
        }
        output.WriteLine($"farthest {farthest:F0} km");
    }
}
