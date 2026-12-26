using AstroCore.Astronomy;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.Drawing;

/// <summary>A line as it was given. See <see cref="LinePainter"/>.</summary>
public sealed record LineLayer(IReadOnlyList<Vector3d> Km, Rgb Color, double Width, double Opacity, Vector3d Zero);

/// <summary>Dots as they were given: either places or orbits. See <see cref="DotPainter"/>.</summary>
public sealed record DotLayer(IReadOnlyList<Vector3d>? Places, IReadOnlyList<OrbitDot>? Orbits, Rgb Color, double Size, Vector3d Zero)
{
    public int Count => Places?.Count ?? Orbits!.Count;
}

/// <summary>
/// Balls, lines and dots, each under a number of its own. It keeps what was given, so that things can be set before there is a card, and a new card gets them all again after the old one was lost.
/// </summary>
public sealed class Layers
{
    private readonly SortedDictionary<int, LineLayer> _lines = [];
    private readonly SortedDictionary<int, DotLayer> _dots = [];
    private IReadOnlyList<Ball> _balls = [];
    private (BallPainter Balls, LinePainter Lines, DotPainter Dots)? _painters;

    public IReadOnlyList<Ball> Balls => _balls;
    public IReadOnlyDictionary<int, LineLayer> Lines => _lines;
    public IReadOnlyDictionary<int, DotLayer> Dots => _dots;

    public void SetBalls(IReadOnlyList<Ball> balls) { _balls = balls; _painters?.Balls.Set(balls); }

    /// <param name="km">From the line's zero (<see cref="PlaceLine"/>). Do not change the list afterwards.</param>
    public void SetLine(int id, IReadOnlyList<Vector3d> km, Rgb color, double width, double opacity = 1)
    {
        _lines[id] = new(km, color, width, opacity, _lines.TryGetValue(id, out var before) ? before.Zero : Vector3d.Zero);
        _painters?.Lines.Set(id, km, color, width, opacity);
    }

    public void StyleLine(int id, Rgb color, double width, double opacity = 1)
    {
        if (!_lines.TryGetValue(id, out var line) || (line.Color, line.Width, line.Opacity) == (color, width, opacity)) return;
        _lines[id] = line with { Color = color, Width = width, Opacity = opacity };
        _painters?.Lines.Style(id, color, width, opacity);
    }

    public void PlaceLine(int id, Vector3d zeroKm)
    {
        if (!_lines.TryGetValue(id, out var line) || line.Zero == zeroKm) return;
        _lines[id] = line with { Zero = zeroKm };
        _painters?.Lines.Place(id, zeroKm);
    }

    public void RemoveLine(int id) { if (_lines.Remove(id)) _painters?.Lines.Remove(id); }

    public void SetPlaces(int id, IReadOnlyList<Vector3d> km, Rgb color, double size)
    {
        _dots[id] = new(km, null, color, size, ZeroOf(id));
        _painters?.Dots.SetPlaces(id, km, color, size);
    }

    public void SetOrbits(int id, IReadOnlyList<OrbitDot> orbits, Rgb color, double size)
    {
        _dots[id] = new(null, orbits, color, size, ZeroOf(id));
        _painters?.Dots.SetOrbits(id, orbits, color, size);
    }

    private Vector3d ZeroOf(int id) => _dots.TryGetValue(id, out var before) ? before.Zero : Vector3d.Zero;

    public void StyleDots(int id, Rgb color, double size)
    {
        if (!_dots.TryGetValue(id, out var dots) || (dots.Color, dots.Size) == (color, size)) return;
        _dots[id] = dots with { Color = color, Size = size };
        _painters?.Dots.Style(id, color, size);
    }

    public void PlaceDots(int id, Vector3d zeroKm)
    {
        if (!_dots.TryGetValue(id, out var dots) || dots.Zero == zeroKm) return;
        _dots[id] = dots with { Zero = zeroKm };
        _painters?.Dots.Place(id, zeroKm);
    }

    public void RemoveDots(int id) { if (_dots.Remove(id)) _painters?.Dots.Remove(id); }

    // ------------------------------------------------------------------ the card

    public void Open(GraphicsCard card)
    {
        var p = (Balls: new BallPainter(card), Lines: new LinePainter(card), Dots: new DotPainter(card));
        _painters = p;
        p.Balls.Set(_balls);
        foreach (var (id, line) in _lines) { p.Lines.Set(id, line.Km, line.Color, line.Width, line.Opacity); p.Lines.Place(id, line.Zero); }
        foreach (var (id, dots) in _dots)
        {
            if (dots.Orbits is { } orbits) p.Dots.SetOrbits(id, orbits, dots.Color, dots.Size);
            else p.Dots.SetPlaces(id, dots.Places!, dots.Color, dots.Size);
            p.Dots.Place(id, dots.Zero);
        }
    }

    public void Close()
    {
        if (_painters is not { } p) return;
        _painters = null;
        p.Balls.Dispose();
        p.Lines.Dispose();
        p.Dots.Dispose();
    }

    public void Draw(Frame frame)
    {
        if (_painters is not { } p) throw new InvalidOperationException("No card is open.");
        p.Balls.Draw(frame); // they hide what is behind them
        p.Dots.Draw(frame);
        p.Lines.Draw(frame); // seen where they pass in front of dots
    }
}
