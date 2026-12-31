using System.Net;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using AstroCore.Astronomy;
using AstroCore.Orbits;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Sun;
using SolarSystem3D.Desktop.Scene;

namespace SolarSystem3D.Desktop.Tests;

/// <summary>When the Sun's picture is asked for and shown. All answers come from memory: no test uses the network.</summary>
public class SunPictureTests
{
    internal static readonly DateTime Date = new(2026, 3, 5, 12, 10, 0, DateTimeKind.Utc);
    private const double SpotLatitude = 20, SpotFromMiddle = -30;

    /// <summary>Answers as Helioviewer does, with a gray Sun that has one spot.</summary>
    internal sealed class Archive : HttpMessageHandler
    {
        public readonly List<string> Asked = [];
        public Func<string, HttpResponseMessage>? Instead;
        public TaskCompletionSource? Wait;
        public DateTime? Taken;
        /// <summary>The top of the Sun never came.</summary>
        public bool IsCut;
        /// <summary>One that keeps its pictures in a new folder.</summary>
        public SunPictureService Service(Func<DateTime> now) => new(new HttpClient(this), Path.Combine(Path.GetTempPath(), "SolarSystem3D-sun-" + Guid.NewGuid().ToString("N")), now);
        private readonly byte[] _png = Png(false);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            string url = request.RequestUri!.OriginalString;
            Assert.StartsWith(SunPictureService.BaseUrl, url);
            if (url.Contains("getClosestImage")) lock (Asked) Asked.Add(url[(url.IndexOf("date=") + 5)..url.IndexOf('&')]);
            if (Wait is { } wait) await wait.Task;
            if (Instead is { } instead) return instead(url);
            var taken = Taken ?? DateTime.Parse(url[(url.IndexOf("date=") + 5)..url.IndexOf('&')], null, System.Globalization.DateTimeStyles.AdjustToUniversal);
            return new(HttpStatusCode.OK) { Content = url.Contains("getClosestImage") ? new StringContent($$"""{"id":"1","date":"{{taken:yyyy-MM-dd HH:mm:ss}}","name":"HMI Int","scale":0.5,"rsun":1935}""") : new ByteArrayContent(IsCut ? Png(true) : _png) };
        }

        private static byte[] Png(bool isCut)
        {
            const int size = 1024;
            double radius = 1935 * 0.5 / SunPictureService.ImageScale, middle = (size - 1) / 2.0;
            var (b0, l0) = SunDisk.EarthView(Date, EarthMoonSystem.Earth.PositionAt(AstroTime.ToJulianDayTT(Date)));
            var spot = SunDisk.ToPixel(SpotLatitude, l0 + SpotFromMiddle, middle, middle, radius, b0, l0)!.Value;
            var dots = new byte[size * size * 4];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    double r = Math.Sqrt((x - middle) * (x - middle) + (y - middle) * (y - middle)) / radius;
                    byte v = r >= 1 ? (byte)0 : (byte)(200 * Srgb.Encode(LimbDarkening.Relative(Math.Sqrt(1 - r * r))));
                    if (Math.Pow(x - spot.X, 2) + Math.Pow(y - spot.Y, 2) < 100) v = 20;
                    if (isCut && y < middle - 0.75 * radius) v = 0; // well away from the spot
                    int at = 4 * (y * size + x);
                    (dots[at], dots[at + 1], dots[at + 2], dots[at + 3]) = (v, v, v, 255);
                }
            using var bitmap = new WriteableBitmap(new PixelSize(size, size), new Vector(96, 96), PixelFormat.Rgba8888, AlphaFormat.Opaque);
            using (var to = bitmap.Lock()) for (int y = 0; y < size; y++) Marshal.Copy(dots, y * size * 4, to.Address + y * to.RowBytes, size * 4);
            using var stream = new MemoryStream();
            bitmap.Save(stream, PngBitmapEncoderOptions.Default);
            return stream.ToArray();
        }
    }

    private sealed class Test
    {
        public readonly Archive Archive = new();
        public readonly SunPicture Sun;
        public DateTime Now = Date.AddDays(30), Clock = Date;
        public double Size = 500;

        public Test() => Sun = new(new SunPictureService(new HttpClient(Archive), Path.Combine(Path.GetTempPath(), "SolarSystem3D-sun-" + Guid.NewGuid().ToString("N")), () => Now), () => Now);

        public void Picture() => Sun.Update(Size, Clock);
        /// <summary>Pictures until nothing is on its way, as the clock on the wall goes on by two seconds.</summary>
        public async Task Settle()
        {
            Picture();
            Now += TimeSpan.FromSeconds(2);
            var end = DateTime.UtcNow.AddSeconds(20);
            do { Picture(); await Task.Delay(2); Assert.True(DateTime.UtcNow < end, "waited too long"); } while (!Sun.IsIdle);
        }
    }

    [Fact]
    public void ThePictureComesOnceTheClockHasSettled() => Screen.Run(async () =>
    {
        var t = new Test();
        t.Picture();
        t.Picture();
        Assert.Empty(t.Archive.Asked); // the clock may still be moving
        Assert.False(t.Sun.IsIdle);
        await t.Settle();
        Assert.Equal(["2026-03-05T12:00:00Z"], t.Archive.Asked);
        Assert.Equal((2048, 1024), (t.Sun.Picture!.Width, t.Sun.Picture.Height));
        Assert.Equal(SunCaption.Status(SunPictureStatus.Picture, SunSource.SdoHmi, Date, new(1, Date.Date.AddHours(12), SunSource.SdoHmi, 0.5, 1935)), t.Sun.Status);
        Assert.Equal(SunCaption.Credit(SunSource.SdoHmi), t.Sun.Credit);
        for (int k = 0; k < 20; k++) await t.Settle();
        Assert.Single(t.Archive.Asked);
        t.Clock = Date.AddHours(1);
        await t.Settle();
        Assert.Equal(2, t.Archive.Asked.Count); // each hour has its own
    });

    [Fact]
    public void TheSpotIsWhereItWas() => Screen.Run(async () =>
    {
        var t = new Test();
        await t.Settle();
        var (_, l0) = SunDisk.EarthView(Date.Date.AddHours(12), EarthMoonSystem.Earth.PositionAt(AstroTime.ToJulianDayTT(Date.Date.AddHours(12))));
        var map = t.Sun.Picture!;
        (int R, int G, int B) At(double lat, double lon)
        {
            lon = (lon + 540) % 360 - 180;
            int at = 4 * ((int)((90 - lat) / 180 * map.Height) * map.Width + (int)((lon + 180) / 360 * map.Width));
            return (map.Levels[0][at + 2], map.Levels[0][at + 1], map.Levels[0][at]);
        }
        var quiet = At(-20, l0 + 30);
        Assert.InRange(quiet.R, 250, 255);
        Assert.InRange(quiet.G, 205, 220); // the color of the Sun: 255, 216, 77
        Assert.InRange(quiet.B, 70, 80);
        Assert.InRange(At(SpotLatitude, l0 + SpotFromMiddle).R, 0, 80);
        Assert.InRange(At(0, l0 + 180).R, 250, 255); // the far side is plain
    });

    /// <summary>SS-089: SOHO's picture of 2008-05-17 06:43 has nothing in its top part, which was a black bite out of the Sun.</summary>
    [Fact]
    public void APartThatNeverCameIsPlainSun() => Screen.Run(async () =>
    {
        var t = new Test { Archive = { IsCut = true } };
        await t.Settle();
        var map = t.Sun.Picture!.Levels[0];
        int black = 0;
        for (int k = 0; k < map.Length; k += 4) if (map[k + 2] < 60) black++;
        Assert.InRange(black, 100, 5000); // the spot, and no more
        Assert.Contains("A part of it is missing", t.Sun.Status);
    });

    [Fact]
    public void ItGoesWhenTheClockIsADayAwayAndComesBackFromTheDisk() => Screen.Run(async () =>
    {
        var t = new Test();
        await t.Settle();
        var first = t.Sun.Picture;
        t.Clock = Date.AddHours(20);
        t.Picture();
        Assert.Same(first, t.Sun.Picture); // still usable while the next one comes
        t.Clock = Date.AddDays(3);
        t.Picture();
        Assert.Null(t.Sun.Picture);
        t.Clock = Date;
        await t.Settle();
        Assert.NotNull(t.Sun.Picture);
        Assert.Single(t.Archive.Asked, "2026-03-05T12:00:00Z");
    });

    [Fact]
    public void OfflineIsSaidAndNotTriedAgainForAMinute() => Screen.Run(async () =>
    {
        var t = new Test();
        t.Archive.Instead = _ => throw new HttpRequestException("no network");
        await t.Settle();
        Assert.Null(t.Sun.Picture);
        Assert.Equal(SunCaption.Status(SunPictureStatus.Offline, SunSource.SdoHmi, Date, null), t.Sun.Status);
        Assert.Equal("", t.Sun.Credit);
        for (int k = 1; k < 10; k++) { t.Clock = Date.AddDays(k); await t.Settle(); }
        Assert.Single(t.Archive.Asked);
        t.Archive.Instead = null;
        t.Now += TimeSpan.FromMinutes(1);
        await t.Settle();
        Assert.NotNull(t.Sun.Picture);
    });

    [Fact]
    public void AnAnswerThatComesTooLateIsNotShown() => Screen.Run(async () =>
    {
        var t = new Test();
        t.Archive.Wait = new(TaskCreationOptions.RunContinuationsAsynchronously);
        t.Picture();
        t.Now += TimeSpan.FromSeconds(2);
        t.Picture();
        await Screen.Until(() => { lock (t.Archive.Asked) return t.Archive.Asked.Count == 1; }, "a request");
        Assert.Null(t.Sun.Status); // nothing is said while it comes
        t.Clock = Date.AddDays(10);
        t.Picture();
        t.Archive.Wait.SetResult();
        t.Archive.Wait = null;
        for (int k = 0; k < 50; k++) { t.Picture(); Assert.Null(t.Sun.Picture); await Task.Delay(2); }
        await t.Settle();
        Assert.NotNull(t.Sun.Picture);
        Assert.Contains("2026-03-15T12:00:00Z", t.Archive.Asked);
    });

    [Fact]
    public void WhileTheClockRunsNothingIsAskedFor() => Screen.Run(async () =>
    {
        var t = new Test();
        for (int k = 0; k < 200; k++)
        {
            t.Picture();
            t.Now += TimeSpan.FromSeconds(1 / 60.0);
            t.Clock += TimeSpan.FromDays(0.5); // a month a second
        }
        await Task.Delay(20);
        Assert.Empty(t.Archive.Asked);
    });

    [Fact]
    public void ASmallSunAnOldDateAndNoServiceAskForNothing() => Screen.Run(async () =>
    {
        var t = new Test { Size = 23 };
        await t.Settle();
        (t.Size, t.Clock) = (500, new(1969, 7, 20, 0, 0, 0, DateTimeKind.Utc));
        await t.Settle();
        Assert.Equal(SunCaption.Status(SunPictureStatus.NoPictureForDate, SunSource.None, t.Clock, null), t.Sun.Status);
        Assert.Empty(t.Archive.Asked);
        var none = new SunPicture(null, () => Date.AddDays(1));
        none.Update(500, Date);
        Assert.True(none.IsIdle);
        Assert.Null(none.Picture);
    });

    /// <summary>SS-086. A picture from while Venus crosses has Venus in it, and the app draws it too.</summary>
    [Fact]
    public void APictureWithAPlanetInItIsNotShown() => Screen.Run(async () =>
    {
        foreach (bool shows in new[] { true, false })
        {
            var t = new Test();
            t.Sun.ShowsPlanet = _ => shows;
            await t.Settle();
            Assert.Equal(shows, t.Sun.Picture is null);
        }
    });

    [Fact]
    public void APictureOfAnotherDayIsNotShown() => Screen.Run(async () =>
    {
        var t = new Test();
        t.Archive.Taken = Date.AddDays(2); // nothing was taken for two days
        await t.Settle();
        Assert.Null(t.Sun.Picture);
        Assert.Equal(SunCaption.Status(SunPictureStatus.NoPictureForDate, SunSource.SdoHmi, Date, null), t.Sun.Status);
    });

    /// <summary>
    /// The archive is two days behind: its newest picture is shown, says so with its date, and its spot has gone on with the Sun, as the Sun's own longitudes do (SS-077). It goes with a clock a week on,
    /// or with one a day before it, and stays with a clock that goes on.
    /// </summary>
    [Fact]
    public void WhileTheArchiveIsBehindItsNewestPictureIsShown() => Screen.Run(async () =>
    {
        var t = new Test { Clock = Date.AddDays(2) };
        t.Now = Date.AddDays(2);
        t.Archive.Taken = Date;
        await t.Settle();
        Assert.NotNull(t.Sun.Picture);
        Assert.Contains("2026-03-05 12:10 UTC, the newest that Helioviewer.org has so far", t.Sun.Status);
        Assert.Equal(SunCaption.Credit(SunSource.SdoHmi), t.Sun.Credit);
        int asked = t.Archive.Asked.Count;
        for (int k = 0; k < 10; k++) await t.Settle();
        Assert.Equal(asked, t.Archive.Asked.Count);
        var (_, l0) = SunDisk.EarthView(Date, EarthMoonSystem.Earth.PositionAt(AstroTime.ToJulianDayTT(Date)));
        double lon = (l0 + SpotFromMiddle + 540) % 360 - 180;
        var map = t.Sun.Picture!;
        Assert.InRange(map.Levels[0][4 * ((int)((90 - SpotLatitude) / 180 * map.Height) * map.Width + (int)((lon + 180) / 360 * map.Width)) + 2], (byte)0, (byte)80);
        t.Clock = Date.AddDays(2.5);
        t.Picture();
        Assert.Same(map, t.Sun.Picture);
        t.Clock = Date.AddDays(-2);
        t.Picture();
        Assert.Null(t.Sun.Picture);
    });

    [Fact]
    public void AnArchiveFarBehindIsSaid() => Screen.Run(async () =>
    {
        var t = new Test { Clock = Date.AddDays(20) };
        t.Now = Date.AddDays(20);
        t.Archive.Taken = Date;
        await t.Settle();
        Assert.Null(t.Sun.Picture);
        Assert.Equal("None: the newest that Helioviewer.org has so far is of 2026-03-05", t.Sun.Status);
    });

    [Fact]
    public void ADamagedPictureLeavesTheSunPlain() => Screen.Run(async () =>
    {
        var t = new Test();
        t.Archive.Instead = _ => new(HttpStatusCode.OK) { Content = new StringContent("not a picture") };
        await t.Settle();
        Assert.Null(t.Sun.Picture);
        Assert.Equal(SunCaption.Status(SunPictureStatus.Failed, SunSource.SdoHmi, Date, null), t.Sun.Status);
    });

    [Fact]
    public void TheSceneLaysItOnTheSunAlsoOnANewCard() => Screen.Run(async () =>
    {
        var (system, loaded, options) = SceneContentTests.Load();
        var archive = new Archive();
        var now = DateTime.UtcNow;
        var scene = new SceneContent(options, sun: new(new SunPictureService(new HttpClient(archive), Path.Combine(Path.GetTempPath(), "SolarSystem3D-sun-" + Guid.NewGuid().ToString("N")), () => now), () => now));
        now = Date.AddDays(1);
        scene.Camera.Resize(300, 200);
        scene.Attach(system);
        SceneContentTests.LookAt(scene, system.Sun, 0.05);
        int number = GlobeMaps.NumberOf(GlobeCatalog.All.Single(g => g.BodyId == "10"));
        for (int round = 0; round < 2; round++)
        {
            using var card = Drawing.GraphicsCard.Open();
            using var target = new Drawing.PictureTarget(card, 300, 200);
            scene.Open(card);
            await Screen.Until(() =>
            {
                now += TimeSpan.FromSeconds(0.1);
                scene.Update(AstroTime.ToJulianDayTT(Date));
                using (var frame = new Drawing.Frame(card, target, scene.Camera, scene.JdTT)) scene.Draw(frame);
                return scene.Layers.MapWidth(number) == 2048;
            }, "the Sun's picture");
            scene.Close();
        }
        Assert.Single(archive.Asked);
        using var last = Drawing.GraphicsCard.Open();
        scene.Open(last);
        scene.Update(AstroTime.ToJulianDayTT(Date.AddDays(5)));
        Assert.Equal((0, false), (scene.Layers.MapWidth(number), scene.Layers.MapsAreComing));
        scene.Close();
    });
}
