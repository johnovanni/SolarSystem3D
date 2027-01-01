namespace SolarSystem3D.Core.Missions;

/// <summary>
/// The missions the app knows. Each is described in a file of its own, Data/Embedded/Missions/Descriptions/(id).json: its README.md says what is in one, and how a mission is added.
/// The sources are in the *-CREDITS.md files of Data/Embedded/Missions, each page opened and listed there.
/// </summary>
public static class MissionCatalog
{
    private const string Folder = "Missions/", Extension = ".json", Order = Folder + "missions.txt";

    /// <summary>In the order of the file missions.txt.</summary>
    public static IReadOnlyList<Mission> All { get; } = Array.AsReadOnly(ReadAll());

    private static Mission[] ReadAll()
    {
        string[] ids = Text(Order).Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] != '#').ToArray();
        string[] files = typeof(MissionCatalog).Assembly.GetManifestResourceNames().Where(n => n.StartsWith(Folder, StringComparison.Ordinal) && n.EndsWith(Extension, StringComparison.Ordinal))
            .Select(n => n[Folder.Length..^Extension.Length]).ToArray();
        // A file that is not in the list would never be seen, and nobody would know why.
        if (ids.Except(files).Concat(files.Except(ids)).FirstOrDefault() is { } alone) throw new InvalidDataException($"{alone} is not both in missions.txt and a file, {alone}{Extension}.");
        return ids.Select(id => MissionFile.Read(Text(Folder + id + Extension), id)).ToArray();
    }

    private static string Text(string name)
    {
        using var stream = typeof(MissionCatalog).Assembly.GetManifestResourceStream(name) ?? throw new InvalidDataException($"{name} is not built into SolarSystem3D.Core.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>
    /// The missions with this text in their name, group, operator, search words (rover, lander, helicopter), in the name or landing place of one of their
    /// craft (Huygens, Gale Crater, Adiri), or in the name of one of their events, ignoring case: "mars" finds the nine Mars missions and "china"
    /// Tianwen-1. All of them for no text.
    /// </summary>
    public static IReadOnlyList<Mission> Search(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        text = text.Trim();
        bool Has(string? name) => name is not null && name.Contains(text, StringComparison.OrdinalIgnoreCase);
        return All.Where(m => Has(m.Name) || Has(m.Group) || Has(m.Operator) || Has(m.SearchWords)
                              || m.Craft.Any(c => Has(c.Name) || Has(c.Landing?.Place)) || m.Events.Any(e => Has(e.Name))).ToArray();
    }
}
