using SolarSystem3D.Core;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Data;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>
/// Compares computed positions with JPL Horizons state vectors (J2000 ecliptic, AU) for
/// 2026-11-10 00:00 TDB (JD 2461354.5), fetched from ssd.jpl.nasa.gov/api/horizons.api.
/// </summary>
public class EphemerisAccuracyTests
{
    private const double Jd = 2461354.5;
    private static readonly Lazy<SolarSystem> System = new(() =>
    {
        // Use only the embedded snapshot so the test is independent of any downloaded cache.
        var store = new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"));
        var s = new SolarSystemFactory(store).Create(out _);
        s.Update(Jd);
        return s;
    });

    private readonly ITestOutputHelper _out;
    public EphemerisAccuracyTests(ITestOutputHelper output) => _out = output;

    /// <summary>Angle in degrees between the computed and reference vectors (as seen from the parent).</summary>
    private static double AngleDeg(Vector3d a, Vector3d b) =>
        Math.Acos(Math.Clamp(Vector3d.Dot(a.Normalized(), b.Normalized()), -1, 1)) / Frames.Deg;

    private void Check(string name, Vector3d computed, Vector3d reference, double maxAngleDeg, double maxRelDistance)
    {
        double ang = AngleDeg(computed, reference);
        double rel = Math.Abs(computed.Length - reference.Length) / reference.Length;
        _out.WriteLine($"{name,-10} angle error {ang,8:F4}°   distance error {rel * 100,7:F3}%");
        Assert.True(ang <= maxAngleDeg, $"{name}: angular error {ang:F4}° exceeds {maxAngleDeg}°");
        Assert.True(rel <= maxRelDistance, $"{name}: distance error {rel:P3} exceeds {maxRelDistance:P3}");
    }

    [Theory]
    [InlineData("Mercury", 7.905690126265739E-02, 2.967145759131760E-01, 1.699796287646893E-02)]
    [InlineData("Earth", 6.726227034059016E-01, 7.270693863771039E-01, -4.613446748933096E-05)]
    [InlineData("Mars", -4.064255462371009E-01, 1.550867358036737E+00, 4.246600620868177E-02)]
    [InlineData("Jupiter", -3.715868902610422E+00, 3.806252250411208E+00, 6.732649458885819E-02)]
    [InlineData("Neptune", 2.983045879580505E+01, 1.506209688557514E+00, -7.184541035923401E-01)]
    [InlineData("Pluto", 2.007131551128247E+01, -2.932744486264410E+01, -2.666852518584616E+00)]
    public void PlanetsMatchHorizons(string name, double x, double y, double z)
    {
        var body = System.Value.Find(name)!;
        Check(name, body.Position, new Vector3d(x, y, z), maxAngleDeg: 0.001, maxRelDistance: 0.00001);
    }

    /// <summary>
    /// Mimas and Tethys pull at each other, and each swings ahead of its even motion and behind it in 70 years, Mimas by 43 degrees. Titan's long axis lay in the wrong direction.
    /// JPL Horizons, from Saturn, J2000 ecliptic, AU, July 1950, 1983, 2016 and 2049 (fetched 2026-12-30).
    /// </summary>
    [Theory]
    [InlineData("Mimas", 2433476.5, -2.391240256966E-04, 1.101456808423E-03, -5.158605507303E-04, 1.2)]
    [InlineData("Mimas", 2445530.166666667, -1.044118259927E-03, -5.769613150514E-04, 4.159808678900E-04, 1.2)]
    [InlineData("Mimas", 2457583.833333333, -1.211737323492E-03, 5.062123854070E-05, 1.084556774354E-04, 1.2)]
    [InlineData("Mimas", 2469637.5, -1.827246817413E-05, -1.094386809818E-03, 6.046984227625E-04, 1.2)]
    [InlineData("Tethys", 2433476.5, -4.816767473525E-04, -1.689327748603E-03, 8.917125326186E-04, 0.1)]
    [InlineData("Tethys", 2445530.166666667, -2.959912866065E-04, -1.697171421290E-03, 9.544776416848E-04, 0.1)]
    [InlineData("Tethys", 2457583.833333333, 1.225502619016E-04, -1.746818714176E-03, 9.016935007748E-04, 0.1)]
    [InlineData("Tethys", 2469637.5, 3.355308358108E-04, -1.745392398933E-03, 8.499091977227E-04, 0.1)]
    [InlineData("Titan", 2433476.5, 2.306528452104E-04, 7.398141994621E-03, -3.848360720203E-03, 0.1)]
    [InlineData("Titan", 2445530.166666667, 3.476835853428E-03, 6.449723587266E-03, -3.671060944389E-03, 0.1)]
    [InlineData("Titan", 2457583.833333333, 6.167300371213E-03, 4.301107734429E-03, -2.828514441938E-03, 0.1)]
    [InlineData("Titan", 2469637.5, 7.706198377420E-03, 1.267260566248E-03, -1.427779222811E-03, 0.1)]
    public void SaturnsMoonsMatchHorizonsForACentury(string name, double jd, double x, double y, double z, double maxAngle) =>
        Check(name, System.Value.Find(name)!.RelativePositionAt(jd), new Vector3d(x, y, z), maxAngle, maxRelDistance: 0.006);

    /// <summary>
    /// Io, Europa and Ganymede pull at one another in step, which turns the long axes of the orbits of Io and Europa backward. The app turned them forward, and Europa was up to 4 degrees off (SS-085).
    /// JPL Horizons, from Jupiter, J2000 ecliptic, AU, 1951, 1984, 2016 and 2049 (fetched 2026-12-30).
    /// </summary>
    [Theory]
    [InlineData("Io", 2433829.91882, -1.607138057982E-03, -2.304391918343E-03, -1.050205584571E-04)]
    [InlineData("Io", 2445994.78143, 9.857663608576E-04, -2.642032338080E-03, -8.030629120152E-05)]
    [InlineData("Io", 2457520.98876, 2.728635909536E-03, -6.712247187608E-04, 1.633302433237E-05)]
    [InlineData("Io", 2469472.96628, 5.615787483071E-04, -2.773044668359E-03, -9.291456149304E-05)]
    [InlineData("Europa", 2433829.91882, 3.785393205269E-03, 2.331541026950E-03, 1.313635705040E-04)]
    [InlineData("Europa", 2445994.78143, -2.248953201882E-03, -3.906949031172E-03, -2.012027717326E-04)]
    [InlineData("Europa", 2457520.98876, -3.743648705736E-03, 2.401330496755E-03, 4.532836125488E-05)]
    [InlineData("Europa", 2469472.96628, 4.299497853881E-03, 1.256636794607E-03, 1.402997305294E-04)]
    public void IoAndEuropaMatchHorizonsForACentury(string name, double jd, double x, double y, double z) =>
        Check(name, System.Value.Find(name)!.RelativePositionAt(jd), new Vector3d(x, y, z), maxAngleDeg: 0.15, maxRelDistance: 0.003);

    /// <summary>
    /// The large moons keep one side toward their planet: longitude 0 of the map. Its place comes from the IAU's model of the spin and the planet's from our orbit, two sources that know nothing of each other,
    /// so a map that is turned, or an orbit that has drifted off, shows here. A moon on an orbit that is not round
    /// swings to and fro, by up to twice the eccentricity (3.3 degrees for Titan and Iapetus), and longitude 0 is set by a crater, which may lie some degrees from the middle of the side that faces the planet (Enceladus).
    /// Mimas: the IAU's turning and JPL's own places leave up to 12.6 degrees between them (docs/research/scientific-inconsistencies.md, 178).
    /// </summary>
    [Theory]
    [InlineData("Io"), InlineData("Europa"), InlineData("Ganymede"), InlineData("Callisto"), InlineData("Titan"), InlineData("Triton")]
    [InlineData("Mimas"), InlineData("Enceladus"), InlineData("Tethys"), InlineData("Dione"), InlineData("Rhea"), InlineData("Iapetus"), InlineData("Charon")]
    public void MoonsKeepTheirFaceToThePlanet(string name)
    {
        var moon = System.Value.Find(name)!;
        Assert.True(SolarSystem3D.Core.Globes.GlobeCatalog.TryGet(moon.Id, out var globe), $"{name} has no globe");
        double worst = 0;
        foreach (int year in new[] { 1980, 1995, 2004, 2015, 2026, 2040 })
        {
            var utc = new DateTime(year, 7, 14, 0, 0, 0, DateTimeKind.Utc);
            var toPlanet = moon.RelativePositionAt(AstroTime.ToJulianDayTT(utc)) * -1.0;
            worst = Math.Max(worst, AngleDeg(toPlanet, globe.Rotation.BodyFixedToEcliptic(utc) * new Vector3d(1, 0, 0)));
        }
        _out.WriteLine($"{name}: the planet is at most {worst:F2} degrees from longitude 0");
        Assert.True(worst <= (name == "Mimas" ? 10 : 7), $"{name}: {worst:F2} degrees");
    }

    [Theory]
    [InlineData("Ceres", -1.408803634573469E-01, 2.637482787039205E+00, 1.094469646723462E-01, 0.02)]
    [InlineData("Eris", 8.506314031511567E+01, 3.973078573508303E+01, -1.720599730248860E+01, 0.02)]
    [InlineData("2P/Encke", 1.562010961848464E+00, 6.418650553013605E-01, 2.531205262805021E-01, 1.0)]
    public void SmallBodiesMatchHorizons(string name, double x, double y, double z, double maxAngle)
    {
        var body = System.Value.Find(name)!;
        Assert.NotNull(body);
        Check(name, body.Position, new Vector3d(x, y, z), maxAngle, 0.02);
    }

    [Fact]
    public void MoonMatchesHorizons()
    {
        var moon = System.Value.Find("Moon")!;
        var earth = System.Value.Find("Earth")!;
        Check("Moon", moon.Position - earth.Position,
              new Vector3d(-1.518324045628562E-03, -2.186718077083572E-03, -2.324870968031709E-04), 0.001, 0.00001);
    }

    /// <summary>Planet-centric satellite positions (JPL mean elements are not perturbation-complete, so tolerances are looser).</summary>
    [Theory]
    [InlineData("Phobos", 2.691650530838505E-05, 5.500743052627653E-05, -9.665159115949493E-06, 3, 0.05)]
    [InlineData("Io", 1.521460832178051E-03, -2.363764313718336E-03, -6.374278966848368E-05, 2, 0.02)]
    [InlineData("Callisto", 1.249385445761251E-02, 1.000681477993145E-04, 1.712311222851822E-04, 1, 0.02)]
    [InlineData("Titan", -7.532094671405597E-03, -2.851656539262713E-03, 2.219585068122440E-03, 2, 0.04)]
    [InlineData("Titania", 2.754166773315032E-03, -6.939743922500244E-04, -6.495731264256095E-04, 1, 0.02)]
    [InlineData("Triton", 7.861885298954206E-04, 1.949096366591529E-03, 1.097893606735228E-03, 1, 0.02)]
    [InlineData("Charon", 6.615892508199137E-05, 1.436665971288802E-06, -1.130397202913707E-04, 1, 0.02)]
    // Irregular moon: strongly perturbed by the Sun, so only phased to the present epoch.
    [InlineData("Himalia", -7.036482125676974E-02, 2.314629774231336E-03, 2.265575234319192E-02, 5, 0.15)]
    public void SatellitesMatchHorizons(string name, double x, double y, double z, double maxAngle, double maxRel)
    {
        var moon = System.Value.Find(name)!;
        Check(name, moon.Position - moon.Parent!.Position, new Vector3d(x, y, z), maxAngle, maxRel);
    }

    [Fact]
    public void CatalogsLoadEverything()
    {
        var s = System.Value;
        _out.WriteLine($"major {s.MajorBodies.Count}, moons {s.Moons.Count()}, asteroids {s.Asteroids.Count()}, comets {s.Comets.Count()}, dwarfs {s.DwarfPlanets.Count()}");
        Assert.True(s.Moons.Count() > 400);
        Assert.True(s.Asteroids.Count() > 5000);
        Assert.True(s.Comets.Count() > 4000);
        Assert.Equal(9, s.DwarfPlanets.Count());
        Assert.All(s.AllBodies, b => Assert.True(double.IsFinite(b.Position.X), $"{b.Name} has a non-finite position"));
    }
}
