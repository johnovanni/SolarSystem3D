namespace SolarSystem3D.Core.Sun;

/// <summary>Which spacecraft supplies the Sun picture for a date.</summary>
public enum SunSource { None, SohoMdi, SdoHmi }

/// <summary>Helioviewer source ids and the date ranges of the two white-light (continuum) picture series.</summary>
public static class SunPictureSources
{
    /// <summary>Helioviewer source id of SOHO/MDI continuum.</summary>
    public const int MdiSourceId = 7;
    /// <summary>Helioviewer source id of SDO/HMI continuum.</summary>
    public const int HmiSourceId = 18;

    public static readonly DateTime MdiFirst = new(1996, 5, 19, 0, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime MdiLast = new(2011, 1, 11, 23, 59, 59, DateTimeKind.Utc);
    public static readonly DateTime HmiFirst = new(2010, 12, 6, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>HMI from <see cref="HmiFirst"/>; MDI from <see cref="MdiFirst"/> up to it; None before, or after <paramref name="nowUtc"/>.</summary>
    public static SunSource For(DateTime clockUtc, DateTime nowUtc)
    {
        if (clockUtc > nowUtc || clockUtc < MdiFirst) return SunSource.None;
        return clockUtc >= HmiFirst ? SunSource.SdoHmi : SunSource.SohoMdi;
    }

    /// <summary>The clock time rounded to the nearest hour (halves round up).</summary>
    public static DateTime RequestTime(DateTime clockUtc)
    {
        var floor = new DateTime(clockUtc.Year, clockUtc.Month, clockUtc.Day, clockUtc.Hour, 0, 0, clockUtc.Kind);
        return (clockUtc - floor) >= TimeSpan.FromMinutes(30) ? floor.AddHours(1) : floor;
    }

    /// <summary>True when the picture was taken within one day of the clock.</summary>
    public static bool IsUsable(DateTime clockUtc, DateTime takenUtc) => (clockUtc - takenUtc).Duration() <= TimeSpan.FromDays(1);
}
