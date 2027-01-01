using AstroCore.Astronomy;
using AstroCore.Orbits;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Orbits;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>The places that the line of an orbit goes through. OrbitLineTests of the app looks at the lines themselves.</summary>
public class OrbitLineTests(ITestOutputHelper output)
{
    private static double SharpestCorner(IReadOnlyList<Vector3d> line)
    {
        double most = 0;
        for (int k = 1; k + 1 < line.Count; k++)
        {
            Vector3d before = (line[k] - line[k - 1]).Normalized(), after = (line[k + 1] - line[k]).Normalized();
            most = Math.Max(most, 2 * Math.Asin(Math.Min(1, (after - before).Length / 2)) / Frames.Deg);
        }
        return most;
    }

    /// <summary>From nearly a circle to a needle, with the body anywhere on it: no corner, the body on the line, and the line closed.</summary>
    [Theory]
    [InlineData(0.01)]
    [InlineData(0.19)]
    [InlineData(0.21)]
    [InlineData(0.6)]
    [InlineData(0.968)]
    [InlineData(0.9999)]
    public void NoOrbitHasCorners(double e)
    {
        var orbit = KeplerOrbit.FromMeanAnomaly(20, e, 30, 40, 50, 0, 2_451_545, "test");
        double most = 0;
        for (int part = 0; part <= 10; part++)
        {
            double jd = 2_451_545 + orbit.PeriodDays!.Value * part / 10;
            var line = OrbitLine.Around(orbit, jd, 720);
            most = Math.Max(most, SharpestCorner(line));
            Assert.InRange(line.Count, 700, 721);
            Assert.Contains(orbit.PositionAt(jd), line);
            Assert.True((line[0] - line[^1]).Length < 1e-6);
        }
        output.WriteLine($"{e}: {most:F1} degrees");
        Assert.InRange(most, 0, 3);
    }

    /// <summary>
    /// During a Vega's mission the line of Halley's Comet goes where JPL has the comet in 1986. That is up to 6.6 million km from the app's own orbit, and the change from one to the other bends the line a little.
    /// </summary>
    [Fact]
    public void HalleysLineHasNoCornersOnAVegaMission()
    {
        var system = HalleyTests.System();
        system.Craft = Spacecraft.For(MissionCatalog.All.Single(m => m.Id == "vega-1").Main, system);
        var orbit = system.Body("1000036").Orbit!;
        Assert.True(orbit is FlybyMoonOrbit { IsUsed: true });
        foreach (string day in new[] { "1984-12-20", "1985-06-11", "1986-02-09", "1986-03-06", "1987-01-30" })
        {
            double jd = Jd(day);
            double corner = SharpestCorner(OrbitLine.Around(orbit, jd, 720));
            output.WriteLine($"{day}: {corner:F1} degrees");
            Assert.InRange(corner, 0, 4);
        }
    }

    private static readonly Lazy<IReadOnlyList<NaturalSatellite>> Moons = new(() => [.. HalleyTests.System().Moons.Where(m => m.Orbit is FlybyMoonOrbit)]);

    public static IEnumerable<object[]> MoonsWithATrack => Moons.Value.Select(m => new object[] { int.Parse(m.Id) });

    /// <summary>
    /// The owner saw Pluto's four small moons on dented lines with a gap, during New Horizons' flyby (2026-12-27): each went along JPL's places and then along the app's own orbit, which do not meet, and Pluto itself
    /// swings about the common center of mass with Charon. The line is the orbit of the date: closed, round, through the moon, and near all the places that JPL has within a turn, counted from what the moon goes round.
    /// </summary>
    [Theory]
    [MemberData(nameof(MoonsWithATrack))]
    public void AVisitedMoonsLineIsItsOrbitOfTheDate(int id)
    {
        const double charonsShare = 106.1 / (869.3 + 106.1);
        var orbit = Moons.Value.Single(m => m.Id == id.ToString()).Orbit!;
        var track = PathData.Default.Track(id);
        bool small = id is >= 902 and <= 905;
        Vector3d Middle(double jd) => small ? PathData.Default.Track(901).RelativeAt(jd) * charonsShare : Vector3d.Zero;
        double period = orbit.PeriodDays!.Value, gap = 0, gliding = 0, corner = 0, off = 0;
        // A few of the stretches will do, the first and longest among them: some moons have more than twenty, all alike.
        foreach (var (start, end, _, _) in track.Stretches.OrderByDescending(s => s.End - s.Start).Take(3).Append(track.Stretches[^1]))
        {
            foreach (double part in new[] { 0.001, 0.01, 0.1, 0.25, 0.5, 0.77, 0.995 })
            {
                double jd = start + (end - start) * part;
                var line = OrbitLine.Around(orbit, jd, 192);
                double size = line.Average(p => p.Length);
                Assert.Contains(orbit.PositionAt(jd), line);
                corner = Math.Max(corner, SharpestCorner(line));
                double open = (line[0] - line[^1]).Length / size;
                Assert.Equal(open, (orbit.SamplePath(jd, 192, 100)[0] - orbit.SamplePath(jd, 192, 100)[^1]).Length / size, 1e-9);
                if (!((FlybyMoonOrbit)orbit).IsPreciseAt(jd))
                {
                    gliding = Math.Max(gliding, open);
                    continue;
                }
                gap = Math.Max(gap, open);
                var fine = OrbitLine.Around(orbit, jd, 2880);
                double from = Math.Max(start, jd - period / 2), to = Math.Min(end, jd + period / 2);
                for (int k = 0; k <= 40; k++)
                {
                    double when = from + (to - from) * k / 40;
                    off = Math.Max(off, FromLine(fine, track.RelativeAt(when) - Middle(when) + Middle(jd)) / size);
                }
            }
        }
        output.WriteLine($"{id}: gap {gap:P4}, while it glides {gliding:P4}, corner {corner:F1} degrees, off JPL's places {off:P2}");
        Assert.InRange(gap, 0, 1e-7);
        Assert.InRange(gliding, 0, 1e-7);
        Assert.InRange(corner, 0, 7);
        Assert.InRange(off, 0, small ? 0.02 : id is 607 or 608 ? 0.01 : 0.002); // Titan pulls Hyperion about, and the Sun Iapetus
    }

    /// <summary>
    /// The far moons' orbits turn, some of them once in a few dozen years, so a line of all the places within a turn does not close: 317 of the 460 moons had a gap of more than 2% of their distance, a few of nearly half. The
    /// line is the orbit as it lies on the date, on every date. The Moon's has a test of its own.
    /// </summary>
    [Fact]
    public void EveryMoonsLineIsClosed()
    {
        var moons = HalleyTests.System().Moons.Where(m => m.Id != "301").ToList();
        Assert.True(moons.Count > 400);
        double gap = 0, corner = 0;
        foreach (var moon in moons)
        {
            foreach (double jd in new[] { 2_433_283.0, 2_461_401.5, 2_488_070.0 })
            {
                var line = OrbitLine.Around(moon.Orbit!, jd, 192);
                double size = line.Average(p => p.Length);
                gap = Math.Max(gap, (line[0] - line[^1]).Length / size);
                corner = Math.Max(corner, SharpestCorner(line));
                Assert.Equal(0, line.Min(p => (p - moon.Orbit!.PositionAt(jd)).Length) / size, 1e-9);
            }
        }
        output.WriteLine($"{moons.Count} moons: gap {gap:P4}, corner {corner:F1} degrees");
        Assert.InRange(gap, 0, 1e-7);
        Assert.InRange(corner, 0, 12);
    }

    /// <summary>
    /// The lines of the small worlds that craft visit go through JPL's places, and the planets change those orbits: after a turn of twelve years a Trojan of Jupiter is not where it was. The ends of the line
    /// meet all the same, halfway round from the world, and near the world the line is its path. (The sharpest corner there, 12.5 degrees, is Leucus' of 1991, long before Lucy.)
    /// </summary>
    [Fact]
    public void EveryVisitedWorldsLineIsClosed()
    {
        var worlds = HalleyTests.System().PassedSmallBodies.Where(b => b.Orbit is { PeriodDays: not null }).ToList();
        Assert.True(worlds.Count > 15);
        double widest = 0;
        foreach (var world in worlds)
        {
            var orbit = world.Orbit!;
            foreach (double jd in new[] { 2_448_559.0, 2_451_545.0, 2_461_629.5, 2_463_659.0 })
            {
                if (world.Id == "20099942" && jd > 2_462_000) // Earth's pull in 2029 gives Apophis another orbit: its two ends are left as they are
                {
                    var open = OrbitLine.Around(orbit, jd, 720);
                    Assert.All(Enumerable.Range(-9, 19), k => Assert.InRange(FromLine(open, orbit.PositionAt(jd + orbit.PeriodDays!.Value * k / 20)), 0, 1e-3));
                    continue;
                }
                double period = orbit.PeriodDays!.Value;
                var line = OrbitLine.Around(orbit, jd, 720);
                double size = line.Average(p => p.Length), gap = (line[0] - line[^1]).Length / size, corner = SharpestCorner([.. line.TakeLast(3), .. line.Skip(1).Take(2)]); // where the ends meet
                widest = Math.Max(widest, (orbit.PositionAt(jd - period / 2) - orbit.PositionAt(jd + period / 2)).Length / size);
                double near = Enumerable.Range(-5, 11).Max(k => FromLine(line, orbit.PositionAt(jd + period * k / 100))) / size;
                Assert.True(gap < 1e-7 && corner < 13 && near < 0.001, $"{world.Name}, {jd}: gap {gap:P4}, corner {corner:F1} degrees, off the path nearby {near:P4}");
                Assert.Equal(0, line.Min(p => (p - orbit.PositionAt(jd)).Length) / size, 1e-9);
            }
        }
        output.WriteLine($"{worlds.Count} worlds; the real path's ends up to {widest:P2} apart");
    }

    /// <summary>
    /// The Moon's line is its real path from half a month before to half a month after. The Sun changes that orbit all the time, so the two ends were up to thousands of km apart (SS-062). Now they meet, and the line
    /// is still the real path near the Moon.
    /// </summary>
    [Fact]
    public void TheMoonsLineIsClosed()
    {
        var orbit = HalleyTests.System().Moons.Single(m => m.Id == "301").Orbit!;
        double period = orbit.PeriodDays!.Value, widest = 0, gap = 0, corner = 0, near = 0, far = 0;
        foreach (double year in new[] { 2_440_400.0, 2_461_042.0, 2_250_000.0 }) // 1969, 2026, and 1448, where the approximate model holds
            for (int month = 0; month < 12; month++)
            {
                double jd = year + 30.4 * month;
                var line = OrbitLine.Around(orbit, jd, 192);
                double size = line.Average(p => p.Length);
                widest = Math.Max(widest, (orbit.PositionAt(jd - period / 2) - orbit.PositionAt(jd + period / 2)).Length / size);
                gap = Math.Max(gap, (line[0] - line[^1]).Length / size);
                corner = Math.Max(corner, SharpestCorner([.. line, .. line.Skip(1).Take(3)])); // also where the ends meet
                Assert.Contains(orbit.PositionAt(jd), line);
                for (int k = -50; k <= 50; k++)
                {
                    double off = FromLine(line, orbit.PositionAt(jd + period * k / 100)) / size;
                    if (Math.Abs(k) <= 10) near = Math.Max(near, off);
                    far = Math.Max(far, off);
                }
            }
        output.WriteLine($"the real path's ends up to {widest:P2} apart; the line's {gap:P5}, corner {corner:F1} degrees, off the path {near:P3} within 36 degrees of the Moon, {far:P2} at most");
        Assert.InRange(widest, 0.01, 0.1);
        Assert.InRange(gap, 0, 1e-7);
        Assert.InRange(corner, 0, 9);
        Assert.InRange(near, 0, 0.002);
        Assert.InRange(far, 0, widest * 0.6);
    }

    private static double FromLine(IReadOnlyList<Vector3d> line, Vector3d place)
    {
        double nearest = double.PositiveInfinity;
        for (int k = 0; k + 1 < line.Count; k++)
        {
            Vector3d from = line[k], piece = line[k + 1] - from;
            double part = Math.Clamp(Vector3d.Dot(place - from, piece) / piece.LengthSquared, 0, 1);
            nearest = Math.Min(nearest, (from + piece * part - place).Length);
        }
        return nearest;
    }

    /// <summary>How far the line leaves the orbit, seen from the Sun, in degrees. A line of many times the pieces is the orbit here.</summary>
    private static double FarthestOff(IReadOnlyList<Vector3d> line, IReadOnlyList<Vector3d> orbit)
    {
        double most = 0;
        foreach (var place in orbit)
        {
            double nearest = double.PositiveInfinity;
            for (int k = 0; k + 1 < line.Count; k++)
            {
                Vector3d from = line[k], piece = line[k + 1] - from;
                double part = Math.Clamp(Vector3d.Dot(place - from, piece) / piece.LengthSquared, 0, 1);
                nearest = Math.Min(nearest, (from + piece * part - place).Length);
            }
            most = Math.Max(most, nearest / place.Length);
        }
        return most / Frames.Deg;
    }

    /// <summary>
    /// The owner saw a comet's line with sharp corners from beside the Sun (2026-12-26): its last piece went from 1 AU straight to 60. A line of 96 pieces is to be as near to its orbit as a circle of 96 pieces
    /// is to a round one, seen from the Sun: 0.03 degrees, a dot and a half in the app's window.
    /// </summary>
    [Theory]
    [InlineData(0.006, 1.0)] // C/2026 A1 (MAPS)
    [InlineData(0.325, 0.9981)] // C/2026 P3 (SWAN)
    [InlineData(0.673, 1.008)] // C/2026 W1 (Sun-Gao)
    [InlineData(0.668, 0.9564)] // C/2026 X2-B (Liao-Gao), all of its ellipse
    [InlineData(0.575, 0.9679)] // Halley's Comet
    [InlineData(0.33, 0.85)] // Encke's Comet
    [InlineData(5, 3)]
    [InlineData(2.5, 0.1)]
    public void ACometsLineIsRoundSeenFromTheSun(double q, double e)
    {
        var orbit = KeplerOrbit.FromPerihelion(q, e, 80, 40, 50, 2_461_400);
        var line = orbit.SamplePath(2_461_401, 96, 60);
        double off = FarthestOff(line, orbit.SamplePath(2_461_401, 6000, 60));
        output.WriteLine($"q {q}, e {e}: {line.Count} places, {off:F3} degrees off");
        Assert.InRange(off, 0, 0.035);
        Assert.InRange(line.Count, 45, 400);
    }

    /// <summary>The line of the selected comet, which is led through it.</summary>
    [Theory]
    [InlineData(0.325, 0.9981)]
    [InlineData(0.668, 0.9564)]
    [InlineData(0.05, 0.9997)]
    public void TheSelectedCometsLineIsRoundSeenFromTheSun(double q, double e)
    {
        var orbit = KeplerOrbit.FromPerihelion(q, e, 80, 40, 50, 2_461_400);
        foreach (double days in new[] { -300.0, -20, 0, 114 })
        {
            var line = OrbitLine.Around(orbit, 2_461_400 + days, 720);
            double off = FarthestOff(line, orbit.SamplePath(2_461_401, 6000, 60));
            output.WriteLine($"q {q}, e {e}, {days} days: {line.Count} places, {off:F3} degrees off");
            Assert.InRange(off, 0, 0.035);
        }
    }
}
