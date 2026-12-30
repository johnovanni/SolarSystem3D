using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;

namespace SolarSystem3D.Tests;

/// <summary>What was wrong or missing in the catalog of moons, from JPL's tables or from their fitting to Horizons.</summary>
public class MoonCatalogTests
{
    private static readonly Lazy<SolarSystem> System = new(() =>
        new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _));
    private static NaturalSatellite Moon(string name) => System.Value.Moons.Single(m => m.Name == name);

    /// <summary>
    /// JPL Horizons, Saturn-centered J2000 ecliptic, km, TDB, from 1991 to 2058. The limits are each moon's own swing about its mean place, which a steady
    /// rate leaves out, over all that time. Before SS-056 the first two were up to 167 degrees off and Hyperion up to 77.
    /// </summary>
    [Theory]
    [InlineData("Helene", 2448380.388194445, 25793.9, -336339.8, 175266.8, 18)]
    [InlineData("Helene", 2452484.388888889, 62908.3, 324171.6, -177015.8, 18)]
    [InlineData("Helene", 2457076.277777778, 372425.3, -62199.8, -3023.8, 18)]
    [InlineData("Helene", 2460663.690972222, 45160.5, -334652.2, 171800.4, 18)]
    [InlineData("Helene", 2462701.341666667, -126425.6, 320497.8, -154767.6, 18)]
    [InlineData("Helene", 2466288.754861111, 376869.1, -46112.6, -13474.6, 18)]
    [InlineData("Helene", 2472688.7, -349821.3, 143355.1, -41854.1, 18)]
    [InlineData("Polydeuces", 2448322.989583333, -238154.6, 270474.5, -118219.4, 33)]
    [InlineData("Polydeuces", 2451824.304861111, 124231.2, -322674.9, 158224.9, 33)]
    [InlineData("Polydeuces", 2455784.809027778, 258859.4, -260504.3, 112595.0, 33)]
    [InlineData("Polydeuces", 2458855.634722222, 189649.2, -298795.0, 138123.1, 33)]
    [InlineData("Polydeuces", 2460606.292361111, -369646.3, 25005.7, 23196.9, 33)]
    [InlineData("Polydeuces", 2463677.118055556, -371713.5, -28527.7, 49762.3, 33)]
    [InlineData("Polydeuces", 2469158.685416667, -146610.9, 314279.1, -151243.6, 33)]
    [InlineData("Hyperion", 2448380.388194445, -1279835.6, 456832.1, -93653.4, 17)]
    [InlineData("Hyperion", 2452484.388888889, -619616.0, 1380349.6, -628415.3, 17)]
    [InlineData("Hyperion", 2457076.277777778, 1024063.7, 735238.1, -467692.3, 17)]
    [InlineData("Hyperion", 2460663.690972222, -94209.4, -1175024.7, 598412.3, 17)]
    [InlineData("Hyperion", 2462701.341666667, -1370476.9, 40179.2, 105465.5, 17)]
    [InlineData("Hyperion", 2466288.754861111, 579822.5, 1173580.7, -647944.8, 17)]
    [InlineData("Hyperion", 2472688.7, 1152253.6, -596010.5, 204694.4, 17)]
    public void SharedAndSwingingMoonsStayNearHorizonsForSeventyYears(string name, double jd, double x, double y, double z, double limitDeg)
    {
        Vector3d jpl = new(x, y, z), app = Moon(name).Orbit!.PositionAt(jd);
        double off = Math.Atan2(Vector3d.Cross(app, jpl).Length, Vector3d.Dot(app, jpl)) / Frames.Deg;
        Assert.True(off < limitDeg, $"{off:0.0} degrees");
    }

    /// <summary>JPL's table of elements has "Magaclite" and "Philophrosyn"; Horizons has them right.</summary>
    [Fact]
    public void NamesAreSpelledRight()
    {
        Assert.Equal(("519", "558"), (Moon("Megaclite").Id, Moon("Philophrosyne").Id));
    }

    /// <summary>JPL's table of sizes lacks these. tools/mend_satellites.py says where each is from.</summary>
    [Theory]
    [InlineData("Cordelia", 21), InlineData("Ophelia", 23), InlineData("Bianca", 27), InlineData("Cressida", 41), InlineData("Desdemona", 35), InlineData("Juliet", 53), InlineData("Portia", 70)]
    [InlineData("Rosalind", 36), InlineData("Belinda", 45), InlineData("Puck", 81), InlineData("Telesto", 12.3), InlineData("Calypso", 9.5), InlineData("Polydeuces", 1.53), InlineData("Methone", 1.45)]
    [InlineData("Pallene", 2.23), InlineData("Daphnis", 3.9), InlineData("Aegaeon", 0.33), InlineData("Anthe", 0.5)]
    [InlineData("Cupid", 9, true), InlineData("Perdita", 13, true), InlineData("Mab", 12, true), InlineData("Hippocamp", 17, true), InlineData("S/2025 U 1", 5, true), InlineData("S/2009 S 2", 0.2, true)]
    public void InnerMoonsHaveTheirSizes(string name, double radiusKm, bool fromBrightness = false)
    {
        Assert.Equal((radiusKm, fromBrightness), (Moon(name).RadiusKm, Moon(name).RadiusIsEstimate));
    }

    [Fact]
    public void NoInnerMoonHasAMadeUpSize() =>
        Assert.Empty(System.Value.Moons.Where(m => !m.IsIrregular && m is { RadiusIsEstimate: true, RadiusKm: 5 } && m.Name != "S/2025 U 1").Select(m => m.Name));
}
