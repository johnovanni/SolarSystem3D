using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Orbits;

namespace SolarSystem3D.Tests;

public class TerrestrialTimeTests
{
    /// <summary>There and back on both sides of a leap second, before leap seconds, and far ahead.</summary>
    [Theory]
    [InlineData("1965-07-15T01:00:57Z"), InlineData("1986-02-09T11:00:00Z"), InlineData("2016-12-31T23:59:58Z"), InlineData("2017-01-01T00:00:01Z"), InlineData("2061-07-28T17:20:00Z")]
    public void GoesBackToTheSameDate(string utc)
    {
        var date = DateTimeOffset.Parse(utc, System.Globalization.CultureInfo.InvariantCulture).UtcDateTime;
        Assert.Equal(0, (TerrestrialTime.ToUtc(AstroTime.ToJulianDayTT(date)) - date).TotalSeconds, 1e-3);
    }

    /// <summary>A comet's date just after midnight by the astronomers' clock is still the day before in UTC.</summary>
    [Fact]
    public void ACometsDayIsInUtc()
    {
        var orbit = KeplerOrbit.FromPerihelion(1, 0.5, 0, 0, 0, 2461041.5003); // 2026-01-01 00:00:26 TT
        Assert.Contains(("Perihelion date", "2025-12-31"), new Comet("1", "x", 1, orbit, "COM").GetDetails());
    }
}
