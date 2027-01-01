using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.SmallWorlds;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>Dimorphos, which goes round Didymos, and Menoetius, which goes round with Patroclus.</summary>
public class CompanionTests
{
    private const string Didymos = "20065803", Dimorphos = "120065803", Patroclus = "20000617", Menoetius = "120000617";

    private static double Apart(string a, string b, double jd) => (Sky.Body(a).PositionAt(jd) - Sky.Body(b).PositionAt(jd)).Length * AuKm;

    private static double Jd(string utc) => AstroTime.ToJulianDayTT(Utc(utc));

    /// <summary>The distances that JPL has, in the days of the missions, and about the same on any other date.</summary>
    [Theory]
    [InlineData(Dimorphos, Didymos, "2022-09-26 23:00", 1.189, 0.005)]
    [InlineData(Dimorphos, Didymos, "2026-12-07 00:00", 1.1615, 0.002)]
    [InlineData(Dimorphos, Didymos, "2024-01-01 00:00", 1.1615, 0.03)]
    [InlineData(Menoetius, Patroclus, "2033-02-27 18:40", 691, 3)]
    [InlineData(Menoetius, Patroclus, "2000-01-01 00:00", 691, 4)]
    public void TheyStayBesideTheirAsteroid(string id, string beside, string utc, double km, double within) => Assert.Equal(km, Apart(id, beside, Jd(utc)), within);

    /// <summary>Hour by hour round its asteroid, also where JPL's places give way to the simple orbit: never a leap.</summary>
    [Theory]
    [InlineData(Dimorphos, Didymos, "2026-10-17 00:00", 0.05)]
    [InlineData(Menoetius, Patroclus, "2033-02-18 00:00", 15)]
    public void TheyGoRoundWithoutALeap(string id, string beside, string from, double mostKm)
    {
        Vector3d At(double jd) => (Sky.Body(id).PositionAt(jd) - Sky.Body(beside).PositionAt(jd)) * AuKm;
        for (int k = 0; k < 24 * 20; k++)
        {
            double jd = Jd(from) + k / 480.0;
            Assert.InRange((At(jd + 1 / 480.0) - At(jd)).Length, 0, mostKm);
        }
    }

    [Fact]
    public void TheyAreAsteroidsThatSayWhatTheyGoRound()
    {
        var moon = Assert.IsType<Asteroid>(Sky.Body(Dimorphos));
        Assert.Equal("Dimorphos", moon.Name);
        Assert.Equal("Moon of the asteroid Didymos", moon.TypeDescription);
        Assert.Equal("The smaller of a pair with Patroclus", Sky.Body(Menoetius).TypeDescription);
        Assert.Contains(moon.GetDetails(), d => d is { Label: "Goes round", Value: "Didymos, every 11.37 hours, 1.16 km from its center" });
        Assert.Contains(Sky.Body(Menoetius).GetDetails(), d => d.Value == "Patroclus, every 4.28 days, 691 km from its center");
        Assert.DoesNotContain(moon.GetDetails(), d => d.Value.Contains("NaN"));
        Assert.Equal(moon, Sky.Find("Dimorphos"));
    }

    /// <summary>A downloaded catalog has no moons of asteroids: they come with their asteroid all the same, and once only.</summary>
    [Fact]
    public void ADownloadedCatalogHasThemToo()
    {
        const string header = "spkid\tname\ta\te\ti\tom\tw\tma\tepoch\tH\tdiameter\tclass";
        var (asteroids, _) = CatalogReader.ReadAsteroids(new StringReader(header + "\n20000004\t4 Vesta (A807 FA)\t2.361\t0.0902\t7.14\t103.70\t151.47\t81.19\t2461200.5\t3.25\t522.77\tMBA"));
        Assert.Single(asteroids, a => a.Id == Dimorphos);
        Assert.Single(asteroids, a => a.Id == Menoetius);
    }

    /// <summary>On an hour when JPL's places count, the facts panel may name them as the nearest.</summary>
    [Fact]
    public void TheirPlaceIsExactInTheDaysOfTheMissions()
    {
        Assert.True(MissionSmallBodies.IsPreciseAt(Sky.Body(Dimorphos), Jd("2022-09-26 23:00")));
        Assert.False(MissionSmallBodies.IsPreciseAt(Sky.Body(Dimorphos), Jd("2024-01-01 00:00")));
        Assert.True(MissionSmallBodies.IsPreciseAt(Sky.Body(Patroclus), Jd("2024-01-01 00:00")));
    }

    /// <summary>DART meets the ground of Dimorphos in the second of the impact, to a tenth of a kilometer.</summary>
    [Fact]
    public void DartReachesDimorphos()
    {
        var track = PathData.Default.Track(-135);
        double jd = track.EndJd;
        double km = (Sky.Body(Didymos).PositionAt(jd) * AuKm + track.RelativeAt(jd) * AuKm - Sky.Body(Dimorphos).PositionAt(jd) * AuKm).Length;
        Assert.InRange(km, 0.02, 0.15);
        Assert.InRange(Math.Abs(jd - Jd("2022-09-26 23:14:24")) * 86400, 0, 2);
    }
}
