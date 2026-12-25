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
}
