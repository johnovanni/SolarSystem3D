using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Orbits;
using SolarSystem3D.Core.Viewing;
using Xunit.Abstractions;

namespace SolarSystem3D.Drawing.Tests;

public class DotTests(Drawn drawn, ITestOutputHelper output) : IClassFixture<Drawn>
{
    private static readonly Rgb White = new(255, 255, 255);
    private const double Au = Drawn.AuKm, Today = 2461400.5; // 2026-12-26

    public static TheoryData<double> Dates => new() { Today, Today + 390, 2086308.5 /* 1000 AD */, 2816788.5 /* 3000 AD */ };

    /// <summary>Of each kind some: the roundest and the longest orbits, and those that come nearest to the Sun.</summary>
    private static List<(CelestialBody Body, KeplerOrbit Orbit)> Sixty()
    {
        var all = Drawn.System.SmallBodies.Where(b => b.Orbit is KeplerOrbit k && DotPainter.CanMove(k)).Select(b => (Body: b, Orbit: (KeplerOrbit)b.Orbit!)).ToList();
        var byE = all.OrderBy(b => b.Orbit.Eccentricity).ToList();
        return [.. byE.Take(10), .. byE.TakeLast(25), .. all.OrderBy(b => b.Orbit.PeriapsisDistance).Take(10), .. all.Where((_, k) => k % (all.Count / 15) == 7).Take(15)];
    }

    [Theory, MemberData(nameof(Dates))]
    public void TheCardMovesDotsAsCoreDoes(double jd)
    {
        var earth = Drawn.System.Find("Earth")!.PositionAt(jd) * Au;
        double worst = 0;
        foreach (var (body, orbit) in Sixty())
        {
            drawn.Dots.SetOrbits(1, [new(orbit)], White, 4);
            var place = body.PositionAt(jd) * Au;
            // From above the Sun, and from beside Earth.
            foreach (var (zero, camera) in new[] { (Vector3d.Zero, Drawn.Toward(new(0, 0.3 * Au, -Au), 7 * place.Length, 0)), (-earth, Drawn.Toward(place - earth, 40_000, 6378)) })
            {
                camera.Slide(180, -70); // not in the middle, where everything is easy
                drawn.Dots.Place(1, zero);
                var (x, y) = camera.Project(place + zero)!.Value;
                var (mx, my, light) = drawn.Draw(camera, jd, drawn.Dots).Middle(x, y);
                Assert.True(light > 5, $"{body.Name} has no dot at {x:0}, {y:0}");
                double off = Math.Sqrt((mx - x) * (mx - x) + (my - y) * (my - y));
                if (off > worst) { worst = off; output.WriteLine($"{body.Name}, e {orbit.Eccentricity:0.000}: {off:0.000} dots"); }
            }
        }
        Assert.InRange(worst, 0, 0.5);
        drawn.Card.ThrowIfRefused();
    }

    [Fact]
    public void PlacesAreDrawnWhereProjectSays()
    {
        var camera = Drawn.Toward(new(1, 2, -0.3), 3 * Au, 0);
        Vector3d[] places = [new(0.3 * Au, 0.1 * Au, 0), new(-0.7 * Au, 0.4 * Au, 0.2 * Au)];
        drawn.Dots.Remove(1);
        drawn.Dots.SetPlaces(2, places, new Rgb(255, 128, 0), 5);
        var picture = drawn.Draw(camera, 0, drawn.Dots);
        foreach (var place in places)
        {
            var (x, y) = camera.Project(place)!.Value;
            var (mx, my, _) = picture.Middle(x, y, 8);
            Assert.Equal(x, mx, 0.05);
            Assert.Equal(y, my, 0.05);
            int at = ((int)y * picture.Width + (int)x) * 4;
            Assert.Equal([255, 128, 0], picture.Dots[at..(at + 3)]);
        }
        drawn.Dots.SetPlaces(2, [], White, 5);
        Assert.Equal(0, drawn.Draw(camera, 0, drawn.Dots).Dots.Where((_, i) => i % 4 != 3).Max(b => (int)b));
        drawn.Dots.Remove(2);
    }

    [Fact]
    public void ADotIsThereOnlyInItsTimeAndNotBeyondItsDistance()
    {
        var orbit = KeplerOrbit.FromPerihelion(1, 0.9, 10, 20, 30, Today); // to 19 AU
        var camera = Drawn.Toward(new(0, 0.1, -1), 60 * Au, 0);
        double Light(double jd) => drawn.Draw(camera, jd, drawn.Dots).Middle(960, 504, 500).Light;
        drawn.Dots.SetOrbits(1, [new(orbit, Today - 60, Today + 60)], White, 4);
        Assert.True(Light(Today - 59.9) > 5 && Light(Today + 59.9) > 5);
        Assert.False(Light(Today - 60.1) > 0 || Light(Today + 60.1) > 0);
        drawn.Dots.SetOrbits(1, [new(orbit, FarthestAu: 10)], White, 4);
        double reached = Today;
        while (orbit.PositionAt(reached).Length < 10) reached += 1;
        Assert.True(Light(reached - 5) > 5);
        Assert.False(Light(reached + 5) > 0);
        drawn.Dots.Remove(1);
    }

    [Fact]
    public void EveryOrbitHasOneWay()
    {
        var kinds = Drawn.System.SmallBodies.GroupBy(b => b.Orbit is KeplerOrbit k && DotPainter.CanMove(k)).ToDictionary(g => g.Key, g => g.ToList());
        output.WriteLine($"{kinds[true].Count} moved by the card, {kinds[false].Count} not ({kinds[false].Count(b => b is Asteroid)} asteroids)");
        Assert.InRange(kinds[true].Count, 5000, 20_000);
        Assert.All(kinds[true], b => Assert.InRange(((KeplerOrbit)b.Orbit!).Eccentricity, 0, 0.97));
        Assert.Contains(kinds[false], b => b.Orbit is FlybyMoonOrbit);
        Assert.Throws<ArgumentException>(() => drawn.Dots.SetOrbits(1, [new(KeplerOrbit.FromPerihelion(1, 1, 0, 0, 0, Today))], White, 4));
    }

    [Fact]
    public void TwoHundredThousandDotsAreMadeInLessThanASecond()
    {
        var orbits = Enumerable.Range(0, 200_000).Select(k => new OrbitDot(KeplerOrbit.FromMeanAnomaly(2 + k % 1000 / 700.0, k % 97 / 200.0, k % 31, k % 360, k * 7 % 360, k * 13 % 360, Today))).ToArray();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        drawn.Dots.SetOrbits(1, orbits, White, 2);
        output.WriteLine($"made in {watch.ElapsedMilliseconds} ms");
        Assert.True(watch.ElapsedMilliseconds < 1000);
        var camera = Drawn.Toward(new(0, 0.5, -1), 9 * Au, 0);
        drawn.Draw(camera, Today, drawn.Dots);
        watch.Restart();
        for (int k = 0; k < 20; k++) new Frame(drawn.Card, drawn.Target, camera, Today + k).With(drawn.Dots).Dispose();
        drawn.Card.Finish();
        output.WriteLine($"one picture in {watch.ElapsedMilliseconds / 20.0:0.0} ms");
        drawn.Dots.Remove(1);
    }
}

internal static class FrameWith { public static Frame With(this Frame frame, IPainter painter) { painter.Draw(frame); return frame; } }
