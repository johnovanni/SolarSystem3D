using System.Runtime.ExceptionServices;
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

    private static readonly List<Action> Pictures = [];

    /// <summary>The views draw a picture for each <see cref="Tick"/>. Without this a click of a test takes as long as twenty pictures, and more if they are slow.</summary>
    static Screen() => Views.SceneView.Pace = Pictures.Add;

    public static void Run(Action what) => Session.Value.Dispatch(() => { what(); return 0; }, CancellationToken.None).GetAwaiter().GetResult();
    public static void Run(Func<Task> what)
    {
        Exception? first = null;
        try
        {
            Session.Value.Dispatch(async () => { try { await what(); } catch (Exception x) { first = x; throw; } return 0; }, CancellationToken.None).GetAwaiter().GetResult();
        }
        catch when (first is not null) { ExceptionDispatchInfo.Throw(first); } // and not what a window that is still open says when Avalonia is taken down
    }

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
        Action[] now = [.. Pictures];
        Pictures.Clear();
        foreach (var picture in now) picture();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }

    public static T Find<T>(this Control root, string name) where T : Control => root.FindControl<T>(name) ?? throw new InvalidOperationException($"no {name}");
}
