using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using SolarSystem3D.Core.Data;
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
                Dispatcher.UIThread.Post(async () => desktop.Shutdown(await Snapshot.RunAsync(snapshot, Snapshot.Window(snapshot))));
                base.OnFrameworkInitializationCompleted();
                return;
            }
            Dispatcher.UIThread.UnhandledException += (_, e) =>
            {
                e.Handled = true;
                MessageWindow.Tell(desktop.MainWindow, "Solar System 3D — unexpected error", e.Exception.Message);
            };
            var window = new MainWindow(new CatalogStore());
            window.FillScreen();
            desktop.MainWindow = window;
        }
        base.OnFrameworkInitializationCompleted();
    }
}
