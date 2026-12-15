using AstroCore.Astronomy;
using AstroCore.Orbits;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>
/// The planets, Pluto and the Moon where JPL says they were, so that spacecraft paths can meet them. Reference vectors are JPL Horizons
/// (km, Sun-centered, J2000 ecliptic, 12:07 TDB), copied from AstroCore's tests/AstroCore.Tests/Data/horizons-positions.json.
/// </summary>
public class PrecisePlanetTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;

    // The approximate models SolarSystem3D used for every date before 2026-12 (JPL Table 1), still used outside 1949 to 2051.
    private static readonly Dictionary<string, IOrbitModel> Old = new()
    {
        ["Earth"] = EarthMoonSystem.Earth,
        ["Mars"] = PlanetOrbits.Mars,
        ["Uranus"] = new PlanetOrbit(19.18916464, -0.00196176, 0.04725744, -0.00004397, 0.77263783, -0.00242939,
                                     313.23810451, 428.48202785, 170.95427630, 0.40805281, 74.01692503, 0.04240589),
        ["Neptune"] = new PlanetOrbit(30.06992276, 0.00026291, 0.00859048, 0.00005105, 1.77004347, 0.00035372,
                                      -55.12002969, 218.45945325, 44.96476227, -0.32241464, 131.78422574, -0.00508664),
        ["Pluto"] = new PlanetOrbit(39.48211675, -0.00031596, 0.24882730, 0.00005170, 17.14001206, 0.00004818,
                                    238.92903833, 145.20780515, 224.06891629, -0.04062942, 110.30393684, -0.01183482),
    };

    private static double Jd(int year, int month = 1, int day = 1) =>
        AstroTime.ToJulianDayUtc(new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc));

    private static SolarSystem SystemAt(double jd)
    {
        var store = new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"));
        var system = new SolarSystemFactory(store).Create(out _);
        system.Update(jd);
        return system;
    }

    [Theory]
    [InlineData("Mercury", 2442136.004861111, -7291906.584168803, -69129710.68147732, -4975030.483983669)] // 1974-03-29, Mariner 10
    [InlineData("Venus", 2438013.004861111, -21492833.09583589, 105370115.1889624, 2670628.707807302)] // 1962-12-14, Mariner 2
    [InlineData("Earth", 2438957.004861111, 60062398.14368481, -139684378.7724243, -10070.2590656355)] // 1965-07-15
    [InlineData("Mars", 2438957.004861111, -153956737.2702482, -174110360.2491756, 150785.313306205)] // 1965-07-15, Mariner 4
    [InlineData("Jupiter", 2443938.004861111, -482178906.145726, 627481232.8138686, 8221284.801874131)] // 1979-03-05, Voyager 1
    [InlineData("Saturn", 2444556.004861111, -1421321728.400727, -54191378.7228927, 57415135.41494969)] // 1980-11-12, Voyager 1
    [InlineData("Saturn", 2453385.004861111, -547508886.4844416, 1239735864.949882, 208477.5927773714)] // 2005-01-14, Huygens
    [InlineData("Uranus", 2446455.004861111, -548875442.2180922, -2807514552.01521, -3292035.103454709)] // 1986-01-24, Voyager 2
    [InlineData("Neptune", 2447764.004861111, 897788626.9440384, -4429260900.37886, 70523754.60523677)] // 1989-08-25, Voyager 2
    [InlineData("Pluto", 2457218.004861111, 1197211495.54147, -4772417376.580799, 164242343.2266564)] // 2015-07-14, New Horizons
    public void PlanetIsWithin100KmOnEncounterDays(string name, double jdTT, double xKm, double yKm, double zKm)
    {
        var system = MajorBodyCatalog.CreateSkeleton();
        system.Update(jdTT);
        double offKm = (system.Find(name)!.Position * AuKm - new Vector3d(xKm, yKm, zKm)).Length;
        output.WriteLine($"{name}: {offKm:N1} km");
        Assert.True(offKm < 100, $"{name} is {offKm:N0} km off");
    }

    /// <summary>The same check starting from the UTC date, as the app's clock does. Reference: JPL Horizons vectors at that UT.</summary>
    [Theory]
    [InlineData("Mars", "1965-07-15T01:00:00Z", -1.547180096596340E+08, -1.735498454965236E+08, 1.812889513950050E+05)]
    [InlineData("Mercury", "1986-01-24T18:00:00Z", 2.166058526644863E+07, -6.323919552985223E+07, -7.153645278908931E+06)]
    [InlineData("Uranus", "1986-01-24T18:00:00Z", -5.487344089010277E+08, -2.807548862836934E+09, -3.294000288389921E+06)]
    [InlineData("Neptune", "1989-08-25T04:00:00Z", 8.976345415723026E+08, -4.429293331748247E+09, 7.052797904860735E+07)]
    [InlineData("Mercury", "2015-04-15T00:00:00Z", 3.190560937169443E+07, 3.463040298315690E+07, -9.757436956232227E+04)]
    [InlineData("Earth", "2026-12-15T18:00:00Z", 1.692362247230399E+07, 1.462685584882501E+08, -9.352170330069959E+03)]
    public void PlanetIsWithin20KmAtTheUtcOnTheClock(string name, string utc, double xKm, double yKm, double zKm)
    {
        var time = DateTime.Parse(utc, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal);
        var system = MajorBodyCatalog.CreateSkeleton();
        system.Update(AstroTime.ToJulianDayTT(time));
        double offKm = (system.Find(name)!.Position * AuKm - new Vector3d(xKm, yKm, zKm)).Length;
        output.WriteLine($"{name} at {utc}: {offKm:N1} km");
        Assert.True(offKm < 20, $"{name} is {offKm:N0} km off at {utc}");
    }

    [Theory]
    [InlineData("Io")]
    [InlineData("Callisto")]
    [InlineData("Titan")]
    [InlineData("Triton")]
    [InlineData("Charon")]
    [InlineData("Moon")]
    public void MoonsKeepTheirPlaceBesideTheirPlanet(string name)
    {
        foreach (double jd in new[] { Jd(1980, 11, 12), Jd(2026, 11, 10) })
        {
            var moon = SystemAt(jd).Find(name)!;
            Assert.True((moon.Position - moon.Parent!.Position - moon.Orbit!.PositionAt(jd)).Length * AuKm < 1, name);
        }
    }

    /// <summary>One trip around takes longer than the precise data lasts, so the line runs through both models.</summary>
    [Theory]
    [InlineData("Uranus")]
    [InlineData("Neptune")]
    [InlineData("Pluto")]
    public void LongOrbitLineHasNoKink(string name)
    {
        var orbit = MajorBodyCatalog.CreateSkeleton().Find(name)!.Orbit!;
        foreach (int year in new[] { 1990, 2049 })
        {
            double[] now = Corners(orbit, Jd(year)), before = Corners(Old[name], Jd(year));
            double worst = now.Zip(before, (a, b) => a - b).Max();
            output.WriteLine($"{name} from {year}: sharpest extra corner {worst:F3}°");
            Assert.True(worst < 2, $"{name} from {year}: {worst:F2}° sharper than before");
        }
    }

    /// <summary>The turn at each inner point of an orbit line, in degrees, with the spacing SceneRenderer.DensePath uses.</summary>
    private static double[] Corners(IOrbitModel orbit, double jd)
    {
        const int samples = 720;
        double period = orbit.PeriodDays!.Value;
        var points = Enumerable.Range(0, samples + 1).Select(k =>
        {
            double u = -1 + 2.0 * k / samples;
            return orbit.PositionAt(jd + period / 2 * u * u * u);
        }).ToArray();
        return Enumerable.Range(1, samples - 1).Select(k =>
        {
            Vector3d a = points[k] - points[k - 1], b = points[k + 1] - points[k];
            return Math.Atan2(Vector3d.Cross(a, b).Length, Vector3d.Dot(a, b)) / Frames.Deg;
        }).ToArray();
    }

    [Fact]
    public void YearThousandAndThreeThousandStillWork()
    {
        foreach (double jd in new[] { Jd(1000), Jd(3000) })
        {
            var system = SystemAt(jd);
            Assert.All(system.MajorBodies, b => Assert.True(double.IsFinite(b.Position.X), b.Name));
            foreach (var (name, orbit) in Old) Assert.Equal(orbit.PositionAt(jd), system.Find(name)!.Position);
        }
    }

    [Fact]
    public void InfoPanelSourceNamesHorizonsOnlyWhereItIsUsed()
    {
        foreach (var body in MajorBodyCatalog.CreateSkeleton().MajorBodies.Where(b => b is not Star))
        {
            Assert.StartsWith("Position: JPL Horizons", body.Orbit!.Describe(Jd(1980)).Source);
            Assert.DoesNotContain("Horizons", body.Orbit.Describe(Jd(1900)).Source);
        }
    }
}
