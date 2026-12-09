using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Windows;
using SolarSystem3D.Core.Diagnostics;
using SolarSystem3D.Core.Sun;

namespace SolarSystem3D.App;

public partial class App : Application
{
    /// <summary>Set when the app was started with <c>--snapshot</c>: render once, save a PNG and exit. Never shows a message box.</summary>
    public static SnapshotOptions? Snapshot { get; private set; }

    /// <summary>
    /// Test-only setting (environment variable): another base URL for the Helioviewer API, e.g. <c>http://127.0.0.1:9/</c> to check
    /// the offline fallback. Documented in the README's developer notes.
    /// </summary>
    public const string SunApiOverrideVariable = "SOLARSYSTEM3D_SUN_API";

    /// <summary>The app's one HTTP client (Sun pictures), disposed on exit.</summary>
    public static HttpClient? Http { get; private set; }

    /// <summary>Fetches the Sun's white-light pictures, cached in %LOCALAPPDATA%\SolarSystem3D\SunPictures.</summary>
    public static SunPictureService? SunPictures { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        Http = CreateHttpClient();
        string cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SolarSystem3D", "SunPictures");
        SunPictures = new SunPictureService(Http, cache, () => DateTime.UtcNow);

        if (SnapshotOptions.IsRequested(e.Args))
        {
            try
            {
                Snapshot = SnapshotOptions.Parse(e.Args);
            }
            catch (FormatException ex)
            {
                StartupUri = null; // open no window
                FailSnapshot(SnapshotOptions.ReportPathOf(e.Args), ex.Message);
                return;
            }
            DispatcherUnhandledException += (_, args) =>
            {
                args.Handled = true;
                FailSnapshot(Snapshot.ReportPath, args.Exception.ToString());
            };
        }
        else
        {
            DispatcherUnhandledException += (_, args) =>
            {
                MessageBox.Show(args.Exception.Message, "Solar System 3D — unexpected error", MessageBoxButton.OK, MessageBoxImage.Error);
                args.Handled = true;
            };
        }
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Http?.Dispose();
        Http = null;
        base.OnExit(e);
    }

    private static HttpClient CreateHttpClient()
    {
        HttpMessageHandler handler = new SocketsHttpHandler();
        string? overrideUrl = Environment.GetEnvironmentVariable(SunApiOverrideVariable);
        if (Uri.TryCreate(overrideUrl, UriKind.Absolute, out var baseUri) && (baseUri.Scheme == Uri.UriSchemeHttp || baseUri.Scheme == Uri.UriSchemeHttps))
            handler = new SunApiRedirectHandler(baseUri, handler);
        var http = new HttpClient(handler);
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue(SunPictureService.UserAgent, null));
        return http;
    }

    /// <summary>Sends requests for <see cref="SunPictureService.BaseUrl"/> to another base URL instead (<see cref="SunApiOverrideVariable"/>).</summary>
    private sealed class SunApiRedirectHandler(Uri baseUri, HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string url = request.RequestUri?.OriginalString ?? "";
            if (url.StartsWith(SunPictureService.BaseUrl, StringComparison.Ordinal))
            {
                string root = baseUri.OriginalString.EndsWith('/') ? baseUri.OriginalString : baseUri.OriginalString + "/";
                request.RequestUri = new Uri(root + url[SunPictureService.BaseUrl.Length..]);
            }
            return base.SendAsync(request, cancellationToken);
        }
    }

    /// <summary>Snapshot mode: writes <paramref name="message"/> to the report file (if there is one) and exits with code 1.</summary>
    public static void FailSnapshot(string? reportPath, string message)
    {
        if (reportPath != null)
        {
            try
            {
                string full = Path.GetFullPath(reportPath);
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllText(full, "Snapshot failed: " + message + Environment.NewLine);
            }
            catch (Exception) { } // nothing more can be reported; the exit code still says it failed
        }
        Current.Shutdown(1);
    }
}
