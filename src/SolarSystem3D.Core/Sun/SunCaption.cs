namespace SolarSystem3D.Core.Sun;

/// <summary>State of the Sun picture download for the caption.</summary>
public enum SunPictureStatus { Downloading, Picture, NoPictureForDate, Offline, Failed }

/// <summary>On-screen text for the Sun (US spelling).</summary>
public static class SunCaption
{
    public const string Note = "Shows only the side of the Sun that faced Earth; the far side is plain.";

    /// <summary>The status line, or null while a download runs (no loading message).</summary>
    public static string? Status(SunPictureStatus status, SunSource source, DateTime clockUtc, SunPictureInfo? info)
    {
        switch (status)
        {
            case SunPictureStatus.Downloading: return null;
            case SunPictureStatus.Picture:
                if (info == null) throw new ArgumentException("A picture status needs the picture info.", nameof(info));
                var which = info.Source != SunSource.None ? info.Source : source;
                string who = which == SunSource.SdoHmi ? "SDO/HMI" : "SOHO/MDI";
                return $"{who} white-light picture, {info.TakenUtc:yyyy-MM-dd HH:mm} UTC. Color is for display.";
            case SunPictureStatus.Offline: return "None: offline";
            case SunPictureStatus.Failed: return "None: the download failed";
            default:
                return clockUtc < SunPictureSources.MdiFirst
                    ? "None: no spacecraft pictures before May 19, 1996"
                    : "None for this date";
        }
    }

    public static string Credit(SunSource source) => source switch
    {
        SunSource.SdoHmi => "Courtesy of NASA/SDO and the AIA, EVE, and HMI science teams.",
        _ => "", // SOHO line: filled in by Task 8
    };
}
