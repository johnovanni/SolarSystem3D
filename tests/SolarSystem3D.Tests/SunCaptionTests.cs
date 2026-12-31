using SolarSystem3D.Core.Sun;

namespace SolarSystem3D.Tests;

public class SunCaptionTests
{
    private static DateTime U(int y, int m, int d, int h = 0, int mi = 0) => new(y, m, d, h, mi, 0, DateTimeKind.Utc);

    [Fact]
    public void Caption_Status()
    {
        var mdi = new SunPictureInfo(1, U(2003, 10, 28, 11, 12), SunSource.SohoMdi, 1.98, 497);
        var hmi = mdi with { Source = SunSource.SdoHmi };
        var clock = U(2003, 10, 28, 11);
        Assert.Null(SunCaption.Status(SunPictureStatus.Downloading, SunSource.SohoMdi, clock, null));
        Assert.Equal("SOHO/MDI white-light picture, 2003-10-28 11:12 UTC. Color is for display.",
            SunCaption.Status(SunPictureStatus.Picture, SunSource.SohoMdi, clock, mdi));
        Assert.Equal("SDO/HMI white-light picture, 2003-10-28 11:12 UTC. Color is for display.",
            SunCaption.Status(SunPictureStatus.Picture, SunSource.SdoHmi, clock, hmi));
        Assert.Equal("None: no spacecraft pictures before May 19, 1996",
            SunCaption.Status(SunPictureStatus.NoPictureForDate, SunSource.None, U(1990, 1, 1), null));
        Assert.Equal("None for this date", SunCaption.Status(SunPictureStatus.NoPictureForDate, SunSource.None, U(2030, 1, 1), null));
        Assert.Equal("SDO/HMI white-light picture, 2003-10-28 11:12 UTC, the newest that Helioviewer.org has so far. Color is for display.",
            SunCaption.Status(SunPictureStatus.Picture, SunSource.SdoHmi, clock.AddDays(2), hmi, isLate: true));
        Assert.Equal("None: the newest that Helioviewer.org has so far is of 2003-10-28",
            SunCaption.Status(SunPictureStatus.NoPictureForDate, SunSource.SdoHmi, clock.AddDays(9), hmi, isLate: true));
        Assert.Equal("SOHO/MDI white-light picture, 2003-10-28 11:12 UTC. A part of it is missing and drawn plain. Color is for display.",
            SunCaption.Status(SunPictureStatus.Picture, SunSource.SohoMdi, clock, mdi, isCut: true));
        Assert.Equal("None: offline", SunCaption.Status(SunPictureStatus.Offline, SunSource.SdoHmi, clock, null));
        Assert.Equal("None: the download failed", SunCaption.Status(SunPictureStatus.Failed, SunSource.SdoHmi, clock, null));
        Assert.Throws<ArgumentException>(() => SunCaption.Status(SunPictureStatus.Picture, SunSource.SdoHmi, clock, null));
        Assert.Equal("Shows only the side of the Sun that faced Earth; the far side is plain.", SunCaption.Note);
        Assert.StartsWith("Courtesy of NASA/SDO and the AIA, EVE, and HMI science teams. ", SunCaption.Credit(SunSource.SdoHmi));
        Assert.StartsWith("Courtesy of SOHO/MDI consortium. SOHO is a project of international cooperation between ESA and NASA. ",
            SunCaption.Credit(SunSource.SohoMdi));
        Assert.EndsWith(SunCaption.HelioviewerCredit, SunCaption.Credit(SunSource.SdoHmi));
        Assert.EndsWith(SunCaption.HelioviewerCredit, SunCaption.Credit(SunSource.SohoMdi));
        Assert.Equal("", SunCaption.Credit(SunSource.None));
    }
}
