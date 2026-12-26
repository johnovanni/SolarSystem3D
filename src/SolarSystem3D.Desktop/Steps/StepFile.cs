using System.Globalization;
using System.Text;

namespace SolarSystem3D.Desktop.Steps;

/// <summary>
/// A small text file of what the app did, one for each run. Every line is handed to the system at once, so that it is there also when the app dies the next moment. The file stays on this
/// computer. Nothing here may ever stop the app: if the file cannot be written, there is none.
/// </summary>
internal sealed class StepFile : IDisposable
{
    public const int MostFiles = 10, MostBytes = 1 << 20;
    /// <summary>What stays of a full file: how it began, and the last part.</summary>
    private const int KeptAtStart = 8 << 10, KeptAtEnd = 256 << 10;
    private const string Name = "steps-", Ended = "ENDED", Told = "TOLD", Dies = "THE APP DIES";

    private readonly FileStream? _file;
    private readonly Func<DateTime> _now;
    private readonly Lock _one = new();

    private StepFile(FileStream? file, Func<DateTime> now) => (_file, _now) = (file, now);

    /// <summary>Where the app keeps them: beside its catalogs.</summary>
    public static string UsualFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SolarSystem3D", "Steps");

    public string? PathName => _file?.Name;

    /// <summary>Begins the file of this run, and removes the oldest ones.</summary>
    public static StepFile Begin(string folder, Func<DateTime>? now = null)
    {
        now ??= () => DateTime.Now;
        try
        {
            Directory.CreateDirectory(folder);
            foreach (string old in All(folder).SkipLast(MostFiles - 1)) TryDelete(old);
            string start = Name + now().ToString("yyyy-MM-dd-HHmmss", CultureInfo.InvariantCulture);
            for (int k = 0; ; k++)
                try { return new(Open(Path.Combine(folder, start + (k == 0 ? "" : $"-{k}") + ".txt"), FileMode.CreateNew), now); }
                catch (IOException) when (k < 20) { } // another copy of the app has begun in the same second
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException) { return new(null, now); }
    }

    /// <summary>
    /// The runs that did not end as they should, the newest first: they died, or were stopped, and the user was not told of them yet. All are asked and not only the last: Windows can hold a dead
    /// app's file for some seconds, in which the user has started it again. A run that still goes on does not count; it holds its file.
    /// </summary>
    public static IReadOnlyList<string> NotEnded(string folder)
    {
        var found = new List<string>();
        try
        {
            foreach (string path in All(folder).Reverse())
                try
                {
                    using var file = Open(path, FileMode.Open);
                    if (!IsOver(LastLines(file))) found.Add(path);
                }
                catch (Exception x) when (x is IOException or UnauthorizedAccessException) { } // it still runs
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
        return found;
    }

    /// <summary>The end can have been asked for and the last lines come after that. If the app dies even then, it has not ended.</summary>
    private static bool IsOver(string[] last)
    {
        int Of(string word) => Array.FindLastIndex(last, l => l.Length > 25 && l.AsSpan(25).StartsWith(word));
        return Of(Told) >= 0 || Of(Ended) > Of(Dies);
    }

    /// <summary>The user knows now: the next start does not say it again.</summary>
    public static void WasTold(string path, DateTime now)
    {
        try
        {
            using var file = Open(path, FileMode.Open);
            file.Seek(0, SeekOrigin.End);
            file.Write(Encoding.UTF8.GetBytes($"{Time(now)}  {Told}. The app said at its next start that this run did not end as it should.{Environment.NewLine}"));
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Adds a line, on any thread.</summary>
    public void Write(string text)
    {
        if (_file is null) return;
        lock (_one)
            try
            {
                if (_file.Length > MostBytes) Shorten();
                _file.Write(Encoding.UTF8.GetBytes($"{Time(_now())}  {Clean(text)}{Environment.NewLine}"));
                _file.Flush(); // to the system, not to the disk: that is enough when the app dies, and takes no time
            }
            catch (Exception x) when (x is IOException or UnauthorizedAccessException or ObjectDisposedException) { } // a full disk, for example
    }

    /// <summary>The app ends as it should, or begins to: at the end of a session the system can stop it before it is through.</summary>
    public void End(string how) => Write($"{Ended}. {how}");

    public void Death(object why) => Write($"{Dies}: {why}");

    public void Dispose() => _file?.Dispose();

    private static IEnumerable<string> All(string folder) => Directory.Exists(folder) ? Directory.GetFiles(folder, Name + "*.txt").OrderBy(f => f, StringComparer.Ordinal) : [];

    /// <summary>Nobody else can write to it, or open it like this, while it is open. On Windows others can read it; on a Mac they always can.</summary>
    private static FileStream Open(string path, FileMode mode) => new(path, mode, FileAccess.ReadWrite, OperatingSystem.IsWindows() ? FileShare.Read : FileShare.None, bufferSize: 0);

    private static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
    }

    private static string Time(DateTime t) => t.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);

    /// <summary>One line, without the name of the user's folder.</summary>
    internal static string Clean(string text)
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (home.Length > 3) text = text.Replace(home, "~", StringComparison.OrdinalIgnoreCase);
        return string.Join(" | ", text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    private static string[] LastLines(FileStream file)
    {
        file.Seek(-Math.Min(file.Length, 4096), SeekOrigin.End);
        using var reader = new StreamReader(file, Encoding.UTF8, leaveOpen: true);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private void Shorten()
    {
        byte[] start = new byte[KeptAtStart], end = new byte[KeptAtEnd];
        _file!.Seek(0, SeekOrigin.Begin);
        _file.ReadExactly(start);
        _file.Seek(-KeptAtEnd, SeekOrigin.End);
        _file.ReadExactly(end);
        int startTo = Array.LastIndexOf(start, (byte)'\n') + 1, endFrom = Array.IndexOf(end, (byte)'\n') + 1;
        byte[] left = [.. start.AsSpan(0, startTo), .. Encoding.UTF8.GetBytes($"… the file was full: a part is left out here …{Environment.NewLine}"), .. end.AsSpan(endFrom)];
        _file.Seek(0, SeekOrigin.Begin);
        _file.Write(left); // over the old text, which is cut off only then: if the app dies in between, more is there and not less
        _file.SetLength(left.Length);
    }
}
