using System.Numerics;
using System.Runtime.InteropServices;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Drawing.Dawn;

namespace SolarSystem3D.Drawing;

/// <summary>A globe, flattened at its poles or not, with a map or of one color.</summary>
/// <param name="Km">Its middle, from the body in the middle of things.</param>
/// <param name="RadiusKm">Of its equator, as it is drawn.</param>
/// <param name="PolarRatio">The radius at its poles divided by that of its equator.</param>
/// <param name="Turn">From its own turning axes to those of the picture. Its x axis goes through 0 degrees north, 0 degrees east.</param>
/// <param name="Color">Where there is no map.</param>
public sealed record Globe(Vector3d Km, double RadiusKm, double PolarRatio, Matrix3d Turn, Rgb Color)
{
    /// <summary>The number of its map (<see cref="GlobePainter.SetMap"/>), or null. While that is not there, the globe has its one color.</summary>
    public int? Map { get; init; }
    /// <summary>How much of the map is seen, from 0 to 1, so that it can come in softly. The darker edge of what glows comes in with it.</summary>
    public double MapPart { get; init; } = 1;
    /// <summary>How bright the night side is, on the screen's scale from 0 to 1.</summary>
    public double Night { get; init; } = 0.2;
    /// <summary>It gives light itself, and is darker toward its edge, as the Sun is.</summary>
    public bool Glows { get; init; }
    /// <summary>The line between day and night, and its width in dots; 0 for none.</summary>
    public Rgb LineColor { get; init; }
    public double LineWidth { get; init; }
    /// <summary>How much of the air of the Earth it has, from 0 to 1. One globe at most.</summary>
    public double Air { get; init; }
    /// <summary>What takes the sunlight from places on it, or null.</summary>
    public Shading? Shading { get; init; }
}

/// <summary>Globes with their maps. They hide what is behind them: paint them before lines and dots.</summary>
public sealed class GlobePainter : IPainter
{
    [StructLayout(LayoutKind.Sequential)] private struct GlobeNumbers { public Vector4 Center, AxisX, AxisY, AxisZ, Eye, Sun, Color, Line, SunAt, Shades; }

    /// <summary>The maps, which other painters can use too.</summary>
    internal CardMaps Maps { get; }

    /// <summary>Paints the air beside the ground, or the sky for an eye inside it. Paint it after everything that hides what is behind it, and before lines and dots.</summary>
    public EarthAir Air { get; }

    private readonly GraphicsCard _card;
    private readonly Owned<RenderPipeline> _pipeline;
    private readonly Owned<Sampler> _smoothly;
    private Owned<Dawn.Buffer>? _data;
    private int _room;
    private Globe[] _globes = [];
    private Vector3d? _light;
    private readonly ShadesOnCard _shades;
    private readonly RingShadeOnCard _ringed;

    /// <summary>How often a measured profile of rings was summed up, for the tests.</summary>
    internal int RingSumsMade => _ringed.SumsMade;

    public GlobePainter(GraphicsCard card)
    {
        (_card, _shades, _ringed) = (card, new(card), new(card));
        using var shader = card.MakeShader("common", "shade", "globe");
        _pipeline = card.MakePipeline(shader, "vertex", "fragment", over: false, CompareFunction.Greater, writesDepth: true);
        _smoothly = card.MakeSampler(goesRound: true, sharpness: 16);
        Maps = new(card);
        Air = new(card);
    }

    /// <param name="light">Where the light comes from. With null there is none, and all is night.</param>
    public void Set(IReadOnlyList<Globe> globes, Vector3d? light) => (_globes, _light) = ([.. globes], light);

    // ------------------------------------------------------------------ maps

    /// <inheritdoc cref="CardMaps.Set"/>
    public void SetMap(int id, MapPicture map) => Maps.Set(id, map);
    public void RemoveMap(int id) => Maps.Remove(id);
    /// <summary>The width of the map that is seen now, or 0.</summary>
    public int WidthOf(int id) => Maps.Get(id) is var map && map != Maps.None ? map.Width : 0;
    /// <summary>A map is on its way.</summary>
    public bool IsLoading => Maps.AreComing;

    // ------------------------------------------------------------------ a picture

    /// <summary>What <see cref="Draw"/> paints: found by <see cref="Prepare"/>, since the card has to work out the air before anything is painted, also the sky behind.</summary>
    private readonly List<(int Number, CardMap Map, int Corners, bool InAir)> _seen = [];

    public void Prepare(Frame frame)
    {
        Maps.Send();
        _seen.Clear();
        Air.None();
        if (_globes.Length == 0) return;
        if (_globes.Length > _room)
        {
            Maps.ForgetGroups();
            Air.ForgetGlobes();
            _data?.Dispose();
            _room = _globes.Length + 16;
            _data = _card.MakeBuffer((ulong)_room * (ulong)Marshal.SizeOf<GlobeNumbers>(), BufferUsage.Storage);
            Air.Globes = _data;
        }
        var numbers = new GlobeNumbers[_globes.Length];
        const double airEdge = 1 + EarthAir.ThickKm / EarthAir.RadiusKm;
        bool hasAir = false;
        _shades.Begin();
        _ringed.Begin();
        for (int k = 0; k < _globes.Length; k++)
        {
            var g = _globes[k];
            var map = Maps.Get(g.Map);
            var eye = Round(g, frame.Camera.EyeKm - g.Km) * (1 / g.RadiusKm);
            if (!(eye.Length > 1.000001) || !frame.Camera.Sees(g.Km, g.RadiusKm * (g.Air > 0 ? airEdge : 1))) continue;
            var (round, outward) = Pieces(eye.Length, frame.Camera);
            var sun = _light is { } light ? Round(g, (light - g.Km).Normalized()) : Vector3d.Zero;
            Vector3d Own(Vector3d v) => g.Turn.Transpose() * v;
            var shading = g.Glows || _light is null ? null : g.Shading;
            var (first, count, sunAt) = _shades.Add(shading, Own);
            numbers[k] = new()
            {
                Center = ViewCamera.To4(g.Km - frame.Camera.EyeKm, g.Glows ? 1 : 0), AxisX = ViewCamera.To4(g.Turn * new Vector3d(g.RadiusKm, 0, 0), g.PolarRatio),
                AxisY = ViewCamera.To4(g.Turn * new Vector3d(0, g.RadiusKm, 0), MapPicture.Decode(g.Night)), AxisZ = ViewCamera.To4(g.Turn * new Vector3d(0, 0, g.RadiusKm * g.PolarRatio), g.Glows ? g.MapPart : g.Air),
                Eye = ViewCamera.To4(eye, round), Sun = ViewCamera.To4(sun, outward), Color = Value(g.Color, map == Maps.None ? 0 : g.MapPart), Line = Value(g.LineColor, g.Glows || _light is null ? 0 : g.LineWidth),
                SunAt = sunAt, Shades = new(first, count, _ringed.Add(shading, Own), 0),
            };
            bool inAir = g.Air > 0 && !g.Glows && !hasAir;
            if (inAir) Air.Begin(frame, k, eye, sun);
            hasAir |= inAir;
            _seen.Add((k, map, round * outward * 6, inAir));
        }
        if (_seen.Count == 0) return;
        _card.Write<GlobeNumbers>(_data!, numbers);
        if (_shades.Send() | _ringed.Send())
        {
            Maps.ForgetGroups();
            Air.ForgetGlobes();
            Air.Shades = _shades.Data;
        }
    }

    public void Draw(Frame frame)
    {
        foreach (var (number, map, corners, inAir) in _seen)
        {
            if (inAir)
            {
                map.GroupInAir ??= _card.MakeGroup(Air.Ground, [(0, _card.Scene), (1, _data!), (2, map.View), (3, _smoothly), (11, _shades.Data), .. Air.ForGround]);
                frame.Paint(Air.Ground, map.GroupInAir, corners, 1, number);
                continue;
            }
            map.Group ??= _card.MakeGroup(_pipeline, (0, _card.Scene), (1, _data!), (2, map.View), (3, _smoothly), (11, _shades.Data), (12, _ringed.Data));
            frame.Paint(_pipeline, map.Group, corners, 1, number);
        }
    }

    private static Vector4 Value(Rgb color, double w) => new(color.R / 255f, color.G / 255f, color.B / 255f, (float)w);

    /// <summary>In the globe's own turning axes, with z divided by the polar ratio: there the globe is a ball.</summary>
    private static Vector3d Round(Globe g, Vector3d v)
    {
        var own = g.Turn.Transpose() * v;
        return own with { Z = own.Z / g.PolarRatio };
    }

    /// <summary>
    /// In how many pieces the globe is drawn, round its middle and from there to its edge: so many that a flat piece is at most 0.1 dot below the true ball. Round the edge that is reckoned with
    /// the size of the edge, and outward with the size of the ground under the eye, which near the ground is many times larger.
    /// </summary>
    private static (int Round, int Outward) Pieces(double far, ViewCamera camera)
    {
        double dotsInARadian = camera.ForTheCard().View.W;
        return ((int)Math.Clamp(Math.PI / Math.Sqrt(0.2 / (dotsInARadian / Math.Sqrt(far * far - 1))), 24, 1024), (int)Math.Clamp(Math.Acos(1 / far) / Math.Sqrt(0.8 * (far - 1) / dotsInARadian), 8, 256));
    }

    public void Dispose()
    {
        Maps.Dispose();
        Air.Dispose();
        _data?.Dispose();
        _shades.Dispose();
        _ringed.Dispose();
        _smoothly.Dispose();
        _pipeline.Dispose();
    }
}
