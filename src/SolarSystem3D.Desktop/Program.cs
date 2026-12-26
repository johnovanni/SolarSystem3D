using Avalonia;
using Avalonia.Win32;

namespace SolarSystem3D.Desktop;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args) => Build().StartWithClassicDesktopLifetime(args);

    /// <summary>
    /// The window as Windows and the Mac have it. On Windows pictures go to the screen by the shortest way: in the trial of December 2026 this made the difference between 39 to 48 and 60 to 70
    /// pictures a second.
    /// </summary>
    public static AppBuilder Build() => AppBuilder.Configure<App>().UsePlatformDetect()
        .With(new Win32PlatformOptions { CompositionMode = [Win32CompositionMode.LowLatencyDxgiSwapChain, Win32CompositionMode.RedirectionSurface] })
        .With(new MacOSPlatformOptions { DisableDefaultApplicationMenuItems = false });
}
