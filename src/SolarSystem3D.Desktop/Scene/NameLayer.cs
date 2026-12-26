using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Viewing;
using CoreRgb = SolarSystem3D.Core.Viewing.Rgb;

namespace SolarSystem3D.Desktop.Scene;

/// <summary>A name in the view, in units of the window.</summary>
internal readonly record struct Name(string Text, Rect Place, CoreRgb Color, double Size);

/// <summary>The names over the picture and the ring round the selected body. Mouse and touch go through it.</summary>
internal sealed class NameLayer : Control
{
    private const double AuKm = GlobeGeometry.AuKm;
    /// <summary>A ball smaller than this hides no names.</summary>
    private const double HidesFrom = 3;
    private const double Gap = 6, RingSize = 22, RingWidth = 1.5;
    private const int MostAsteroids = 40, MostComets = 30, AsteroidsToTry = 5000;

    private readonly SceneContent _scene;
    private readonly Dictionary<(string, double, CoreRgb), FormattedText> _texts = [];
    private IReadOnlyList<Name> _names = [];
    private Point? _selection;

    public NameLayer(SceneContent scene) => (_scene, IsHitTestVisible, ClipToBounds) = (scene, false, true);

    public IReadOnlyList<Name> Names => _names;

    /// <summary>Puts the names where the bodies are in the picture just made.</summary>
    public void Refresh()
    {
        if (_texts.Count > 2000) _texts.Clear();
        _names = Place(_scene, (text, size) => { var t = Text(text, size, default); return new(t.Width, t.Height); });
        _selection = SelectionPlace(_scene);
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        if (_selection is { } at)
            context.DrawEllipse(null, new Pen(new SolidColorBrush(ToAvalonia(Palette.Selection)), RingWidth), at, (RingSize - RingWidth) / 2, (RingSize - RingWidth) / 2);
        foreach (var name in _names) context.DrawText(Text(name.Text, name.Size, name.Color), name.Place.Position);
    }

    private FormattedText Text(string text, double size, CoreRgb color)
    {
        if (!_texts.TryGetValue((text, size, color), out var made))
            _texts[(text, size, color)] = made = new(text, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Typeface.Default, size, new SolidColorBrush(ToAvalonia(color)));
        return made;
    }

    private static Color ToAvalonia(CoreRgb c) => Color.FromRgb(c.R, c.G, c.B);

    // ------------------------------------------------------------------ where they go

    /// <summary>Where the ring round the selected body is, or null: nothing is selected, or it is out of view or behind a ball.</summary>
    public static Point? SelectionPlace(SceneContent scene) => scene.Selected is { } body && scene.System is not null ? new View(scene).Visible(scene.At(body), 20) : null;

    /// <summary>
    /// Chooses the names to show, the most important first; one that would cover another is left out. The selected body, the Sun and moons that look large always have theirs, on another side if need be.
    /// </summary>
    /// <param name="measure">How large a text is at a size.</param>
    public static List<Name> Place(SceneContent scene, Func<string, double, Size> measure)
    {
        var names = new List<Name>();
        if (scene.System is not { } system) return names;
        var options = scene.Options;
        var view = new View(scene);

        if (scene.Selected is { } selected && view.Visible(scene.At(selected), 20) is { } s) Add(selected.Name, s, Palette.Selection, 13, always: true);
        if (scene.Origin is Asteroid or Comet) Label(scene.Origin, Palette.SmallBodyLabel, 14, always: true);
        if (options.LabelPlanets)
        {
            Label(system.Sun, Palette.PlanetLabel, 13, always: true);
            foreach (var p in system.Planets.Reverse()) Label(p, Palette.PlanetLabel, 13); // the crowded inner planets give way
        }
        if (options.LabelDwarfPlanets && options.ShowDwarfPlanets) foreach (var d in system.DwarfPlanets) Label(d, Palette.DwarfLabel, 12);
        if (options.LabelMoons)
            foreach (var m in scene.VisibleMoons.Where(m => (!m.IsIrregular || options.LabelIrregularMoons) &&
                         scene.PixelsAcross((m.Position - m.Parent!.Position).Length * AuKm, scene.At(m.Parent!)) > (m.IsIrregular ? 60 : 30)).OrderBy(m => m.IsIrregular).ThenByDescending(m => m.RadiusKm))
                Label(m, Palette.MoonLabel, 11, always: LooksLarge(m));
        if (options.LabelAsteroids && options.ShowAsteroids)
        {
            var bright = scene.AsteroidsByBrightness;
            Parallel.For(0, Math.Min(AsteroidsToTry, bright.Count), k => bright[k].UpdatePosition(scene.JdTT));
            LabelMost(bright.Take(AsteroidsToTry), MostAsteroids, Palette.SmallBodyLabel);
        }
        if (options.LabelComets && options.ShowComets)
        {
            var comets = system.Comets.ToArray();
            Parallel.ForEach(comets, c => c.UpdatePosition(scene.JdTT));
            LabelMost(comets.Where(c => c.Position.Length < 6 && c.IsPlausiblyPresent(scene.JdTT)).OrderBy(c => c.Position.Length).Concat(comets.Where(c => c.IsNumberedPeriodic && c.Position.Length >= 6)),
                MostComets, Palette.CometMarker);
        }
        if (options.ShowEclipticGrid)
        {
            var sun = scene.At(system.Sun);
            foreach (double r in OrbitLines.GridRadii) OnGrid($"{r:0} AU", r, -60);
            OnGrid("♈ Vernal equinox", OrbitLines.GridRadii[^1] * OrbitLines.EquinoxLine, 0);
            void OnGrid(string text, double au, double degrees)
            {
                if (view.Visible(sun + new Vector3d(Math.Cos(degrees * Math.PI / 180), Math.Sin(degrees * Math.PI / 180), 0) * (au * AuKm)) is { } at) Add(text, at, Palette.GridLabel, 10);
            }
        }
        return names;

        bool LooksLarge(CelestialBody body) => scene.PixelsAcross(2 * scene.DrawnRadius(body), scene.At(body)) >= GlobeThresholds.FineBallPx && scene.Camera.Sees(scene.At(body), scene.DrawnRadius(body));

        void LabelMost(IEnumerable<CelestialBody> bodies, int most, CoreRgb color)
        {
            foreach (var body in bodies) if (body != scene.Origin && Label(body, color, 11) && --most == 0) return;
        }

        bool Label(CelestialBody body, CoreRgb color, double size, bool always = false) => body != scene.Selected && view.Visible(scene.At(body)) is { } at && Add(body.Name, at, color, size, always);

        bool Add(string text, Point at, CoreRgb color, double size, bool always = false)
        {
            var (w, h) = measure(text, size);
            foreach (var place in Places().Take(always ? 4 : 1))
                if (place.Right >= 0 && place.Left <= view.Size.Width && place.Bottom >= 0 && place.Top <= view.Size.Height && !names.Exists(n => n.Place.Intersects(place)))
                {
                    names.Add(new(text, place, color, size));
                    return true;
                }
            return false;
            IEnumerable<Rect> Places() => [new(at.X + Gap, at.Y - h / 2, w, h), new(at.X - Gap - w, at.Y - h / 2, w, h), new(at.X + Gap, at.Y + h / 2 + 1, w, h), new(at.X + Gap, at.Y - 1.5 * h - 1, w, h)];
        }
    }

    /// <summary>What the camera sees, in units of the window, and what is behind a ball.</summary>
    private sealed class View
    {
        private readonly SceneContent _scene;
        private readonly List<Sphere> _balls;

        public View(SceneContent scene)
        {
            _scene = scene;
            Size = new(scene.Camera.Width / scene.DotsPerPixel, scene.Camera.Height / scene.DotsPerPixel);
            _balls = [.. scene.Balls.Where(b => scene.PixelsAcross(2 * b.Ball.RadiusKm, b.Ball.Km) >= HidesFrom).Select(b => new Sphere(b.Ball.Km, b.Ball.RadiusKm))];
        }

        public Size Size { get; }

        /// <summary>Where a place is in the view, or null: outside it by more than a margin, or behind a ball.</summary>
        public Point? Visible(Vector3d km, double margin = 0) =>
            _scene.Camera.Project(km) is { } p && _scene.Camera.IsInPicture(p, margin * _scene.DotsPerPixel) && !Occlusion.IsHidden(_scene.Camera.EyeKm, km, _balls) ? new(p.X / _scene.DotsPerPixel, p.Y / _scene.DotsPerPixel) : null;
    }
}
