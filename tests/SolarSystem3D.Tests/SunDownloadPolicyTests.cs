using SolarSystem3D.Core.Sun;

namespace SolarSystem3D.Tests;

public class SunDownloadPolicyTests
{
    private static readonly DateTime T0 = new(2024, 5, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Key = T0;

    [Fact]
    public void Policy_TooSmall_Null()
    {
        var p = new SunDownloadPolicy();
        p.NextRequest(23, T0, T0);
        Assert.Null(p.NextRequest(23, T0, T0.AddSeconds(5)));
        Assert.Equal(Key, p.NextRequest(24, T0, T0.AddSeconds(5)));
    }

    [Fact]
    public void Policy_WaitsOneSecondOnNewKey()
    {
        var p = new SunDownloadPolicy();
        Assert.Null(p.NextRequest(100, T0, T0));
        Assert.Null(p.NextRequest(100, T0, T0.AddSeconds(0.9)));
        Assert.Equal(Key, p.NextRequest(100, T0, T0.AddSeconds(1.0)));
    }

    [Fact]
    public void Policy_InFlight_Null()
    {
        var p = new SunDownloadPolicy();
        p.NextRequest(100, T0, T0);
        Assert.Equal(Key, p.NextRequest(100, T0, T0.AddSeconds(1)));
        p.Started(Key);
        Assert.Null(p.NextRequest(100, T0, T0.AddSeconds(2)));
    }

    [Fact]
    public void Policy_AfterPicture_SameKeyNull()
    {
        var p = new SunDownloadPolicy();
        p.NextRequest(100, T0, T0);
        p.Started(Key);
        p.Finished(Key, SunPictureStatus.Picture, T0.AddSeconds(3));
        Assert.Null(p.NextRequest(100, T0, T0.AddSeconds(4)));
        Assert.Null(p.NextRequest(100, T0, T0.AddMinutes(10)));
    }

    [Fact]
    public void Policy_AfterNoPicture_SameKeyNull()
    {
        var p = new SunDownloadPolicy();
        p.NextRequest(100, T0, T0);
        p.Started(Key);
        p.Finished(Key, SunPictureStatus.NoPictureForDate, T0.AddSeconds(3));
        Assert.Null(p.NextRequest(100, T0, T0.AddMinutes(10)));
    }

    [Theory]
    [InlineData(SunPictureStatus.Failed)]
    [InlineData(SunPictureStatus.Offline)]
    public void Policy_AfterFailure_RetriesAfter60s(SunPictureStatus status)
    {
        var p = new SunDownloadPolicy();
        p.NextRequest(100, T0, T0);
        p.Started(Key);
        var fin = T0.AddSeconds(5);
        p.Finished(Key, status, fin);
        Assert.Null(p.NextRequest(100, T0, fin.AddSeconds(59)));
        Assert.Equal(Key, p.NextRequest(100, T0, fin.AddSeconds(60)));
    }

    [Fact]
    public void Policy_TimeLapse_NeverRequestsUntilClockStops()
    {
        var p = new SunDownloadPolicy();
        var now = T0;
        for (int i = 0; i < 100; i++)
        {
            Assert.Null(p.NextRequest(100, T0.AddHours(i), now));
            now = now.AddMilliseconds(100);
        }
        var stopped = T0.AddHours(99);
        Assert.Null(p.NextRequest(100, stopped, now.AddSeconds(0.5)));
        Assert.Equal(stopped, p.NextRequest(100, stopped, now.AddSeconds(1.0)));
    }
}
