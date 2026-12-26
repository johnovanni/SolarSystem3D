using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Orbits;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Drawing.Dawn;

namespace SolarSystem3D.Drawing;

/// <summary>A small body that the card moves by itself.</summary>
/// <param name="ShownFromJd">It has a dot from this date (TT) until <paramref name="ShownUntilJd"/>.</param>
/// <param name="FarthestAu">It has no dot farther from the Sun than this.</param>
public readonly record struct OrbitDot(KeplerOrbit Orbit, double ShownFromJd = double.NegativeInfinity, double ShownUntilJd = double.PositiveInfinity, double FarthestAu = double.PositiveInfinity);

/// <summary>
/// Dots of one size, in layers of one color each. A layer has either places, or orbits on which the card moves the dots with the frame's date: then nothing has to be sent for a new picture, however many
/// there are. The places and orbits are in km and along the axes of the ecliptic, from the layer's own zero.
/// </summary>
public sealed class DotPainter : IPainter
{
    private const double J2000 = 2451545.0, AuKm = 149_597_870.7;

    [StructLayout(LayoutKind.Sequential)] private struct LayerNumbers { public Vector4 EyeHigh, EyeLow, Color; public int Days; public float Part; public Vector2 Spare; }
    [StructLayout(LayoutKind.Sequential)] private struct OrbitNumbers { public Vector4 ToPerihelion, Sideways, Time; public uint Turns, TurnsADay; public int TurnsADayRest; public uint Spare; }

    private sealed class Layer : IDisposable
    {
        public Vector3d Zero;
        public Rgb Color;
        public double Size;
        public bool Orbits;
        public int Count, Room;
        public required Owned<Dawn.Buffer> Numbers;
        public Owned<Dawn.Buffer>? Data;
        public Owned<BindGroup>? Group;
        public void Forget() { Group?.Dispose(); Data?.Dispose(); (Group, Data, Room) = (null, null, 0); }
        public void Dispose() { Forget(); Numbers.Dispose(); }
    }

    private readonly GraphicsCard _card;
    private readonly SortedDictionary<int, Layer> _layers = [];
    private readonly Owned<RenderPipeline> _place, _orbit;

    public DotPainter(GraphicsCard card)
    {
        _card = card;
        using var shader = card.MakeShader("common", "dots");
        _place = card.MakePipeline(shader, "place", "fragment", over: true, CompareFunction.Greater, writesDepth: false);
        _orbit = card.MakePipeline(shader, "orbit", "fragment", over: true, CompareFunction.Greater, writesDepth: false);
    }

    /// <summary>Whether the card can move a body: on a closed orbit that does not turn itself and is not too long. The others need their places from Core.</summary>
    public static bool CanMove(KeplerOrbit orbit) => orbit is { IsClosed: true, Eccentricity: <= 0.97, NodeRate: 0, ApsisRate: 0 };

    public void SetOrbits(int id, IReadOnlyList<OrbitDot> orbits, Rgb color, double size)
    {
        var numbers = new OrbitNumbers[orbits.Count];
        foreach (var o in orbits) if (!CanMove(o.Orbit)) throw new ArgumentException("The card cannot move a body on this orbit.", nameof(orbits)); // not in Parallel.For, which would wrap it
        Parallel.For(0, numbers.Length, k => numbers[k] = Of(orbits[k]));
        Set<OrbitNumbers>(id, numbers, true, color, size);
    }

    private static OrbitNumbers Of(OrbitDot dot)
    {
        var o = dot.Orbit;
        double a = o.SemiMajorAxis * AuKm, e = o.Eccentricity;
        // The directions are Core's own, as in KeplerOrbit.PositionAt.
        var turn = o.Frame * Conic.OrbitRotation(o.Inclination, o.AscendingNode, o.ArgPeriapsis);
        double aDay = o.MeanMotion / Math.Tau, at = o.MeanAnomalyAtEpoch / Math.Tau + aDay * (J2000 - o.Epoch);
        double parts = (aDay - Math.Floor(aDay)) * 4294967296.0, whole = Math.Round(parts);
        return new()
        {
            ToPerihelion = ViewCamera.To4(turn * new Vector3d(a, 0, 0), 1 - e), Sideways = ViewCamera.To4(turn * new Vector3d(0, a * Math.Sqrt((1 - e) * (1 + e)), 0), dot.FarthestAu * AuKm),
            Time = new((float)(dot.ShownFromJd - J2000), (float)(dot.ShownUntilJd - J2000), (float)aDay, (float)e),
            Turns = (uint)(long)((at - Math.Floor(at)) * 4294967296.0), TurnsADay = (uint)(long)whole, TurnsADayRest = (int)Math.Clamp((parts - whole) * 4294967296.0, int.MinValue, int.MaxValue),
        };
    }

    public void SetPlaces(int id, IReadOnlyList<Vector3d> km, Rgb color, double size)
    {
        var numbers = new (Vector4, Vector4)[km.Count];
        for (int k = 0; k < numbers.Length; k++) numbers[k] = Frame.Split(km[k]);
        Set<(Vector4, Vector4)>(id, numbers, false, color, size);
    }

    /// <summary>Another color or size for a layer that is there.</summary>
    public void Style(int id, Rgb color, double size) { if (_layers.TryGetValue(id, out var layer)) (layer.Color, layer.Size) = (color, size); }

    /// <summary>Where the layer's zero is, from the body in the middle. It is there itself if nothing is said.</summary>
    public void Place(int id, Vector3d zeroKm) { if (_layers.TryGetValue(id, out var layer)) layer.Zero = zeroKm; }

    public void Remove(int id) { if (_layers.Remove(id, out var layer)) layer.Dispose(); }

    private void Set<T>(int id, ReadOnlySpan<T> numbers, bool orbits, Rgb color, double size) where T : unmanaged
    {
        if (!_layers.TryGetValue(id, out var layer))
            _layers[id] = layer = new() { Numbers = _card.MakeBuffer((ulong)Marshal.SizeOf<LayerNumbers>(), BufferUsage.Uniform) };
        (layer.Color, layer.Size, layer.Count) = (color, size, numbers.Length);
        if (numbers.Length == 0) return;
        if (layer.Orbits != orbits || layer.Room < numbers.Length)
        {
            layer.Forget();
            layer.Orbits = orbits;
            layer.Room = numbers.Length + numbers.Length / 4;
            layer.Data = _card.MakeBuffer((ulong)layer.Room * (ulong)Unsafe.SizeOf<T>(), BufferUsage.Storage);
            layer.Group = _card.MakeGroup(orbits ? _orbit : _place, (0, _card.Scene), (1, layer.Numbers), (orbits ? 3u : 2u, layer.Data));
        }
        _card.Write(layer.Data!, numbers);
    }

    public void Draw(Frame frame)
    {
        double since = frame.JdTT - J2000, days = Math.Floor(since);
        foreach (var layer in _layers.Values)
        {
            if (layer.Count == 0) continue;
            var (high, low) = Frame.Split(frame.Camera.EyeKm - layer.Zero);
            LayerNumbers numbers = new() { EyeHigh = high, EyeLow = low, Color = new(layer.Color.R / 255f, layer.Color.G / 255f, layer.Color.B / 255f, (float)layer.Size), Days = (int)days, Part = (float)(since - days) };
            _card.Write(layer.Numbers, new ReadOnlySpan<LayerNumbers>(in numbers));
            frame.Paint(layer.Orbits ? _orbit : _place, layer.Group!, 6, layer.Count);
        }
    }

    public void Dispose()
    {
        foreach (var layer in _layers.Values) layer.Dispose();
        _layers.Clear();
        _place.Dispose();
        _orbit.Dispose();
    }
}
