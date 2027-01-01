using AstroCore.Astronomy;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.Drawing;

/// <summary>A line as it was given. See <see cref="LinePainter"/>.</summary>
/// <param name="InPieces">The points are pairs of ends, and not one after another along the line.</param>
public sealed record LineLayer(IReadOnlyList<Vector3d> Km, Rgb Color, double Width, double Opacity, Vector3d Zero, bool InPieces = false, LineFade? Fade = null);

/// <summary>Dots as they were given: either places or orbits. See <see cref="DotPainter"/>.</summary>
public sealed record DotLayer(IReadOnlyList<Vector3d>? Places, IReadOnlyList<OrbitDot>? Orbits, Rgb Color, double Size, Vector3d Zero)
{
    public int Count => Places?.Count ?? Orbits!.Count;
}

/// <summary>
/// The sky, globes, balls, shapes, rings, lines and dots. It keeps what was given, so that things can be set before there is a card, and a new card gets them all again after the old one was lost. Only the maps of the globes
/// are too large for that: they have to be set again after <see cref="Open"/>.
/// </summary>
public sealed class Layers
{
    private readonly SortedDictionary<int, LineLayer> _lines = [];
    private readonly SortedDictionary<int, DotLayer> _dots = [];
    private IReadOnlyList<Ball> _balls = [];
    private (GlobePainter Globes, BallPainter Balls, ShapePainter Shapes, RingPainter Rings, LinePainter Lines, DotPainter Dots, SkyPainter Sky)? _painters;
    private IReadOnlyList<Globe> _globes = [];
    private IReadOnlyList<Shape> _shapes = [];
    private IReadOnlyList<Rings> _rings = [];
    private Vector3d? _light;

    /// <summary>What is behind all the rest. Null: black.</summary>
    public Sky? Sky { get; private set; }
    public void SetSky(Sky? sky) { Sky = sky; _painters?.Sky.Set(sky); }

    public IReadOnlyList<Ball> Balls => _balls;
    public IReadOnlyDictionary<int, LineLayer> Lines => _lines;
    public IReadOnlyDictionary<int, DotLayer> Dots => _dots;

    public void SetBalls(IReadOnlyList<Ball> balls) { _balls = balls; _painters?.Balls.Set(balls, _light); }

    public IReadOnlyList<Globe> Globes => _globes;
    public void SetGlobes(IReadOnlyList<Globe> globes) { _globes = globes; _painters?.Globes.Set(globes, _light); }

    public IReadOnlyList<Shape> Shapes => _shapes;
    public void SetShapes(IReadOnlyList<Shape> shapes) { _shapes = shapes; _painters?.Shapes.Set(shapes, _light); }

    public IReadOnlyList<Rings> Rings => _rings;
    public void SetRings(IReadOnlyList<Rings> rings) { _rings = rings; _painters?.Rings.Set(rings, _light); }

    /// <summary>Where the light comes from that globes, shapes, rings and balls are lit by. With null it is the first ball that glows.</summary>
    public void SetLight(Vector3d? km)
    {
        _light = km;
        _painters?.Globes.Set(_globes, km);
        _painters?.Balls.Set(_balls, km);
        _painters?.Shapes.Set(_shapes, km);
        _painters?.Rings.Set(_rings, km);
    }

    /// <summary>Gives a globe or a shape its map. It is sent to the card with the next pictures.</summary>
    /// <returns>False if there is no card to send it to.</returns>
    public bool SetMap(int id, MapPicture map)
    {
        _painters?.Globes.SetMap(id, map);
        return _painters is not null;
    }

    public void RemoveMap(int id) => _painters?.Globes.RemoveMap(id);
    /// <summary>The width of a map that is on the card, or 0.</summary>
    public int MapWidth(int id) => _painters?.Globes.WidthOf(id) ?? 0;
    /// <summary>A map is still on its way to the card.</summary>
    public bool MapsAreComing => _painters?.Globes.IsLoading ?? false;

    /// <param name="km">From the line's zero (<see cref="PlaceLine"/>). Do not change the list afterwards.</param>
    public void SetLine(int id, IReadOnlyList<Vector3d> km, Rgb color, double width, double opacity = 1, LineFade? fade = null)
    {
        _lines[id] = new(km, color, width, opacity, _lines.TryGetValue(id, out var before) ? before.Zero : Vector3d.Zero, Fade: fade);
        _painters?.Lines.Set(id, km, color, width, opacity, fade);
    }

    /// <summary>The same for a line of pieces, which may grow in every picture.</summary>
    /// <param name="pairs">Pairs of ends. Pieces that meet are joined.</param>
    public void SetPieces(int id, IReadOnlyList<Vector3d> pairs, Rgb color, double width, double opacity = 1, LineFade? fade = null)
    {
        _lines[id] = new(pairs, color, width, opacity, _lines.TryGetValue(id, out var before) ? before.Zero : Vector3d.Zero, InPieces: true, fade);
        _painters?.Lines.SetPieces(id, pairs, color, width, opacity, fade);
    }

    public void StyleLine(int id, Rgb color, double width, double opacity = 1, LineFade? fade = null)
    {
        if (!_lines.TryGetValue(id, out var line) || (line.Color, line.Width, line.Opacity, line.Fade) == (color, width, opacity, fade)) return;
        _lines[id] = line with { Color = color, Width = width, Opacity = opacity, Fade = fade };
        _painters?.Lines.Style(id, color, width, opacity, fade);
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

    /// <summary>How many cards there have been. When it changes, all maps are gone.</summary>
    public int Cards { get; private set; }
    public bool IsOpen => _painters is not null;

    public void Open(GraphicsCard card)
    {
        Cards++;
        List<IDisposable> made = [];
        try
        {
            var globes = Made(new GlobePainter(card));
            _painters = (globes, Made(new BallPainter(card)), Made(new ShapePainter(card, globes)), Made(new RingPainter(card)), Made(new LinePainter(card)), Made(new DotPainter(card)), Made(new SkyPainter(card)));
        }
        catch
        {
            foreach (var painter in made) painter.Dispose(); // Close knows only of all seven
            throw;
        }
        var p = _painters.Value;

        T Made<T>(T painter) where T : IDisposable { made.Add(painter); return painter; }

        p.Sky.Set(Sky);
        p.Globes.Set(_globes, _light);
        p.Balls.Set(_balls, _light);
        p.Shapes.Set(_shapes, _light);
        p.Rings.Set(_rings, _light);
        foreach (var (id, line) in _lines) 
        {
            if (line.InPieces) p.Lines.SetPieces(id, line.Km, line.Color, line.Width, line.Opacity, line.Fade);
            else p.Lines.Set(id, line.Km, line.Color, line.Width, line.Opacity, line.Fade);
            p.Lines.Place(id, line.Zero);
        }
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
        p.Globes.Dispose();
        p.Balls.Dispose();
        p.Shapes.Dispose();
        p.Rings.Dispose();
        p.Lines.Dispose();
        p.Dots.Dispose();
        p.Sky.Dispose();
    }

    public void Draw(Frame frame)
    {
        if (_painters is not { } p) throw new InvalidOperationException("No card is open.");
        p.Globes.Prepare(frame); // first: the shapes use its maps
        p.Shapes.Prepare(frame);
        p.Rings.Prepare(frame);
        p.Sky.Draw(frame); // behind everything
        p.Globes.Draw(frame); // they hide what is behind them
        p.Balls.Draw(frame);
        p.Shapes.Draw(frame); // with their dust, which veils only what is empty
        p.Globes.Air.Draw(frame); // over what shines through it
        p.Rings.Draw(frame); // what is behind them shines through
        p.Dots.Draw(frame);
        p.Lines.Draw(frame); // seen where they pass in front of dots
    }
}
