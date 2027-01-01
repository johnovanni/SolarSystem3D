using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using AstroCore.Astronomy;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Eclipses;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.SmallWorlds;
using SolarSystem3D.Core.Viewing;
using CoreRgb = SolarSystem3D.Core.Viewing.Rgb;

namespace SolarSystem3D.Desktop.Scene;

/// <summary>A name in the view, in units of the window.</summary>
/// <param name="Dot">For a place on a globe: where it is. It has a dot there, and its name a dark ground, so that it can be read on any map.</param>
/// <param name="IsBacked">The name of a spacecraft: it has a dark ground too.</param>
internal readonly record struct Name(string Text, Rect Place, CoreRgb Color, double Size, Point? Dot = null, bool IsBacked = false);

/// <summary>The names over the picture and the ring round the selected body. Mouse and touch go through it.</summary>
internal sealed class NameLayer : Control
{
    private const double AuKm = GlobeGeometry.AuKm;
    private const double Gap = 6, RingSize = 22, RingWidth = 1.5;
    /// <summary>Of places on globes: the dark ground goes beyond the letters by this, and the dot has a dark rim.</summary>
    private const double PadX = 3, PadY = 1, DotSize = 3, RimSize = 5.5, DotLift = 1.001;
    private static readonly IBrush Ground = new ImmutableSolidColorBrush(Color.FromArgb(170, 8, 12, 20)), Rim = new ImmutableSolidColorBrush(Color.FromRgb(8, 12, 20));
    private static readonly IPen WhitePen = new ImmutablePen(Brushes.White.ToImmutable(), 2);
    /// <summary>The mark of the craft that is followed is a white dot in a ring, that of another a smaller ring.</summary>
    private const double CraftRing = 16, CraftDot = 7, OtherRing = 12, CraftNameSize = 14;
    /// <summary>The upright line at a landing place, in white on a wider dark one, and the dot at its foot.</summary>
    private const double PinHeight = 24, PinWidth = 2, PinEdge = 1.5, PinFoot = 7;
    private static readonly IPen RimPen = new ImmutablePen(new ImmutableSolidColorBrush(Color.FromArgb(170, 8, 12, 20)));
    private const int MostAsteroids = 40, MostComets = 30, AsteroidsToTry = 5000;

    private readonly SceneContent _scene;
    private readonly Dictionary<(string, double, CoreRgb), FormattedText> _texts = [];
    private IReadOnlyList<Name> _names = [];
    private Point? _selection;
    private MissionMarks _marks = new(null, []);

    public NameLayer(SceneContent scene) => (_scene, IsHitTestVisible, ClipToBounds) = (scene, false, true);

    public IReadOnlyList<Name> Names => _names;
    /// <summary>The globe that fills the view, if names of places are asked for and none of them is in view, and the name that is nearest.</summary>
    public (CelestialBody World, string Nearest)? WithoutNames { get; private set; }

    /// <summary>Puts the names where the bodies are in the picture just made.</summary>
    public void Refresh()
    {
        if (_texts.Count > 2000) _texts.Clear();
        _names = Place(_scene, (text, size) => { var t = Text(text, size, default); return new(t.Width, t.Height); }, out var without);
        WithoutNames = without;
        _marks = _scene.Mission.Marks();
        _selection = SelectionPlace(_scene);
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        foreach (var (_, place) in _marks.Others) context.DrawEllipse(Ground, WhitePen, place, (OtherRing - 2) / 2, (OtherRing - 2) / 2);
        if (_marks.Craft is { } craft)
        {
            context.DrawEllipse(Ground, WhitePen, craft, (CraftRing - 2) / 2, (CraftRing - 2) / 2);
            context.DrawEllipse(Brushes.White, null, craft, CraftDot / 2, CraftDot / 2);
            if (_marks is { IsLanded: true, LandingPlace: null }) DrawPin(craft - new Point(0, CraftRing / 2)); // on top of the ring
        }
        if (_marks.LandingPlace is { } landing)
        {
            DrawPin(landing);
            context.DrawEllipse(Brushes.White, RimPen, landing, (PinFoot - 1) / 2, (PinFoot - 1) / 2);
        }
        if (_selection is { } at)
            context.DrawEllipse(null, new Pen(new SolidColorBrush(ToAvalonia(Palette.Selection)), RingWidth), at, (RingSize - RingWidth) / 2, (RingSize - RingWidth) / 2);
        foreach (var name in _names)
        {
            var text = Text(name.Text, name.Size, name.Color);
            if (name.Dot is null && !name.IsBacked) { context.DrawText(text, name.Place.Position); continue; }
            if (name.Dot is { } dot)
            {
                context.DrawEllipse(Rim, null, dot, RimSize / 2, RimSize / 2);
                context.DrawEllipse(new SolidColorBrush(ToAvalonia(name.Color)), null, dot, DotSize / 2, DotSize / 2);
            }
            context.FillRectangle(Ground, name.Place, name.IsBacked ? 3 : 0);
            context.DrawText(text, name.Place.Position + new Point(PadX, PadY));
        }

        void DrawPin(Point foot)
        {
            context.FillRectangle(Ground, new(foot.X - PinWidth / 2 - PinEdge, foot.Y - PinHeight - PinEdge, PinWidth + 2 * PinEdge, PinHeight + PinEdge));
            context.FillRectangle(Brushes.White, new(foot.X - PinWidth / 2, foot.Y - PinHeight, PinWidth, PinHeight));
        }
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
    public static Point? SelectionPlace(SceneContent scene) => scene switch
    {
        { System: null } => null,
        { Selected: null } => scene.Stars.SelectedNow is { Where: SkyName.Beside or SkyName.BesideTheRing } place ? new Sight(scene).Visible(scene.Stars.Far(place.Way)) : null,
        { Selected: Spacecraft craft } => craft == scene.System.Craft ? scene.Mission.Marks().Craft : null,
        _ => new Sight(scene).Visible(scene.At(scene.Selected), 20),
    };

    /// <summary>How many moons are in the picture: not those beside it, and not those behind a ball.</summary>
    public static int MoonsInView(SceneContent scene)
    {
        if (scene.VisibleMoons.Count == 0) return 0;
        var view = new Sight(scene);
        return scene.VisibleMoons.Count(m => view.Visible(scene.At(m), scene.PixelsAcross(scene.DrawnRadius(m), scene.At(m))) is not null || IsUnderTheEye(m));

        // From near its ground a moon's middle can be far beside the picture that its edge fills, as at Huygens' landing.
        bool IsUnderTheEye(NaturalSatellite m) => (scene.At(m) - scene.Camera.EyeKm).Length < 3 * scene.DrawnRadius(m) && scene.Camera.Sees(scene.At(m), scene.DrawnRadius(m));
    }

    /// <summary>
    /// Chooses the names to show, the most important first; one that would cover another is left out. The selected body, the Sun and moons that look large always have theirs, on another side or below the craft's if need be.
    /// </summary>
    /// <param name="measure">How large a text is at a size.</param>
    public static List<Name> Place(SceneContent scene, Func<string, double, Size> measure) => Place(scene, measure, out _);

    /// <param name="without">See <see cref="WithoutNames"/>.</param>
    public static List<Name> Place(SceneContent scene, Func<string, double, Size> measure, out (CelestialBody World, string Nearest)? without)
    {
        without = null;
        var names = new List<Name>();
        if (scene.System is not { } system) return names;
        var options = scene.Options;
        var view = new Sight(scene);

        // The spacecraft before everything else, so that nothing takes their place.
        List<Rect> marks = [];
        var found = scene.Mission.Marks(view);
        var (craftAt, others) = (found.Craft, found.Others);
        if (craftAt is { } place) marks.Add(Around(place, CraftRing));
        marks.AddRange(others.Select(o => Around(o.At, OtherRing)));
        if (found.LandingPlace is { } landing)
        {
            // The way ahead stays clear: the craft's name is on the side that it comes from, below its path, and the landing place's beyond the pin.
            marks.Add(new(landing.X - PinWidth / 2 - PinEdge, landing.Y - PinHeight - PinEdge, PinWidth + 2 * PinEdge, PinHeight + PinEdge + PinFoot / 2));
            if (craftAt is { } coming) AddCraft(system.Craft!.Name, coming, CraftRing, onTheLeft: found.FromTheLeft, below: true);
            AddCraft("Landing place", landing, 2, onTheLeft: !found.FromTheLeft, color: new(255, 255, 255));
        }
        else if (craftAt is { } mark) AddCraft(system.Craft!.Name, mark, CraftRing);
        foreach (var (other, at) in others) AddCraft(other.Name, at, OtherRing);
        int ofCraft = names.Count;

        if (scene.Selected is { } selected and not Spacecraft && view.Visible(scene.At(selected), 20) is { } s) Add(selected.Name, s, Palette.Selection, 13, always: true);
        foreach (var body in scene.ShownApart) Label(body, Palette.SmallBodyLabel, 14, always: true);
        if (scene.Origin is Asteroid or Comet && !scene.ShownApart.Contains(scene.Origin)) Label(scene.Origin, Palette.SmallBodyLabel, 14, always: true);
        if (options.LabelPlanets)
        {
            if (scene.Watched is null) Label(system.Sun, Palette.PlanetLabel, 13, always: true); // one looks at the Sun then, and its name would be in the way
            foreach (var p in system.Planets.Reverse()) Label(p, Palette.PlanetLabel, 13); // the crowded inner planets give way
        }
        if (options.LabelDwarfPlanets && options.ShowDwarfPlanets) foreach (var d in system.DwarfPlanets) Label(d, Palette.DwarfLabel, 12);
        if (options.LabelMoons)
            foreach (var m in scene.VisibleMoons.Where(m => (!m.IsIrregular || options.LabelIrregularMoons) &&
                         scene.PixelsAcross((m.Position - m.Parent!.Position).Length * AuKm, scene.At(m.Parent!)) > (m.IsIrregular ? 60 : 30)).OrderBy(m => m.IsIrregular).ThenByDescending(m => m.RadiusKm))
                Label(m, Palette.MoonLabel, 11, always: LooksLarge(m));
        if (options.LabelFeatures) without = LabelPlaces();
        if (options.LabelAsteroids && options.ShowAsteroids && scene.Watched is null)
        {
            var bright = scene.AsteroidsByBrightness;
            Parallel.For(0, Math.Min(AsteroidsToTry, bright.Count), k => bright[k].UpdatePosition(scene.JdTT));
            LabelMost(bright.Take(AsteroidsToTry), MostAsteroids, Palette.SmallBodyLabel);
        }
        if (options.LabelComets && options.ShowComets && scene.Watched is null)
        {
            var comets = system.Comets.ToArray();
            Parallel.ForEach(comets, c => c.UpdatePosition(scene.JdTT));
            LabelMost(comets.Where(c => c.Position.Length < 6 && c.IsPlausiblyPresent(scene.JdTT)).OrderBy(c => c.Position.Length).Concat(comets.Where(c => c.IsNumberedPeriodic && c.Position.Length >= 6)),
                MostComets, Palette.CometMarker);
        }
        if (options.ShowEclipticGrid && scene.Watched is null)
        {
            var sun = scene.At(system.Sun);
            foreach (double r in OrbitLines.GridRadii) OnGrid($"{r:0} AU", r, -60);
            OnGrid("♈ Vernal equinox", OrbitLines.GridRadii[^1] * OrbitLines.EquinoxLine, 0);
            void OnGrid(string text, double au, double degrees)
            {
                if (view.Visible(sun + new Vector3d(Math.Cos(degrees * Math.PI / 180), Math.Sin(degrees * Math.PI / 180), 0) * (au * AuKm)) is { } at) Add(text, at, Palette.GridLabel, 10);
            }
        }
        if (scene.Stars.SelectedNow is { } known && view.Visible(scene.Stars.Far(known.Way)) is { } there) Add(known.Text, Put(known.Text, known.Way, there, 13, known.Where), Palette.Selection, 13, always: true);
        foreach (var (text, way, color, size, where) in scene.Stars.Names())
            if (view.Visible(scene.Stars.Far(way)) is { } at) Add(text, Put(text, way, at, size, where), color, size);
        DarkenOnTheSun();
        return names;

        Point Put(string text, Vector3d way, Point at, double size, SkyName where) => where switch
        {
            SkyName.InTheMiddle => new(at.X - Gap - measure(text, size).Width / 2, at.Y),
            SkyName.UnderTheLine => new(at.X, at.Y + size),
            SkyName.BesideTheRing => new(at.X + scene.Stars.RingAt(way), at.Y),
            _ => at,
        };

        static Rect Around(Point at, double wide) => new(at.X - wide / 2, at.Y - wide / 2, wide, wide);

        // Always there: to the right of its mark or to the left, or else below or above what is in its way.
        // On a side that is asked for it stays, a little higher or lower if need be, as long as there is a place.
        void AddCraft(string text, Point at, double ring, bool? onTheLeft = null, bool below = false, CoreRgb? color = null)
        {
            var (w, h) = measure(text, CraftNameSize);
            (w, h) = (w + 2 * PadX, h + 2 * PadY);
            double right = at.X + ring / 2 + 5, left = at.X - ring / 2 - 5 - w, highest = Math.Max(0, view.Size.Height - h);
            Rect? first = null;
            double[] sides = onTheLeft == true ? [left, right] : [right, left];
            int[] steps = [0, 1, -1, 2, -2, 3, -3, 4, -4];
            foreach (var (x, step) in onTheLeft is null ? steps.SelectMany(s => sides.Select(x => (x, s))) : sides.SelectMany(x => steps.Select(s => (x, s))))
            {
                var place = new Rect(x, Math.Clamp((below ? at.Y + 2 : at.Y - h / 2) + step * (h / 2 + 2), 0, highest), w, h);
                if (place.Left < 0 || place.Right > view.Size.Width) continue;
                first ??= place;
                if (names.Exists(n => n.Place.Intersects(place)) || marks.Exists(m => m.Intersects(place)) || scene.Covered.Any(c => c.Intersects(place))) continue;
                names.Add(new(text, place, color ?? Palette.Mission, CraftNameSize, IsBacked: true));
                return;
            }
            names.Add(new(text, first ?? new(Math.Max(0, left), Math.Clamp(at.Y - h / 2, 0, highest), w, h), color ?? Palette.Mission, CraftNameSize, IsBacked: true));
        }

        bool LooksLarge(CelestialBody body) => scene.PixelsAcross(2 * scene.DrawnRadius(body), scene.At(body)) >= GlobeThresholds.FineBallPx && scene.Camera.Sees(scene.At(body), scene.DrawnRadius(body));

        (CelestialBody, string)? LabelPlaces()
        {
            (CelestialBody, string)? none = null;
            double widest = 0;
            foreach (var (body, spec, globe) in scene.Globes)
                Of(body, spec, globe.Km, globe.RadiusKm, globe.Turn, eye => FeatureNames.MinCosForCamera(eye.Length / globe.RadiusKm), f =>
                    view.Visible(globe.Km + globe.Turn * GlobeGeometry.SurfacePoint(spec, f.LatDeg, f.LonEastDeg) * (globe.RadiusKm * DotLift)));
            foreach (var (body, world, shape) in view.Shapes)
                if (SmallWorlds.MapOf(world) is { } map)
                    Of(body, map, shape.Shape.Km, shape.Shape.RadiusKm, shape.Shape.Turn, _ => 0, f =>
                    {
                        // On the hills, wherever the ground is there; and one can be behind another.
                        var (sinLat, cosLat) = Math.SinCos(f.LatDeg * Math.PI / 180);
                        var (sinLon, cosLon) = Math.SinCos(f.LonEastDeg * Math.PI / 180);
                        if (shape.Body.GroundBelow(new(cosLat * cosLon, cosLat * sinLon, sinLat)) is not { } ground) return null;
                        return view.Visible(shape.InThePicture(ground * 1.002), onTheGroundOf: body);
                    });
            return none;

            void Of(CelestialBody body, GlobeSpec spec, Vector3d middle, double radius, Matrix3d turn, Func<Vector3d, double> minCos, Func<FeatureName, Point?> placeOf)
            {
                double size = scene.PixelsAcross(2 * radius, middle);
                if (size < GlobeThresholds.NamesPx || FeaturesOf(spec) is not { Count: > 0 } features) return;
                // Drawn a hundred times as large, Earth has the whole Moon in it: nothing of that is seen, so its places have no names.
                if (scene.Balls.Any(b => b.Body != body && b.Ball.RadiusKm > radius && (b.Ball.Km - middle).LengthSquared < b.Ball.RadiusKm * b.Ball.RadiusKm)) return;
                var eye = turn.Transpose() * (scene.Camera.EyeKm - middle);
                int before = names.Count;
                foreach (var f in FeatureNames.Facing(features, eye, minCos: minCos(eye))) if (placeOf(f) is { } at) Add(f.Name, at, Palette.FeatureLabel, 12, isPlace: true);
                if (size > widest && eye.Length > radius && scene.Camera.Sees(middle, radius))
                    (none, widest) = (names.Count == before ? (body, FeatureNames.Nearest(features, eye)!.Name) : null, size);
            }
        }

        void LabelMost(IEnumerable<CelestialBody> bodies, int most, CoreRgb color)
        {
            foreach (var body in bodies) if (body != scene.Origin && !scene.ShownApart.Contains(body) && Label(body, color, 11) && --most == 0) return;
        }

        bool Label(CelestialBody body, CoreRgb color, double size, bool always = false) => body != scene.Selected && view.Visible(scene.At(body)) is { } at && Add(body.Name, at, color, size, always, beside: Beside(body));

        // A planet before the Sun is a black disk, and its name is not to lie on that.
        double Beside(CelestialBody body) => scene.Watched is null ? 0 : scene.PixelsAcross(2 * body.RadiusKm, scene.At(body)) / 2;

        bool Add(string text, Point at, CoreRgb color, double size, bool always = false, bool isPlace = false, double beside = 0)
        {
            double Gap = NameLayer.Gap + beside;
            var (w, h) = measure(text, size);
            if (isPlace) (w, h) = (w + 2 * PadX, h + 2 * PadY);
            // The last places are just below the names of craft that are in the way. Of others, such as one far down the picture, they would be nowhere near the body.
            foreach (var place in always ? Places().Concat(names.Take(ofCraft).Where(n => Places().Any(n.Place.Intersects)).Select(n => new Rect(at.X + Gap, n.Place.Bottom + 1, w, h))) : Places().Take(1))
                if (place.Right >= 0 && place.Left <= view.Size.Width && place.Bottom >= 0 && place.Top <= view.Size.Height && !names.Exists(n => n.Place.Intersects(place)) && !marks.Exists(m => m.Intersects(place)) && !scene.Covered.Any(c => c.Intersects(place)))
                {
                    names.Add(new(text, place, color, size, isPlace ? at : null));
                    return true;
                }
            return false;
            IEnumerable<Rect> Places() => [new(at.X + Gap, at.Y - h / 2, w, h), new(at.X - Gap - w, at.Y - h / 2, w, h), new(at.X + Gap, at.Y + h / 2 + 1, w, h), new(at.X + Gap, at.Y - 1.5 * h - 1, w, h)];
        }

        // Light letters cannot be read on the Sun.
        void DarkenOnTheSun()
        {
            if (scene.Watched is null || view.Visible(scene.At(system.Sun)) is not { } sun) return;
            double radius = scene.PixelsAcross(2 * ShadowCasters.SunKm, scene.At(system.Sun)) / 2;
            for (int k = 0; k < names.Count; k++)
                if (names[k] is { IsBacked: false } name && Point.Distance(name.Place.Center, sun) < radius) names[k] = name with { Color = Palette.OnTheSun };
        }
    }

    private static readonly Dictionary<string, IReadOnlyList<FeatureName>> Features = [];

    private static IReadOnlyList<FeatureName>? FeaturesOf(GlobeSpec spec)
    {
        if (spec.FeatureFile is not { } file) return null;
        if (!Features.TryGetValue(file, out var read)) Features[file] = read = FeatureNames.Load(file);
        return read;
    }
}
