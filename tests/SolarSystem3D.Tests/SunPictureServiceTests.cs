using System.Net;
using System.Net.Sockets;
using SolarSystem3D.Core.Sun;

namespace SolarSystem3D.Tests;

public sealed class SunPictureServiceTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Req = new(2024, 5, 10, 12, 0, 0, DateTimeKind.Utc);
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ss3d-sun-" + Guid.NewGuid().ToString("N"));

    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    private static byte[] Png(int w = 1024, int h = 1024)
    {
        var b = new byte[33];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R' }.CopyTo(b, 0);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(b.AsSpan(16), (uint)w);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(b.AsSpan(20), (uint)h);
        return b;
    }

    private static string Json(string date = "2024-05-10 11:58:30") =>
        "{\"id\":\"12345\",\"date\":\"" + date + "\",\"name\":\"HMI Int\",\"scale\":0.504,\"rsun\":1900.5}";

    private sealed class Fake(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> f) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = new();
        public List<string> PathAndQueries { get; } = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            lock (Requests) { Requests.Add(r); PathAndQueries.Add(r.RequestUri!.PathAndQuery); }
            return f(r, ct);
        }
    }

    private static Task<HttpResponseMessage> Ok(HttpRequestMessage r, byte[]? png = null, string? json = null)
    {
        var isShot = r.RequestUri!.AbsolutePath.EndsWith("takeScreenshot/");
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        { Content = new ByteArrayContent(isShot ? (png ?? Png()) : System.Text.Encoding.UTF8.GetBytes(json ?? Json())) });
    }

    private SunPictureService Make(Fake h, long limit = 100 * 1024 * 1024, TimeSpan? timeout = null) =>
        new(new HttpClient(h), _dir, () => Now, limit, timeout);

    [Fact]
    public async Task Service_Success_CachesAndSecondCallUsesNoHttp()
    {
        var h = new Fake((r, _) => Ok(r));
        var s = Make(h);
        var a = await s.GetAsync(Req, default);
        Assert.Equal(SunPictureStatus.Picture, a.Status);
        Assert.Equal(12345, a.Info!.Id);
        Assert.Equal(1024u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(a.Png.AsSpan(16)));
        Assert.True(File.Exists(Path.Combine(_dir, "2024051012_18.png")));
        Assert.True(File.Exists(Path.Combine(_dir, "2024051012_18.json")));
        Assert.Equal(2, h.Requests.Count);
        var b = await s.GetAsync(Req, default);
        Assert.Equal(SunPictureStatus.Picture, b.Status);
        Assert.Equal(a.Info, b.Info);
        Assert.Equal(2, h.Requests.Count);
    }

    [Fact]
    public async Task Service_Before1996_NoHttp()
    {
        var h = new Fake((r, _) => Ok(r));
        var res = await Make(h).GetAsync(new DateTime(1996, 5, 18, 0, 0, 0, DateTimeKind.Utc), default);
        Assert.Equal(SunPictureStatus.NoPictureForDate, res.Status);
        Assert.Empty(h.Requests);
    }

    [Fact]
    public async Task Service_PictureThirtyHoursAway_NoPictureForDate()
    {
        var h = new Fake((r, _) => Ok(r, json: Json("2024-05-11 18:00:00")));
        var res = await Make(h).GetAsync(Req, default);
        Assert.Equal(SunPictureStatus.NoPictureForDate, res.Status);
        Assert.Empty(Directory.Exists(_dir) ? Directory.GetFiles(_dir) : []);
    }

    /// <summary>
    /// Helioviewer can be days behind (SS-077: on 2026-12-28 its newest picture was two days old). Its newest is then the picture, up to a week old, and is not kept as that of the later hour.
    /// Whether it is the newest is asked for: a hole in the archive with newer pictures after it is not that.
    /// </summary>
    [Theory]
    [InlineData("2024-05-14 11:58:30", "2024-05-14 11:58:30", 0, SunPictureStatus.Picture, true)] // two days old, asked for at the last whole hour
    [InlineData("2024-05-09 20:00:00", "2024-05-09 20:00:00", 0, SunPictureStatus.Picture, true)] // almost a week
    [InlineData("2024-05-09 10:00:00", "2024-05-09 10:00:00", 0, SunPictureStatus.NoPictureForDate, true)] // more
    [InlineData("2024-05-13 11:58:30", "2024-05-13 11:58:30", 24, SunPictureStatus.Picture, true)] // the clock is a day back
    [InlineData("2024-05-13 11:58:30", "2024-05-16 09:00:00", 24, SunPictureStatus.NoPictureForDate, false)] // there are newer ones
    [InlineData("2024-05-16 11:58:30", "2024-05-16 11:58:30", 0, SunPictureStatus.Picture, false)]
    public async Task Service_TheNewestIsShownWhileTheArchiveIsBehind(string closest, string newest, int hoursBack, SunPictureStatus status, bool isLate)
    {
        var now = new DateTime(2024, 5, 16, 12, 20, 0, DateTimeKind.Utc);
        var request = SunPictureSources.RequestTime(now, now).AddHours(-hoursBack);
        var h = new Fake((r, _) => Ok(r, json: Json(r.RequestUri!.Query.Contains("date=2024-05-16T12:00:00Z") ? newest : closest)));
        var res = await new SunPictureService(new HttpClient(h), _dir, () => now).GetAsync(request, default);
        Assert.Equal((status, isLate), (res.Status, res.IsLate));
        Assert.Equal(status == SunPictureStatus.Picture, res.Png is not null);
        if (isLate) Assert.Equal(closest, res.Info!.TakenUtc.ToString("yyyy-MM-dd HH:mm:ss"));
        Assert.Equal(status == SunPictureStatus.Picture && !isLate, Directory.Exists(_dir) && Directory.GetFiles(_dir).Length > 0);
        Assert.Equal(hoursBack > 0 ? 3 : 2, h.Requests.Count);
    }

    [Fact]
    public async Task Service_SocketFailure_Offline()
    {
        var h = new Fake((_, _) => throw new HttpRequestException("no route", new SocketException()));
        Assert.Equal(SunPictureStatus.Offline, (await Make(h).GetAsync(Req, default)).Status);
    }

    [Fact]
    public async Task Service_Http500_Failed()
    {
        var h = new Fake((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)));
        Assert.Equal(SunPictureStatus.Failed, (await Make(h).GetAsync(Req, default)).Status);
    }

    [Fact]
    public async Task Service_Timeout_Failed()
    {
        var h = new Fake(async (_, ct) => { await Task.Delay(Timeout.Infinite, ct); return null!; });
        var res = await Make(h, timeout: TimeSpan.FromMilliseconds(50)).GetAsync(Req, default);
        Assert.Equal(SunPictureStatus.Failed, res.Status);
    }

    [Fact]
    public async Task Service_CallerCancellation_Throws()
    {
        var h = new Fake(async (_, ct) => { await Task.Delay(Timeout.Infinite, ct); return null!; });
        using var cts = new CancellationTokenSource(50);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Make(h).GetAsync(Req, cts.Token));
    }

    [Fact]
    public async Task Service_CorruptPng_Failed()
    {
        var h = new Fake((r, _) => Ok(r, png: new byte[] { 1, 2, 3, 4, 5 }));
        Assert.Equal(SunPictureStatus.Failed, (await Make(h).GetAsync(Req, default)).Status);
        var h2 = new Fake((r, _) => Ok(r, png: Png(512, 512)));
        Assert.Equal(SunPictureStatus.Failed, (await Make(h2).GetAsync(Req, default)).Status);
        var h3 = new Fake((r, _) => Ok(r, json: "{not json"));
        Assert.Equal(SunPictureStatus.Failed, (await Make(h3).GetAsync(Req, default)).Status);
        Assert.False(Directory.Exists(_dir) && Directory.GetFiles(_dir).Length > 0);
    }

    [Fact]
    public async Task Service_TrimsLeastRecentlyUsedFirst()
    {
        Directory.CreateDirectory(_dir);
        // Three old cached pictures, each about 1 KB with its json; "b" is touched most recently of the old ones.
        var t = DateTime.UtcNow.AddHours(-10);
        foreach (var (name, age) in new[] { ("2024010100_18", 3), ("2024010200_18", 1), ("2024010300_18", 2) })
        {
            var png = Png(); Array.Resize(ref png, 1000);
            File.WriteAllBytes(Path.Combine(_dir, name + ".png"), png);
            File.WriteAllText(Path.Combine(_dir, name + ".json"), Json());
            File.SetLastWriteTimeUtc(Path.Combine(_dir, name + ".png"), t.AddHours(-age));
        }
        // Limit leaves room for about 3 pictures; the new download makes 4, so exactly the oldest goes.
        var h = new Fake((r, _) => Ok(r));
        var s = Make(h, limit: 3300);
        await s.GetAsync(Req, default);
        Assert.False(File.Exists(Path.Combine(_dir, "2024010100_18.png")));
        Assert.False(File.Exists(Path.Combine(_dir, "2024010100_18.json")));
        Assert.True(File.Exists(Path.Combine(_dir, "2024010200_18.png")));
        Assert.True(File.Exists(Path.Combine(_dir, "2024010300_18.png")));
        Assert.True(File.Exists(Path.Combine(_dir, "2024051012_18.png")));
    }

    [Fact]
    public async Task Service_CacheHitRefreshesFileTime()
    {
        var h = new Fake((r, _) => Ok(r));
        var s = Make(h);
        await s.GetAsync(Req, default);
        var path = Path.Combine(_dir, "2024051012_18.png");
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddDays(-5));
        await s.GetAsync(Req, default);
        Assert.True(File.GetLastWriteTimeUtc(path) > DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public async Task Service_RequestUrlsAndUserAgent()
    {
        var h = new Fake((r, _) => Ok(r));
        await Make(h).GetAsync(Req, default);
        var urls = h.Requests.Select(r => r.RequestUri!.OriginalString).ToList();
        Assert.Contains("https://api.helioviewer.org/v2/getClosestImage/?date=2024-05-10T12:00:00Z&sourceId=18", urls);
        Assert.Contains("https://api.helioviewer.org/v2/takeScreenshot/?date=2024-05-10T12:00:00Z&imageScale=2.4&layers=[18,1,100]&x0=0&y0=0&width=1024&height=1024&display=true&watermark=false", urls);
        // What goes on the wire (request line) keeps the literal brackets, as the measured working requests did.
        Assert.Contains(h.PathAndQueries, p => p.EndsWith("layers=[18,1,100]&x0=0&y0=0&width=1024&height=1024&display=true&watermark=false"));
        Assert.All(h.Requests, r => Assert.Equal("SolarSystem3D", r.Headers.UserAgent.ToString()));
    }

    [Fact]
    public async Task Service_UsesMdiSourceBefore2010()
    {
        var h = new Fake((r, _) => Ok(r, json: Json("2005-06-01 00:10:00").Replace("HMI", "MDI")));
        var res = await Make(h).GetAsync(new DateTime(2005, 6, 1, 0, 0, 0, DateTimeKind.Utc), default);
        Assert.Equal(SunPictureStatus.Picture, res.Status);
        Assert.Contains(h.Requests, r => r.RequestUri!.OriginalString.Contains("sourceId=7"));
        Assert.Contains(h.Requests, r => r.RequestUri!.OriginalString.Contains("layers=[7,1,100]"));
    }

    [Fact]
    public async Task Service_OneRequestFails_OtherCancelledAtOnce()
    {
        var h = new Fake(async (r, ct) =>
        {
            if (r.RequestUri!.AbsolutePath.EndsWith("takeScreenshot/")) { await Task.Delay(Timeout.Infinite, ct); return null!; }
            throw new HttpRequestException("no route", new SocketException());
        });
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var res = await Make(h).GetAsync(Req, default);   // default 20 s timeout: must not be waited for
        Assert.Equal(SunPictureStatus.Offline, res.Status);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(5));
    }
}
