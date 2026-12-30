using System.Text;
using System.Text.Json;

namespace SolarSystem3D.Core.Data;

/// <summary>
/// Downloads current asteroid and comet orbital elements from the JPL Small-Body Database Query API
/// (ssd-api.jpl.nasa.gov/sbdb_query.api) and stores them in the <see cref="CatalogStore"/> cache.
/// </summary>
/// <remarks>
/// Planetary satellites are not downloaded at run time: the built-in satellite catalog is JPL's mean-element
/// table with each moon's phase and rate calibrated against JPL Horizons, which a raw download would lose.
/// </remarks>
public sealed class CatalogDownloader : IDisposable
{
    private const string SbdbQuery = "https://ssd-api.jpl.nasa.gov/sbdb_query.api";

    private readonly HttpClient _http;
    private readonly CatalogStore _store;

    /// <param name="web">The way to JPL; another one in tests.</param>
    public CatalogDownloader(CatalogStore store, HttpMessageHandler? web = null)
    {
        _store = store;
        _http = new HttpClient(web ?? new HttpClientHandler()) { Timeout = TimeSpan.FromMinutes(5) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("SolarSystem3D/1.0");
    }

    public void Dispose() => _http.Dispose();

    /// <summary>JPL has over 4,000 comets. An answer with less than half of them is a fault.</summary>
    private const int FewestComets = 2000;

    /// <summary>
    /// Downloads the <paramref name="count"/> brightest numbered asteroids, the brightest near-Earth asteroids, and every comet. Both files are kept only when both answers are good: otherwise the catalogs stay
    /// as they were.
    /// </summary>
    /// <exception cref="InvalidDataException">JPL's answer is not a catalog, or far too short.</exception>
    public async Task<(int Asteroids, int Comets)> DownloadAsync(int count, int nearEarthCount, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        const string fields = "spkid,full_name,a,e,i,om,w,ma,epoch,H,diameter,class";
        progress?.Report($"Downloading {count:N0} asteroids from JPL SBDB…");
        var main = await QuerySbdbAsync($"{SbdbQuery}?fields={fields}&sb-kind=a&sb-ns=n&sort=H&limit={count}", ct).ConfigureAwait(false);
        progress?.Report($"Downloading {nearEarthCount:N0} near-Earth asteroids…");
        var near = await QuerySbdbAsync($"{SbdbQuery}?fields={fields}&sb-kind=a&sb-group=neo&sort=H&limit={nearEarthCount}", ct).ConfigureAwait(false);
        progress?.Report("Downloading comets from JPL SBDB…");
        var every = await QuerySbdbAsync($"{SbdbQuery}?fields=spkid,full_name,q,e,i,om,w,tp,epoch,class,diameter&sb-kind=c", ct).ConfigureAwait(false);

        // What counts is what the app can read, not how many rows there are.
        const string header = "spkid\tname\ta\te\ti\tom\tw\tma\tepoch\tH\tdiameter\tclass\n";
        Check(CatalogReader.CountAsteroids(new StringReader(Text(header, main))), count / 2, "asteroids");
        Check(CatalogReader.CountAsteroids(new StringReader(Text(header, near))), nearEarthCount / 2, "near-Earth asteroids");
        string comets = Text("spkid\tname\tq\te\ti\tom\tw\ttp\tepoch\tclass\tdiameter\n", every);
        Check(CatalogReader.CountComets(new StringReader(comets)), FewestComets, "comets");

        await _store.SaveAsync(CatalogStore.AsteroidsFile, Text(header, main.Concat(near)), ct).ConfigureAwait(false);
        await _store.SaveAsync(CatalogStore.CometsFile, comets, ct).ConfigureAwait(false);
        return (main.Count + near.Count, every.Count);

        static void Check(int found, int fewest, string what)
        {
            if (found < fewest) throw new InvalidDataException($"JPL's answer has only {found:N0} {what} that can be read. The catalogs stay as they were.");
        }
    }

    private async Task<List<JsonElement>> QuerySbdbAsync(string url, CancellationToken ct)
    {
        await using var stream = await _http.GetStreamAsync(url, ct).ConfigureAwait(false);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct).ConfigureAwait(false);
        if (!doc.RootElement.TryGetProperty("data", out var data))
            throw new InvalidDataException("JPL's answer is not a catalog. The catalogs stay as they were.");
        return data.EnumerateArray().Select(r => r.Clone()).ToList();
    }

    private static string Text(string header, IEnumerable<JsonElement> rows)
    {
        var sb = new StringBuilder(header);
        foreach (var row in rows)
        {
            bool first = true;
            foreach (var cell in row.EnumerateArray())
            {
                if (!first) sb.Append('\t');
                first = false;
                if (cell.ValueKind == JsonValueKind.String) sb.Append(cell.GetString()!.Trim().Replace('\t', ' '));
                else if (cell.ValueKind == JsonValueKind.Number) sb.Append(cell.GetRawText());
            }
            sb.Append('\n');
        }
        return sb.ToString();
    }
}
