using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Sun;
using SolarSystem3D.Desktop.Steps;
using SolarSystem3D.Desktop.Views;

namespace SolarSystem3D.Desktop;

public sealed class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            if (SelfCheck.From(desktop.Args ?? []) is { } check)
            {
                desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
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
            var died = StepFile.NotEnded(StepFile.UsualFolder);
            var steps = StepFile.Begin(StepFile.UsualFolder);
            AppDomain.CurrentDomain.UnhandledException += (_, e) => steps.Death(e.ExceptionObject);
            Dispatcher.UIThread.UnhandledException += (_, e) =>
            {
                e.Handled = true;
                steps.Write("error: " + e.Exception);
                MessageWindow.Tell(desktop.MainWindow, "Solar System 3D — unexpected error", e.Exception.Message);
            };
            var window = new MainWindow(new CatalogStore(), sun: SunPictures());
            window.FillScreen();
            KeepSteps(steps, window, died);
            desktop.ShutdownRequested += (_, _) => steps.End("The app was asked to end.");
            desktop.MainWindow = window;
        }
        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>What the app does goes into the file from now on, until the window is closed. The user is told once if an earlier run did not end as it should, and where its steps are.</summary>
    /// <param name="died">Their files, the newest first.</param>
    internal static StepLog KeepSteps(StepFile steps, MainWindow window, IReadOnlyList<string> died)
    {
        var log = new StepLog(steps, window);
        window.Closed += (_, _) => steps.End("The window was closed.");
        if (died.Count > 0) window.Opened += (_, _) => TellOfDeath(window, died);
        return log;
    }

    private static void TellOfDeath(Window window, IReadOnlyList<string> died)
    {
        string path = died[0];
        foreach (string file in died) StepFile.WasTold(file, DateTime.Now);
        MessageWindow.Tell(window, "Solar System 3D",
            $"""
            The app did not end as it should in an earlier run. That is also so when the computer was switched off meanwhile, or when the app was stopped in another way than by closing its window.

            If it closed by itself, this file helps to find out why. It says what the app did in that run. It is only on this computer and is not sent anywhere:

            {path}
            """, ("Show the file", () => _ = window.Launcher.LaunchFileInfoAsync(new FileInfo(path))));
    }

    /// <summary>A developer's setting: another address than Helioviewer's for the Sun's pictures, as in the app for Windows. An address that nobody answers shows what the app does without a network.</summary>
    private const string OtherSunAddress = "SOLARSYSTEM3D_SUN_API";

    /// <summary>Gets the Sun's pictures and keeps them in the folder where the app for Windows has them.</summary>
    internal static SunPictureService SunPictures()
    {
        HttpMessageHandler handler = new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(10) };
        if (Uri.TryCreate(Environment.GetEnvironmentVariable(OtherSunAddress), UriKind.Absolute, out var other)) handler = new Elsewhere(other, handler);
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SolarSystem3D", "SunPictures");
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
