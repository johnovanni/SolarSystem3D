using Avalonia;
using Avalonia.Media.Imaging;
using AstroCore.Astronomy;
using AstroCore.Stars;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Sky;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Drawing;
using Star = AstroCore.Stars.Star;

namespace SolarSystem3D.Desktop.Scene;

/// <summary>Where a name goes: beside its place, or beside the ring around it, in the middle over it, or beside it and lower, so that the line of the ecliptic does not go through it.</summary>
internal enum SkyName { Beside, BesideTheRing, InTheMiddle, UnderTheLine }

/// <summary>
/// Decides what is behind the bodies, from a star set: the stars, the Milky Way, the ecliptic and the constellations. The set is a folder of files beside the program, read when stars are first asked for. Any other set can
/// take its place while the app runs (<see cref="Use"/>). The painter, <see cref="SkyPainter"/>, knows nothing of all this.
/// </summary>
/// <param name="folder">Where the set is. Null: beside the program.</param>
internal sealed class StarSky(SceneContent scene, string? folder = null)
{
    private const string OwnSet = "real-sky";
    private const double Degree = Math.PI / 180;
    /// <summary>In units of the window.</summary>
    private const double FigureWidth = 1, EclipticWidth = 1.1, MarkWidth = 1.3;
    /// <summary>The Milky Way of NASA's picture is made for a dark room, and here it would outshine the stars.</summary>
    private const double PictureStrength = 0.36;
    /// <summary>How much of a star's own color it has. In its full color Aldebaran looks like an asteroid of the main belt.</summary>
    private const double Tint = 0.5;
    private const double FigureStrength = 0.85, EclipticStrength = 0.75;
    /// <summary>So far that it makes no difference where in the Solar System the eye is.</summary>
    private const double FarKm = 1e15;
    private const double MarkDegrees = 0.7;
    /// <summary>A star is hit from this far, in units of the window.</summary>
    private const double Reach = 8;

    /// <summary>The lines round the sky, which are the same for every date: dashes of a degree, and across them a mark every 30 degrees.</summary>
    private static readonly Vector3d[] Ecliptic =
    [
        .. Enumerable.Range(0, 180).SelectMany(k => new[] { OnEcliptic(2 * k + 0.5), OnEcliptic(2 * k + 1.5) }),
        .. Enumerable.Range(0, 12).SelectMany(k => new[] { OnEcliptic(30 * k, -0.7), OnEcliptic(30 * k, 0.7) }),
    ];

    /// <summary>A ring with a cross where the Sun goes, and a ring alone where it comes from.</summary>
    private static readonly Vector3d[] SunsWay =
    [
        .. Ring(SolarApex.Way), .. Ring(-SolarApex.Way),
        .. Enumerable.Range(0, 2).SelectMany(k => new[] { Around(SolarApex.Way, MarkDegrees, 90 * k), Around(SolarApex.Way, MarkDegrees, 90 * k + 180) }),
    ];

    private readonly string _folder = folder ?? StarSet.FolderOf(OwnSet);
    private StarSet? _chosen, _own;
    private string _mistake = "", _pictureMistake = "";
    private Vector3d[] _ways = [];
    private Dictionary<int, int> _numbers = [];
    private SkyStar[] _stars = [];
    private Vector3d[] _figures = [];
    private List<(string Name, Vector3d Way)> _figureNames = [];
    private (StarSet Set, int Year)? _madeFor;
    private (SkyLine[] Lines, bool Figures, StarFigure? Chosen, bool Sun, double Width)? _lines;
    private (StarSet Set, MapPicture? Picture)? _picture;
    private Task _reading = Task.CompletedTask;

    /// <summary>The set that is shown, or was last. Null until stars are asked for, and if the app's own has a mistake.</summary>
    public StarSet? Set => _chosen ?? _own;
    /// <summary>What to say on screen if something is wrong with the set, or "".</summary>
    public string Note { get; private set; } = "";
    /// <summary>The picture of the Milky Way is there, or is not wanted.</summary>
    public bool IsIdle => _reading.IsCompleted;
    /// <summary>The star, constellation or mark that was chosen.</summary>
    public SkyPlace? Selected { get; set; }

    /// <summary>Shows other stars from the next picture on. Null: the app's own again.</summary>
    public void Use(StarSet? set) => _chosen = set;

    /// <summary>The names of the constellations and where they go.</summary>
    public IReadOnlyList<(string Name, Vector3d Way)> FigureNames => _figureNames;

    /// <summary>Where a star of the set stands, along the axes of the scene, of length 1. The same from everywhere in the Solar System.</summary>
    public Vector3d WayTo(Star star) => _ways[_numbers[star.Id]];

    /// <summary>The same for anything in the sky. Null if it is not in the set that is shown.</summary>
    public Vector3d? WayTo(SkyPlace place)
    {
        if (place is SunsWayPlace sun) return sun.Way;
        if (Find() is not { } set) return null;
        Make(set);
        return !IsInTheSet(place) ? null : place is StarPlace { Star: var star } ? WayTo(star) : _figureNames.Find(f => f.Name == place.Name).Way;
    }

    /// <summary>The set to search in. It is read now if it was not yet.</summary>
    public StarSet? Find()
    {
        if (Set is null && _mistake == "") Read();
        return Set;
    }

    private bool IsInTheSet(SkyPlace place) => place switch
    {
        StarPlace { Star: var star } => Set!.Find(star.Id) == star,
        FigurePlace { Figure: var figure } => figure.Lines.Count > 0 && Set!.Figures.Contains(figure),
        _ => HasSunsWay,
    };

    /// <summary>A place to look for in the picture, in a direction.</summary>
    public Vector3d Far(Vector3d way) => scene.Camera.EyeKm + way * FarKm;

    /// <summary>How far a mark's ring is from its middle, in units of the window.</summary>
    public double RingAt(Vector3d way) => scene.PixelsAcross(MarkDegrees * Degree * FarKm, Far(way));

    private bool IsShown => scene.Options.ShowStars && Set is not null && scene.Layers.Sky is { Strength: > 0.2 };
    private bool HasLines => scene.Watched is null;
    /// <summary>It is our Sun's way, and means nothing among the stars of a game.</summary>
    private bool HasSunsWay => _chosen is null;

    // ------------------------------------------------------------------ a picture

    public void Update()
    {
        Note = "";
        if (!scene.Options.ShowStars) { scene.Layers.SetSky(null); return; }
        if (Find() is not { } set)
        {
            Note = _mistake;
            scene.Layers.SetSky(null);
            return;
        }
        Make(set);
        Note = _pictureMistake;
        double dots = scene.DotsPerPixel, bright = scene.Options.StarBrightness;
        scene.Layers.SetSky(new()
        {
            Stars = _stars, Lines = Lines(dots), Picture = PictureOf(set), PictureAxes = Frames.EclipticFromEquatorial, PictureStrength = PictureStrength * bright, StarSize = dots * scene.Options.MarkerSize, StarStrength = bright,
            Strength = Through(),
        });
    }

    private void Read()
    {
        try { _own = StarSet.Load(_folder); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { _mistake = "The stars cannot be shown: " + e.Message; }
    }

    /// <summary>The places of the stars, for the middle of the nearest year: the fastest of them moves a hundredth of a degree in seven years.</summary>
    private void Make(StarSet set)
    {
        double year = 2000 + (scene.JdTT - AstroTime.J2000) / 365.25;
        if (_madeFor is { } made && made.Set == set && made.Year == (int)Math.Round(year)) return;
        bool same = _madeFor?.Set == set;
        _madeFor = (set, (int)Math.Round(year));
        _ways = [.. set.Stars.Select(s => Frames.EclipticFromEquatorial * s.Direction(Math.Round(year) - set.Epoch))];
        if (!same)
        {
            _numbers = set.Stars.Select((s, k) => (s.Id, k)).ToDictionary(x => x.Id, x => x.k);
            if (Selected is not null && !IsInTheSet(Selected)) Selected = null;
            _pictureMistake = "";
        }
        _stars = [.. set.Stars.Select((s, k) => new SkyStar(_ways[k], StarLight.Size(s.Magnitude), StarLight.Strength(s.Magnitude), ColorOf(s)))];
        _figures = [.. set.Figures.SelectMany(Pairs)];
        _figureNames = [.. set.Figures.Where(f => f.Lines.Count > 0).Select(f => (f.Name, PlaceOf(f)))];
        if (_lines is { Figures: true } or { Chosen: not null }) _lines = null;
    }

    private static Rgb ColorOf(Star star)
    {
        var (r, g, b) = Star.ColorOf(star.ColorIndex);
        return new(Part(r), Part(g), Part(b));
        static byte Part(double c) => (byte)Math.Round(255 * (1 - Tint * (1 - c)));
    }

    /// <summary>In the middle of its stars; if that is far from all its lines, as with the two parts of Serpens, on the line nearest to it.</summary>
    private Vector3d PlaceOf(StarFigure figure)
    {
        var middles = figure.Lines.Select(l => (_ways[_numbers[l.From]] + _ways[_numbers[l.To]]).Normalized()).ToList();
        var sum = middles.Aggregate(Vector3d.Zero, (s, m) => s + m);
        if (!(sum.Length > 1e-6)) return middles[0];
        var middle = sum.Normalized();
        var nearest = middles.MinBy(m => (m - middle).Length);
        return (nearest - middle).Length > 8 * Degree ? nearest : middle;
    }

    private static IEnumerable<Vector3d> Ring(Vector3d way) => Enumerable.Range(0, 24).SelectMany(k => new[] { Around(way, MarkDegrees, 15 * k), Around(way, MarkDegrees, 15 * (k + 1)) });

    /// <summary>A place some degrees from another, in a direction counted from the one along the ecliptic.</summary>
    private static Vector3d Around(Vector3d way, double off, double direction)
    {
        var along = Vector3d.Cross(new(0, 0, 1), way).Normalized();
        var (sin, cos) = Math.SinCos(direction * Degree);
        return (way + Math.Tan(off * Degree) * (cos * along + sin * Vector3d.Cross(way, along))).Normalized();
    }

    private static Vector3d OnEcliptic(double longitude, double latitude = 0)
    {
        var (sin, cos) = Math.SinCos(longitude * Degree);
        var (high, wide) = Math.SinCos(latitude * Degree);
        return new(cos * wide, sin * wide, high);
    }

    /// <summary>The same lists as long as nothing about them changes, so that the card gets them once.</summary>
    private SkyLine[] Lines(double dots)
    {
        if (!HasLines) return [];
        bool figures = scene.Options.ShowConstellations && _figures.Length > 0;
        var chosen = (Selected as FigurePlace)?.Figure;
        if (_lines is { } made && made.Figures == figures && made.Chosen == chosen && made.Sun == HasSunsWay && made.Width == dots) return made.Lines;
        List<SkyLine> lines = [];
        if (figures) lines.Add(new(_figures, Palette.Constellation, FigureWidth * dots, FigureStrength));
        if (chosen is not null) lines.Add(new(Pairs(chosen), Palette.Selection, FigureWidth * dots, FigureStrength));
        if (HasSunsWay) lines.Add(new(SunsWay, Palette.SunsWay, MarkWidth * dots, 1));
        lines.Add(new(Ecliptic, Palette.Ecliptic, EclipticWidth * dots, EclipticStrength));
        _lines = ([.. lines], figures, chosen, HasSunsWay, dots);
        return _lines.Value.Lines;
    }

    private Vector3d[] Pairs(StarFigure figure) => [.. figure.Lines.SelectMany(l => new[] { _ways[_numbers[l.From]], _ways[_numbers[l.To]] })];

    /// <summary>Read in the background, once there is a card to draw it.</summary>
    private MapPicture? PictureOf(StarSet set)
    {
        if (_picture is { } known && known.Set == set) return known.Picture;
        if (set.Picture is not { } file || !scene.Layers.IsOpen) return null;
        if (!_reading.IsCompleted) return null;
        _picture = (set, null);
        _reading = ReadPicture();
        return null;

        async Task ReadPicture()
        {
            try
            {
                var picture = await Task.Run(() =>
                {
                    using var bitmap = new Bitmap(file);
                    return MapPicture.FromBgra(GlobeMaps.PixelsOf(bitmap), bitmap.PixelSize.Width, bitmap.PixelSize.Height);
                });
                if (_picture?.Set == set) _picture = (set, picture);
            }
            catch (Exception e) { if (_picture?.Set == set) _pictureMistake = "The picture of the sky cannot be shown: " + e.Message; }
        }
    }

    /// <summary>How much of the sky comes through the air and the clouds round the eye.</summary>
    private double Through()
    {
        double least = 1;
        foreach (var (body, ball) in scene.Balls)
        {
            if (body is not (Planet or NaturalSatellite) || (scene.Camera.EyeKm - ball.Km).Length > 1.5 * scene.DrawnRadius(body)) continue;
            if (body.Id == StarLight.EarthId && !scene.Options.ShowEarthAir) continue;
            var (sphere, pole, ratio) = scene.FormOf(body, ball);
            var up = scene.Camera.EyeKm - sphere.Centre;
            double height = ((up + pole * (Vector3d.Dot(up, pole) * (1 / ratio - 1))).Length / sphere.Radius - 1) * body.RadiusKm; // in a planet drawn too large, as in the real one
            var sun = scene.At(scene.System!.Sun) - scene.Camera.EyeKm;
            least = Math.Min(least, StarLight.Through(body.Id, height, 90 - Math.Atan2(Vector3d.Cross(up, sun).Length, Vector3d.Dot(up, sun)) / Degree));
        }
        return least;
    }

    // ------------------------------------------------------------------ names and clicks

    /// <summary>The names that are asked for, the most important first, with their places in the sky.</summary>
    public IEnumerable<(string Text, Vector3d Way, Rgb Color, double Size, SkyName Where)> Names()
    {
        if (!IsShown || !HasLines) yield break;
        for (int k = 0; k < 12; k++) yield return ($"Ecliptic {30 * k}°", OnEcliptic(30 * k), Palette.EclipticLabel, 10, SkyName.UnderTheLine);
        if (HasSunsWay) foreach (var place in SunsWays) if (place != Selected) yield return (place.Name, place.Way, Palette.SunsWay, 12, SkyName.BesideTheRing);
        if (scene.Options.ShowConstellations) foreach (var (name, way) in _figureNames) if (name != (Selected as FigurePlace)?.Name) yield return (name, way, Palette.ConstellationLabel, 12, SkyName.InTheMiddle);
        if (scene.Options.LabelStars) foreach (var star in Set!.Stars.Where(s => s.Name != "" && s != (Selected as StarPlace)?.Star).OrderBy(s => s.Magnitude)) yield return (star.Name, WayTo(star), Palette.StarLabel, 11, SkyName.Beside);
    }

    private static readonly SunsWayPlace[] SunsWays = [SunsWayPlace.Apex, SunsWayPlace.Antapex];

    /// <summary>What was chosen, if stars are shown: its name and where it is.</summary>
    public (string Text, Vector3d Way, SkyName Where)? SelectedNow =>
        Selected is { } place && IsShown && IsInTheSet(place) && WayTo(place) is { } way ? (place.Name, way, place is FigurePlace ? SkyName.InTheMiddle : place is SunsWayPlace ? SkyName.BesideTheRing : SkyName.Beside) : null;

    /// <summary>The star or mark that a click means, a bright star before a faint one beside it, or null.</summary>
    /// <param name="click">In units of the window.</param>
    public SkyPlace? At(Point click)
    {
        if (!IsShown) return null;
        var view = new Sight(scene);
        var (best, least) = ((SkyPlace?)null, double.PositiveInfinity);
        Star? bestStar = null;
        if (HasSunsWay && HasLines) foreach (var place in SunsWays) if (Score(place.Way, 0) is { } score) (best, least) = (place, score);
        foreach (var star in Set!.Stars) if (Score(WayTo(star), star.Magnitude) is { } score) (bestStar, least) = (star, score);
        return bestStar is null ? best : new StarPlace(bestStar);

        double? Score(Vector3d way, double magnitude)
        {
            if (scene.Camera.Project(Far(way)) is not { } dots) return null;
            double off = Point.Distance(new(dots.X / scene.DotsPerPixel, dots.Y / scene.DotsPerPixel), click), score = off + Math.Max(0, magnitude) / 2;
            return off <= Reach && score < least && view.Visible(Far(way)) is not null ? score : null;
        }
    }
}
