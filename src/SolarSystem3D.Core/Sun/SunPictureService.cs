using System.Buffers.Binary;
using System.Net;
using System.Net.Http.Headers;

namespace SolarSystem3D.Core.Sun;

/// <param name="IsLate">
/// The archive is behind, and has none of the date asked for yet: <paramref name="Info"/> is of its newest picture, more than a day older. It comes with the picture if that is not too old
/// (<see cref="SunPictureSources.OldestLate"/>), and otherwise with <see cref="SunPictureStatus.NoPictureForDate"/>.
/// </param>
public sealed record SunPictureResult(SunPictureStatus Status, SunPictureInfo? Info, byte[]? Png, bool IsLate = false);

/// <summary>
/// Gets a white-light Sun picture from Helioviewer (or the disk cache). Never throws, except
/// <see cref="OperationCanceledException"/> when the caller's own token is cancelled.
/// The PNG is only validated here (signature and 1024 x 1024 in the IHDR chunk); decoding to gray happens in the App.
/// </summary>
public sealed class SunPictureService(HttpClient http, string cacheDirectory, Func<DateTime> utcNow,
    long cacheLimitBytes = 100 * 1024 * 1024, TimeSpan? timeout = null)
{
    public const string BaseUrl = "https://api.helioviewer.org/v2/";
    public const string UserAgent = "SolarSystem3D";
    public const int PictureSize = 1024;
    public const double ImageScale = 2.4;
    private readonly TimeSpan _timeout = timeout ?? TimeSpan.FromSeconds(20);

    private static string Iso(DateTime t) => t.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + "Z";

    public static string InfoUrl(DateTime requestUtc, int sourceId) =>
        $"{BaseUrl}getClosestImage/?date={Iso(requestUtc)}&sourceId={sourceId}";

    public static string PictureUrl(DateTime requestUtc, int sourceId) =>
        $"{BaseUrl}takeScreenshot/?date={Iso(requestUtc)}&imageScale=2.4&layers=[{sourceId},1,100]&x0=0&y0=0&width={PictureSize}&height={PictureSize}&display=true&watermark=false";

    public async Task<SunPictureResult> GetAsync(DateTime requestUtc, CancellationToken ct)
    {
        requestUtc = requestUtc.ToUniversalTime();
        var source = SunPictureSources.For(requestUtc, utcNow());
        if (source == SunSource.None) return new(SunPictureStatus.NoPictureForDate, null, null);
        int sourceId = source == SunSource.SdoHmi ? SunPictureSources.HmiSourceId : SunPictureSources.MdiSourceId;
        string stem = Path.Combine(cacheDirectory, $"{requestUtc:yyyyMMddHH}_{sourceId}");

        if (TryReadCache(stem) is { } hit) return hit;

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(_timeout);
            var infoTask = FetchAsync(InfoUrl(requestUtc, sourceId), cts);
            var pngTask = FetchAsync(PictureUrl(requestUtc, sourceId), cts);
            try { await Task.WhenAll(infoTask, pngTask).ConfigureAwait(false); }
            catch
            {
                // A failure cancels the other request (see FetchAsync); report the real cause, not the cancellation it caused.
                var causes = new[] { infoTask, pngTask }.Where(t => t.IsFaulted).Select(t => t.Exception!.InnerException!).ToList();
                var cause = causes.FirstOrDefault(c => c is HttpRequestException { StatusCode: null }) ?? causes.FirstOrDefault();
                if (cause != null && !ct.IsCancellationRequested) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(cause).Throw();
                throw;
            }
            string json = System.Text.Encoding.UTF8.GetString(infoTask.Result);
            byte[] png = pngTask.Result;

            var info = SunPictureInfo.Parse(json);
            bool isLate = !SunPictureSources.IsUsable(requestUtc, info.TakenUtc);
            if (isLate && !await IsTheNewestAsync(info, requestUtc, sourceId, cts).ConfigureAwait(false)) return new(SunPictureStatus.NoPictureForDate, null, null);
            if (isLate && !SunPictureSources.IsUsableLate(requestUtc, info.TakenUtc)) return new(SunPictureStatus.NoPictureForDate, info, null, true);
            if (!IsValidPng(png)) return new(SunPictureStatus.Failed, null, null);

            if (isLate) return new(SunPictureStatus.Picture, info, png, true); // not kept: that hour's own picture can still come
            try
            {
                Directory.CreateDirectory(cacheDirectory);
                File.WriteAllBytes(stem + ".png", png);
                File.WriteAllText(stem + ".json", json, new System.Text.UTF8Encoding(false));
                Trim(stem + ".png");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* cache is best effort */ }
            return new(SunPictureStatus.Picture, info, png);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) { return new(SunPictureStatus.Failed, null, null); } // our own 20 s timeout
        catch (HttpRequestException e) when (e.StatusCode is null) { return new(SunPictureStatus.Offline, null, null); }
        catch (Exception) { return new(SunPictureStatus.Failed, null, null); }
    }

    /// <summary>Whether a picture older than the date asked for is the newest that the archive has, and not one before a hole in it. The series of SOHO is over, so nothing of it is late.</summary>
    private async Task<bool> IsTheNewestAsync(SunPictureInfo info, DateTime requestUtc, int sourceId, CancellationTokenSource cts)
    {
        if (sourceId != SunPictureSources.HmiSourceId || info.TakenUtc > requestUtc) return false;
        var now = utcNow();
        var latest = SunPictureSources.RequestTime(now, now);
        if (requestUtc >= latest) return true; // it was asked for just now
        return SunPictureInfo.Parse(System.Text.Encoding.UTF8.GetString(await FetchAsync(InfoUrl(latest, sourceId), cts).ConfigureAwait(false))).TakenUtc <= info.TakenUtc;
    }

    private async Task<byte[]> FetchAsync(string url, CancellationTokenSource cts)
    {
        try { return await FetchCoreAsync(url, cts.Token).ConfigureAwait(false); }
        catch { cts.Cancel(); throw; }
    }

    private async Task<byte[]> FetchCoreAsync(string url, CancellationToken token)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.UserAgent.Add(new ProductInfoHeaderValue(UserAgent, null));
        using var resp = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
    }

    /// <summary>PNG signature, an IHDR chunk, and width and height both 1024.</summary>
    public static bool IsValidPng(byte[] b)
    {
        ReadOnlySpan<byte> sig = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        if (b.Length < 24 || !b.AsSpan(0, 8).SequenceEqual(sig)) return false;
        if (!b.AsSpan(12, 4).SequenceEqual("IHDR"u8)) return false;
        return BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(16, 4)) == PictureSize
            && BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(20, 4)) == PictureSize;
    }

    private SunPictureResult? TryReadCache(string stem)
    {
        try
        {
            if (!File.Exists(stem + ".png") || !File.Exists(stem + ".json")) return null;
            var png = File.ReadAllBytes(stem + ".png");
            if (!IsValidPng(png)) return null;
            var info = SunPictureInfo.Parse(File.ReadAllText(stem + ".json"));
            var now = DateTime.UtcNow;
            File.SetLastWriteTimeUtc(stem + ".png", now);
            File.SetLastWriteTimeUtc(stem + ".json", now);
            return new(SunPictureStatus.Picture, info, png);
        }
        catch (Exception) { return null; }
    }

    /// <summary>Deletes the least recently used pictures (oldest write time first) until the cache fits; never the one just saved.</summary>
    private void Trim(string justSavedPng)
    {
        var files = new DirectoryInfo(cacheDirectory).GetFiles("*.png")
            .Select(f => (Png: f, Json: new FileInfo(Path.ChangeExtension(f.FullName, ".json"))))
            .ToList();
        long total = files.Sum(f => f.Png.Length + (f.Json.Exists ? f.Json.Length : 0));
        foreach (var f in files.OrderBy(f => f.Png.LastWriteTimeUtc))
        {
            if (total <= cacheLimitBytes) break;
            if (string.Equals(f.Png.FullName, justSavedPng, StringComparison.OrdinalIgnoreCase)) continue;
            total -= f.Png.Length + (f.Json.Exists ? f.Json.Length : 0);
            try { f.Png.Delete(); if (f.Json.Exists) f.Json.Delete(); } catch (IOException) { }
        }
    }
}
