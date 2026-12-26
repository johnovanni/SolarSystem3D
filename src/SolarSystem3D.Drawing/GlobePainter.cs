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
}

/// <summary>Globes with their maps. They hide what is behind them: paint them before lines and dots.</summary>
public sealed class GlobePainter : IPainter
{
    /// <summary>What goes to the card for one picture, so that a large map does not hold it up.</summary>
    private const int BytesAPicture = 4 << 20;

    [StructLayout(LayoutKind.Sequential)] private struct GlobeNumbers { public Vector4 Center, AxisX, AxisY, AxisZ, Eye, Sun, Color, Line; }

    /// <summary>A map on the card, or on its way there.</summary>
    private sealed class CardMap(MapPicture picture, Owned<Texture> texture) : IDisposable
    {
        public int Width { get; } = picture.Width;
        /// <summary>What has still to be sent; null when all is there.</summary>
        public MapPicture? Picture = picture;
        public int Level, Row;
        public Owned<Texture> Texture { get; } = texture;
        public Owned<TextureView> View { get; } = texture.MakeView();
        public Owned<BindGroup>? Group, GroupInAir;
        public void Forget() { Group?.Dispose(); GroupInAir?.Dispose(); Group = GroupInAir = null; }
        public void Dispose() { Forget(); View.Dispose(); Texture.Dispose(); }
    }

    /// <summary>Paints the air beside the ground. Paint it after everything that hides what is behind it, and before lines and dots.</summary>
    public EarthAir Air { get; }

    private readonly GraphicsCard _card;
    private readonly Owned<RenderPipeline> _pipeline;
    private readonly Owned<Sampler> _smoothly;
    private readonly CardMap _none;
    private readonly Dictionary<int, CardMap> _maps = [], _coming = [];
    private Owned<Dawn.Buffer>? _data;
    private int _room;
    private Globe[] _globes = [];
    private Vector3d? _light;

    public GlobePainter(GraphicsCard card)
    {
        _card = card;
        using var shader = card.MakeShader("common", "globe");
        _pipeline = card.MakePipeline(shader, "vertex", "fragment", over: false, CompareFunction.Greater, writesDepth: true);
        _smoothly = card.MakeSampler(goesRound: true, sharpness: 16);
        _none = Begin(MapPicture.FromBgra([0, 0, 0, 255], 1, 1));
        Send(_none, int.MaxValue);
        Air = new(card);
    }

    /// <param name="light">Where the light comes from. With null there is none, and all is night.</param>
    public void Set(IReadOnlyList<Globe> globes, Vector3d? light) => (_globes, _light) = ([.. globes], light);

    // ------------------------------------------------------------------ maps

    /// <summary>Sends a map to the card, a part with each picture. Until all of it is there, the one before it under this number stays.</summary>
    public void SetMap(int id, MapPicture map)
    {
        if (_coming.Remove(id, out var late)) late.Dispose();
        _coming[id] = Begin(map);
    }

    public void RemoveMap(int id)
    {
        if (_coming.Remove(id, out var coming)) coming.Dispose();
        if (_maps.Remove(id, out var map)) map.Dispose();
    }

    /// <summary>The width of the map that is seen now, or 0.</summary>
    public int WidthOf(int id) => _maps.TryGetValue(id, out var map) ? map.Width : 0;
    /// <summary>A map is on its way.</summary>
    public bool IsLoading => _coming.Count > 0;

    private CardMap Begin(MapPicture map) =>
        new(map, _card.MakeTexture(map.Width, map.Height, TextureFormat.BGRA8UnormSrgb, TextureUsage.TextureBinding | TextureUsage.CopyDst, levels: map.Levels.Count));

    /// <returns>How much was sent.</returns>
    private int Send(CardMap map, int most)
    {
        int sent = 0;
        while (map.Picture is { } picture && sent < most)
        {
            int width = Math.Max(1, picture.Width >> map.Level), height = Math.Max(1, picture.Height >> map.Level);
            int rows = Math.Clamp((most - sent) / (4 * width), 1, height - map.Row);
            _card.WriteRows(map.Texture, map.Level, map.Row, width, rows, 4 * width, picture.Levels[map.Level].AsSpan(4 * width * map.Row, 4 * width * rows));
            sent += 4 * width * rows;
            map.Row += rows;
            if (map.Row == height) (map.Level, map.Row) = (map.Level + 1, 0);
            if (map.Level == picture.Levels.Count) map.Picture = null;
        }
        return sent;
    }

    private void SendMaps()
    {
        int left = BytesAPicture;
        foreach (var (id, map) in _coming.ToList())
        {
            if (left <= 0) return;
            left -= Send(map, left);
            if (map.Picture is not null) continue;
            _coming.Remove(id);
            if (_maps.Remove(id, out var before)) before.Dispose();
            _maps[id] = map;
        }
    }

    // ------------------------------------------------------------------ a picture

    public void Draw(Frame frame)
    {
        SendMaps();
        Air.None();
        if (_globes.Length == 0) return;
        if (_globes.Length > _room)
        {
            foreach (var map in _maps.Values.Append(_none)) map.Forget();
            Air.ForgetGlobes();
            _data?.Dispose();
            _room = _globes.Length + 16;
            _data = _card.MakeBuffer((ulong)_room * (ulong)Marshal.SizeOf<GlobeNumbers>(), BufferUsage.Storage);
            Air.Globes = _data;
        }
        var numbers = new GlobeNumbers[_globes.Length];
        var seen = new List<(int Number, CardMap Map, int Corners, bool InAir)>();
        const double airEdge = 1 + EarthAir.ThickKm / EarthAir.RadiusKm;
        bool hasAir = false;
        for (int k = 0; k < _globes.Length; k++)
        {
            var g = _globes[k];
            var map = g.Map is { } id && _maps.TryGetValue(id, out var there) ? there : _none;
            var eye = Round(g, frame.Camera.EyeKm - g.Km) * (1 / g.RadiusKm);
            if (!(eye.Length > 1.000001) || !frame.Camera.Sees(g.Km, g.RadiusKm * (g.Air > 0 ? airEdge : 1))) continue;
            var (round, outward) = Pieces(eye.Length, frame.Camera);
            var sun = _light is { } light ? Round(g, (light - g.Km).Normalized()) : Vector3d.Zero;
            numbers[k] = new()
            {
                Center = ViewCamera.To4(g.Km - frame.Camera.EyeKm, g.Glows ? 1 : 0), AxisX = ViewCamera.To4(g.Turn * new Vector3d(g.RadiusKm, 0, 0), g.PolarRatio),
                AxisY = ViewCamera.To4(g.Turn * new Vector3d(0, g.RadiusKm, 0), MapPicture.Decode(g.Night)), AxisZ = ViewCamera.To4(g.Turn * new Vector3d(0, 0, g.RadiusKm * g.PolarRatio), g.Glows ? g.MapPart : g.Air),
                Eye = ViewCamera.To4(eye, round), Sun = ViewCamera.To4(sun, outward), Color = Value(g.Color, map == _none ? 0 : g.MapPart), Line = Value(g.LineColor, g.Glows || _light is null ? 0 : g.LineWidth),
            };
            bool inAir = g.Air > 0 && !g.Glows && !hasAir && eye.Length > airEdge;
            if (inAir) Air.Begin(frame, k, eye, sun);
            hasAir |= inAir;
            seen.Add((k, map, round * outward * 6, inAir));
        }
        if (seen.Count == 0) return;
        _card.Write<GlobeNumbers>(_data!, numbers);
        foreach (var (number, map, corners, inAir) in seen)
        {
            if (inAir)
            {
                map.GroupInAir ??= _card.MakeGroup(Air.Ground, [(0, _card.Scene), (1, _data!), (2, map.View), (3, _smoothly), .. Air.ForGround]);
                frame.Paint(Air.Ground, map.GroupInAir, corners, 1, number);
                continue;
            }
            map.Group ??= _card.MakeGroup(_pipeline, (0, _card.Scene), (1, _data!), (2, map.View), (3, _smoothly));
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
        foreach (var map in _maps.Values.Concat(_coming.Values).Append(_none)) map.Dispose();
        Air.Dispose();
        _data?.Dispose();
        _smoothly.Dispose();
        _pipeline.Dispose();
    }
}
