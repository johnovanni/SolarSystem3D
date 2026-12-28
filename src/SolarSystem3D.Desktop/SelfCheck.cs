using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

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

    /// <summary>How long the program may take to end after its answer.</summary>
    internal TimeSpan Goodbye { get; init; } = TimeSpan.FromSeconds(10);

    private readonly ManualResetEventSlim _answered = new();
    private readonly Lock _writing = new();
    private int _code = NoAnswer;

    public static SelfCheck? From(IReadOnlyList<string> args)
    {
        int at = args.ToList().IndexOf(Switch);
        return at < 0 || at + 1 >= args.Count ? null : new(Path.GetFullPath(args[at + 1]), at + 2 < args.Count && !args[at + 2].StartsWith("--") ? Path.GetFullPath(args[at + 2]) : null);
    }

    /// <summary>
    /// Ends the program after a minute and a half without an answer, and soon after the answer if it has not ended by itself: a bad driver can hang the window's thread at any time, also while the window closes,
    /// and an installer waits for the end of the program. Call it before anything else is done.
    /// </summary>
    public void Watch() => Watch(Limit, EndAtOnce);

    internal void Watch(TimeSpan limit, Action<int> leave) => new Thread(() =>
    {
        if (_answered.Wait(limit)) Thread.Sleep(Goodbye);
        else Answer(NoAnswer, $"No answer: the check was not finished after {limit.TotalSeconds:0.#} seconds.\n");
        leave(_code);
    }) { IsBackground = true, Name = "watch" }.Start();

    /// <summary>Without asking the libraries, as <see cref="Environment.Exit"/> does: the driver's could hang there too.</summary>
    private static void EndAtOnce(int code)
    {
        if (OperatingSystem.IsWindows()) TerminateProcess(-1, (uint)code);
        else ExitNow(code);
    }

    [DllImport("kernel32.dll")]
    private static extern int TerminateProcess(nint process, uint code);

    [DllImport("libc", EntryPoint = "_exit")]
    private static extern void ExitNow(int code);

    /// <summary>For an error that came from somewhere else in the app. Answers "cannot draw" if there is no answer yet.</summary>
    /// <returns>The exit code.</returns>
    public int Fail(Exception x) => Answer(CannotDraw, $"Cannot draw: {x}\n");

    /// <summary>There is one answer, the first.</summary>
    /// <returns>Its exit code.</returns>
    private int Answer(int code, string text)
    {
        lock (_writing)
        {
            if (_answered.IsSet) return _code;
            _code = code;
            try { File.WriteAllText(Report, text); }
            catch (Exception x) when (x is IOException or UnauthorizedAccessException) { } // the exit code still says it
            _answered.Set();
            return code;
        }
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
            window.AsksNothing = true;
            window.Show();
            if (await Task.WhenAny(first.Task, Task.Delay(Patience)) != first.Task)
                return Answer(NoAnswer, $"No answer: no picture came within {Patience.TotalSeconds:0.#} seconds.\n");
            double start = (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalSeconds;
            if (failed is null) await Task.Delay(Warmth);
            int before = count;
            long from = Stopwatch.GetTimestamp();
            if (failed is null) await Task.Delay(Length);
            double seconds = Stopwatch.GetElapsedTime(from).TotalSeconds;
            if (failed is null && Picture is not null) await Snapshot.SaveAsync(window, Picture);
            if (failed is not null)
                return Answer(CannotDraw, $"Cannot draw: {failed}\n");
            var card = view.Stage.Card;
            return Answer(CanDraw, string.Create(CultureInfo.InvariantCulture,
                $"Can draw: {card.Description}{(card.IsSoftware ? ", software" : "")}\nPictures: {(count - before) / seconds:0.0} a second, {view.Bounds.Width * window.RenderScaling:0} x {view.Bounds.Height * window.RenderScaling:0} dots, {(view.CopiesPictures ? "copied" : "shared with the window")}\nFirst picture: {start:0.0} seconds after the start\n"));
        }
        catch (Exception x)
        {
            return Fail(x);
        }
    }
}
