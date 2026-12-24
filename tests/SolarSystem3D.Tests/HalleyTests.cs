using System.Globalization;
using AstroCore.Astronomy;
using AstroCore.Orbits;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Orbits;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// Halley's Comet in 1986: where JPL has it while a Vega mission is on, and at any other time on the app's own orbit, just as before (the owner approved this with the plan of 2026-12-23).
/// </summary>
public class HalleyTests(ITestOutputHelper output)
{
    private const string Halley = "1000036";

    /// <summary>A system of its own, as a mission changes it.</summary>
    internal static SolarSystem System() =>
        new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _);

    private static void Fly(SolarSystem system, string mission) =>
        system.Craft = mission == "" ? null : Spacecraft.For(MissionCatalog.All.Single(m => m.Id == mission).Main, system);

    /// <summary>The app's own orbit, from the row of its comet catalog.</summary>
    private static KeplerOrbit Own() => KeplerOrbit.FromPerihelion(0.575, 0.9679, 162.19, 59.10, 112.24, 2446469.97);

    private static readonly string[] Dates = ["1910-04-20", "1984-06-01", "1985-06-11", "1986-03-06 07:20", "1986-03-09 07:20", "1987-12-01", "2026-12-24", "2061-07-28"];

    [Theory]
    [InlineData("vega-1")]
    [InlineData("vega-2")]
    public void HalleyIsWhereJplHasIt(string mission)
    {
        var system = System();
        system.Update(Jd("1986-03-06 07:20"));
        Fly(system, mission);
        double worst = 0;
        foreach (var r in Load("vega1").GetProperty("worlds").EnumerateArray())
        {
            double jd = r.GetProperty("jdTdb").GetDouble();
            var there = new Vector3d(r.GetProperty("xKm").GetDouble(), r.GetProperty("yKm").GetDouble(), r.GetProperty("zKm").GetDouble());
            worst = Math.Max(worst, (system.Body(Halley).PositionAt(jd) * AuKm - there).Length);
        }
        output.WriteLine($"within {worst:F1} km of JPL's; the app's own orbit is {(Own().PositionAt(Jd("1986-03-06 07:20")) - system.Body(Halley).PositionAt(Jd("1986-03-06 07:20"))).Length * AuKm:N0} km off");
        Assert.InRange(worst, 0, 100);
        // It is there at once, and not only after the clock has moved.
        Assert.Equal(system.Body(Halley).PositionAt(Jd("1986-03-06 07:20")), system.Body(Halley).Position);
    }

    /// <summary>With no mission on, with another one on, and after a Vega mission: place, line and figures are the app's own to the last digit, in 1986 and in 2061.</summary>
    [Fact]
    public void ExploreIsUnchanged()
    {
        var system = System();
        void Same(string when)
        {
            var (body, own) = ((Comet)system.Body(Halley), Own());
            Assert.Equal(("1P/Halley", 5.5), (body.Name, body.RadiusKm));
            foreach (string date in Dates)
            {
                double jd = Jd(date);
                Assert.True(own.PositionAt(jd) == body.PositionAt(jd), $"{when}, {date}");
                Assert.Equal(own.Describe(jd), body.Orbit!.Describe(jd));
                Assert.Equal(own.SamplePath(jd, 96, 60), body.Orbit!.SamplePath(jd, 96, 60));
            }
        }
        Same("at the start");
        Fly(system, "voyager-2"); // at Uranus in January 1986
        Same("with Voyager 2");
        system.Update(Jd("1986-03-06 07:20"));
        Fly(system, "vega-1");
        Assert.NotEqual(Own().PositionAt(Jd("1986-03-06 07:20")), system.Body(Halley).Position);
        Fly(system, "");
        Same("after Vega 1");
        Assert.Equal(Own().PositionAt(Jd("1986-03-06 07:20")), system.Body(Halley).Position);
    }

    /// <summary>A catalog downloaded in the middle of the mission brings the comet anew: it must still be where Vega passes it. And without a mission it must not.</summary>
    [Fact]
    public void ANewCatalogKeepsItInPlace()
    {
        var system = System();
        double jd = Jd("1986-03-06 07:20");
        system.Update(jd);
        void Reload()
        {
            var fresh = System();
            system.ReplaceSmallBodies([.. fresh.Asteroids, .. fresh.Comets]);
        }
        Reload();
        Assert.Equal(Own().PositionAt(jd), system.Body(Halley).Position);
        Fly(system, "vega-1");
        var placed = system.Body(Halley).Position;
        Reload();
        Assert.Equal(placed, system.Body(Halley).Position);
        Assert.InRange((system.Craft!.PositionAt(jd) - placed).Length * AuKm, 8_800, 9_000);
    }

    /// <summary>A craft's path beside the comet is the same whether the comet is shown there or not, as the lines are worked out on other threads and before the mission is on.</summary>
    [Fact]
    public void ThePathDoesNotDependOnWhatIsShown()
    {
        var system = System();
        var craft = Spacecraft.For(MissionCatalog.All.Single(m => m.Id == "vega-1").Main, system);
        double[] days = [.. Enumerable.Range(0, 40).Select(k => Jd("1986-03-04 07:20") + k * 0.1)];
        var before = days.Select(craft.PositionAt).ToList();
        system.Craft = craft;
        Assert.Equal(before, days.Select(craft.PositionAt).ToList());
    }

    /// <summary>Its orbit's line on the mission is as round at the Sun as in Explore: 96 points evenly in time would be 290 days apart, and cut straight across.</summary>
    [Fact]
    public void ItsLineIsRoundAtTheSun()
    {
        var system = System();
        double jd = Jd("1986-03-06 07:20");
        var own = system.Body(Halley).Orbit!.SamplePath(jd, 96, 60);
        Fly(system, "vega-1");
        foreach (double when in new[] { jd, jd - 300, jd + 300 })
        {
            var line = system.Body(Halley).Orbit!.SamplePath(when, 96, 60);
            double worst = own.Max(p => line.Zip(line.Skip(1)).Min(s => FromSegment(p, s.First, s.Second)));
            output.WriteLine($"{worst:F3} AU from the line in Explore, nearest to the Sun {line.Min(p => p.Length):F3} AU, longest piece {line.Zip(line.Skip(1)).Max(s => (s.First - s.Second).Length):F1} AU");
            Assert.InRange(worst, 0, 0.06);
        }
        static double FromSegment(Vector3d p, Vector3d a, Vector3d b)
        {
            double u = Math.Clamp(Vector3d.Dot(p - a, b - a) / (b - a).LengthSquared, 0, 1);
            return (p - a - (b - a) * u).Length;
        }
    }

    [Fact]
    public void ItsNameIsShown()
    {
        var system = System();
        var m = MissionCatalog.All.Single(x => x.Id == "vega-1");
        Fly(system, "vega-1");
        Assert.Equal(("Halley's Comet", "Halley's Comet"), (MissionFacts.Called(system.Body(Halley), true), MissionFacts.Called(system.Body(Halley))));
        var session = new MissionSession();
        session.Start(m, () => new BeforeMission(default, false, false, "", null, null));
        Assert.Contains(Halley, session.AsteroidsToShow(Utc("1986-03-06 03:00")));
        Assert.Equal(Halley, session.BodyToWatch(Utc("1986-03-06 07:15")));
        var rows = MissionFacts.At(system.Craft!, system, Utc("1986-03-06 07:20:06"))!.Rows;
        foreach (var (label, value) in rows) output.WriteLine($"{label}: {value}");
        Assert.Equal("Halley's Comet", rows.Single(r => r.Label == "Comet nearby").Value);
        Assert.StartsWith("About 8,900 km", rows.Single(r => r.Label == "Distance to Halley's Comet").Value);
        Assert.StartsWith("79", rows.Single(r => r.Label == "Speed relative to Halley's Comet").Value);
    }
}
