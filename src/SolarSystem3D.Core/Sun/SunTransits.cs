using AstroCore.Astronomy;
using SolarSystem3D.Core.Eclipses;

namespace SolarSystem3D.Core.Sun;

/// <summary>
/// The hours in which Mercury or Venus stands before the Sun, seen from the Earth. A photograph of the Sun from then has the planet in it, and the app draws the planet too: it would show twice. So the picture for such an
/// hour is one from just before.
/// </summary>
public sealed class SunTransits
{
    /// <summary>The spacecraft that takes the pictures goes round the Earth, or is well before it, and sees Venus cross up to three quarters of an hour earlier or later than the middle of the Earth would.</summary>
    private static readonly TimeSpan Margin = TimeSpan.FromHours(1);
    private readonly Lazy<IReadOnlyList<(DateTime From, DateTime Until)>> _times;

    public SunTransits(SolarSystem system) => _times = new(() =>
    {
        var found = new List<(DateTime, DateTime)>();
        if (system.Find("Earth") is not { } earth) return found;
        foreach (var planet in EclipseFinder.InsideOf(system, earth))
            for (double jd = AstroTime.ToJulianDayTT(SunPictureSources.MdiFirst); EclipseFinder.Crossing(earth, planet, jd, forward: true) is { } c; jd = c.Jd)
                found.Add((TerrestrialTime.ToUtc(c.FromJd) - Margin, TerrestrialTime.ToUtc(c.UntilJd) + Margin));
        return found;
    });

    /// <summary>The date to ask a picture for: the clock's, or in the hours of a crossing two hours before it begins.</summary>
    public DateTime PictureDate(DateTime clockUtc)
    {
        // The picture is asked for by the full hour, up to half an hour from the clock.
        foreach (var (from, until) in _times.Value) if (clockUtc >= from - TimeSpan.FromMinutes(30) && clockUtc <= until + TimeSpan.FromMinutes(30)) return from - TimeSpan.FromHours(1);
        return clockUtc;
    }

    /// <summary>Whether a planet is in a picture.</summary>
    public bool ShowsPlanet(DateTime takenUtc) => _times.Value.Any(t => takenUtc >= t.From && takenUtc <= t.Until);
}
