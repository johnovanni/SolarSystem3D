using System.Globalization;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Rendering.Composition;

namespace SolarSystem3D.Desktop;

/// <summary>
/// <c>--check REPORT [PICTURE]</c>: opens the window, draws for some seconds, writes down whether and how this computer can draw, saves what the window shows, and quits. The exit code is 0 if it can.
/// It asks nothing and shows no message, so that an installer can use it.
/// </summary>
internal sealed record SelfCheck(string Report, string? Picture)
{
    private static readonly TimeSpan Warmth = TimeSpan.FromSeconds(1.5), Length = TimeSpan.FromSeconds(3), Patience = TimeSpan.FromSeconds(30);

    public static SelfCheck? From(IReadOnlyList<string> args)
    {
        int at = args.ToList().IndexOf("--check");
        return at < 0 || at + 1 >= args.Count ? null : new(Path.GetFullPath(args[at + 1]), at + 2 < args.Count && !args[at + 2].StartsWith("--") ? Path.GetFullPath(args[at + 2]) : null);
    }

    public async Task<int> RunAsync(MainWindow window)
    {
        try
        {
            var view = window.View;
            string? failed = null;
            var first = new TaskCompletionSource();
            int count = 0;
            view.Failed += message => { failed = message; first.TrySetResult(); };
            view.AfterPicture += () => { count++; first.TrySetResult(); };
            window.Show();
            if (await Task.WhenAny(first.Task, Task.Delay(Patience)) != first.Task) failed = "No picture came within 30 seconds.";
            if (failed is null) await Task.Delay(Warmth);
            int before = count;
            long from = System.Diagnostics.Stopwatch.GetTimestamp();
            if (failed is null) await Task.Delay(Length);
            double seconds = System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalSeconds;
            if (failed is null && Picture is not null)
            {
                var visual = ElementComposition.GetElementVisual(window)!;
                using var picture = await visual.Compositor.CreateCompositionVisualSnapshot(visual, window.RenderScaling);
                picture.Save(Picture, PngBitmapEncoderOptions.Default);
            }
            await File.WriteAllTextAsync(Report, failed is not null ? $"Cannot draw: {failed}\n" : string.Create(CultureInfo.InvariantCulture,
                $"Can draw: {view.Stage.Card.Description}\nPictures: {(count - before) / seconds:0.0} a second, {view.Bounds.Width * window.RenderScaling:0} x {view.Bounds.Height * window.RenderScaling:0} dots, {(view.CopiesPictures ? "copied" : "shared with the window")}\n"));
            return failed is null ? 0 : 1;
        }
        catch (Exception x)
        {
            try { await File.WriteAllTextAsync(Report, $"Cannot draw: {x}\n"); } catch (IOException) { }
            return 1;
        }
    }
}
