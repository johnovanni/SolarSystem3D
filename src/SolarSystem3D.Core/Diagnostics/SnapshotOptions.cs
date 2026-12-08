using System.Globalization;

namespace SolarSystem3D.Core.Diagnostics;

/// <summary>Which way the snapshot camera looks at the body.</summary>
public enum SnapshotView
{
    /// <summary>The overview camera's direction (from above the ecliptic, looking along +Y).</summary>
    Default,
    /// <summary>Along the Earth→body direction, so the Moon shows its real libration.</summary>
    FromEarth,
    /// <summary>Along the Sun→body direction, so the day side faces the camera.</summary>
    FromSun,
}

/// <summary>
/// The app's <c>--snapshot</c> diagnostic: render one body at one instant to a PNG and exit.
/// <c>SolarSystem3D.exe --snapshot &lt;body&gt; &lt;utcIso&gt; &lt;out.png&gt; [--from-earth | --from-sun] [--names] [--no-globes] [--bench] [--select]</c>
/// </summary>
/// <param name="Body">Body name or JPL id, e.g. "Moon" or "301".</param>
/// <param name="Utc">The instant to show (UTC).</param>
/// <param name="OutputPath">The PNG to write; messages go to <see cref="ReportPath"/>.</param>
/// <param name="View">Camera direction.</param>
/// <param name="Names">Turn on feature names.</param>
/// <param name="NoGlobes">Draw no globes (plain balls), as a performance baseline.</param>
/// <param name="Bench">Time 200 clock steps of 0.01 day and write the mean and maximum to <see cref="ReportPath"/>.</param>
/// <param name="Select">Also select the body, so its info rows show in the side panel.</param>
public sealed record SnapshotOptions(
    string Body,
    DateTime Utc,
    string OutputPath,
    SnapshotView View,
    bool Names,
    bool NoGlobes,
    bool Bench,
    bool Select)
{
    public const string Switch = "--snapshot";

    public const string Usage =
        "Usage: SolarSystem3D.exe --snapshot <body> <utcIso> <out.png> [--from-earth | --from-sun] [--names] [--no-globes] [--bench] [--select]";

    /// <summary>The text file beside the PNG that receives error messages and benchmark results.</summary>
    public string ReportPath => OutputPath + ".txt";

    /// <summary>True when the command line asks for a snapshot (the switch comes first).</summary>
    public static bool IsRequested(IReadOnlyList<string> args) =>
        args.Count > 0 && string.Equals(args[0], Switch, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The report path for a snapshot command line even when it does not parse, so the error can still be written
    /// beside the intended PNG. Null if there is no output argument.
    /// </summary>
    public static string? ReportPathOf(IReadOnlyList<string> args) =>
        args.Count > 3 && !args[3].StartsWith("--", StringComparison.Ordinal) ? args[3] + ".txt" : null;

    /// <summary>Parses a snapshot command line (starting with <see cref="Switch"/>). Throws <see cref="FormatException"/> with a readable message.</summary>
    public static SnapshotOptions Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (!IsRequested(args)) throw new FormatException($"The first argument must be {Switch}. {Usage}");
        if (args.Count < 4 || args.Skip(1).Take(3).Any(a => a.StartsWith("--", StringComparison.Ordinal) || string.IsNullOrWhiteSpace(a)))
            throw new FormatException($"A snapshot needs a body, a UTC date and time, and an output PNG. {Usage}");

        string body = args[1].Trim();
        if (!DateTime.TryParse(args[2], CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var utc))
            throw new FormatException($"Could not read the date and time \"{args[2]}\"; use ISO 8601, e.g. 2026-06-21T12:00:00Z. {Usage}");
        utc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);

        string output = args[3];
        if (!string.Equals(Path.GetExtension(output), ".png", StringComparison.OrdinalIgnoreCase))
            throw new FormatException($"The output file must end in .png: \"{output}\". {Usage}");

        var view = SnapshotView.Default;
        bool names = false, noGlobes = false, bench = false, select = false;
        foreach (string flag in args.Skip(4))
        {
            switch (flag.ToLowerInvariant())
            {
                case "--from-earth":
                case "--from-sun":
                    var v = flag.Equals("--from-earth", StringComparison.OrdinalIgnoreCase) ? SnapshotView.FromEarth : SnapshotView.FromSun;
                    if (view != SnapshotView.Default && view != v)
                        throw new FormatException($"Use only one of --from-earth and --from-sun. {Usage}");
                    view = v;
                    break;
                case "--names": names = true; break;
                case "--no-globes": noGlobes = true; break;
                case "--bench": bench = true; break;
                case "--select": select = true; break;
                default: throw new FormatException($"Unknown option \"{flag}\". {Usage}");
            }
        }
        return new SnapshotOptions(body, utc, output, view, names, noGlobes, bench, select);
    }
}
