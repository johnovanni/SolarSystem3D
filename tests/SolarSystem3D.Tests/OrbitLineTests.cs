using AstroCore.Astronomy;
using AstroCore.Orbits;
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
