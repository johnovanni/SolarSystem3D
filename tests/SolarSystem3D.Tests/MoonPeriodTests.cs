using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>
/// Every moon goes round its planet in the time JPL gives for it. A rate fitted from positions at the same hour of every day can be wrong by
/// a whole turn a day and still fit them all (SS-008), so these tests time the moons through their turns, and look at other hours.
/// </summary>
public class MoonPeriodTests
{
    private const double Start = 2461041.5; // 2026-01-01

    /// <summary>
    /// Regular moons, measured against JPL's mean sidereal period. The moons that match Horizons differ from it by up to 0.73% (Europa),
    /// because the catalog's periods and apsis and node rates are rounded; a whole turn a day too many is 19% or more.
    /// </summary>
    private const double RegularTolerance = 0.01;

    /// <summary>
    /// Irregular moons. The Sun disturbs these orbits strongly: in a sample of 47, JPL's mean period was mostly within 2.2% of the one in
    /// Horizons, once 10% from it, and for S/2023 S 38 far out. The model also turns the apsides of retrograde orbits the wrong way, which makes some of those moons
    /// up to 7.3% slow. That is a separate fault from SS-008; this limit allows for it, and should come down when it is mended.
    /// </summary>
    private const double IrregularTolerance = 0.10;

    /// <summary>Moons whose JPL mean elements contradict JPL Horizons, so there is no sound period, or drift, to hold them to.</summary>
    private static readonly Dictionary<string, string> Excused = new()
    {
        ["65273"] = "S/2023 S 38: the elements give 546 days and an eccentricity of 0.909; Horizons has it going round in 1,212 days at 0.36",
        ["719"] = "Setebos: the period agrees, but the elements turn the node and apsis once in 48 years; in Horizons that takes 1,000 or more",
    };

    private static readonly Lazy<SolarSystem> System = new(() =>
        new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _));

    private readonly ITestOutputHelper _out;
    public MoonPeriodTests(ITestOutputHelper output) => _out = output;

    /// <summary>JPL's mean period, in days, of each moon in the catalog's order, without Earth's Moon, which has its own theory.</summary>
    private static List<(string Id, double Period)> JplPeriods()
    {
        using var reader = CatalogStore.OpenEmbedded(CatalogStore.SatellitesFile);
        var lines = reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).Where(l => l[0] != '#').ToList();
        int column = Array.IndexOf(lines[0].Split('\t'), "P_days");
        return lines.Skip(1).Select(l => l.Split('\t')).Where(c => c[0] != "301")
            .Select(c => (c[0], double.Parse(c[column], CultureInfo.InvariantCulture))).DistinctBy(p => p.Item1).ToList(); // JPL has Puck twice, with the same period
    }

    /// <summary>The mean time for one turn: the angle swept in small steps through the time of twenty of JPL's periods.</summary>
    private static double MeasuredPeriod(CelestialBody moon, double jplPeriod)
    {
        const int turns = 20, stepsPerTurn = 60;
        double step = jplPeriod / stepsPerTurn, swept = 0;
        var last = moon.Orbit!.PositionAt(Start);
        for (int k = 1; k <= turns * stepsPerTurn; k++)
        {
            var next = moon.Orbit.PositionAt(Start + k * step);
            swept += AngleDeg(last, next);
            last = next;
        }
        return turns * jplPeriod * 360 / swept;
    }

    private static double AngleDeg(Vector3d a, Vector3d b) =>
        Math.Atan2(Vector3d.Cross(a, b).Length, Vector3d.Dot(a, b)) / Frames.Deg;

    [Fact]
    public void EveryMoonGoesRoundInJplsPeriod()
    {
        var periods = JplPeriods();
        var moons = System.Value.Moons.OfType<NaturalSatellite>().Where(m => m.Id != "301").ToList();
        Assert.Equal(periods.Select(p => p.Id).Order(), moons.Select(m => m.Id).Order());

        var wrong = new List<string>();
        foreach (var (moon, (_, jpl)) in moons.OrderBy(m => m.Id).Zip(periods.OrderBy(p => p.Id)))
        {
            double measured = MeasuredPeriod(moon, jpl), shown = moon.Orbit!.PeriodDays!.Value;
            double tolerance = moon.IsIrregular ? IrregularTolerance : RegularTolerance;
            bool right = Math.Abs(measured / jpl - 1) <= tolerance && Math.Abs(shown / jpl - 1) <= tolerance;
            if (!right) _out.WriteLine($"{moon.Id} {moon.Name}: goes round in {measured:F4} days, shown as {shown:F4}, JPL {jpl:F4}");
            // An excused moon that comes right must leave the list.
            if (right == Excused.ContainsKey(moon.Id)) wrong.Add(moon.Name);
        }
        Assert.True(wrong.Count == 0, $"Wrong period: {string.Join(", ", wrong)}");
    }

    /// <summary>JPL's table has Puck twice, from two reckonings, and there were two of it at Uranus (SS-054).</summary>
    [Fact]
    public void NoMoonIsThereTwice()
    {
        var moons = System.Value.Moons.ToList();
        Assert.Empty(moons.GroupBy(m => m.Id).Where(g => g.Count() > 1).Select(g => g.First().Name));
        Assert.Empty(moons.GroupBy(m => m.Name).Where(g => g.Count() > 1).Select(g => g.Key));
        Assert.Equal(29, moons.OfType<NaturalSatellite>().Count(m => m.Parent!.Name == "Uranus"));
    }

    /// <summary>JPL Horizons (ura184), Uranus-centered J2000 ecliptic, km, TDB. Of the two rows for Puck the newer one is within 0.7 degrees here, the older one up to 2.7 off.</summary>
    [Theory]
    [InlineData(2456902, 8.078536049596283E+04, -1.433897316605726E+04, 2.371738534954540E+04)]
    [InlineData(2460311, -2.855788890703231E+04, 1.604107986626612E+04, 7.934737313707368E+04)]
    [InlineData(2461285, 3.159848489007012E+04, -1.906879661207092E+04, -7.683379702899915E+04)]
    [InlineData(2464694, 7.408384227419368E+04, -1.064105177285829E+04, 4.326570853166901E+04)]
    [InlineData(2465181, 4.115931134638387E+04, -1.963939141371268E+04, -7.291993146556479E+04)]
    public void PuckIsWhereHorizonsHasIt(double jd, double x, double y, double z)
    {
        double off = AngleDeg(System.Value.Moons.Last(m => m.Id == "715").Orbit!.PositionAt(jd), new(x, y, z));
        Assert.True(off < 0.7, $"{off:0.00} degrees");
        Assert.Single(System.Value.Moons, m => m.Id == "715");
    }

    /// <summary>JPL Horizons, planet-centered J2000 ecliptic, AU, TDB: four times in 2026, none of them 00:00 or 12:00.</summary>
    /// <remarks>
    /// The limits allow for each moon's own swing about its mean motion, which a steady rate leaves out. From 2018 to 2030 Horizons has Calypso
    /// swinging 3.5 degrees either way about every 2 years, and Methone 5 degrees either way about every 15 months, on top of a slower drift.
    /// </remarks>
    [Theory]
    [InlineData("Tethys", 2461085.77, 5.448031872586493E-04, -1.702944468778667E-03, 8.271823617313779E-04, 1)]
    [InlineData("Tethys", 2461169.9375, -1.429120593563009E-03, 1.244928638692977E-03, -5.353147238987743E-04, 1)]
    [InlineData("Tethys", 2461262.21875, -1.552704004289750E-04, 1.743692049667880E-03, -9.033710622007249E-04, 1)]
    [InlineData("Tethys", 2461359.359375, -3.723042694630109E-04, -1.695008954288656E-03, 9.317187163331898E-04, 1)]
    [InlineData("Telesto", 2461085.77, 1.917593760457563E-03, -4.421098546238299E-04, 9.022883684325119E-05, 3)]
    [InlineData("Telesto", 2461169.9375, -1.878473892918930E-03, -4.537503786780680E-04, 3.804791271824072E-04, 3)]
    [InlineData("Telesto", 2461262.21875, -1.764783188560492E-03, 8.203005279877458E-04, -3.045063280926895E-04, 3)]
    [InlineData("Telesto", 2461359.359375, 1.456032445264490E-03, -1.211701484641258E-03, 5.391480603782123E-04, 3)]
    [InlineData("Calypso", 2461085.77, -1.450937816711616E-03, -1.135369811216490E-03, 6.944399587572284E-04, 7)]
    [InlineData("Calypso", 2461169.9375, 5.463154030309994E-04, 1.679085295937802E-03, -8.743657978242068E-04, 7)]
    [InlineData("Calypso", 2461262.21875, 1.620774693286100E-03, 9.473284829289913E-04, -5.979441580438823E-04, 7)]
    [InlineData("Calypso", 2461359.359375, -1.824984241996881E-03, -5.985242336087539E-04, 4.332860837509464E-04, 7)]
    [InlineData("Methone", 2461085.77, 2.937999318603126E-04, 1.107313958724654E-03, -6.086655598976072E-04, 8)]
    [InlineData("Methone", 2461169.9375, -1.122510477553307E-03, -5.241130819743052E-04, 3.835922273006132E-04, 8)]
    [InlineData("Methone", 2461262.21875, 1.293256101615530E-03, -3.767348737423030E-05, -1.060389429305572E-04, 8)]
    [InlineData("Methone", 2461359.359375, 1.037897025643137E-04, 1.142112473433853E-03, -6.080170430138997E-04, 8)]
    [InlineData("S/2025 U 1", 2461085.77, -4.569071339319743E-05, 8.538778323800751E-05, 3.586838989801261E-04, 3)]
    [InlineData("S/2025 U 1", 2461169.9375, 2.475381644377796E-04, -1.146383194983269E-04, -2.649404227482471E-04, 3)]
    [InlineData("S/2025 U 1", 2461262.21875, 1.630649361542987E-04, -1.351658541687086E-05, 3.622667069261564E-04, 3)]
    [InlineData("S/2025 U 1", 2461359.359375, 3.152276191219743E-04, -7.674204426855466E-05, -2.287518803358112E-04, 3)]
    public void MoonsMatchHorizonsAtOtherHours(string name, double jd, double x, double y, double z, double limit)
    {
        double error = AngleDeg(System.Value.Find(name)!.Orbit!.PositionAt(jd), new Vector3d(x, y, z));
        _out.WriteLine($"{name} {jd}: {error:F2} degrees from Horizons");
        Assert.True(error <= limit, $"{name} at {jd}: {error:F2} degrees from Horizons");
    }
}
