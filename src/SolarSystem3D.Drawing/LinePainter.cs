using System.Numerics;
using System.Runtime.InteropServices;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Drawing.Dawn;

namespace SolarSystem3D.Drawing;

/// <summary>A line that fades with the distance from a place.</summary>
/// <param name="Center">The place, from the line's zero.</param>
/// <param name="WholeKm">As far from there as this it is whole.</param>
/// <param name="GoneKm">From here on nothing is left of it. More than <paramref name="WholeKm"/>.</param>
public readonly record struct LineFade(Vector3d Center, double WholeKm, double GoneKm);

/// <summary>
/// Lines through points, each of one color and width. They keep their width in dots, however near they pass. The points are in km from the line's own zero, so that a line that moves with its planet
/// is sent once only. All lines are painted in one go.
/// </summary>
public sealed class LinePainter : IPainter
{
    [StructLayout(LayoutKind.Sequential)] private struct LineNumbers { public Vector4 EyeHigh, EyeLow, Color, Fade; }

    private sealed class Line
    {
        public required (Vector4 High, Vector4 Low)[] Places;
        public int Count, First = -1; // where they lie in the buffer
        public Vector3d Zero;
        public Rgb Color;
        public double Width, Opacity;
        public LineFade? Fade;
        public bool Sent;
    }

    private readonly GraphicsCard _card;
    private readonly SortedDictionary<int, Line> _lines = [];
    private readonly Owned<RenderPipeline> _pipeline;
    private Owned<Dawn.Buffer>? _numbers, _places;
    private Owned<BindGroup>? _group;
    private bool _anew = true;
    private int _count, _room, _roomForLines;

    public LinePainter(GraphicsCard card)
    {
        _card = card;
        using var shader = card.MakeShader("common", "lines");
        _pipeline = card.MakePipeline(shader, "vertex", "fragment", over: true, CompareFunction.Greater, writesDepth: false);
    }

    /// <param name="width">In dots.</param>
    /// <param name="opacity">From 0 to 1.</param>
    public void Set(int id, IReadOnlyList<Vector3d> km, Rgb color, double width, double opacity, LineFade? fade = null)
    {
        var line = Room(id, km.Count, grows: false);
        for (int k = 0; k < km.Count; k++) line.Places[k] = Frame.Split(km[k], 0, k == km.Count - 1 ? 1 : 0);
        Fill(line, km.Count, color, width, opacity, fade);
    }

    /// <summary>A line of pieces: pairs of ends. Pieces that meet are joined. It may grow in every picture: it has room for more.</summary>
    public void SetPieces(int id, IReadOnlyList<Vector3d> pairs, Rgb color, double width, double opacity, LineFade? fade = null)
    {
        if (pairs.Count % 2 != 0) throw new ArgumentException("Every piece has two ends.", nameof(pairs));
        int count = 0;
        for (int k = 0; k < pairs.Count; k += 2) count += k > 0 && pairs[k] == pairs[k - 1] ? 1 : 2;
        var line = Room(id, count, grows: true);
        int at = 0;
        for (int k = 0; k < pairs.Count; k += 2)
        {
            if (k == 0 || pairs[k] != pairs[k - 1]) line.Places[at++] = Frame.Split(pairs[k], 0, 0);
            line.Places[at++] = Frame.Split(pairs[k + 1], 0, k + 2 < pairs.Count && pairs[k + 2] == pairs[k + 1] ? 0 : 1);
        }
        Fill(line, count, color, width, opacity, fade);
    }

    private Line Room(int id, int count, bool grows)
    {
        if (_lines.TryGetValue(id, out var line) && line.Places.Length >= count) return line;
        _anew = true;
        return _lines[id] = new() { Places = new (Vector4, Vector4)[grows ? Math.Max(64, count + count / 2) : count], Zero = line?.Zero ?? Vector3d.Zero };
    }

    private static void Fill(Line line, int count, Rgb color, double width, double opacity, LineFade? fade)
    {
        for (int k = count; k < line.Places.Length; k++) line.Places[k] = (Vector4.Zero, new(0, 0, 0, 1)); // nothing
        (line.Count, line.Color, line.Width, line.Opacity, line.Fade, line.Sent) = (count, color, width, opacity, fade, false);
    }

    /// <summary>Another color, width, opacity and fading for a line that is there.</summary>
    public void Style(int id, Rgb color, double width, double opacity, LineFade? fade = null) { if (_lines.TryGetValue(id, out var line)) (line.Color, line.Width, line.Opacity, line.Fade) = (color, width, opacity, fade); }

    /// <summary>Where the line's zero is, from the body in the middle. It is there itself if nothing is said.</summary>
    public void Place(int id, Vector3d zeroKm) { if (_lines.TryGetValue(id, out var line)) line.Zero = zeroKm; }

    public void Remove(int id) => _anew |= _lines.Remove(id);

    /// <summary>How often all the lines were sent to the card together.</summary>
    internal int LaidOut { get; private set; }

    public void Draw(Frame frame)
    {
        if (_lines.Count == 0) return;
        Send();
        if (_count == 0) return;
        var numbers = new LineNumbers[_lines.Count];
        int k = 0;
        foreach (var line in _lines.Values)
        {
            var (high, low) = Frame.Split(frame.Camera.EyeKm - line.Zero, (float)line.Width, (float)(line.Fade?.GoneKm ?? 0));
            var place = line.Fade is { } f ? line.Zero + f.Center - frame.Camera.EyeKm : Vector3d.Zero;
            numbers[k++] = new() { EyeHigh = high, EyeLow = low, Color = new(line.Color.R / 255f, line.Color.G / 255f, line.Color.B / 255f, line.Count < 2 ? 0 : (float)line.Opacity), Fade = new((float)place.X, (float)place.Y, (float)place.Z, (float)(line.Fade?.WholeKm ?? 0)) };
        }
        _card.Write<LineNumbers>(_numbers!, numbers);
        frame.Paint(_pipeline, _group!, 6, _count - 1);
    }

    /// <summary>Sends the points of lines that have changed, or all of them if they have to lie elsewhere.</summary>
    private void Send()
    {
        if (_anew)
        {
            _anew = false;
            LaidOut++;
            _count = _lines.Values.Sum(l => l.Places.Length);
            if (_count == 0) return;
            if (_count > _room || _lines.Count > _roomForLines)
            {
                _group?.Dispose();
                _places?.Dispose();
                _numbers?.Dispose();
                (_room, _roomForLines) = (_count + _count / 2, _lines.Count + _lines.Count / 2 + 8);
                _places = _card.MakeBuffer((ulong)_room * 32, BufferUsage.Storage);
                _numbers = _card.MakeBuffer((ulong)_roomForLines * (ulong)Marshal.SizeOf<LineNumbers>(), BufferUsage.Storage);
                _group = _card.MakeGroup(_pipeline, (0, _card.Scene), (1, _numbers), (2, _places));
            }
            var all = new (Vector4, Vector4)[_count];
            int at = 0, index = 0;
            foreach (var line in _lines.Values)
            {
                Number(line, index++);
                line.Places.CopyTo(all, at);
                (line.First, line.Sent) = (at, true);
                at += line.Places.Length;
            }
            _card.Write<(Vector4, Vector4)>(_places!, all);
            return;
        }
        int number = 0;
        foreach (var line in _lines.Values)
        {
            if (!line.Sent)
            {
                Number(line, number);
                _card.Write<(Vector4, Vector4)>(_places!, line.Places, (ulong)line.First * 32);
                line.Sent = true;
            }
            number++;
        }
    }

    private static void Number(Line line, int index) { for (int k = 0; k < line.Places.Length; k++) line.Places[k].High.W = index; }

    public void Dispose()
    {
        _group?.Dispose();
        _places?.Dispose();
        _numbers?.Dispose();
        _pipeline.Dispose();
    }
}
