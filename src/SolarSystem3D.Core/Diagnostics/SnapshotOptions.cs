using System.Globalization;
using SolarSystem3D.Core.Missions;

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
/// The app's <c>--snapshot</c> diagnostic: render one body, or the view of a mission, at one instant to a PNG and exit. See <see cref="Usage"/>.
/// </summary>
/// <param name="Body">Body name or JPL id, e.g. "Moon" or "301".</param>
/// <param name="Utc">The instant to show (UTC).</param>
/// <param name="OutputPath">The PNG to write; messages go to <see cref="ReportPath"/>.</param>
/// <param name="View">Camera direction.</param>
/// <param name="Names">Turn on feature names.</param>
/// <param name="NoGlobes">Draw no globes (plain balls), as a performance baseline.</param>
/// <param name="Bench">Time 200 clock steps of 0.01 day and write the mean and maximum to <see cref="ReportPath"/>.</param>
/// <param name="Select">Also select the body, so its info rows show in the side panel.</param>
/// <param name="MissionId">A mission to turn on, or null. The view is then the mission's own, Ride along, and the body is only used by <paramref name="Select"/>.</param>
/// <param name="WholePath">Show the mission's whole path instead of riding along.</param>
/// <param name="Size">The size of the window with its frame, or null for that of a maximized window.</param>
/// <param name="CraftId">The craft of the mission to follow, or null for its main one (the one followed when the mission starts).</param>
/// <param name="BodySize">"Body size" on the Explore tab, from 1 to 1000, or null to leave it at 1.</param>
/// <param name="DistanceKm">How far the eye is from the middle of the body, or null to have the body fill 70% of the height.</param>
/// <param name="FieldOfView">How wide the view is, in degrees; null for 45 with a distance, and 5 without, which shows a world nearly as from far away.</param>
/// <param name="CatalogFolder">Where asteroids.tsv and comets.tsv are, instead of the user's own; null for those.</param>
/// <param name="Show">The view that "Show it" opens, of the first eclipse or crossing that ends after the date: "sun-eclipse", "moon-eclipse", or the planet that passes before the Sun as seen from the body. The clock is at the date.</param>
/// <param name="Telescope">"Telescope" on the Explore tab, or null for what the view has.</param>
/// <param name="Stars">Turn on the stars, the Milky Way and the ecliptic.</param>
/// <param name="Constellations">The stars with the constellations and the names of the stars.</param>
/// <param name="About">The picture is of the About window, opened over the view.</param>
public sealed record SnapshotOptions(
    string Body,
    DateTime Utc,
    string OutputPath,
    SnapshotView View,
    bool Names,
    bool NoGlobes,
    bool Bench,
    bool Select,
    string? MissionId = null,
    bool WholePath = false,
    (int Width, int Height)? Size = null,
    string? CraftId = null,
    double? BodySize = null,
    double? DistanceKm = null,
    double? FieldOfView = null,
    string? CatalogFolder = null,
    bool About = false,
    string? Show = null,
    double? Telescope = null,
    bool Stars = false,
    bool Constellations = false)
{
    public const string Switch = "--snapshot";

    public const string Usage =
        "Usage: SolarSystem3D.exe --snapshot <body> <utcIso> <out.png> [--from-earth | --from-sun] [--names] [--no-globes] [--bench] [--select] " +
        "[--mission <id> [--whole-path] [--craft <id>]] [--size <width>x<height>] [--body-size <1 to 1000>] " +
        "[--distance <km>] [--field-of-view <1 to 120 degrees>] [--catalog <folder>] [--about] [--show <sun-eclipse | moon-eclipse | planet>] [--telescope <1 to 2500>] [--stars | --constellations]";

    /// <summary>The window does not get smaller than this.</summary>
    private const int MinWidth = 1000, MinHeight = 640;
    private const int MaxSide = 10_000;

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
        bool names = false, about = false, noGlobes = false, bench = false, select = false, wholePath = false, stars = false, constellations = false;
        string? mission = null, craft = null;
        (int, int)? size = null;
        double? bodySize = null, distance = null, wide = null;
        string? catalog = null, show = null;
        double? telescope = null;
        for (int k = 4; k < args.Count; k++)
        {
            string flag = args[k];
            string Value() => k + 1 < args.Count && !args[k + 1].StartsWith("--", StringComparison.Ordinal)
                ? args[++k]
                : throw new FormatException($"{flag} needs a value after it. {Usage}");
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
                case "--about": about = true; break;
                case "--stars": stars = true; break;
                case "--constellations": stars = constellations = true; break;
                case "--no-globes": noGlobes = true; break;
                case "--bench": bench = true; break;
                case "--select": select = true; break;
                case "--mission": mission = ReadMission(Value()); break;
                case "--whole-path": wholePath = true; break;
                case "--size": size = ReadSize(Value()); break;
                case "--craft": craft = Value(); break;
                case "--body-size": bodySize = ReadBodySize(Value()); break;
                case "--distance": distance = ReadNumber(flag, Value(), double.Epsilon, 1e12, "a number of km"); break;
                case "--field-of-view": wide = ReadNumber(flag, Value(), 1, 120, "a number of degrees from 1 to 120"); break;
                case "--show": show = Value(); break;
                case "--telescope": telescope = ReadNumber(flag, Value(), 1, 2500, "a number from 1 to 2500"); break;
                case "--catalog": catalog = ReadCatalog(Value()); break;
                default: throw new FormatException($"Unknown option \"{flag}\". {Usage}");
            }
        }
        if (wholePath && mission is null) throw new FormatException($"--whole-path needs --mission. {Usage}");
        if (craft is not null) craft = ReadCraft(mission, craft);
        if (mission is not null && view != SnapshotView.Default)
            throw new FormatException($"--mission has its own view: --from-earth and --from-sun don't go with it. {Usage}");
        if (mission is not null && (distance ?? wide) is not null)
            throw new FormatException($"--mission has its own view: --distance and --field-of-view don't go with it. {Usage}");
        if (show is not null && (mission is not null || view != SnapshotView.Default || (distance ?? wide) is not null))
            throw new FormatException($"--show has its own view: --mission, --from-earth, --from-sun, --distance and --field-of-view don't go with it. {Usage}");
        return new SnapshotOptions(body, utc, output, view, names, noGlobes, bench, select, mission, wholePath, size, craft, bodySize, distance, wide, catalog, about, show, telescope, stars, constellations);
    }

    private static string ReadMission(string id) =>
        MissionCatalog.All.FirstOrDefault(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase))?.Id
        ?? throw new FormatException($"No mission \"{id}\". The missions are {string.Join(", ", MissionCatalog.All.Select(m => m.Id))}. {Usage}");

    private static string ReadCraft(string? missionId, string id)
    {
        var mission = MissionCatalog.All.FirstOrDefault(m => m.Id == missionId) ?? throw new FormatException($"--craft needs --mission. {Usage}");
        return mission.Craft.FirstOrDefault(c => string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase))?.Id
            ?? throw new FormatException($"{mission.Name} has no craft \"{id}\". Its craft are {string.Join(", ", mission.Craft.Select(c => c.Id))}. {Usage}");
    }

    private static double ReadBodySize(string text) =>
        double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double size) && size is >= 1 and <= 1000
            ? size
            : throw new FormatException($"Could not use the body size \"{text}\"; give a number from 1 to 1000, as on the slider. {Usage}");

    private static double ReadNumber(string flag, string text, double from, double to, string what) =>
        double.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out double number) && number >= from && number <= to
            ? number
            : throw new FormatException($"Could not use \"{text}\" for {flag}; give {what}. {Usage}");

    private static string ReadCatalog(string folder) =>
        File.Exists(Path.Combine(folder, Data.CatalogStore.AsteroidsFile)) ? folder : throw new FormatException($"There is no {Data.CatalogStore.AsteroidsFile} in the folder \"{folder}\". {Usage}");

    private static (int, int) ReadSize(string text)
    {
        string[] sides = text.Split('x', 'X');
        if (sides.Length == 2 && int.TryParse(sides[0], NumberStyles.None, CultureInfo.InvariantCulture, out int width) &&
            int.TryParse(sides[1], NumberStyles.None, CultureInfo.InvariantCulture, out int height) &&
            width is >= MinWidth and <= MaxSide && height is >= MinHeight and <= MaxSide) return (width, height);
        throw new FormatException($"Could not use the size \"{text}\"; give it as 1536x816, and at least {MinWidth}x{MinHeight}. {Usage}");
    }
}
