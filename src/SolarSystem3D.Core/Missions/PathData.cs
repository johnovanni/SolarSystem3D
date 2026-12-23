using System.Globalization;
using System.Security.Cryptography;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// The paths of the spacecraft, and of the moons they passed, from NASA's files and JPL Horizons. The data files are made by
/// tools/missions/build_paths.py (voyager.paths, which also describes the format), build_mars_paths.py (mars.paths), build_cassini_paths.py
/// (cassini.paths), build_pioneer_paths.py (pioneer.paths), build_newhorizons_paths.py (newhorizons.paths), build_galileo_paths.py (galileo.paths), build_juno_paths.py (juno.paths) build_near_paths.py (near.paths), build_rosetta_paths.py (rosetta.paths) build_hayabusa2_paths.py (hayabusa2.paths) build_osirisrex_paths.py (osirisrex.paths) and build_dawn_paths.py (dawn.paths) and build_inner_paths.py (mariner2.paths and the other missions to Mercury and Venus) and build_early_paths.py (mariner4.paths). Their
/// sources are in Data/Embedded/Missions/CREDITS.md, MARS-CREDITS.md, CASSINI-CREDITS.md, PIONEER-CREDITS.md, NEWHORIZONS-CREDITS.md, GALILEO-CREDITS.md, JUNO-CREDITS.md and NEAR-CREDITS.md.
/// Every embedded <c>*.paths</c> file is read. A spacecraft's track is in one file only; a moon's may come from several, for flybys on different dates.
/// </summary>
public sealed class PathData
{
    private const string Extension = ".paths";
    private const int ChecksumBytes = 32, MaxDegree = 50;

    private static readonly Lazy<PathData> LazyDefault = new(() =>
    {
        var assembly = typeof(PathData).Assembly;
        var files = new List<(string Name, PathData Data)>();
        foreach (string resource in assembly.GetManifestResourceNames().Where(n => n.EndsWith(Extension, StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            using var stream = assembly.GetManifestResourceStream(resource)!;
            string name = resource[(resource.LastIndexOf('.', resource.Length - Extension.Length - 1) + 1)..];
            files.Add((name, Load(stream, name)));
        }
        return files.Count > 0 ? Join(files.ToArray()) : throw new InvalidDataException("No .paths file is built into SolarSystem3D.Core.");
    });

    private readonly Dictionary<int, PathTrack> _tracks;
    private readonly Dictionary<int, string> _files;

    private PathData(Dictionary<int, PathTrack> tracks, string file) : this(tracks, tracks.Keys.ToDictionary(id => id, _ => file)) { }

    private PathData(Dictionary<int, PathTrack> tracks, Dictionary<int, string> files) => (_tracks, _files) = (tracks, files);

    /// <summary>
    /// All the tracks of several files together. A moon's track (a positive id) may be in several files when their dates do not overlap: the
    /// pieces join in date order, and the time between them is a gap. Throws <see cref="InvalidDataException"/> naming both files if two have
    /// the same spacecraft (a negative id), or the same moon on the same dates.
    /// </summary>
    public static PathData Join(params (string Name, PathData Data)[] files)
    {
        ArgumentNullException.ThrowIfNull(files);
        var tracks = new Dictionary<int, PathTrack>();
        var origin = new Dictionary<int, string>();
        foreach (var (name, data) in files)
            foreach (var (id, track) in data._tracks)
            {
                if (tracks.TryAdd(id, track))
                {
                    origin[id] = name;
                    continue;
                }
                if (id < 0) throw new InvalidDataException($"Track {id} is in both {origin[id]} and {name}.");
                var pieces = tracks[id].Pieces.Concat(track.Pieces).OrderBy(p => p.Start).ToArray();
                if (pieces.Zip(pieces.Skip(1)).Any(p => p.First.End > p.Second.Start))
                    throw new InvalidDataException($"Track {id} is in both {origin[id]} and {name}, on the same dates.");
                tracks[id] = new PathTrack(pieces);
                origin[id] = $"{origin[id]} and {name}";
            }
        return new PathData(tracks, origin);
    }

    /// <summary>The data built into the app, loaded on first use.</summary>
    public static PathData Default => LazyDefault.Value;

    public bool Contains(int naifId) => _tracks.ContainsKey(naifId);

    /// <summary>The path of a spacecraft (-31 is Voyager 1, -32 Voyager 2) or of a moon they passed (501 is Io).</summary>
    public PathTrack Track(int naifId) =>
        _tracks.TryGetValue(naifId, out var track) ? track : throw new ArgumentException($"No path for {naifId}.", nameof(naifId));

    /// <summary>Reads a path file. Throws <see cref="InvalidDataException"/> naming <paramref name="name"/> if it is damaged.</summary>
    public static PathData Load(Stream stream, string name)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        byte[] all = memory.ToArray();

        if (all.Length < 12 + ChecksumBytes || !all.AsSpan(0, 8).SequenceEqual("SS3DPTH1"u8))
            throw new InvalidDataException($"{name} is not a path file.");
        int length = all.Length - ChecksumBytes;
        if (!SHA256.HashData(all.AsSpan(0, length)).AsSpan().SequenceEqual(all.AsSpan(length)))
            throw new InvalidDataException($"{name} is damaged: its checksum does not match.");

        using var reader = new BinaryReader(new MemoryStream(all, 8, length - 8)); // always little-endian, like the file
        var tracks = new Dictionary<int, PathTrack>();
        try
        {
            for (int left = reader.ReadInt32(); left > 0; left--)
            {
                int id = reader.ReadInt32(), count = reader.ReadInt32();
                var pieces = new List<PathTrack.Piece>();
                for (int k = 0; k < count; k++) pieces.Add(ReadPiece(reader, name));
                if (pieces.Count == 0 || pieces.Any(p => !(p.Start < p.End)) || pieces.Zip(pieces.Skip(1)).Any(p => p.First.End > p.Second.Start))
                    throw new InvalidDataException($"{name}: the dates of track {id} are out of order.");
                if (pieces.Any(p => !Enum.IsDefined(p.Label)))
                    throw new InvalidDataException($"{name}: track {id} has an unknown label.");
                if (!tracks.TryAdd(id, new PathTrack(pieces.ToArray())))
                    throw new InvalidDataException($"{name} has track {id} twice.");
            }
        }
        catch (EndOfStreamException e)
        {
            throw new InvalidDataException($"{name} has the wrong length.", e);
        }
        if (reader.BaseStream.Position != reader.BaseStream.Length) throw new InvalidDataException($"{name} has the wrong length.");
        return new PathData(tracks, name);
    }

    private static PathTrack.Piece ReadPiece(BinaryReader reader, string name)
    {
        double start = reader.ReadDouble(), end = reader.ReadDouble();
        string center = reader.ReadInt32().ToString(CultureInfo.InvariantCulture);
        var label = (PathLabel)reader.ReadInt32();
        int degree = reader.ReadInt32();
        if (degree is < 0 or > MaxDegree) throw new InvalidDataException($"{name} has a piece of degree {degree}.");
        var km = new double[3 * (degree + 1)];
        for (int c = 0; c < km.Length; c++) km[c] = reader.ReadDouble();
        return new PathTrack.Piece(start, end, label, center, km);
    }
}
