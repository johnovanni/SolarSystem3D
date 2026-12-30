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

    /// <summary>
    /// HMI from <see cref="HmiFirst"/>; MDI from <see cref="MdiFirst"/> up to it; None before <see cref="MdiFirst"/>, or when the
    /// clock is more than 23 hours after <paramref name="nowUtc"/>. A picture can only exist up to now, but
    /// <see cref="RequestTime"/> clamps the request to the last whole hour before now, so a clock up to 23 h ahead still
    /// maps to a real request, and a picture at most 24 h from the clock is still <see cref="IsUsable"/>.
    /// </summary>
    public static SunSource For(DateTime clockUtc, DateTime nowUtc)
    {
        if (clockUtc > nowUtc.AddHours(23) || clockUtc < MdiFirst) return SunSource.None;
        return clockUtc >= HmiFirst ? SunSource.SdoHmi : SunSource.SohoMdi;
    }

    /// <summary>
    /// The clock time rounded to the nearest hour (halves round up), but never later than the last whole hour before
    /// <paramref name="nowUtc"/>: a picture for a future hour cannot exist.
    /// </summary>
    public static DateTime RequestTime(DateTime clockUtc, DateTime nowUtc)
    {
        var floor = new DateTime(clockUtc.Year, clockUtc.Month, clockUtc.Day, clockUtc.Hour, 0, 0, clockUtc.Kind);
        var rounded = (clockUtc - floor) >= TimeSpan.FromMinutes(30) ? floor.AddHours(1) : floor;
        var nowFloor = new DateTime(nowUtc.Year, nowUtc.Month, nowUtc.Day, nowUtc.Hour, 0, 0, clockUtc.Kind);
        return rounded < nowFloor ? rounded : nowFloor;
    }

    /// <summary>How old the newest picture may be and still be shown while the archive is behind: a week. The Sun turns a quarter in that time, and spots come and go.</summary>
    public static readonly TimeSpan OldestLate = TimeSpan.FromDays(7);

    /// <summary>Whether the archive's newest picture may stand in for one of the clock's date, which the archive does not have yet.</summary>
    public static bool IsUsableLate(DateTime clockUtc, DateTime newestUtc) => newestUtc <= clockUtc.AddDays(1) && clockUtc - newestUtc <= OldestLate;

    /// <summary>True when the picture was taken within one day of the clock.</summary>
    public static bool IsUsable(DateTime clockUtc, DateTime takenUtc) => (clockUtc - takenUtc).Duration() <= TimeSpan.FromDays(1);
}
