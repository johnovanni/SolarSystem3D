using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Sky;

namespace SolarSystem3D.Tests;

public class SkyDirectionTests
{
    private static readonly SolarSystem System = new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _);

    private const DateTimeStyles AssumeUtc = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal;

    private static Vector3d Way(double raHours, double decDeg)
    {
        var (a, d) = (raHours * Math.PI / 12, decDeg * Math.PI / 180);
        return new(Math.Cos(d) * Math.Cos(a), Math.Cos(d) * Math.Sin(a), Math.Sin(d));
    }

    private static double Jd(string utc) => AstroTime.ToJulianDayTT(DateTime.Parse(utc, null, AssumeUtc));

    /// <summary>Places (J2000) of stars whose names say where they are, both poles, and some close to a border or across 0 h.</summary>
    [Theory]
    [InlineData(4.5987, 16.51, "Taurus")] [InlineData(5.919, 7.407, "Orion")] [InlineData(5.438, 28.608, "Taurus")] [InlineData(0.1398, 29.09, "Andromeda")] [InlineData(23.0793, 15.205, "Pegasus")]
    [InlineData(2.5303, 89.264, "Ursa Minor")] [InlineData(12, 90, "Ursa Minor")] [InlineData(0, -90, "Octans")] [InlineData(21.147, -88.956, "Octans")] [InlineData(8, 87, "Cepheus")] [InlineData(12.45, -63.1, "Crux")]
    [InlineData(17.5822, 12.56, "Ophiuchus")] [InlineData(15.7378, 6.4256, "Serpens")] [InlineData(18.3552, -2.899, "Serpens")] [InlineData(0.0, 0.0, "Pisces")] [InlineData(23.93, -10, "Aquarius")] [InlineData(0.05, -10, "Cetus")]
    [InlineData(20.69, 45.28, "Cygnus")] [InlineData(6.4, -52.696, "Carina")] [InlineData(16.4901, -26.432, "Scorpius")] [InlineData(14.6601, -60.834, "Centaurus")] [InlineData(1.6286, -57.237, "Eridanus")]
    public void APlaceIsInItsConstellation(double raHours, double decDeg, string name) => Assert.Equal(name, Constellations.At(Way(raHours, decDeg)).Name);

    /// <summary>The borders leave no gap and do not overlap: every place is in one constellation, and all 88 are found, with the sizes that are published.</summary>
    [Fact]
    public void EveryPlaceIsInOneConstellation()
    {
        var found = new Dictionary<string, int>();
        const int count = 100_000;
        for (int k = 0; k < count; k++)
        {
            double z = 1 - (2 * k + 1.0) / count, a = k * Math.PI * (3 - Math.Sqrt(5)), r = Math.Sqrt(1 - z * z);
            var way = new Vector3d(r * Math.Cos(a), r * Math.Sin(a), z);
            Assert.Equal(1, Constellations.CountAt(way));
            string name = Constellations.At(way).Name;
            found[name] = found.GetValueOrDefault(name) + 1;
        }
        Assert.Equal(88, found.Count);
        foreach (var (name, area) in new[] { ("Hydra", 1302.8), ("Virgo", 1294.4), ("Ursa Major", 1279.7), ("Cetus", 1231.4), ("Orion", 594.1), ("Ursa Minor", 255.9), ("Octans", 291.0), ("Cepheus", 587.8), ("Crux", 68.4) })
            Assert.InRange(found[name] * 41252.96 / count, area * 0.98 - 3, area * 1.02 + 3);
    }

    /// <summary>Known events: Mars at opposition in Taurus with the Moon before it (8 December 2022), the great conjunction in Capricornus (21 December 2020), Pluto's crossing of the ecliptic (24 October 2018), the Sun at the equinox.</summary>
    [Theory]
    [InlineData("Mars", "2022-12-08T04:38:00Z", "Taurus")] [InlineData("Moon", "2022-12-08T04:38:00Z", "Taurus")] [InlineData("Jupiter", "2020-12-21T18:00:00Z", "Capricornus")] [InlineData("Saturn", "2020-12-21T18:00:00Z", "Capricornus")]
    [InlineData("Sun", "2026-03-20T14:46:00Z", "Pisces")] [InlineData("Sun", "2026-12-05T00:00:00Z", "Ophiuchus")] [InlineData("Pluto", "2015-07-14T12:00:00Z", "Sagittarius")]
    public void ABodyIsInTheConstellationThatItWasSeenIn(string body, string utc, string name)
    {
        var seen = SeenFromEarth.Of(System.Find(body)!, System, Jd(utc))!.Value;
        Assert.StartsWith("In " + name + ", ", seen.InWords);
    }

    [Fact]
    public void PlacesAreThoseThatWerePublished()
    {
        // The great conjunction: Jupiter and Saturn 0.10 degrees apart.
        double jd = Jd("2020-12-21T18:20:00Z");
        SeenFromEarth jupiter = SeenFromEarth.Of(System.Find("Jupiter")!, System, jd)!.Value, saturn = SeenFromEarth.Of(System.Find("Saturn")!, System, jd)!.Value;
        Assert.InRange((jupiter.Direction - saturn.Direction).Length * 180 / Math.PI, 0.098, 0.106);
        // The equinox: 0 degrees of that year's ecliptic is 0.37 less on that of J2000.
        var sun = SeenFromEarth.Of(System.Find("Sun")!, System, Jd("2026-03-20T14:46:00Z"))!.Value;
        Assert.InRange(sun.LongitudeDeg, 359.62, 359.65);
        Assert.InRange(Math.Abs(sun.LatitudeDeg), 0, 0.01);
        Assert.EndsWith("on the ecliptic", sun.InWords);
        Assert.Null(SeenFromEarth.Of(System.Find("Earth")!, System, jd));
    }

    /// <summary>Venus covered Regulus on 7 July 1959, about 14:30 UTC.</summary>
    [Fact]
    public void VenusWasBeforeRegulusIn1959()
    {
        var set = AstroCore.Stars.StarSet.Load(AstroCore.Stars.StarSet.FolderOf("real-sky"));
        var regulus = Frames.EclipticFromEquatorial * set.Stars.Single(s => s.Name == "Regulus").Direction(1959.51 - set.Epoch);
        double least = Enumerable.Range(0, 60).Min(k => (SeenFromEarth.Of(System.Find("Venus")!, System, Jd("1959-07-07T14:00:00Z") + k / 1440.0)!.Value.Direction - regulus).Length) * 180 / Math.PI;
        Assert.InRange(least, 0, 0.02);
    }

    /// <summary>Mars was stationary on 30 October 2022 and 12 January 2023.</summary>
    [Fact]
    public void MarsTurnsBackOnTheRightDays()
    {
        double Speed(double jd) => (Longitude(jd + 0.5) - Longitude(jd - 0.5) + 540) % 360 - 180;
        double Longitude(double jd) => SeenFromEarth.Of(System.Find("Mars")!, System, jd)!.Value.LongitudeDeg;
        double from = Jd("2022-10-01T00:00:00Z");
        var turns = Enumerable.Range(1, 150).Select(k => from + k).Where(jd => Math.Sign(Speed(jd)) != Math.Sign(Speed(jd - 1))).ToList();
        Assert.Equal(2, turns.Count);
        Assert.InRange(turns[0] - Jd("2022-10-30T12:00:00Z"), -2, 2);
        Assert.InRange(turns[1] - Jd("2023-01-12T20:00:00Z"), -2, 2);
    }

    [Theory]
    [InlineData(2.34, "2.3° north of the ecliptic")] [InlineData(-0.06, "0.1° south of the ecliptic")] [InlineData(0.04, "on the ecliptic")] [InlineData(-17.12, "17.1° south of the ecliptic")]
    public void TheLatitudeIsSaidInWords(double latitude, string words)
    {
        double b = latitude * Math.PI / 180;
        var taurus = new Vector3d(Math.Cos(b) * Math.Cos(1.1), Math.Cos(b) * Math.Sin(1.1), Math.Sin(b));
        Assert.EndsWith(", " + words, new SeenFromEarth(taurus).InWords);
    }
}
