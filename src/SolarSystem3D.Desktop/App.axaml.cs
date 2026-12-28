using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using SolarSystem3D.App;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Sun;
using SolarSystem3D.Desktop.Views;

namespace SolarSystem3D.Desktop;

public sealed class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        Name = AppInfo.DisplayName;
        // On the Mac, the first line of the menu with the app's name.
        var about = new NativeMenuItem($"About {AppInfo.DisplayName}");
        about.Click += (_, _) => { if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: { IsVisible: true } window }) AboutWindow.Open(window); };
        NativeMenu.SetMenu(this, new NativeMenu { about });
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            if (Program.SelfCheck is { } check)
            {
                desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                Dispatcher.UIThread.UnhandledException += (_, e) => { e.Handled = true; desktop.Shutdown(check.Fail(e.Exception)); };
                Dispatcher.UIThread.Post(async () => desktop.Shutdown(await check.RunAsync(new MainWindow(new CatalogStore()))));
                base.OnFrameworkInitializationCompleted();
                return;
            }
            if (Program.Snapshot is { } snapshot)
            {
                desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                Dispatcher.UIThread.Post(async () => desktop.Shutdown(await Snapshot.RunAsync(snapshot, Snapshot.Window(snapshot, SunPictures()))));
                base.OnFrameworkInitializationCompleted();
                return;
            }
            Dispatcher.UIThread.UnhandledException += (_, e) =>
            {
                e.Handled = true;
                MessageWindow.Tell(desktop.MainWindow, $"{AppInfo.DisplayName}: unexpected error", e.Exception.Message);
            };
            var window = new MainWindow(new CatalogStore(), sun: SunPictures());
            window.FillScreen();
            desktop.MainWindow = window;
        }
        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>A developer's setting: another address than Helioviewer's for the Sun's pictures, as in the app for Windows. An address that nobody answers shows what the app does without a network.</summary>
    private const string OtherSunAddress = "SOLARSYSTEM3D_SUN_API";

    /// <summary>Gets the Sun's pictures and keeps them in the folder where the app for Windows has them.</summary>
    internal static SunPictureService SunPictures()
    {
        HttpMessageHandler handler = new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(10) };
        if (Uri.TryCreate(Environment.GetEnvironmentVariable(OtherSunAddress), UriKind.Absolute, out var other)) handler = new Elsewhere(other, handler);
        string folder = Path.Combine(CatalogStore.DefaultFolder, "SunPictures");
        return new(new HttpClient(handler), folder, () => DateTime.UtcNow);
    }

    private sealed class Elsewhere(Uri address, HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri?.OriginalString is { } url && url.StartsWith(SunPictureService.BaseUrl, StringComparison.Ordinal))
                request.RequestUri = new Uri(address.OriginalString.TrimEnd('/') + "/" + url[SunPictureService.BaseUrl.Length..]);
            return base.SendAsync(request, ct);
        }
    }
}
