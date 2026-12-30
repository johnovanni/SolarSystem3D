using System.Numerics;
using System.Runtime.InteropServices;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Drawing.Dawn;

namespace SolarSystem3D.Drawing;

/// <summary>A plain ball of one color.</summary>
/// <param name="Km">Its middle, from the body in the middle of things.</param>
/// <param name="Glows">It gives light itself. The first such ball lights the others: the Sun.</param>
/// <param name="LeastDots">Where it would be smaller than this, it is a flat dot of this size.</param>
public readonly record struct Ball(Vector3d Km, double RadiusKm, Rgb Color, bool Glows, double LeastDots)
{
    /// <summary>What takes the sunlight from it, or null. A dot stays as it is.</summary>
    public Shading? Shading { get; init; }
}

/// <summary>Balls, each reckoned dot by dot, so that they are round at any distance. They hide what is behind them: paint them before lines and dots.</summary>
public sealed class BallPainter : IPainter
{
    [StructLayout(LayoutKind.Sequential)] private struct BallNumbers { public Vector4 Center, ToSun, Color, SunAt, Shades; }

    private readonly GraphicsCard _card;
    private readonly Owned<RenderPipeline> _pipeline;
    private Owned<Dawn.Buffer>? _data;
    private Owned<BindGroup>? _group;
    private readonly ShadesOnCard _shades;
    private Ball[] _balls = [];
    private Vector3d? _light;
    private BallNumbers[] _numbers = [];
    private int _room;

    public BallPainter(GraphicsCard card)
    {
        (_card, _shades) = (card, new(card));
        using var shader = card.MakeShader("common", "shade", "ball");
        _pipeline = card.MakePipeline(shader, "vertex", "fragment", over: false, CompareFunction.Greater, writesDepth: true);
    }

    /// <param name="light">Where the light comes from, or null for the first ball that glows. With neither, all are lit from everywhere.</param>
    public void Set(IReadOnlyList<Ball> balls, Vector3d? light = null) => (_balls, _light) = ([.. balls], light);

    public void Draw(Frame frame)
    {
        if (_balls.Length == 0) return;
        if (_balls.Length > _room)
        {
            _group?.Dispose();
            _group = null;
            _data?.Dispose();
            _room = _balls.Length * 3 / 2 + 16;
            _numbers = new BallNumbers[_room];
            _data = _card.MakeBuffer((ulong)_room * (ulong)Marshal.SizeOf<BallNumbers>(), BufferUsage.Storage);
        }
        Vector3d eye = frame.Camera.EyeKm, sun = _light ?? Array.Find(_balls, b => b.Glows).Km;
        bool isLit = _light is not null || Array.Exists(_balls, b => b.Glows);
        _shades.Begin();
        for (int k = 0; k < _balls.Length; k++)
        {
            var b = _balls[k];
            var (first, count, sunAt) = _shades.Add(b.Shading, v => v);
            _numbers[k] = new()
            {
                Center = ViewCamera.To4(b.Km - eye, b.RadiusKm), ToSun = ViewCamera.To4((sun - b.Km).Normalized(), b.Glows || !isLit ? 1 : 0),
                Color = new(b.Color.R / 255f, b.Color.G / 255f, b.Color.B / 255f, (float)b.LeastDots),
                SunAt = sunAt, Shades = new(first, count, 0, 0),
            };
        }
        if (_shades.Send()) { _group?.Dispose(); _group = null; }
        _group ??= _card.MakeGroup(_pipeline, (0, _card.Scene), (1, _data!), (11, _shades.Data));
        _card.Write<BallNumbers>(_data!, _numbers.AsSpan(0, _balls.Length));
        frame.Paint(_pipeline, _group, 6, _balls.Length);
    }

    public void Dispose()
    {
        _group?.Dispose();
        _data?.Dispose();
        _shades.Dispose();
        _pipeline.Dispose();
    }
}
