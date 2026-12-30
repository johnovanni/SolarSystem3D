using System.Security.Cryptography;

namespace SolarSystem3D.Core.Rings;

/// <summary>
/// How opaque Saturn's rings are at each distance from the planet, from a star that Cassini watched shine through them, in Data/Embedded/Rings/rings.bin.
/// tools/rings/build_rings.py makes it and describes its format. The sources are in Data/Embedded/Rings/RINGS-CREDITS.md.
/// </summary>
public sealed class SaturnProfile
{
    private const string Resource = "SolarSystem3D.Core.Data.Embedded.Rings.rings.bin";
    private const int HeadBytes = 28, ChecksumBytes = 32;

    private static readonly Lazy<SaturnProfile> LazyDefault = new(() =>
    {
        using var stream = typeof(SaturnProfile).Assembly.GetManifestResourceStream(Resource) ?? throw new InvalidDataException("rings.bin is not built in.");
        return Load(stream);
    });

    private readonly float[] _tau;

    private SaturnProfile(float[] tau, double innerKm, double stepKm) => (_tau, InnerKm, StepKm) = (tau, innerKm, stepKm);

    /// <summary>The profile built into the app, loaded on first use.</summary>
    public static SaturnProfile Default => LazyDefault.Value;

    public double InnerKm { get; }
    public double StepKm { get; }
    public double OuterKm => InnerKm + StepKm * (_tau.Length - 1);

    /// <summary>The optical depths, from <see cref="InnerKm"/> on, every <see cref="StepKm"/>.</summary>
    public ReadOnlySpan<float> Taus => _tau;

    /// <summary>The optical depth, seen straight down, at a distance from Saturn's center; 0 where there is no ring.</summary>
    public double TauAt(double radiusKm)
    {
        double at = (radiusKm - InnerKm) / StepKm;
        if (!(at >= 0 && at <= _tau.Length - 1)) return 0;
        int k = Math.Min((int)at, _tau.Length - 2);
        return _tau[k] + (_tau[k + 1] - _tau[k]) * (at - k);
    }

    /// <summary>Reads a profile. Throws <see cref="InvalidDataException"/> if it is damaged.</summary>
    public static SaturnProfile Load(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        byte[] all = memory.ToArray();
        if (all.Length < HeadBytes + ChecksumBytes || !all.AsSpan(0, 8).SequenceEqual("SS3DRNG1"u8)) throw new InvalidDataException("rings.bin is not a profile of rings.");
        int length = all.Length - ChecksumBytes;
        if (!SHA256.HashData(all.AsSpan(0, length)).AsSpan().SequenceEqual(all.AsSpan(length))) throw new InvalidDataException("rings.bin is damaged: its checksum does not match.");
        using var reader = new BinaryReader(new MemoryStream(all, 8, length - 8)); // always little-endian, like the file
        int count = reader.ReadInt32();
        double inner = reader.ReadDouble(), step = reader.ReadDouble();
        if (count < 2 || length != HeadBytes + 4L * count || !(step > 0)) throw new InvalidDataException("rings.bin has the wrong length.");
        var tau = new float[count];
        for (int k = 0; k < count; k++) tau[k] = reader.ReadSingle();
        return new SaturnProfile(tau, inner, step);
    }
}
