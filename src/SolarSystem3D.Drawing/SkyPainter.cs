using System.Numerics;
using System.Runtime.InteropServices;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Drawing.Dawn;

namespace SolarSystem3D.Drawing;

/// <summary>A dot infinitely far away.</summary>
/// <param name="Direction">Along the axes of the scene, of length 1.</param>
/// <param name="Size">In dots.</param>
/// <param name="Strength">From 0 to 1.</param>
public readonly record struct SkyStar(Vector3d Direction, double Size, double Strength, Rgb Color);

/// <summary>Straight pieces on the sky, infinitely far away.</summary>
/// <param name="Pairs">The two ends of each piece, as directions of length 1.</param>
public sealed record SkyLine(IReadOnlyList<Vector3d> Pairs, Rgb Color, double Width, double Opacity);

/// <summary>All that is behind the bodies. The lists and the picture are kept, not copied: give new ones instead of changing them. A list that is the same one as before is not sent to the card again.</summary>
public sealed record Sky
{
    public IReadOnlyList<SkyStar> Stars { get; init; } = [];
    public IReadOnlyList<SkyLine> Lines { get; init; } = [];
    /// <summary>A faint picture of the whole sky, twice as wide as it is high, that lies under the rest.</summary>
    public MapPicture? Picture { get; init; }
    /// <summary>From the picture's axes to those of the scene: x is its middle, y a quarter of its width to the left of it, z its top.</summary>
    public Matrix3d PictureAxes { get; init; } = Matrix3d.Identity;
    public double PictureStrength { get; init; } = 1;
    /// <summary>Multiplies the size of every star.</summary>
    public double StarSize { get; init; } = 1;
    /// <summary>Multiplies the strength of every star.</summary>
    public double StarStrength { get; init; } = 1;
    /// <summary>Multiplies all of it: stars, lines and picture.</summary>
    public double Strength { get; init; } = 1;
}

/// <summary>
/// Draws the <see cref="Sky"/>. It has to be the first painter: it lies behind everything, and hides nothing. It knows directions only, and neither names nor where they come from. The lists may be
/// other ones in every picture, as in a ship that is so fast that the stars move.
/// </summary>
public sealed class SkyPainter : IPainter
{
    [StructLayout(LayoutKind.Sequential)] private struct SkyNumbers { public Vector4 MiddleHigh, MiddleLow, RowX, RowY, RowW, PictureX, PictureY, PictureZ, Stars; }
    [StructLayout(LayoutKind.Sequential)] private struct StarNumbers { public Vector4 High, Low, Color; }
    [StructLayout(LayoutKind.Sequential)] private struct PieceNumbers { public Vector4 FromHigh, FromLow, ToHigh, ToLow, Color; }

    /// <summary>A list on the card, with room to grow.</summary>
    private sealed class Table<T>(GraphicsCard card, RenderPipeline pipeline, Owned<Dawn.Buffer> numbers, int binding) : IDisposable where T : unmanaged
    {
        private Owned<Dawn.Buffer>? _data;
        private int _room;
        public int Count { get; private set; }
        public Owned<BindGroup>? Group { get; private set; }

        public void Send(ReadOnlySpan<T> rows)
        {
            Count = rows.Length;
            if (Count == 0) return;
            if (Count > _room)
            {
                Dispose();
                _room = Count + Count / 4;
                _data = card.MakeBuffer((ulong)_room * (ulong)Marshal.SizeOf<T>(), BufferUsage.Storage);
                Group = card.MakeGroup(pipeline, (0, card.Scene), (1, numbers), (binding, _data));
            }
            card.Write(_data!, rows);
        }

        public void Dispose() { Group?.Dispose(); _data?.Dispose(); (Group, _data, _room) = (null, null, 0); }
    }

    private readonly GraphicsCard _card;
    private readonly Owned<RenderPipeline> _star, _line, _whole;
    private readonly Owned<Dawn.Buffer> _numbers;
    private readonly Owned<Sampler> _between;
    private readonly Table<StarNumbers> _stars;
    private readonly Table<PieceNumbers> _pieces;
    private Owned<Texture>? _texture;
    private Owned<TextureView>? _view;
    private Owned<BindGroup>? _group;
    private Sky _sky = new();

    public SkyPainter(GraphicsCard card)
    {
        _card = card;
        using var shader = card.MakeShader("common", "sky");
        _star = card.MakePipeline(shader, "star", "starDot", over: true, CompareFunction.Always, writesDepth: false);
        _line = card.MakePipeline(shader, "line", "linePart", over: true, CompareFunction.Always, writesDepth: false);
        _whole = card.MakePipeline(shader, "whole", "pictureDot", over: true, CompareFunction.Always, writesDepth: false);
        _numbers = card.MakeBuffer((ulong)Marshal.SizeOf<SkyNumbers>(), BufferUsage.Uniform);
        _between = card.MakeSampler(goesRound: true);
        (_stars, _pieces) = (new(card, _star, _numbers, 2), new(card, _line, _numbers, 3));
    }

    /// <summary>How often a list or picture was sent to the card.</summary>
    internal int Sent { get; private set; }

    /// <param name="sky">Null: nothing.</param>
    public void Set(Sky? sky)
    {
        var before = _sky;
        _sky = sky ?? new();
        if (!ReferenceEquals(before.Stars, _sky.Stars)) SendStars();
        if (!ReferenceEquals(before.Lines, _sky.Lines)) SendLines();
        if (!ReferenceEquals(before.Picture, _sky.Picture)) SendPicture();
    }

    private void SendStars()
    {
        var rows = new StarNumbers[_sky.Stars.Count];
        for (int k = 0; k < rows.Length; k++)
        {
            var s = _sky.Stars[k];
            var (high, low) = Frame.Split(s.Direction, (float)s.Size);
            rows[k] = new() { High = high, Low = low, Color = ColorOf(s.Color, s.Strength) };
        }
        _stars.Send(rows);
        Sent++;
    }

    private void SendLines()
    {
        var rows = new PieceNumbers[_sky.Lines.Sum(l => l.Pairs.Count / 2)];
        int at = 0;
        foreach (var line in _sky.Lines)
        {
            if (line.Pairs.Count % 2 != 0) throw new ArgumentException("Every piece has two ends.");
            for (int k = 0; k < line.Pairs.Count; k += 2)
            {
                var from = Frame.Split(line.Pairs[k], (float)line.Width);
                var to = Frame.Split(line.Pairs[k + 1]);
                rows[at++] = new() { FromHigh = from.High, FromLow = from.Low, ToHigh = to.High, ToLow = to.Low, Color = ColorOf(line.Color, line.Opacity) };
            }
        }
        _pieces.Send(rows);
        Sent++;
    }

    private static Vector4 ColorOf(Rgb c, double strength) => new(c.R / 255f, c.G / 255f, c.B / 255f, (float)strength);

    private void SendPicture()
    {
        ForgetPicture();
        if (_sky.Picture is not { } map) return;
        _texture = _card.MakeTexture(map.Width, map.Height, TextureFormat.BGRA8UnormSrgb, TextureUsage.TextureBinding | TextureUsage.CopyDst, levels: map.Levels.Count);
        for (int k = 0; k < map.Levels.Count; k++)
        {
            int width = Math.Max(1, map.Width >> k);
            _card.WriteRows(_texture, k, 0, width, Math.Max(1, map.Height >> k), 4 * width, map.Levels[k]);
        }
        _view = _texture.MakeView();
        _group = _card.MakeGroup(_whole, (0, _card.Scene), (1, _numbers), (4, _view), (5, _between));
        Sent++;
    }

    private void ForgetPicture() { _group?.Dispose(); _view?.Dispose(); _texture?.Dispose(); (_group, _view, _texture) = (null, null, null); }

    public void Draw(Frame frame)
    {
        double all = Math.Clamp(_sky.Strength, 0, 1), picture = _sky.PictureStrength * all;
        bool shown = _group is not null && picture > 0;
        if (all == 0 || !shown && _stars.Count == 0 && _pieces.Count == 0) return;
        var (x, y, w) = frame.Camera.Rows();
        var middle = frame.Camera.WayTo(frame.Camera.Width / 2.0, frame.Camera.Height / 2.0);
        var (high, low) = Frame.Split(middle);
        double smaller = _sky.Picture is { } map ? Math.Log2(map.Width / Math.Tau / frame.Camera.DotsInARadian) : 0;
        SkyNumbers numbers = new()
        {
            MiddleHigh = high, MiddleLow = low, RowX = Row(x), RowY = Row(y), RowW = Row(w),
            PictureX = ViewCamera.To4(_sky.PictureAxes * new Vector3d(1, 0, 0), picture), PictureY = ViewCamera.To4(_sky.PictureAxes * new Vector3d(0, 1, 0), Math.Max(0, smaller)),
            PictureZ = ViewCamera.To4(_sky.PictureAxes * new Vector3d(0, 0, 1), 0), Stars = new((float)_sky.StarSize, (float)_sky.StarStrength, (float)all, (float)all),
        };
        _card.Write(_numbers, new ReadOnlySpan<SkyNumbers>(in numbers));
        if (shown) frame.Paint(_whole, _group!, 3);
        if (_pieces.Count > 0) frame.Paint(_line, _pieces.Group!, 6, _pieces.Count);
        if (_stars.Count > 0) frame.Paint(_star, _stars.Group!, 6, _stars.Count);

        Vector4 Row(Vector3d row) => ViewCamera.To4(row, Vector3d.Dot(row, middle));
    }

    public void Dispose()
    {
        ForgetPicture();
        _stars.Dispose();
        _pieces.Dispose();
        foreach (IDisposable d in (IDisposable[])[_numbers, _between, _star, _line, _whole]) d.Dispose();
    }
}
