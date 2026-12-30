using Avalonia;
using Avalonia.Win32;
using SolarSystem3D.Core.Diagnostics;

namespace SolarSystem3D.Desktop;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        SelfCheck = SelfCheck.From(args);
        SelfCheck?.Watch();
        if (SnapshotOptions.IsRequested(args) && (Snapshot = Desktop.Snapshot.Read(args)) is null) return 1; // no window for a mistake
        return Build().StartWithClassicDesktopLifetime(args);
    }

    /// <summary>The check that was asked for on the command line, or null.</summary>
    internal static SelfCheck? SelfCheck { get; private set; }

    /// <summary>The picture that was asked for on the command line, or null.</summary>
    internal static SnapshotOptions? Snapshot { get; private set; }

    /// <summary>
    /// The window as Windows and the Mac have it. On Windows pictures go to the screen by the shortest way: in the trial of December 2026 this made the difference between 39 to 48 and 60 to 70
    /// pictures a second.
    /// </summary>
    public static AppBuilder Build() => AppBuilder.Configure<App>().UsePlatformDetect()
        .With(new Win32PlatformOptions { CompositionMode = [Win32CompositionMode.LowLatencyDxgiSwapChain, Win32CompositionMode.RedirectionSurface] })
        .With(new MacOSPlatformOptions { DisableDefaultApplicationMenuItems = false });
}
