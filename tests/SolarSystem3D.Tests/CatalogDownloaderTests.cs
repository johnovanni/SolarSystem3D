using System.Net;
using SolarSystem3D.Core.Data;

namespace SolarSystem3D.Tests;

/// <summary>What the app does with JPL's answers, good and bad (SS-080). No test here goes to the network.</summary>
public sealed class CatalogDownloaderTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "SolarSystem3D-downloader-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(_folder)) Directory.Delete(_folder, true); }

    private sealed class Jpl(Func<string, string> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(answer(Uri.UnescapeDataString(request.RequestUri!.Query))) });
    }

    private static string Data(int rows, Func<int, string> row) => "{\"data\":[" + string.Join(',', Enumerable.Range(1, rows).Select(row)) + "]}";
    private static string Asteroids(int rows, int from = 0) => Data(rows, k => $"[\"{29_000_000 + from + k}\",\"{from + k} X\",\"2.5\",\"0.1\",\"5\",\"10\",\"20\",\"30\",\"2461200.5\",\"12.1\",null,\"MBA\"]");
    private static string Comets(int rows) => Data(rows, k => $"[\"{1_900_000 + k}\",\"C/{k} X\",\"1.5\",\"0.99\",\"5\",\"10\",\"20\",\"2451545.12\",\"2461200.5\",\"COM\",null]");
    private static string Good(string query) => query.Contains("sb-kind=c") ? Comets(4100) : query.Contains("neo") ? Asteroids(100, 5000) : Asteroids(1000);

    private (CatalogStore Store, CatalogDownloader Downloader) With(Func<string, string> answer)
    {
        var store = new CatalogStore(_folder);
        return (store, new CatalogDownloader(store, new Jpl(answer)));
    }

    [Fact]
    public async Task AGoodAnswerIsKept()
    {
        var (store, downloader) = With(Good);
        using (downloader) Assert.Equal((1100, 4100), await downloader.DownloadAsync(1000, 100));
        Assert.True(store.HasDownloadedCopy(CatalogStore.AsteroidsFile) && store.HasDownloadedCopy(CatalogStore.CometsFile));
    }

    /// <summary>An empty or short answer, or one with nothing in it that the app can read, leaves both files as they were.</summary>
    [Theory]
    [InlineData("sb-kind=c", "{\"data\":[]}", "comets"), InlineData("sb-ns=n", "{\"data\":[]}", "asteroids"), InlineData("neo", "{\"data\":[]}", "asteroids")]
    [InlineData("sb-ns=n", "{\"data\":[[\"1\",\"x\"]]}", "asteroids"), InlineData("sb-kind=c", "{\"count\":0}", "JPL")]
    public async Task ABadAnswerChangesNothing(string which, string answer, string said)
    {
        var (store, downloader) = With(q => q.Contains(which) ? answer : Good(q));
        await store.SaveAsync(CatalogStore.AsteroidsFile, "old asteroids");
        await store.SaveAsync(CatalogStore.CometsFile, "old comets");
        using (downloader) Assert.Contains(said, (await Assert.ThrowsAsync<InvalidDataException>(() => downloader.DownloadAsync(1000, 100))).Message);
        Assert.Equal(("old asteroids", "old comets"), (File.ReadAllText(store.CachePath(CatalogStore.AsteroidsFile)), File.ReadAllText(store.CachePath(CatalogStore.CometsFile))));
    }

    /// <summary>Rows that are there but cannot be read count for nothing.</summary>
    [Fact]
    public async Task RowsWithoutFiguresAreNotACatalog()
    {
        var (store, downloader) = With(q => q.Contains("sb-kind=c") ? Data(4100, k => $"[\"{1_900_000 + k}\",\"C/{k} X\",null,null,null,null,null,null,null,null,null]") : Good(q));
        using (downloader) await Assert.ThrowsAsync<InvalidDataException>(() => downloader.DownloadAsync(1000, 100));
        Assert.False(store.HasDownloadedCopy(CatalogStore.AsteroidsFile) || store.HasDownloadedCopy(CatalogStore.CometsFile));
    }
}
