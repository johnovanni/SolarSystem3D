using System.Numerics;
using System.Runtime.InteropServices;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Rings;
using SolarSystem3D.Drawing.Dawn;

namespace SolarSystem3D.Drawing;

/// <summary>The rings of one planet.</summary>
/// <param name="Km">The middle of the planet, from the body in the middle of things.</param>
/// <param name="Scale">How many times larger than it is the planet is drawn, and its rings with it.</param>
/// <param name="Turn">From the axes of the rings to those of the picture: x goes to where longitudes are counted from (<see cref="NarrowRing"/>), z to the pole.</param>
/// <param name="EquatorialKm">The true radius of the planet's equator, and <paramref name="PolarRatio"/> that at its poles in parts of it: for its shadow.</param>
/// <param name="JdTT">The date, for rings that are off center and for arcs.</param>
public sealed record Rings(RingSystem System, Vector3d Km, double Scale, Matrix3d Turn, double EquatorialKm, double PolarRatio, double JdTT)
{
    /// <summary>How much of them is there, from 0 to 1, so that they can come in softly.</summary>
    public double Part { get; init; } = 1;
    /// <summary>How wide a line is at least, in dots.</summary>
    public double LineDots { get; init; } = 1;
}

/// <summary>
/// Rings about planets, reckoned dot by dot. What is behind them shines through as much as they let it: paint them after all that hides. Lines and dots that are painted after them are hidden behind
/// their thick parts only.
/// </summary>
public sealed class RingPainter : IPainter
{
    private const int MostBands = 6, MostNarrow = 12, MostArcs = 8, Size = 9 + MostBands + 2 * MostNarrow + MostArcs; // in groups of four numbers
    private const int Heights = 64, TablePieces = 64, Pieces = 96;

    /// <summary>Lines and dots in the plane of the rings lie on them, and are not half in them: for what is behind them the rings are this many dots farther away, and this many km at most.</summary>
    private const double UnderDots = 0.8, UnderKm = 3000;

    private readonly GraphicsCard _card;
    private readonly Owned<RenderPipeline> _paint, _cover;
    private readonly Owned<ComputePipeline> _sumUp, _addPieces;
    private Owned<Dawn.Buffer>? _numbers, _profile, _table;
    private Owned<BindGroup>? _group, _coverGroup, _tableGroup, _addGroup;
    private int _room;
    private Rings[] _rings = [];
    private Vector3d? _light;
    private readonly List<int> _seen = [];
    private (RingSystem System, double SinSun, bool Lit)? _tableFor;
    private SaturnProfile? _profileOf;

    public RingPainter(GraphicsCard card)
    {
        _card = card;
        using var shader = card.MakeShader("common", "rings");
        _paint = card.MakePipeline(shader, "vertex", "fragment", over: true, CompareFunction.Greater, writesDepth: false);
        _cover = card.MakePipeline(shader, "vertex", "covered", over: true, CompareFunction.Greater, writesDepth: true);
        _sumUp = card.MakeComputePipeline(shader, "sumUp");
        _addPieces = card.MakeComputePipeline(shader, "addPieces");
    }

    /// <param name="light">Where the light comes from. With null the rings are dark.</param>
    public void Set(IReadOnlyList<Rings> rings, Vector3d? light)
    {
        foreach (var r in rings)
            if (r.System.Bands.Count > MostBands || r.System.Narrow.Count > MostNarrow || r.System.Arcs.Count > MostArcs) throw new ArgumentException($"{r.System.PlanetId} has more rings than can be drawn.");
        (_rings, _light) = ([.. rings], light);
    }

    /// <summary>How often the table of a measured profile was made, for the tests.</summary>
    internal int TablesMade { get; private set; }

    public void Prepare(Frame frame)
    {
        _seen.Clear();
        var camera = frame.Camera;
        for (int k = 0; k < _rings.Length; k++)
            if (_rings[k] is var r && r.Part > 0 && camera.Sees(r.Km, r.System.OuterKm * r.Scale)) _seen.Add(k);
        if (_seen.Count == 0) return;
        _seen.Sort((a, b) => (_rings[b].Km - camera.EyeKm).LengthSquared.CompareTo((_rings[a].Km - camera.EyeKm).LengthSquared)); // the farthest first
        if (_rings.Length > _room)
        {
            Forget();
            _numbers?.Dispose();
            _room = _rings.Length + 4;
            _numbers = _card.MakeBuffer((ulong)(_room * Size * 16), BufferUsage.Storage);
        }
        var numbers = new Vector4[_rings.Length * Size];
        foreach (int k in _seen) Write(_rings[k], camera, numbers.AsSpan(k * Size, Size));
        _card.Write<Vector4>(_numbers!, numbers);

        int measured = _seen.FindIndex(k => _rings[k].System.Profile is not null);
        var profile = measured < 0 ? null : _rings[_seen[measured]].System.Profile;
        if (_profile is null || profile is not null && profile != _profileOf) MakeProfile(profile);
        _group ??= _card.MakeGroup(_paint, (0, _card.Scene), (1, _numbers!), (2, _profile!), (3, _table!));
        _coverGroup ??= _card.MakeGroup(_cover, (0, _card.Scene), (1, _numbers!), (2, _profile!), (3, _table!));
        if (measured < 0) return;
        int number = _seen[measured];
        var sun = numbers[number * Size + 5];
        double sin = Math.Abs(sun.Z);
        bool lit = sun.Z >= 0 == numbers[number * Size + 4].Z >= 0;
        // The Sun moves slowly over the rings. A part in five hundred of its height is not seen: that changes no value by a third of one step of the screen.
        if (_tableFor is { } made && made.System == _rings[number].System && made.Lit == lit && Math.Abs(made.SinSun - sin) <= 2e-3 * Math.Max(sin, 1e-5)) return;
        _tableFor = (_rings[number].System, sin, lit);
        TablesMade++;
        _tableGroup ??= _card.MakeGroup(_sumUp, (1, _numbers!), (2, _profile!), (4, _table!));
        _addGroup ??= _card.MakeGroup(_addPieces, (2, _profile!), (4, _table!));
        frame.Compute(_sumUp, _tableGroup, TablePieces, number + 1); // the last row is that of this planet
        frame.Compute(_addPieces, _addGroup, 1, 1);
    }

    public void Draw(Frame frame)
    {
        foreach (int k in _seen)
        {
            frame.Paint(_paint, _group!, 6 * Pieces, 1, k);
            frame.Paint(_cover, _coverGroup!, 6 * Pieces, 1, k);
        }
    }

    private void MakeProfile(SaturnProfile? profile)
    {
        Forget();
        _profile?.Dispose();
        _table?.Dispose();
        _profileOf = profile;
        int count = profile?.Taus.Length ?? 2;
        var numbers = new float[3 + count];
        (numbers[0], numbers[1], numbers[2]) = ((float)(profile?.InnerKm ?? 0), (float)(profile?.StepKm ?? 1), count);
        profile?.Taus.CopyTo(numbers.AsSpan(3));
        _profile = _card.MakeBuffer((ulong)numbers.Length * 4, BufferUsage.Storage);
        _card.Write<float>(_profile, numbers);
        _table = _card.MakeBuffer((ulong)((count + TablePieces) * Heights * 8), BufferUsage.Storage);
    }

    private void Forget()
    {
        _group?.Dispose();
        _coverGroup?.Dispose();
        _tableGroup?.Dispose();
        _addGroup?.Dispose();
        (_group, _coverGroup, _tableGroup, _addGroup, _tableFor) = (null, null, null, null, null);
    }

    /// <summary>As <c>Rings</c> in rings.wgsl.</summary>
    private void Write(Rings r, ViewCamera camera, Span<Vector4> to)
    {
        var system = r.System;
        float Light(double tau, double reflectivity) => (float)(system.Look == RingLook.Brightened ? RingTone.Level(system, tau) : reflectivity);
        Vector3d Own(Vector3d v) => r.Turn.Transpose() * v;
        var eye = Own(camera.EyeKm - r.Km) * (1 / r.Scale);
        var sun = _light is { } light ? Own((light - r.Km).Normalized()) : Vector3d.Zero;
        double far = Math.Max(eye.Length, 1), sinEye = Math.Max(Math.Abs(eye.Z) / far, 0.02), dot = 1 / camera.DotsAcross(1, camera.EyeKm + camera.LookKm);
        double spare = 2 * dot * (far + system.OuterKm) / sinEye;
        double inner = Math.Min(system.Bands.Count > 0 ? system.Bands[0].InnerKm : double.MaxValue, system.Narrow.Select(n => n.SemiMajorKm * (1 - n.Eccentricity)).DefaultIfEmpty(double.MaxValue).Min());
        if (system.Profile is { } profile) inner = Math.Min(inner, profile.InnerKm);
        var arcs = system.Arcs.Where(a => a.IsThere(r.JdTT)).ToList();
        var z = r.Turn * new Vector3d(0, 0, 1);
        to[0] = ViewCamera.To4(r.Km - camera.EyeKm, r.Scale);
        to[1] = ViewCamera.To4(r.Turn * new Vector3d(1, 0, 0), Math.Max(system.OuterKm, system.Profile?.OuterKm ?? 0) + spare);
        to[2] = ViewCamera.To4(r.Turn * new Vector3d(0, 1, 0), r.Part);
        to[3] = ViewCamera.To4(z, r.PolarRatio);
        to[4] = ViewCamera.To4(eye, r.EquatorialKm);
        to[5] = ViewCamera.To4(sun, Math.Max(0, inner - spare));
        to[6] = new((float)system.Color.Red, (float)system.Color.Green, (float)system.Color.Blue, (float)system.Look);
        to[7] = new(system.Bands.Count, system.Narrow.Count, arcs.Count, (float)r.LineDots);
        to[8] = new(0, (float)system.ArcRadiusKm, system.Profile is null ? 0 : 1, (float)Math.Min(UnderDots * dot / sinEye, UnderKm / far));
        for (int k = 0; k < system.Bands.Count; k++) to[9 + k] = new((float)system.Bands[k].InnerKm, (float)system.Bands[k].OuterKm, (float)system.Bands[k].Tau, Light(system.Bands[k].Tau, system.Bands[k].Reflectivity));
        for (int k = 0; k < system.Narrow.Count; k++)
        {
            var n = system.Narrow[k];
            var (sin, cos) = Math.SinCos(n.PeriapsisDegAt(r.JdTT) * Frames.Deg);
            to[9 + MostBands + 2 * k] = new((float)n.SemiMajorKm, (float)n.Eccentricity, (float)n.MinWidthKm, (float)n.MaxWidthKm);
            to[10 + MostBands + 2 * k] = new((float)cos, (float)sin, (float)n.Tau, Light(n.Tau, n.Reflectivity));
        }
        for (int k = 0; k < arcs.Count; k++) to[9 + MostBands + 2 * MostNarrow + k] = new((float)(arcs[k].MiddleDeg(r.JdTT) * Frames.Deg), (float)(arcs[k].LengthDeg / 2 * Frames.Deg), 0, 0);
    }

    public void Dispose()
    {
        Forget();
        foreach (IDisposable? d in (IDisposable?[])[_table, _profile, _numbers, _addPieces, _sumUp, _cover, _paint]) d?.Dispose();
    }
}
