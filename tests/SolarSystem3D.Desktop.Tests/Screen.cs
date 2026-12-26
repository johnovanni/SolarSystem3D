using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Threading;

[assembly: CollectionBehavior(DisableTestParallelization = true)] // Avalonia has one thread for windows

namespace SolarSystem3D.Desktop.Tests;

/// <summary>Avalonia without a screen. All that touches a window runs in <see cref="Run"/>.</summary>
internal static class Screen
{
    private static readonly Lazy<HeadlessUnitTestSession> Session = new(() => HeadlessUnitTestSession.StartNew(typeof(Screen)));

    /// <summary>Found by Avalonia by its name.</summary>
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UseSkia().UseHarfBuzz().WithInterFont()
        .With(new FontManagerOptions { DefaultFamilyName = "fonts:Inter#Inter" }).UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });

    public static void Run(Action what) => Session.Value.Dispatch(() => { what(); return 0; }, CancellationToken.None).GetAwaiter().GetResult();
    public static void Run(Func<Task> what) => Session.Value.Dispatch(async () => { await what(); return 0; }, CancellationToken.None).GetAwaiter().GetResult();

    /// <summary>Lets the window work, picture by picture, until something is so.</summary>
    public static async Task Until(Func<bool> so, string what, double seconds = 20)
    {
        var end = DateTime.UtcNow.AddSeconds(seconds);
        while (!so())
        {
            Assert.True(DateTime.UtcNow < end, $"waited too long: {what}");
            Tick();
            await Task.Delay(5);
        }
    }

    public static void Tick()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }

    public static T Find<T>(this Control root, string name) where T : Control => root.FindControl<T>(name) ?? throw new InvalidOperationException($"no {name}");
}
