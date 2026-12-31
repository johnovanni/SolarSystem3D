namespace SolarSystem3D.Core.Sun;

/// <summary>State of the Sun picture download for the caption.</summary>
public enum SunPictureStatus { Downloading, Picture, NoPictureForDate, Offline, Failed }

/// <summary>On-screen text for the Sun (US spelling).</summary>
public static class SunCaption
{
    public const string Note = "Shows only the side of the Sun that faced Earth; the far side is plain.";

    /// <summary>The status line, or null while a download runs (no loading message).</summary>
    /// <param name="isLate">The archive is behind: <paramref name="info"/> is of its newest picture (<see cref="SunPictureResult.IsLate"/>).</param>
    /// <param name="isCut">A part of the picture never came (<see cref="SunGaps"/>).</param>
    public static string? Status(SunPictureStatus status, SunSource source, DateTime clockUtc, SunPictureInfo? info, bool isLate = false, bool isCut = false)
    {
        switch (status)
        {
            case SunPictureStatus.Downloading: return null;
            case SunPictureStatus.Picture:
                if (info == null) throw new ArgumentException("A picture status needs the picture info.", nameof(info));
                var which = info.Source != SunSource.None ? info.Source : source;
                string who = which == SunSource.SdoHmi ? "SDO/HMI" : "SOHO/MDI";
                return $"{who} white-light picture, {info.TakenUtc:yyyy-MM-dd HH:mm} UTC{(isLate ? ", the newest that Helioviewer.org has so far" : "")}.{(isCut ? " A part of it is missing and drawn plain." : "")} Color is for display.";
            case SunPictureStatus.Offline: return "None: offline";
            case SunPictureStatus.Failed: return "None: the download failed";
            default:
                if (isLate && info is not null) return $"None: the newest that Helioviewer.org has so far is of {info.TakenUtc:yyyy-MM-dd}";
                return clockUtc < SunPictureSources.MdiFirst
                    ? "None: no spacecraft pictures before May 19, 1996"
                    : "None for this date";
        }
    }

    /// <summary>Helioviewer asks for no credit line; its About page names the project and its funders, so the app says where the picture came from.</summary>
    public const string HelioviewerCredit = "Picture served by Helioviewer.org (the Helioviewer Project, funded by ESA and NASA).";

    /// <summary>
    /// The credit line each mission asks for, from its own page (read 2026-12-08; see Assets/Maps/CREDITS.md), then
    /// <see cref="HelioviewerCredit"/>. Empty for <see cref="SunSource.None"/>.
    /// SDO (https://sdo.gsfc.nasa.gov/data/rules.php): "Courtesy of NASA/SDO and the AIA, EVE, and HMI science teams."
    /// SOHO (https://soho.nascom.nasa.gov/data/summary/copyright.html): "Courtesy of SOHO/[instrument] consortium. SOHO is a project of
    /// international cooperation between ESA and NASA.", with the instrument MDI.
    /// </summary>
    public static string Credit(SunSource source) => source switch
    {
        SunSource.SdoHmi => "Courtesy of NASA/SDO and the AIA, EVE, and HMI science teams. " + HelioviewerCredit,
        SunSource.SohoMdi => "Courtesy of SOHO/MDI consortium. SOHO is a project of international cooperation between ESA and NASA. " + HelioviewerCredit,
        _ => "",
    };
}
