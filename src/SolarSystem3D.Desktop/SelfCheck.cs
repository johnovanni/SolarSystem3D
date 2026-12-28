using System.Diagnostics;
using System.Globalization;

namespace SolarSystem3D.Desktop;

/// <summary>
/// <c>--check REPORT [PICTURE]</c>: opens the window, draws for some seconds, writes down whether and how this computer can draw, saves what the window shows, and quits.
/// It asks nothing and shows no message, so that an installer can use it.
/// </summary>
internal sealed record SelfCheck(string Report, string? Picture)
{
    public const string Switch = "--check";

    /// <summary>The exit codes. An installer should take any other one as <see cref="NoAnswer"/>.</summary>
    public const int CanDraw = 0, CannotDraw = 1, NoAnswer = 2;

    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(90);

    /// <summary>How long it waits for the first picture, then lets .NET warm up, then counts.</summary>
    internal TimeSpan Patience { get; init; } = TimeSpan.FromSeconds(70);
    internal TimeSpan Warmth { get; init; } = TimeSpan.FromSeconds(1.5);
    internal TimeSpan Length { get; init; } = TimeSpan.FromSeconds(3);

    private int _done;

    public static SelfCheck? From(IReadOnlyList<string> args)
    {
        int at = args.ToList().IndexOf(Switch);
        return at < 0 || at + 1 >= args.Count ? null : new(Path.GetFullPath(args[at + 1]), at + 2 < args.Count && !args[at + 2].StartsWith("--") ? Path.GetFullPath(args[at + 2]) : null);
    }

    /// <summary>Ends the program after a minute and a half, even if the window's thread hangs in the driver of the card. Call it before anything else is done.</summary>
    public void Watch() => Watch(Limit, () =>
    {
        new Thread(() => { Thread.Sleep(5000); Process.GetCurrentProcess().Kill(); }) { IsBackground = true }.Start(); // if leaving hangs too
        Environment.Exit(NoAnswer);
    });

    internal void Watch(TimeSpan limit, Action leave) => new Thread(() =>
    {
        Thread.Sleep(limit);
        if (Write($"No answer: the check was not finished after {limit.TotalSeconds:0.#} seconds.\n")) leave();
    }) { IsBackground = true, Name = "watch" }.Start();

    /// <returns>Whether it was the first to write. There is one answer.</returns>
    private bool Write(string answer)
    {
        if (Interlocked.Exchange(ref _done, 1) != 0) return false;
        try { File.WriteAllText(Report, answer); }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException) { } // the exit code still says it
        return true;
    }

    public async Task<int> RunAsync(MainWindow window)
    {
        try
        {
            var view = window.View;
            string? failed = null;
            var first = new TaskCompletionSource();
            int count = 0;
            view.Failed += why => { failed = why.Message; first.TrySetResult(); };
            view.AfterPicture += () => { count++; first.TrySetResult(); };
            window.Show();
            if (await Task.WhenAny(first.Task, Task.Delay(Patience)) != first.Task)
            {
                Write($"No answer: no picture came within {Patience.TotalSeconds:0.#} seconds.\n");
                return NoAnswer;
            }
            double start = (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalSeconds;
            if (failed is null) await Task.Delay(Warmth);
            int before = count;
            long from = Stopwatch.GetTimestamp();
            if (failed is null) await Task.Delay(Length);
            double seconds = Stopwatch.GetElapsedTime(from).TotalSeconds;
            if (failed is null && Picture is not null) await Snapshot.SaveAsync(window, Picture);
            if (failed is not null)
            {
                Write($"Cannot draw: {failed}\n");
                return CannotDraw;
            }
            var card = view.Stage.Card;
            Write(string.Create(CultureInfo.InvariantCulture,
                $"Can draw: {card.Description}{(card.IsSoftware ? ", software" : "")}\nPictures: {(count - before) / seconds:0.0} a second, {view.Bounds.Width * window.RenderScaling:0} x {view.Bounds.Height * window.RenderScaling:0} dots, {(view.CopiesPictures ? "copied" : "shared with the window")}\nFirst picture: {start:0.0} seconds after the start\n"));
            return CanDraw;
        }
        catch (Exception x)
        {
            Write($"Cannot draw: {x}\n");
            return CannotDraw;
        }
    }
}
