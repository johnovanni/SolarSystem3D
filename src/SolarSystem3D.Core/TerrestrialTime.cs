using AstroCore.Astronomy;

namespace SolarSystem3D.Core;

/// <summary>From the astronomers' clock (TT), by which orbits are counted, to the clock on the wall.</summary>
public static class TerrestrialTime
{
    /// <summary>
    /// The UTC of a TT Julian date. TT is ahead of UTC by the leap seconds and 32.184 s, and which leap seconds count depends on the date, so
    /// the answer is found by trying again. Two rounds are exact, as a leap second can only change the guess once.
    /// </summary>
    public static DateTime ToUtc(double jdTT)
    {
        var utc = AstroTime.FromJulianDayUtc(jdTT - AstroTime.TtMinusUtcSeconds(AstroTime.FromJulianDayUtc(jdTT)) / 86400.0);
        return AstroTime.FromJulianDayUtc(jdTT - AstroTime.TtMinusUtcSeconds(utc) / 86400.0);
    }
}
