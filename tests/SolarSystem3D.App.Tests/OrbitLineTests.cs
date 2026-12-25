using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// The lines of the orbits have no corners. A comet hurries round the Sun in months and then takes decades for the rest: a line through places evenly apart in time cuts straight across beside the Sun. The owner
/// saw it with Halley's Comet on 2026-12-24.
/// </summary>
public class OrbitLineTests(ITestOutputHelper output)
{
    /// <summary>The sharpest corner of lines given as pairs of ends, in degrees. Pairs that do not meet belong to two orbits.</summary>
    private static double SharpestCorner(Point3DCollection pairs)
    {
        double most = 0;
        for (int k = 2; k + 1 < pairs.Count; k += 2)
        {
            if (pairs[k] != pairs[k - 1]) continue;
            Vector3D before = pairs[k - 1] - pairs[k - 2], after = pairs[k + 1] - pairs[k];
            if (before.Length > 0 && after.Length > 0) most = Math.Max(most, Vector3D.AngleBetween(before, after));
        }
        return most;
    }

    /// <summary>
    /// The yellow line of the selected body, with the body at the far end of its orbit, near the Sun and between: it is round everywhere, passes the Sun as near as the panel says, and the body is on it.
    /// </summary>
    [Fact]
    public void TheOrbitOfTheSelectedBodyIsRound() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        TestApp.ViewModel(out var fresh);
        s.Controller.ReplaceSmallBodies(fresh.Asteroids.Concat<CelestialBody>(fresh.Comets).ToList());
        s.Vm.Clock.IsRunning = false;
        s.Vm.Display.ShowSelectedOrbit = true;
        var system = s.Controller.System!;
        var bodies = new List<CelestialBody> { system.Body("1000036") };
        foreach (string name in new[] { "Mercury", "Pluto", "Eris", "Sedna", "Nereid" }) bodies.Add(system.Find(name)!);
        bodies.AddRange(system.Asteroids.Where(a => a.Orbit!.PeriodDays > 0).OrderByDescending(a => a.Orbit!.Describe(system.JulianDateTT).Eccentricity).Take(3));
        bodies.AddRange(system.Comets.Where(c => c.Orbit!.PeriodDays is > 0 and < 5e6).OrderByDescending(c => c.Orbit!.Describe(system.JulianDateTT).Eccentricity).Take(3));
        var wrong = new List<string>();
        foreach (var body in bodies)
        {
            s.Vm.SelectedBody = body;
            foreach (var date in new[] { new DateTime(1986, 2, 9), new DateTime(2005, 1, 1), new DateTime(2026, 12, 25, 1, 38, 8) })
            {
                s.Vm.Clock.Utc = DateTime.SpecifyKind(date, DateTimeKind.Utc);
                s.Seconds(0.2);
                var line = s.Controller.SelectedOrbitLine;
                double corner = SharpestCorner(line), perihelion = body.Orbit!.Describe(system.JulianDateTT).PeriapsisAu;
                var center = s.ScenePoint(body.Parent ?? system.Sun);
                double nearest = line.Min(p => (p - center).Length), off = line.Min(p => (p - s.ScenePoint(body)).Length);
                string text = $"{body.Name}, {date:yyyy-MM-dd}: {line.Count / 2} pieces, sharpest corner {corner:F1} degrees, nearest {nearest:G5} AU (its orbit {perihelion:G5}), the body {off * 149_597_870.7:F3} km off its line";
                output.WriteLine(text);
                if (corner > 3 || Math.Abs(nearest / perihelion - 1) > 0.05 || off * 149_597_870.7 > 0.1) wrong.Add(text);
            }
        }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    });

    /// <summary>The thin lines of the comets have fewer pieces, as there are hundreds of them, but no corner that shows.</summary>
    [Fact]
    public void TheOrbitsOfAllPeriodicCometsAreRound() => TestApp.OnUiThread(() =>
    {
        var s = new TestScene();
        TestApp.ViewModel(out var fresh);
        s.Controller.ReplaceSmallBodies(fresh.Asteroids.Take(10).Concat<CelestialBody>(fresh.Comets).ToList());
        s.Vm.Display.ShowPeriodicCometOrbits = true;
        s.Seconds(1);
        var lines = s.Controller.CometOrbitLines;
        double corner = SharpestCorner(lines);
        output.WriteLine($"{lines.Count / 2} pieces, sharpest corner {corner:F1} degrees");
        Assert.True(lines.Count > 10_000);
        Assert.InRange(corner, 0, 8);
    });
}
