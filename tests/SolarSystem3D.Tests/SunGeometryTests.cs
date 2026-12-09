using AstroCore.Astronomy;
using AstroCore.Orbits;
using SolarSystem3D.Core.Sun;

namespace SolarSystem3D.Tests;

public class SunGeometryTests
{
    private static DateTime U(int y, int m, int d, int h = 0, int mi = 0) => new(y, m, d, h, mi, 0, DateTimeKind.Utc);

    [Fact]
    public void Sources_ByDate()
    {
        var now = U(2026, 12, 8, 12);
        Assert.Equal(SunSource.None, SunPictureSources.For(U(1996, 5, 18), now));
        Assert.Equal(SunSource.SohoMdi, SunPictureSources.For(U(1996, 5, 19), now));
        Assert.Equal(SunSource.SohoMdi, SunPictureSources.For(U(2005, 6, 1), now));
        Assert.Equal(SunSource.SdoHmi, SunPictureSources.For(U(2010, 12, 6), now));
        Assert.Equal(SunSource.SdoHmi, SunPictureSources.For(U(2024, 5, 10), now));
        Assert.Equal(SunSource.None, SunPictureSources.For(now.AddDays(1), now));
        Assert.Equal(7, SunPictureSources.MdiSourceId);
        Assert.Equal(18, SunPictureSources.HmiSourceId);
        Assert.Equal(U(2026, 3, 1, 10), SunPictureSources.RequestTime(U(2026, 3, 1, 10, 29)));
        Assert.Equal(U(2026, 3, 1, 11), SunPictureSources.RequestTime(U(2026, 3, 1, 10, 31)));
        var c = U(2026, 3, 1, 10);
        Assert.True(SunPictureSources.IsUsable(c, c.AddHours(24)));
        Assert.True(SunPictureSources.IsUsable(c, c.AddHours(-24)));
        Assert.False(SunPictureSources.IsUsable(c, c.AddHours(24).AddMinutes(1)));
        Assert.False(SunPictureSources.IsUsable(c, c.AddHours(-24).AddMinutes(-1)));
    }

    [Fact]
    public void Info_Parse()
    {
        const string mdi = """{"id":"99398031","date":"2000-01-01 11:11:32","name":"MDI Int","scale":1.9808334,"rsun":497.19502}""";
        const string hmi = """{"id":"156614210","date":"2024-05-10 12:00:00","name":"HMI Int","scale":0.6059792067733836,"rsun":1583.625294850877,"scaleCorrection":0.990}""";
        var m = SunPictureInfo.Parse(mdi);
        Assert.Equal(99398031L, m.Id);
        Assert.Equal(U(2000, 1, 1, 11, 11).AddSeconds(32), m.TakenUtc);
        Assert.Equal(SunSource.SohoMdi, m.Source);
        Assert.Equal(1.9808334, m.NativeScale, 9);
        Assert.Equal(497.19502, m.NativeRsunPx, 9);
        Assert.Equal(410.36, m.RadiusPx(2.4), 2);
        var h = SunPictureInfo.Parse(hmi);
        Assert.Equal(156614210L, h.Id);
        Assert.Equal(SunSource.SdoHmi, h.Source);
        Assert.Equal(399.85, h.RadiusPx(2.4), 2);
    }

    [Fact]
    public void Disk_RoundTripAndLimbs()
    {
        const double r = 400, c = 511.5;
        var mid = SunDisk.ToHeliographic(c, c, c, c, r, 5, 120)!.Value;
        Assert.Equal(5, mid.LatDeg, 6);
        Assert.Equal(120, mid.LonDeg, 6);
        var rng = new Random(5);
        for (int i = 0; i < 50; i++)
        {
            double a = rng.NextDouble() * 2 * Math.PI, d = Math.Sqrt(rng.NextDouble()) * 0.99 * r;
            double x = c + d * Math.Cos(a), y = c + d * Math.Sin(a);
            var h = SunDisk.ToHeliographic(x, y, c, c, r, 5, 120)!.Value;
            var p = SunDisk.ToPixel(h.LatDeg, h.LonDeg, c, c, r, 5, 120)!.Value;
            Assert.Equal(x, p.X, 6);
            Assert.Equal(y, p.Y, 6);
        }
        // East limb is left (L0 - 87.4), west limb right (L0 + 87.4): longitude grows toward the west.
        var east = SunDisk.ToHeliographic(c - r * 0.999, c, c, c, r, 0, 120)!.Value;
        var west = SunDisk.ToHeliographic(c + r * 0.999, c, c, c, r, 0, 120)!.Value;
        Assert.Equal(120 - 87.4, east.LonDeg, 0.1);
        Assert.Equal(120 + 87.4, west.LonDeg, 0.1);
        var top = SunDisk.ToHeliographic(c, c - r * 0.999, c, c, r, 0, 120)!.Value;
        Assert.Equal(87.4, top.LatDeg, 0.1);
        Assert.Null(SunDisk.ToPixel(5, 300, c, c, r, 5, 120));
        Assert.Null(SunDisk.ToHeliographic(c + r * 1.01, c, c, c, r, 5, 120));
    }

    private static double B0On(DateTime d)
    {
        var e = EarthMoonSystem.Earth.PositionAt(AstroTime.ToJulianDayTT(d));
        return SunDisk.EarthView(d, e).B0Deg;
    }

    [Fact]
    public void EarthView_B0Range()
    {
        double min = 99, max = -99; DateTime dmin = default, dmax = default;
        for (var d = U(2026, 1, 1); d < U(2027, 1, 1); d = d.AddHours(6))
        {
            double b = B0On(d);
            if (b < min) { min = b; dmin = d; }
            if (b > max) { max = b; dmax = d; }
        }
        Assert.InRange(min, -7.3, -7.15);
        Assert.InRange(max, 7.15, 7.3);
        Assert.InRange(dmin.DayOfYear, 55, 70);   // early March
        Assert.InRange(dmax.DayOfYear, 242, 256); // early September
        Assert.InRange(Math.Abs(B0On(U(2026, 6, 6))), 0, 0.3);
        Assert.InRange(Math.Abs(B0On(U(2026, 12, 8))), 0, 0.3);
        Assert.True(B0On(U(2026, 6, 5)) * B0On(U(2026, 6, 8)) < 0); // zero crossing within June 5-8
    }

    [Fact]
    public void LimbDarkening_Law()
    {
        Assert.Equal(1, LimbDarkening.Relative(1), 12);
        Assert.Equal(1 - 0.6, LimbDarkening.Relative(0), 12);
        double prev = LimbDarkening.Relative(0);
        for (double mu = 0.05; mu <= 1.0001; mu += 0.05)
        {
            double v = LimbDarkening.Relative(mu);
            Assert.True(v > prev);
            prev = v;
        }
    }
}
