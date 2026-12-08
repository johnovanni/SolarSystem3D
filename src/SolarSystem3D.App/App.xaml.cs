using System.IO;
using System.Windows;
using SolarSystem3D.Core.Diagnostics;

namespace SolarSystem3D.App;

public partial class App : Application
{
    /// <summary>Set when the app was started with <c>--snapshot</c>: render once, save a PNG and exit. Never shows a message box.</summary>
    public static SnapshotOptions? Snapshot { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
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
