using System.Globalization;
using AstroCore.Astronomy;
using AstroCore.Earth;
using AstroCore.Orbits;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Orbits;
using SolarSystem3D.Core.SmallWorlds;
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

    /// <summary>The app's own orbit, as it is when no mission has been on.</summary>
    private static IOrbitModel Own() => ((FlybyMoonOrbit)System().Body(Halley).Orbit!).Outside;

    /// <summary>
    /// JPL Horizons (1P, the solution of 1986), from the Sun, J2000 ecliptic, AU, TDB. JPL's catalog has the elements of 1968 for Halley's Comet: with them alone it came round 23.7 hours early in 1986, and
    /// 2.7 AU from its place at its return of 2061 (SS-079).
    /// </summary>
    [Theory]
    [InlineData(2418795.956818940, -0.05298, -0.65579, 0.09520, 0.1)] // May 1910
    [InlineData(2432996.546015338, -19.67056, 27.48955, -9.95471, 0.04)] // 1949
    [InlineData(2445004.934478160, -3.20931, 11.71564, -2.81868, 0.04)] // 1982, between the two sets of elements
    [InlineData(2446466.401633879, 0.43796, -0.36141, 0.17990, 0.013)] // February 1986
    [InlineData(2453992.957485829, -19.53572, 21.50178, -8.91455, 0.05)] // 2006
    [InlineData(2461397.724408137, -19.30976, 27.47767, -9.84280, 0.05)] // December 2026
    [InlineData(2467511.528676226, -13.28836, 24.17274, -7.64636, 0.05)] // 2043
    [InlineData(2474039.415305102, 0.20391, -0.54851, 0.14807, 0.05)] // August 2061
    public void ItIsNearHorizonsAlsoWithoutAMission(double jd, double x, double y, double z, double limitAu) =>
        Assert.InRange((System().Body(Halley).PositionAt(jd) - new Vector3d(x, y, z)).Length, 0, limitAu);

    /// <summary>It passes from one set of elements to the other without a jump, and is on its line all the time.</summary>
    [Fact]
    public void ItGlidesFromOneSetOfElementsToTheOther()
    {
        var orbit = System().Body(Halley).Orbit!;
        for (double jd = Jd("1979-06-01"); jd < Jd("1985-09-01"); jd += 20)
        {
            double step = (orbit.PositionAt(jd + 1) - orbit.PositionAt(jd)).Length, before = (orbit.PositionAt(jd) - orbit.PositionAt(jd - 1)).Length;
            Assert.InRange(step / before, 0.99, 1.01);
            var line = OrbitLine.Around(orbit, jd, 720);
            Assert.InRange(line.Min(p => (p - orbit.PositionAt(jd)).Length), 0, 1e-9);
            Assert.InRange((line[0] - line[^1]).Length, 0, 1e-3); // closed
        }
    }

    /// <summary>NASA's archive has 1986-02-09.459 (International Halley Watch, orbit no. 61). The catalog's times are good to 0.01 day, so the panel names the day only.</summary>
    [Fact]
    public void ThePanelGivesTheRightDay() =>
        Assert.Contains(("Perihelion date", "1986-02-09"), System().Body(Halley).GetDetails());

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
            Assert.Equal(("1P/Halley", 4.58), (body.Name, body.RadiusKm)); // the size of its measured shape, on every date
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
            // The line that is drawn is the ellipse of the date: it closes at the far end, and the comet is on it.
            var drawn = OrbitLine.Around(system.Body(Halley).Orbit!, when, 720);
            Assert.InRange((drawn[0] - drawn[^1]).Length, 0, 1e-3);
            Assert.InRange(drawn.Min(p => (p - system.Body(Halley).Orbit!.PositionAt(when)).Length), 0, 1e-9);
        }
        static double FromSegment(Vector3d p, Vector3d a, Vector3d b)
        {
            double u = Math.Clamp(Vector3d.Dot(p - a, b - a) / (b - a).LengthSquared, 0, 1);
            return (p - a - (b - a) * u).Length;
        }
    }

    private static double Degrees(Vector3d a, Vector3d b) => Math.Acos(Math.Clamp(Vector3d.Dot(a.Normalized(), b.Normalized()), -1, 1)) / Frames.Deg;

    private static Vector3d Way(double lonDeg, double latDeg) =>
        new(Math.Cos(latDeg * Frames.Deg) * Math.Cos(lonDeg * Frames.Deg), Math.Cos(latDeg * Frames.Deg) * Math.Sin(lonDeg * Frames.Deg), Math.Sin(latDeg * Frames.Deg));

    private static TumblingSpin Spin => Assert.IsType<TumblingSpin>(SmallWorldCatalog.TryGet(Halley, out var world) ? world.Spin : null);

    /// <summary>
    /// The big end pointed as published at all three flybys. NASA's table (EAR-C-COMPIL-5-COMET-NUC-ROTATION-V1.0) gives March 9: right ascension 314, declination -7. The other two are not put in. Sagdeev
    /// et al. (1989), pages 548 and 549, have them in ecliptic longitude and latitude, from the pictures: 79, +15 on March 6, but then the other end, as Belton (1990) found, and 235, -32, one of two answers, on
    /// March 14. They give their own error as 5 degrees.
    /// </summary>
    [Fact]
    public void ItsLongAxisPointedAsPublished()
    {
        const double sinceB1950 = 0.70; // what ecliptic longitudes grew by from the equinox of 1950 to that of 2000
        var nasa = Matrix3d.RotationX(-Frames.ObliquityJ2000) * Way(314, -7);
        foreach (var (when, published, most) in new[] { ("1986-03-09 07:20:38", nasa, 0.5), ("1986-03-09 07:20", Way(310 + sinceB1950, 9), 5), ("1986-03-06 07:20", Way(79 + 180 + sinceB1950, -15), 5), ("1986-03-14 00:03", Way(235 + sinceB1950, -32), 5) })
        {
            double off = Degrees(Spin.AxesAt(Jd(when)) * new Vector3d(0, 0, 1), published);
            output.WriteLine($"{when}: {off:F1} degrees from the published direction");
            Assert.InRange(off, 0, most);
        }
    }

    /// <summary>The label of the shape's file counts longitude so that Vega 2 stood over 270 degrees in picture 2:00:30, taken 1.5 seconds before it was nearest (Stooke and Abergel 1991, table 1).</summary>
    [Fact]
    public void VegaTwoSawTheSideThatTheShapesLabelSays()
    {
        var system = System();
        Fly(system, "vega-2");
        double nearest = Jd("1986-03-09 07:20"), jd = nearest - 1.5 / 86_400;
        double Km(double at) => (system.Craft!.PositionAt(at) - system.Body(Halley).PositionAt(at)).Length * AuKm;
        Assert.True(Km(nearest) < Km(nearest - 5.0 / 86_400) && Km(nearest) < Km(nearest + 5.0 / 86_400));
        var over = GeoPosition.FromVector(Spin.AxesAt(jd).Transpose() * (system.Craft!.PositionAt(jd) - system.Body(Halley).PositionAt(jd)).Normalized());
        output.WriteLine($"over {over.LatitudeDeg:F1}, {over.LongitudeDeg:F1}");
        Assert.Equal(-90, over.LongitudeDeg, 0.5); // 270 east
    }

    /// <summary>
    /// Giotto's picture is the test of it all: nothing was fitted to it. North up and the Sun to the left, the thin end points up and to the left, the big end lies down and to the right, and the outline is that of
    /// Keller et al. (1987), figure 7: by its scale about 15 km from end to end, with its highest place at the thin end, its farthest right at the big end above the middle of that end, and a long flat side below.
    /// Rolled the other way round since Vega 2, it would look otherwise.
    /// </summary>
    [Fact]
    public void GiottoSawThisOutline()
    {
        var towardGiotto = Way(340.5 + 0.7, 10) * -1; // it flew along ecliptic longitude 340.5, latitude 10 past the comet, and looked ahead: Sagdeev et al., page 549
        var right = Vector3d.Cross(new Vector3d(0, 0, 1), towardGiotto).Normalized();
        var up = Vector3d.Cross(towardGiotto, right);
        double jd = Jd("1986-03-14 00:03");
        (double X, double Y)[] Outline(Matrix3d axes) => [.. ShapeData.Default.Shapes[1000036].CornersKm.Select(c => axes * c).Select(c => (Vector3d.Dot(c, right), Vector3d.Dot(c, up)))];
        var seen = Outline(Spin.AxesAt(jd));
        double length = seen.Max(a => seen.Max(b => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y))));
        var (left, top, far) = (seen.MinBy(c => c.X), seen.MaxBy(c => c.Y), seen.MaxBy(c => c.X));
        output.WriteLine($"{length:F1} km long; left end {left}, top {top}, right end {far}, lowest {seen.Min(c => c.Y):F1}");
        Assert.Equal(15, length, 1.0);
        Assert.True(left.Y > 2 && top.X < -3 && far.Y < 0.5 && far.Y > seen.Min(c => c.Y) + 2);
        // The side below is flat: over 4.5 km the lowest places are within half a kilometer. Rolled the other way since Vega 2 passed, that side would slope by two.
        static double Slope((double X, double Y)[] outline)
        {
            double Lowest(double x) => outline.Where(c => Math.Abs(c.X - x) < 0.5).Min(c => c.Y);
            return Math.Abs(Lowest(-1) - Lowest(3.5));
        }
        var angles = Spin.AnglesAt(Spin.EpochJd);
        double flat = Slope(seen), other = Slope(Outline(new TumblingSpin(6.78, -60.42, 66, 3.69, -7.1, Spin.EpochJd, angles.RoundDeg, angles.RollDeg).AxesAt(jd)));
        output.WriteLine($"the side below slopes by {flat:F1} km, rolled the other way by {other:F1} km");
        Assert.InRange(flat, 0, 0.5);
        Assert.InRange(other, 1.5, 10);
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

    [Fact]
    public void ACometHasAllItsDustNearTheSunAndNoneFarFromIt()
    {
        Assert.Equal((1.0, 1.0, 0.0, 0.0), (SmallWorld.HazeAt(0.6), SmallWorld.HazeAt(1), SmallWorld.HazeAt(3), SmallWorld.HazeAt(35)));
        for (double au = 1; au < 3; au += 0.1) Assert.InRange(SmallWorld.HazeAt(au + 0.1), 0, SmallWorld.HazeAt(au));
        Assert.Equal(Halley, Assert.Single(SmallWorldCatalog.All, w => w.HazeKm > 0).Id);
    }
}
