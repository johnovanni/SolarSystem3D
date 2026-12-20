using System.Security.Cryptography;
using AstroCore.Astronomy;

namespace SolarSystem3D.Core.SmallWorlds;

/// <summary>
/// The measured shapes, and the tables of spins that changed, in Data/Embedded/Shapes/shapes.bin. tools/shapes/build_shapes.py makes it and describes its
/// format. The sources are in Data/Embedded/Shapes/SHAPES-CREDITS.md.
/// </summary>
public sealed class ShapeData
{
    private const string Resource = "SolarSystem3D.Core.Data.Embedded.Shapes.shapes.bin";
    private const int ChecksumBytes = 32;
    private const double Whole = 32767;

    private static readonly Lazy<ShapeData> LazyDefault = new(() =>
    {
        using var stream = typeof(ShapeData).Assembly.GetManifestResourceStream(Resource) ?? throw new InvalidDataException("shapes.bin is not built into SolarSystem3D.Core.");
        return Load(stream);
    });

    private ShapeData(Dictionary<int, BodyShape> shapes, Dictionary<int, TabledSpin> spins) => (Shapes, Spins) = (shapes, spins);

    /// <summary>The data built into the app, loaded on first use.</summary>
    public static ShapeData Default => LazyDefault.Value;

    /// <summary>By the world's id in JPL's catalogs.</summary>
    public IReadOnlyDictionary<int, BodyShape> Shapes { get; }

    public IReadOnlyDictionary<int, TabledSpin> Spins { get; }

    /// <summary>Reads a shapes file. Throws <see cref="InvalidDataException"/> if it is damaged.</summary>
    public static ShapeData Load(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        byte[] all = memory.ToArray();
        if (all.Length < 12 + ChecksumBytes || !all.AsSpan(0, 8).SequenceEqual("SS3DSHP1"u8)) throw new InvalidDataException("shapes.bin is not a file of shapes.");
        int length = all.Length - ChecksumBytes;
        if (!SHA256.HashData(all.AsSpan(0, length)).AsSpan().SequenceEqual(all.AsSpan(length)))
            throw new InvalidDataException("shapes.bin is damaged: its checksum does not match.");

        using var reader = new BinaryReader(new MemoryStream(all, 8, length - 8)); // always little-endian, like the file
        var shapes = new Dictionary<int, BodyShape>();
        var spins = new Dictionary<int, TabledSpin>();
        try
        {
            for (int left = reader.ReadInt32(); left > 0; left--)
            {
                int id = reader.ReadInt32(), corners = reader.ReadInt32(), triangles = reader.ReadInt32();
                double part = reader.ReadDouble() / Whole;
                var km = new Vector3d[corners];
                for (int k = 0; k < corners; k++) km[k] = new Vector3d(reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16()) * part;
                var numbers = new int[3 * triangles];
                for (int k = 0; k < numbers.Length; k++) numbers[k] = reader.ReadUInt16();
                if (numbers.Any(n => n >= corners)) throw new InvalidDataException($"shapes.bin: shape {id} names a corner that it does not have.");
                shapes.Add(id, new BodyShape(km, numbers));
            }
            for (int left = reader.ReadInt32(); left > 0; left--)
            {
                int id = reader.ReadInt32();
                var rows = new (double, double, double, double)[reader.ReadInt32()];
                for (int k = 0; k < rows.Length; k++) rows[k] = (reader.ReadDouble(), reader.ReadDouble(), reader.ReadDouble(), reader.ReadDouble());
                spins.Add(id, new TabledSpin(rows));
            }
        }
        catch (EndOfStreamException e)
        {
            throw new InvalidDataException("shapes.bin has the wrong length.", e);
        }
        if (reader.BaseStream.Position != reader.BaseStream.Length) throw new InvalidDataException("shapes.bin has the wrong length.");
        return new ShapeData(shapes, spins);
    }
}
