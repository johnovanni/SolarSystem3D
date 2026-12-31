using System.Globalization;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Sun;

namespace SolarSystem3D.Tests;

/// <summary>No photograph of the Sun with Mercury or Venus in it (SS-086).</summary>
public class SunTransitsTests
{
    private static readonly SunTransits Transits = new(new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _));
    private static DateTime Utc(string date) => DateTime.SpecifyKind(DateTime.Parse(date, CultureInfo.InvariantCulture), DateTimeKind.Utc);

    /// <summary>Venus was before the Sun from 22:10 on June 5, 2012 to 4:49 the next day.</summary>
    [Fact]
    public void WhileVenusCrossesThePictureIsFromBefore()
    {
        foreach (string during in new[] { "2012-06-05 21:20", "2012-06-05 22:10", "2012-06-06 01:29", "2012-06-06 05:30" })
        {
            var asked = SunPictureSources.RequestTime(Transits.PictureDate(Utc(during)), Utc("2026-12-30 12:00"));
            Assert.InRange(asked, Utc("2012-06-05 19:00"), Utc("2012-06-05 21:00"));
            Assert.False(Transits.ShowsPlanet(asked));
        }
        Assert.True(Transits.ShowsPlanet(Utc("2012-06-06 01:29")));
    }

    /// <summary>At any minute about a crossing: the hour that is asked for has no planet in it.</summary>
    [Theory]
    [InlineData("2012-06-06 01:29")]
    [InlineData("2016-05-09 14:57")]
    [InlineData("2019-11-11 15:20")]
    [InlineData("2004-06-08 08:20")]
    public void NoHourThatIsAskedForHasAPlanetInIt(string middle)
    {
        for (int minute = -900; minute <= 900; minute += 7)
            Assert.False(Transits.ShowsPlanet(SunPictureSources.RequestTime(Transits.PictureDate(Utc(middle).AddMinutes(minute)), Utc("2026-12-30 12:00"))), $"{minute}");
        Assert.True(Transits.ShowsPlanet(Utc(middle)));
    }

    [Fact]
    public void OnOtherDaysItIsTheClocks()
    {
        foreach (string date in new[] { "2012-06-05 12:00", "2012-06-06 12:00", "2020-01-01 00:00", "1990-01-01 00:00", "2300-01-01 00:00" })
        {
            Assert.Equal(Utc(date), Transits.PictureDate(Utc(date)));
            Assert.False(Transits.ShowsPlanet(Utc(date)));
        }
    }
}
