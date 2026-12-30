using System.Numerics;
using System.Runtime.InteropServices;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Drawing.Dawn;

namespace SolarSystem3D.Drawing;

/// <summary>A measured shape made of triangles. Keep it and use it again: its corners go to the card only once.</summary>
public sealed class ShapeMesh
{
    /// <param name="corners">From the middle, in km, in the world's own axes.</param>
    /// <param name="normals">Straight up from the ground at each corner. The light goes smoothly from one to the next.</param>
    /// <param name="triangles">Three numbers of corners for each.</param>
    public ShapeMesh(IReadOnlyList<Vector3d> corners, IReadOnlyList<Vector3d> normals, IReadOnlyList<int> triangles)
    {
        if (normals.Count != corners.Count || triangles.Count % 3 != 0 || triangles.Count == 0) throw new ArgumentException("A corner without its normal, or a triangle without its corners.");
        GreatestRadiusKm = corners.Max(c => c.Length);
        Corners = new Vector4[2 * corners.Count];
        for (int k = 0; k < corners.Count; k++) (Corners[2 * k], Corners[2 * k + 1]) = (ViewCamera.To4(corners[k] * (1 / GreatestRadiusKm), 0), ViewCamera.To4(normals[k], 0));
        Triangles = [.. triangles.Select(t => (uint)t)];
    }

    /// <summary>From the middle to the farthest corner.</summary>
    public double GreatestRadiusKm { get; }
    internal Vector4[] Corners { get; }
    internal uint[] Triangles { get; }
}

/// <summary>A world with a measured shape.</summary>
/// <param name="Km">Its middle, from the body in the middle of things.</param>
/// <param name="Scale">How many times larger than it is it is drawn.</param>
/// <param name="Turn">From its own axes to those of the picture.</param>
/// <param name="Color">Where there is no map.</param>
public sealed record Shape(ShapeMesh Mesh, Vector3d Km, double Scale, Matrix3d Turn, Rgb Color)
{
    /// <summary>The number of its map, which lies on it by longitude and latitude, or null.</summary>
    public int? Map { get; init; }
    /// <summary>How much of the map is seen, from 0 to 1, so that it can come in softly.</summary>
    public double MapPart { get; init; } = 1;
    /// <summary>How bright the night side and the shadows are, on the screen's scale from 0 to 1.</summary>
    public double Night { get; init; } = 0.2;
    /// <summary>Its hills throw shadows. False for a smooth ball, which needs none.</summary>
    public bool ShadesItself { get; init; } = true;
    /// <summary>Dust that streams out from it evenly and shines in the Sun, or null.</summary>
    public Dust? Dust { get; init; }
    /// <summary>How much of the sunlight reaches it, from 0 in the full shadow of another body to 1.</summary>
    public double Sunlight { get; init; } = 1;

    public double RadiusKm => Mesh.GreatestRadiusKm * Scale;
}

/// <param name="Brightness">The light where one looks past the middle at one greatest radius, against white ground under a high Sun. It is half of that at twice the distance.</param>
public sealed record Dust(double Brightness, Rgb Color);

/// <summary>Worlds with measured shapes. They hide what is behind them: paint them before lines and dots, and after globes and balls, which their dust does not veil.</summary>
public sealed class ShapePainter : IPainter
{
    private const int SunPicture = 2048;
    /// <summary>A shape that is smaller in the picture, in dots, has no shadows on itself: they could not be seen.</summary>
    private const double ShadesFrom = 4;
    /// <summary>Dust that is nowhere brighter than this does not change the picture.</summary>
    private const double LeastLight = 1e-4;

    [StructLayout(LayoutKind.Sequential)] private struct ShapeNumbers { public Vector4 Center, AxisX, AxisY, AxisZ, Sun, SideA, SideB, Color, Dust; }

    private sealed record OnCard(Owned<Dawn.Buffer> Corners, Owned<Dawn.Buffer> Triangles, int Count);

    /// <summary>What the Sun sees of a shape: how near each part is to it.</summary>
    private sealed class FromSun(Owned<Texture> texture) : IDisposable
    {
        public Owned<TextureView> View { get; } = texture.MakeView();
        public (ShapeMesh Mesh, Vector3d Sun)? Of;
        public void Dispose() { View.Dispose(); texture.Dispose(); }
    }

    private readonly GraphicsCard _card;
    private readonly CardMaps _maps;
    private readonly Owned<RenderPipeline> _paint, _sunView, _beside;
    private readonly Owned<Sampler> _smoothly, _isLit;
    private readonly Dictionary<ShapeMesh, OnCard> _meshes = new(ReferenceEqualityComparer.Instance);
    private readonly List<FromSun> _fromSun = [];
    private readonly List<(int Number, FromSun Sun, bool IsSeen, bool HasDust)> _seen = [];
    private Owned<Dawn.Buffer>? _data;
    private int _room;
    private Shape[] _shapes = [];
    private Vector3d? _light;

    /// <param name="globes">Has the maps.</param>
    public ShapePainter(GraphicsCard card, GlobePainter globes)
    {
        (_card, _maps) = (card, globes.Maps);
        using var shader = card.MakeShader("common", "shape");
        _paint = card.MakePipeline(shader, "vertex", "fragment", over: false, CompareFunction.Greater, writesDepth: true);
        _beside = card.MakePipeline(shader, "everywhere", "beside", over: true, CompareFunction.GreaterEqual, writesDepth: false);
        _sunView = card.MakeDepthPipeline(shader, "sunView");
        _smoothly = card.MakeSampler(goesRound: true, sharpness: 16);
        _isLit = card.MakeComparer();
    }

    /// <param name="light">Where the light comes from. With null there is none, and all is night.</param>
    public void Set(IReadOnlyList<Shape> shapes, Vector3d? light) => (_shapes, _light) = ([.. shapes], light);

    /// <summary>How often a shape was looked at from the Sun, for the tests.</summary>
    internal int SunPicturesMade { get; private set; }

    public void Prepare(Frame frame)
    {
        _seen.Clear();
        if (_shapes.Length == 0) return;
        if (_shapes.Length > _room)
        {
            _data?.Dispose();
            _room = _shapes.Length + 4;
            _data = _card.MakeBuffer((ulong)_room * (ulong)Marshal.SizeOf<ShapeNumbers>(), BufferUsage.Storage);
        }
        var camera = frame.Camera;
        var numbers = new ShapeNumbers[_shapes.Length];
        for (int k = 0; k < _shapes.Length; k++)
        {
            var s = _shapes[k];
            double radius = s.RadiusKm, dots = camera.DotsAcross(2 * radius, s.Km);
            var sun = _light is { } light ? s.Turn.Transpose() * (light - s.Km).Normalized() : Vector3d.Zero;
            bool isSeen = camera.Sees(s.Km, radius), isLit = _light is not null, shades = isLit && s.ShadesItself && dots >= ShadesFrom;
            // From afar the way past the middle is not nearer to it than half a dot.
            bool hasDust = isLit && s.Dust is { Brightness: > 0 } dust && dust.Brightness / Math.Max(1 / Math.Max(dots, 1e-9), 0.005) > LeastLight;
            if (!isSeen && !hasDust) continue;
            var a = Vector3d.Cross(sun, Math.Abs(sun.Z) > 0.9 ? new(1, 0, 0) : new Vector3d(0, 0, 1));
            a = a.Length > 0 ? a.Normalized() : new(1, 0, 0);
            numbers[k] = new()
            {
                Center = ViewCamera.To4(s.Km - camera.EyeKm, radius), AxisX = ViewCamera.To4(s.Turn * new Vector3d(1, 0, 0), MapPicture.Decode(s.Night)),
                AxisY = ViewCamera.To4(s.Turn * new Vector3d(0, 1, 0), _maps.Get(s.Map) == _maps.None ? 0 : s.MapPart), AxisZ = ViewCamera.To4(s.Turn * new Vector3d(0, 0, 1), shades ? 1 : 0),
                Sun = ViewCamera.To4(sun, hasDust ? s.Dust!.Brightness / Math.PI : 0), SideA = ViewCamera.To4(a, 0), SideB = ViewCamera.To4(Vector3d.Cross(sun, a), 0),
                Color = Value(s.Color), Dust = (hasDust ? InLight(s.Dust!.Color) : default) with { W = (float)s.Sunlight },
            };
            if (_seen.Count == _fromSun.Count) _fromSun.Add(new(_card.MakeTexture(SunPicture, SunPicture, Canvas.DepthFormat, TextureUsage.RenderAttachment | TextureUsage.TextureBinding)));
            var there = _fromSun.Find(f => f.Of is { } of && of.Mesh == s.Mesh && of.Sun == sun && !_seen.Exists(x => x.Sun == f)) ?? _fromSun.First(f => !_seen.Exists(x => x.Sun == f));
            _seen.Add((k, there, isSeen, hasDust));
        }
        if (_seen.Count == 0) return;
        _card.Write<ShapeNumbers>(_data!, numbers);
        foreach (var (k, there, _, hasDust) in _seen)
        {
            var (mesh, sun) = (_shapes[k].Mesh, new Vector3d(0, 0, 0));
            if (_light is { } light) sun = _shapes[k].Turn.Transpose() * (light - _shapes[k].Km).Normalized();
            if (numbers[k].AxisZ.W == 0 && !hasDust || there.Of == (mesh, sun)) continue;
            there.Of = (mesh, sun);
            SunPicturesMade++;
            var on = Get(mesh);
            using var group = _card.MakeGroup(_sunView, (1, _data!), (2, on.Corners), (3, on.Triangles));
            frame.FindNearest(there.View, _sunView, group, on.Count, k);
        }
    }

    public void Draw(Frame frame)
    {
        foreach (var (k, sun, isSeen, _) in _seen)
        {
            if (!isSeen) continue;
            var on = Get(_shapes[k].Mesh);
            using var group = _card.MakeGroup(_paint, (0, _card.Scene), (1, _data!), (2, on.Corners), (3, on.Triangles), (4, _maps.Get(_shapes[k].Map).View), (5, _smoothly), (6, sun.View), (7, _isLit));
            frame.Paint(_paint, group, on.Count, 1, k);
        }
        foreach (var (k, sun, _, hasDust) in _seen)
        {
            if (!hasDust) continue;
            using var group = _card.MakeGroup(_beside, (0, _card.Scene), (1, _data!), (6, sun.View), (7, _isLit));
            frame.Paint(_beside, group, 3, 1, k);
        }
    }

    private OnCard Get(ShapeMesh mesh)
    {
        if (_meshes.TryGetValue(mesh, out var there)) return there;
        there = new(_card.MakeBuffer((ulong)mesh.Corners.Length * 16, BufferUsage.Storage), _card.MakeBuffer((ulong)mesh.Triangles.Length * 4, BufferUsage.Storage), mesh.Triangles.Length);
        _card.Write<Vector4>(there.Corners, mesh.Corners);
        _card.Write<uint>(there.Triangles, mesh.Triangles);
        return _meshes[mesh] = there;
    }

    private static Vector4 InLight(Rgb color) => new((float)MapPicture.Decode(color.R / 255.0), (float)MapPicture.Decode(color.G / 255.0), (float)MapPicture.Decode(color.B / 255.0), 0);
    private static Vector4 Value(Rgb color) => new(color.R / 255f, color.G / 255f, color.B / 255f, 1);

    public void Dispose()
    {
        foreach (var on in _meshes.Values) { on.Corners.Dispose(); on.Triangles.Dispose(); }
        foreach (var sun in _fromSun) sun.Dispose();
        foreach (IDisposable? d in (IDisposable?[])[_data, _smoothly, _isLit, _paint, _beside, _sunView]) d?.Dispose();
    }
}
