using System.Globalization;
using System.Security.Cryptography;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// The paths of the spacecraft, and of the moons they passed, from NASA's files and JPL Horizons. The data file is made by
/// tools/missions/build_paths.py, which also describes its format. Its sources are in Data/Embedded/Missions/CREDITS.md.
/// </summary>
public sealed class PathData
{
    private const string FileName = "voyager.paths";
    private const int ChecksumBytes = 32, MaxDegree = 50;

    private static readonly Lazy<PathData> LazyDefault = new(() =>
    {
        var assembly = typeof(PathData).Assembly;
        string? resource = assembly.GetManifestResourceNames().SingleOrDefault(n => n.EndsWith("." + FileName, StringComparison.Ordinal));
        using var stream = resource is null ? null : assembly.GetManifestResourceStream(resource);
        return Load(stream ?? throw new InvalidDataException($"{FileName} is missing from SolarSystem3D.Core."), FileName);
    });

    private readonly Dictionary<int, PathTrack> _tracks;

    private PathData(Dictionary<int, PathTrack> tracks) => _tracks = tracks;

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
        return new PathData(tracks);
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
