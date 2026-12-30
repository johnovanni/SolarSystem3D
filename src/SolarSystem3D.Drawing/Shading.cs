using System.Numerics;
using System.Runtime.InteropServices;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Rings;
using SolarSystem3D.Drawing.Dawn;

namespace SolarSystem3D.Drawing;

/// <summary>A body that stands before the Sun for some place on another one.</summary>
/// <param name="Km">Where it is, in true km from the middle of the other, along the axes of the picture.</param>
/// <param name="RadiusKm">Of its equator.</param>
/// <param name="Pole">The way to its pole, of length 1.</param>
/// <param name="PolarRatio">The radius at its poles divided by that of its equator.</param>
/// <param name="Rest">The light, as parts of full sunlight in red, green and blue, that still comes where it covers all of the Sun. Null: none.</param>
public sealed record Shade(Vector3d Km, double RadiusKm, Vector3d Pole, double PolarRatio, (double Red, double Green, double Blue)? Rest = null);

/// <summary>What takes the sunlight from places on a body. All lengths are the true ones, however large the body is drawn, so the shadows are where they are on its ground.</summary>
/// <param name="RadiusKm">The true radius of the body's equator.</param>
/// <param name="SunKm">Where the Sun is, in true km from the body's middle.</param>
/// <param name="SunRadiusKm">How large the Sun is: that makes the edges of the shadows soft.</param>
public sealed record Shading(double RadiusKm, Vector3d SunKm, double SunRadiusKm, IReadOnlyList<Shade> Shades)
{
    /// <summary>Rings about the body, in the plane of its equator, that throw their shadow on it. For globes only.</summary>
    public Rings? Rings { get; init; }
}

/// <summary>Gathers the numbers of shade.wgsl for all bodies of a picture, and keeps them on the card.</summary>
internal sealed class ShadesOnCard(GraphicsCard card) : IDisposable
{
    [StructLayout(LayoutKind.Sequential)] private struct ShadeNumbers { public Vector4 At, Pole, Rest; }

    private readonly List<ShadeNumbers> _shades = [];
    private Owned<Dawn.Buffer>? _data;
    private int _room;

    public Owned<Dawn.Buffer> Data => _data!;

    public void Begin() => _shades.Clear();

    /// <summary>Adds what throws shadows on one body.</summary>
    /// <param name="own">From the axes of the picture to the body's own.</param>
    /// <returns>The number of the first shade and how many there are, and where the Sun is, as shade.wgsl wants them.</returns>
    public (int First, int Count, Vector4 Sun) Add(Shading? shading, Func<Vector3d, Vector3d> own)
    {
        if (shading is null) return default;
        int first = _shades.Count;
        double one = 1 / shading.RadiusKm;
        foreach (var s in shading.Shades)
            _shades.Add(new()
            {
                At = ViewCamera.To4(own(s.Km) * one, s.RadiusKm * one), Pole = ViewCamera.To4(own(s.Pole), 1 / s.PolarRatio - 1),
                Rest = s.Rest is var (r, g, b) ? new((float)r, (float)g, (float)b, 0) : default,
            });
        return (first, shading.Shades.Count, ViewCamera.To4(own(shading.SunKm) * one, shading.SunRadiusKm * one));
    }

    /// <summary>Sends them.</summary>
    /// <returns>True if they have a new place on the card: then all groups that have the old one are of no use.</returns>
    public bool Send()
    {
        bool moved = _data is null || _shades.Count > _room;
        if (moved)
        {
            _data?.Dispose();
            _room = Math.Max(_shades.Count * 2, 16);
            _data = card.MakeBuffer((ulong)_room * (ulong)Marshal.SizeOf<ShadeNumbers>(), BufferUsage.Storage);
        }
        if (_shades.Count > 0) card.Write<ShadeNumbers>(_data!, CollectionsMarshal.AsSpan(_shades));
        return moved;
    }

    public void Dispose() => _data?.Dispose();
}

/// <summary>How much of the sunlight the rings keep from the planet's ground: the numbers of <c>ringed</c> in globe.wgsl.</summary>
internal sealed class RingShadeOnCard(GraphicsCard card) : IDisposable
{
    private readonly List<float> _numbers = [];
    private Owned<Dawn.Buffer>? _data;
    private int _room;
    private (SaturnProfile Profile, double SinSun)? _sumsFor;
    private float[] _sums = [];

    public Owned<Dawn.Buffer> Data => _data!;
    /// <summary>How often a measured profile was summed up, for the tests.</summary>
    internal int SumsMade { get; private set; }

    public void Begin() => _numbers.Clear();

    /// <param name="own">From the axes of the picture to those of the planet, whose z is its pole.</param>
    /// <returns>Where the numbers of this planet begin, or -1 if its rings throw no shadow: those of dust alone do not, nor any that the Sun shines on from the edge.</returns>
    public int Add(Shading? shading, Func<Vector3d, Vector3d> own)
    {
        if (shading?.Rings is not { System.Look: not RingLook.Brightened, Part: > 0 } rings) return -1;
        double sin = Math.Abs(own(shading.SunKm).Normalized().Z);
        if (sin < 1e-5) return -1;
        int first = _numbers.Count;
        float[] sums = rings.System.Profile is { } profile ? SumsOf(profile, sin) : [];
        var narrow = rings.System.Narrow;
        _numbers.AddRange([(float)(rings.System.Profile?.InnerKm ?? 0), (float)(rings.System.Profile?.StepKm ?? 1), sums.Length, narrow.Count, (float)shading.RadiusKm, (float)rings.Part]);
        foreach (var n in narrow)
        {
            var (s, c) = Math.SinCos(n.PeriapsisDegAt(rings.JdTT) * Frames.Deg);
            var nearest = own(rings.Turn * new Vector3d(c, s, 0));
            _numbers.AddRange([(float)n.SemiMajorKm, (float)n.Eccentricity, (float)n.MinWidthKm, (float)n.MaxWidthKm, (float)nearest.X, (float)nearest.Y, (float)(1 - Math.Exp(-n.Tau / sin)), 0]);
        }
        _numbers.AddRange(sums);
        return first;
    }

    /// <summary>For each step of the profile, how much is kept from there inward, so that the mean over any width is one subtraction. The Sun moves slowly over the rings: see <see cref="RingPainter"/>.</summary>
    private float[] SumsOf(SaturnProfile profile, double sin)
    {
        if (_sumsFor is var (p, s) && p == profile && Math.Abs(s - sin) <= 2e-3 * sin) return _sums;
        _sumsFor = (profile, sin);
        SumsMade++;
        _sums = new float[profile.Taus.Length];
        double sum = 0, before = 0;
        for (int k = 0; k < _sums.Length; k++)
        {
            double kept = 1 - Math.Exp(-Math.Max(profile.Taus[k], 0) / sin);
            if (k > 0) sum += (before + kept) / 2;
            (_sums[k], before) = ((float)sum, kept);
        }
        return _sums;
    }

    /// <inheritdoc cref="ShadesOnCard.Send"/>
    public bool Send()
    {
        bool moved = _data is null || _numbers.Count > _room;
        if (moved)
        {
            _data?.Dispose();
            _room = Math.Max(_numbers.Count * 5 / 4, 64);
            _data = card.MakeBuffer((ulong)_room * 4, BufferUsage.Storage);
        }
        if (_numbers.Count > 0) card.Write<float>(_data!, CollectionsMarshal.AsSpan(_numbers));
        return moved;
    }

    public void Dispose() => _data?.Dispose();
}
