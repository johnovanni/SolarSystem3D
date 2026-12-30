using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Orbits;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>
/// The outer moons, which the Sun pulls hard, against JPL Horizons at six dates from 1961 to 2049 (SS-009, SS-010), and the four small moons of Pluto, which go round Pluto and Charon together (SS-061).
/// With JPL's mean figures as they stood half of the outer moons were more than 57 degrees from their places, as good as anywhere. An ellipse that turns evenly cannot follow the Sun's pull itself, so some
/// degrees are left: with the figures of tools/fit_outer_moons.py mostly 4, and for a few long orbits up to 17 on the average.
/// </summary>
public class OuterMoonTests(ITestOutputHelper output)
{
    private static readonly Lazy<SolarSystem> System = new(() =>
        new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _));

    private static double AngleDeg(Vector3d a, Vector3d b) => Math.Atan2(Vector3d.Cross(a, b).Length, Vector3d.Dot(a, b)) / Frames.Deg;

    /// <summary>By moon, how far it is from its place at each date, in degrees as seen from its planet.</summary>
    private static Dictionary<string, double[]> Off(Func<string, bool> which)
    {
        var moons = System.Value.Moons.ToDictionary(m => m.Id);
        return File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Data", "outer-moons.tsv")).Skip(2).Select(l => l.Split('\t')).Where(c => which(c[0]))
            .GroupBy(c => c[0]).ToDictionary(g => g.Key, g => g.Select(c =>
            {
                double[] n = [.. c.Skip(1).Select(v => double.Parse(v, CultureInfo.InvariantCulture))];
                return AngleDeg(moons[c[0]].Orbit!.PositionAt(n[0]), new(n[1], n[2], n[3]));
            }).ToArray());
    }

    private static bool IsPlutos(string id) => id is "902" or "903" or "904" or "905";
    private static double Rms(double[] off) => Math.Sqrt(off.Average(a => a * a));

    [Fact]
    public void OuterMoonsAreWhereHorizonsHasThem()
    {
        var off = Off(id => !IsPlutos(id));
        Assert.Equal(393, off.Count);
        double[] all = [.. off.Values.SelectMany(o => o).Order()];
        output.WriteLine($"half within {all[all.Length / 2]:0.0} degrees, 95 in 100 within {all[(int)(0.95 * all.Length)]:0.0}, the farthest {all[^1]:0.0}");
        foreach (var (id, o) in off.OrderByDescending(o => Rms(o.Value)).Take(8)) output.WriteLine($"{id}: {string.Join(" ", o.Select(a => $"{a:0}"))}");
        Assert.True(all[all.Length / 2] < 5 && all[(int)(0.95 * all.Length)] < 20, "see the output");
        Assert.All(off, o => Assert.True(Rms(o.Value) < 45, $"{o.Key}: {Rms(o.Value):0} degrees"));
    }

    [Fact]
    public void PlutosSmallMoonsAreWhereHorizonsHasThem()
    {
        var off = Off(IsPlutos);
        Assert.Equal(4, off.Count);
        foreach (var (id, o) in off) output.WriteLine($"{id}: {string.Join(" ", o.Select(a => $"{a:0.00}"))}");
        Assert.All(off, o => Assert.True(o.Value.Max() < 1.5, $"{o.Key}: {o.Value.Max():0.00} degrees"));
    }

    /// <summary>The panel says where a moon's figures come from: JPL's table, or our own fit to JPL's places.</summary>
    [Theory]
    [InlineData("813", "Fitted to JPL Horizons, 1950 to 2050"), InlineData("609", "Fitted to JPL Horizons, 1950 to 2050"), InlineData("606", "JPL mean satellite elements, phase calibrated to JPL Horizons")]
    [InlineData("902", "Fitted to JPL Horizons, 1950 to 2050, about the common center of Pluto and Charon")]
    public void TheSourceOfTheFiguresIsNamed(string id, string source) => Assert.EndsWith(source, System.Value.Moons.Single(m => m.Id == id).Orbit!.Describe(J).Source);

    /// <summary>
    /// The Sun turns the long axis of an outer moon's orbit onward, whichever way the moon goes round, and its node against the moon's motion. Checked with an orbit made up for it.
    /// </summary>
    [Theory]
    [InlineData(30, 1)]
    [InlineData(150, -1)]
    public void TheAxisTurnsOnwardAndTheNodeAgainstTheMotion(double inclination, int way)
    {
        const double motion = 0.5, axisYears = 100, nodeYears = 80, year = 365.25;
        KeplerOrbit orbit = Orbit(axisYears), still = Orbit(0);
        // The node: a quarter of its turn later the pole of the orbit has gone a quarter round, against the motion.
        double Pole(double jd)
        {
            var pole = Vector3d.Cross(orbit.PositionAt(jd), orbit.PositionAt(jd + 0.01));
            return Math.Atan2(pole.Y, pole.X) / Frames.Deg;
        }
        double moved = Math.IEEERemainder(Pole(J + nodeYears / 4 * year) - Pole(J), 360);
        Assert.Equal(-90 * way, moved, 1.0);
        // The axis: after a quarter of its turn the nearest point lies a quarter farther along the orbit than without its turning.
        double at = J + axisYears / 4 * year;
        var plane = Vector3d.Cross(orbit.PositionAt(at), orbit.PositionAt(at + 0.01)).Normalized();
        Vector3d a = Nearest(orbit, at), b = Nearest(still, at);
        double along = Math.Atan2(Vector3d.Dot(Vector3d.Cross(b, a), plane), Vector3d.Dot(a, b)) / Frames.Deg;
        Assert.InRange(along, 89, 95); // it goes on turning, by up to 4 degrees, until the moon next comes to its nearest point
        // One turn as seen against the stars: the axis and, along the orbit, the node are part of it.
        double perYear = 360 / axisYears - 360 / nodeYears;
        Assert.Equal(360 / (motion + perYear / year), orbit.PeriodDays!.Value, 0.01);

        KeplerOrbit Orbit(double axis) => KeplerOrbit.ForSatellite(1e7, 0.3, 40, 20, inclination, 70, 360 / motion, axis, nodeYears, J, Matrix3d.Identity, "ecliptic");
        Vector3d Nearest(KeplerOrbit o, double from) => Enumerable.Range(0, 7200).Select(k => o.PositionAt(from + k * 0.1)).MinBy(p => p.Length);
    }

    private const double J = 2451545;
}
