using System.Globalization;
using AstroCore.Astronomy;
using AstroCore.Orbits;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Orbits;
using SolarSystem3D.Core.SmallWorlds;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>How the small worlds turn, and that each is in the app whatever catalog was downloaded.</summary>
public class SmallWorldTests(ITestOutputHelper output)
{
    private static SmallWorld World(string id) => SmallWorldCatalog.TryGet(id, out var w) ? w : throw new InvalidOperationException(id);

    private static DateTime UtcOf(double jdTT) => AstroTime.FromJulianDayUtc(jdTT - AstroTime.TtMinusUtcSeconds(AstroTime.FromJulianDayUtc(jdTT)) / 86400.0);

    [Fact]
    public void SpinsMatchNasasToolkit()
    {
        foreach (var group in ShapeTests.Reference.GetProperty("spins").EnumerateArray().GroupBy(s => s.GetProperty("id").GetInt32()))
        {
            var world = World(group.Key.ToString(CultureInfo.InvariantCulture));
            double worst = 0;
            foreach (var s in group)
            {
                double[] axes = s.GetProperty("axes").EnumerateArray().Select(x => x.GetDouble()).ToArray();
                var turn = world.Spin!.BodyFixedToEcliptic(UtcOf(s.GetProperty("jdTdb").GetDouble()));
                for (int a = 0; a < 3; a++)
                {
                    var ours = turn * new Vector3d(a == 0 ? 1 : 0, a == 1 ? 1 : 0, a == 2 ? 1 : 0);
                    var theirs = new Vector3d(axes[3 * a], axes[3 * a + 1], axes[3 * a + 2]);
                    worst = Math.Max(worst, 2 * Math.Asin((ours - theirs).Length / 2) * 180 / Math.PI);
                }
            }
            output.WriteLine($"{world.Name}: {group.Count()} dates, within {worst:F4} degrees");
            Assert.True(group.Count() >= 20);
            Assert.True(worst < (world.Id == "1000012" ? 0.015 : 0.01), $"{world.Name} is {worst:F4} degrees off");
        }
    }

    /// <summary>No page gives Mathilde's pole. The archive says from where each picture was taken on the turning asteroid, which gives it.</summary>
    [Fact]
    public void MathildeFacesItsPicturesAsTheArchiveSays()
    {
        var spin = World("20000253").Spin!;
        var off = new List<double>();
        foreach (var p in ShapeTests.Reference.GetProperty("mathildePictures").EnumerateArray())
        {
            var place = spin.ToBodyFixed(ShapeTests.Vector(p.GetProperty("direction")), UtcOf(p.GetProperty("jdTdb").GetDouble())).ToUnitVector();
            var theirs = new AstroCore.Earth.GeoPosition(p.GetProperty("latitude").GetDouble(), p.GetProperty("eastLongitude").GetDouble()).ToUnitVector();
            off.Add(Math.Acos(Math.Min(1, Vector3d.Dot(place, theirs))) * 180 / Math.PI);
        }
        // Those taken at the closest point, where the craft's place over the ground ran on by 7 degrees in 2 seconds, are known only to the second.
        output.WriteLine($"{off.Count} pictures: {off.Average():F2} degrees on average, {off.Max():F2} at most");
        Assert.Equal(25, off.Count);
        Assert.InRange(off.Average(), 0, 0.25);
        Assert.InRange(off.Max(), 0, 1.2);
    }

    [Fact]
    public void TheCometsSpinFollowsItsTable()
    {
        var spin = Assert.IsType<TabledSpin>(World("1000012").Spin);
        // It slowed a little toward the Sun, then sped up by 22 minutes a turn as its jets pushed on it.
        Assert.Equal(12.404, spin.PeriodHoursAt(Jd(2014, 7, 1)), 0.001);
        Assert.Equal(12.431, spin.PeriodHoursAt(Jd(2015, 5, 20)), 0.003);
        Assert.Equal(12.055, spin.PeriodHoursAt(Jd(2016, 9, 5)), 0.003);
        // Outside its dates it goes on at its last rate, with no jump.
        Assert.Equal(12.404, spin.PeriodHoursAt(Jd(1995, 1, 1)), 0.001);
        Assert.Equal(12.055, spin.PeriodHoursAt(Jd(2040, 1, 1)), 0.01);
        foreach (double edge in new[] { spin.StartJd, spin.EndJd })
        {
            var x = new Vector3d(1, 0, 0);
            var before = spin.AxesAt(edge - 1e-5) * x;
            var after = spin.AxesAt(edge + 1e-5) * x;
            Assert.InRange((after - before).Length * 180 / Math.PI, 0.005, 0.02); // 2e-5 days at 2 turns a day are 0.0145 degrees
        }
    }

    private static double Jd(int y, int m, int d) => AstroTime.ToJulianDayTT(new DateTime(y, m, d, 0, 0, 0, DateTimeKind.Utc));

    [Fact]
    public void ACometInPlaceDoesNotThrow()
    {
        var own = KeplerOrbit.FromPerihelion(1.243, 0.6409, 7.04, 50.14, 12.80, 2457247.59);
        var comet = new Comet("1000012", "67P/Churyumov-Gerasimenko", 1.65, new Moved(own), "JFc", own);
        Assert.False(comet.IsSungrazer);
        Assert.True(comet.IsPlausiblyPresent(2451545));
        Assert.Equal(2457247.59, comet.PerihelionJd, 6);
        Assert.NotEmpty(comet.GetDetails());
    }

    private sealed class Moved(IOrbitModel inner) : IOrbitModel
    {
        public Vector3d PositionAt(double jdTT) => inner.PositionAt(jdTT) + new Vector3d(1e-3, 0, 0);
        public double? PeriodDays => inner.PeriodDays;
        public IReadOnlyList<Vector3d> SamplePath(double jdTT, int segments, double maxRadiusAu) => inner.SamplePath(jdTT, segments, maxRadiusAu);
        public OrbitSummary Describe(double jdTT) => inner.Describe(jdTT);
    }

    /// <summary>A downloaded catalog may leave out a faint world, or bring the comet with the orbit of a later return.</summary>
    [Fact]
    public void ADownloadedCatalogWithoutItStillHasIt()
    {
        const string header = "spkid\tname\ta\te\ti\tom\tw\tma\tepoch\tH\tdiameter\tclass";
        var (asteroids, _) = CatalogReader.ReadAsteroids(new StringReader(header + "\n20000004\t4 Vesta (A807 FA)\t2.361\t0.0902\t7.14\t103.70\t151.47\t81.19\t2461200.5\t3.25\t522.77\tMBA"));
        foreach (string id in new[] { "20000253", "20000433", "20002867", "20000021", "20162173", "20101955", "20098943", "20099942", "20000951", "20000243", "20486958", "20000016", "20052246", "20065803", "20152830", "20003548", "20015094", "20011351", "20021900", "20000617" })
            Assert.Equal(World(id).MeanRadiusKm, Assert.Single(asteroids, a => a.Id == id).RadiusKm);
        Assert.Single(asteroids, a => a.Id == "20000004");

        const string comets = "spkid\tname\tq\te\ti\tom\tw\ttp\tepoch\tclass\tdiameter";
        var none = CatalogReader.ReadComets(new StringReader(comets + "\n1000036\t1P/Halley\t0.575\t0.9679\t162.19\t59.10\t112.24\t2446469.97\t2439875.5\tHTC\t11.0"));
        Assert.Equal(["1P/Halley", "26P/Grigg-Skjellerup", "67P/Churyumov-Gerasimenko"], none.Select(c => c.Name));
        var later = CatalogReader.ReadComets(new StringReader(comets + "\n1000012\t67P/Churyumov-Gerasimenko\t1.211\t0.6497\t3.87\t36.33\t22.15\t2459521.0\t2460000.5\tJFc\t3.4"));
        Assert.Equal(["67P/Churyumov-Gerasimenko", "1P/Halley", "26P/Grigg-Skjellerup"], later.Select(c => c.Name));
        Assert.Equal((2459521.0, World("1000012").MeanRadiusKm), (later[0].PerihelionJd, later[0].RadiusKm));
    }

    [Fact]
    public void EveryWorldIsInTheBuiltInCatalogsAndMoonsStayMoons()
    {
        var system = new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "ss3d-none-" + Guid.NewGuid()))).Create(out _);
        Assert.All(SmallWorldCatalog.All, w =>
        {
            var body = Assert.Single(system.AllBodies, b => b.Id == w.Id);
            if (w.Id.Length > 3) Assert.Equal(w.MeanRadiusKm, body.RadiusKm);
        });
        Assert.IsType<DwarfPlanet>(system.Body("20000001"));
        Assert.IsType<NaturalSatellite>(system.Body("401"));
        Assert.IsType<Comet>(system.Body("1000012"));
    }
}
