using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// Reads the description of a mission from its file, Data/Embedded/Missions/Descriptions/(id).json. The README.md there says what each field means. Nothing is guessed: a field that is misspelled,
/// missing or there twice, a date or a length of time that cannot be read, or a craft that the mission has not, stops the reading with an <see cref="InvalidDataException"/> that says where.
/// </summary>
internal static partial class MissionFile
{
    private static readonly string[] Dates = ["yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm:ss.FFF"];

    /// <param name="json">What is in the file.</param>
    /// <param name="id">The name of the file without ".json": the mission's id.</param>
    public static Mission Read(string json, string id)
    {
        try
        {
            return ToMission(JsonSerializer.Deserialize(json, Json.Default.MissionJson) ?? throw new FormatException("It is empty."), id);
        }
        catch (Exception e) when (e is JsonException or FormatException)
        {
            throw new InvalidDataException($"{id}.json: {e.Message}", e);
        }
    }

    private static Mission ToMission(MissionJson m, string id)
    {
        if (m.Id != id) throw new FormatException($"Its id is \"{m.Id}\".");
        if (m.Craft.Length == 0) throw new FormatException("It has no craft.");
        if (m.Events.Length == 0) throw new FormatException("It has no events.");
        if (m.Craft.GroupBy(c => c.Id).FirstOrDefault(g => g.Count() > 1) is { } twice) throw new FormatException($"Two craft have the id \"{twice.Key}\".");
        string? Known(string? craftId) => craftId is null || m.Craft.Any(c => c.Id == craftId) ? craftId : throw new FormatException($"It has no craft \"{craftId}\".");

        var craft = m.Craft.Select(c => new MissionCraft(c.Id, c.Name, c.Path)
        {
            InSentence = c.InSentence ?? c.Name, InTimeline = c.InTimeline ?? c.Name, Landing = c.Landing is { } site ? ToSite(site) : null,
            Source = c.Source, AccuracyNote = c.AccuracyNote, AccuracyOf = ByLabel(c.Accuracy), AccuracyWhere = c.AccuracyWhere, NameOf = ByLabel(c.PathNames),
            EndUtc = c.End is { } end ? Utc(end) : MissionPace.PathEnd, EndNote = c.EndNote, GapNote = c.GapNote, CarriedById = Known(c.CarriedBy), DocksWithId = Known(c.DocksWith),
        }).ToArray();
        var events = m.Events.Select(e => ToEvent(e) with { CraftId = Known(e.Craft) }).ToArray();
        for (int k = 1; k < events.Length; k++)
            if (events[k].Utc < events[k - 1].Utc) throw new FormatException($"The event \"{events[k].Name}\" is before the one that stands above it.");

        var main = craft[0];
        var mission = new Mission(m.Id, m.Name, m.Group, m.Operator, Utc(m.Launch), main.NaifId, Array.AsReadOnly(events))
        {
            SearchWords = m.SearchWords, Landing = main.Landing, Source = main.Source, AccuracyNote = main.AccuracyNote, AccuracyOf = main.AccuracyOf, AccuracyWhere = main.AccuracyWhere,
            EndUtc = m.End is { } last ? Utc(last) : main.EndUtc,
        };
        // A mission whose one craft is what the mission itself says makes that craft when asked, also after "with" (Mission.Craft).
        return craft.Length == 1 && mission.Main == main ? mission : mission with { Craft = Array.AsReadOnly(craft) };
    }

    private static MissionEvent ToEvent(EventJson e)
    {
        var utc = Utc(e.Utc);
        return new(e.Name, utc.ToString("MMMM d, yyyy 'UTC'", CultureInfo.InvariantCulture), utc, e.Message, e.SlowEitherSide is { } slow ? Span(slow) : TimeSpan.Zero, e.SlowedFor, e.Body);
    }

    private static LandingSite ToSite(SiteJson s)
    {
        // A map of Earth does not count latitude from Earth's center, and the difference is up to 21 km: so the file must say which it is.
        if (s.Body == GroundFacts.EarthId ? s.MapLatitude is null || s.Latitude is not null : s.Latitude is null || s.MapLatitude is not null)
            throw new FormatException("A landing on Earth gives mapLatitude, and one on any other body gives latitude.");
        double latitude = s.MapLatitude ?? s.Latitude!.Value;
        if (Math.Abs(latitude) > 90) throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"There is no latitude {latitude}."));
        if (s.EastLongitude is < -180 or > 360) throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"There is no longitude {s.EastLongitude}."));
        if (s.BodyFixedKm is { Length: not 3 }) throw new FormatException("bodyFixedKm is not three numbers.");
        return new(s.Body, s.MapLatitude is { } map ? LandingSite.FromMapLatitude(map) : latitude, s.EastLongitude, Utc(s.Touchdown), s.Place)
        {
            MapLatitudeDeg = s.MapLatitude, ShownDecimals = s.Decimals, HasGround = s.HasGround, IsPublished = s.IsPublished, IsPlaceKnown = s.IsPlaceKnown, IsAtSea = s.IsAtSea, PlaceWord = s.PlaceWord, PlaceNote = s.PlaceNote,
            BodyFixedKm = s.BodyFixedKm is [var x, var y, var z] ? new(x, y, z) : null,
        };
    }

    private static DateTime Utc(string date) =>
        DateTime.TryParseExact(date, Dates, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var utc) ? utc
            : throw new FormatException($"\"{date}\" is not a date such as 1969-07-20 20:17:40.");

    /// <summary>A length of time as a person writes it: "20 minutes", "1 hour", "1.5 days".</summary>
    private static TimeSpan Span(string text) =>
        text.Split(' ') is [var number, var unit] && double.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double n) && n > 0
            ? unit switch
            {
                "minute" or "minutes" => TimeSpan.FromMinutes(n),
                "hour" or "hours" => TimeSpan.FromHours(n),
                "day" or "days" => TimeSpan.FromDays(n),
                _ => throw NotASpan(text),
            }
            : throw NotASpan(text);

    private static FormatException NotASpan(string text) => new($"\"{text}\" is not a length of time such as 6 hours.");

    /// <summary>The labels are written as in <see cref="PathLabel"/>, with a small first letter.</summary>
    private static IReadOnlyDictionary<PathLabel, string>? ByLabel(Dictionary<string, string>? texts) => texts?.ToDictionary(
        t => Enum.GetValues<PathLabel>().Where(l => JsonNamingPolicy.CamelCase.ConvertName(l.ToString()) == t.Key).Cast<PathLabel?>().FirstOrDefault()
             ?? throw new FormatException($"\"{t.Key}\" is not a label of a path."), t => t.Value);

    // What may stand in a file. A "note" is for whoever reads the file: where the facts are from. The app does not show it.
    internal sealed record MissionJson(string Id, string Name, string Group, string Operator, string Launch, CraftJson[] Craft, EventJson[] Events, string? End = null, string SearchWords = "", string? Note = null);

    internal sealed record CraftJson(
        string Id, string Name, int Path, string Source, string? InSentence = null, string? InTimeline = null, string? AccuracyNote = null, Dictionary<string, string>? Accuracy = null,
        AccuracyWhere? AccuracyWhere = null, Dictionary<string, string>? PathNames = null, string? End = null, string? EndNote = null, string? GapNote = null, string? CarriedBy = null,
        string? DocksWith = null, SiteJson? Landing = null, string? Note = null);

    internal sealed record SiteJson(
        string Body, double EastLongitude, string Touchdown, string Place, double? Latitude = null, double? MapLatitude = null, int Decimals = 2, bool HasGround = true, bool IsPublished = true, bool IsPlaceKnown = true,
        bool IsAtSea = false, string? PlaceWord = null, string? PlaceNote = null, double[]? BodyFixedKm = null, string? Note = null);

    internal sealed record EventJson(
        string Name, string Utc, string Message, string? SlowEitherSide = null, string? SlowedFor = null, string? Body = null, string? Craft = null, string? Note = null);

    [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
    [JsonSerializable(typeof(MissionJson))]
    private sealed partial class Json : JsonSerializerContext;
}
