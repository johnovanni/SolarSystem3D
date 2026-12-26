using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// 2D overlay drawn on top of the 3D viewport: object name labels (with simple collision avoidance),
/// the selection ring, the spacecraft's marker, and the pin at its landing place. TextBlocks are pooled so per-frame updates do not allocate.
/// </summary>
public sealed class LabelOverlay
{
    private readonly Canvas _canvas;
    private readonly List<Border> _pool = new();
    private readonly List<TextBlock> _texts = new();
    private readonly List<Rect> _occupied = new();
    private readonly Dictionary<Color, SolidColorBrush> _brushes = new();
    private readonly Ellipse _selectionRing, _craftDot, _craftRing;
    /// <summary>The upright line at a landing place, in white on a wider dark one, and the dot at its foot.</summary>
    private readonly Rectangle _pinEdge, _pin;
    private readonly Ellipse _pinFoot;
    /// <summary>The spacecraft's marker and name, which even forced labels keep clear of.</summary>
    private Rect _craftArea = Rect.Empty;
    private int _used;

    /// <summary>The rings of the mission's other craft, which are shown but not followed: as many as have been needed, and how many are in use.</summary>
    private readonly List<Ellipse> _otherRings = new();
    private int _othersUsed;
    private const double BackingPadX = 3, BackingPadY = 1;
    private const double CraftRingSize = 16, CraftDotSize = 7, CraftFontSize = 14, OtherRingSize = 12;

    /// <summary>The view cube and its ring, in the bottom right corner of the view: a name is not put there.</summary>
    private const double ViewCubeSize = 75;
    private const double PinHeight = 24, PinWidth = 2, PinEdge = 1.5, PinFootSize = 7;
    private static readonly SolidColorBrush BackingBrush = MakeBacking();

    private static SolidColorBrush MakeBacking()
    {
        var b = new SolidColorBrush(Color.FromArgb(170, 8, 12, 20));
        b.Freeze();
        return b;
    }

    public LabelOverlay(Canvas canvas)
    {
        _canvas = canvas;
        _canvas.IsHitTestVisible = false;
        _selectionRing = new Ellipse
        {
            Width = 22, Height = 22, Stroke = new SolidColorBrush(Palette.Selection.ToWpf()), StrokeThickness = 1.5,
            Visibility = Visibility.Collapsed,
        };
        _canvas.Children.Add(_selectionRing);
        // The dark edge keeps the line visible in front of bright ground.
        _pinEdge = new Rectangle { Width = PinWidth + 2 * PinEdge, Height = PinHeight + PinEdge, Fill = BackingBrush, Visibility = Visibility.Collapsed };
        _pin = new Rectangle { Width = PinWidth, Height = PinHeight, Fill = Brushes.White, Visibility = Visibility.Collapsed };
        _pinFoot = new Ellipse { Width = PinFootSize, Height = PinFootSize, Fill = Brushes.White, Stroke = BackingBrush, StrokeThickness = 1, Visibility = Visibility.Collapsed };
        _canvas.Children.Add(_pinEdge);
        _canvas.Children.Add(_pin);
        _canvas.Children.Add(_pinFoot);
        // The dark filling keeps the marker visible in front of a bright planet.
        _craftRing = new Ellipse { Width = CraftRingSize, Height = CraftRingSize, Stroke = Brushes.White, StrokeThickness = 2, Fill = BackingBrush, Visibility = Visibility.Collapsed };
        _craftDot = new Ellipse { Width = CraftDotSize, Height = CraftDotSize, Fill = Brushes.White, Visibility = Visibility.Collapsed };
        _canvas.Children.Add(_craftRing);
        _canvas.Children.Add(_craftDot);
    }

    /// <summary>Where the names of the mission's craft are now, in the order drawn: the followed one first.</summary>
    public IReadOnlyList<Rect> CraftNames => _craftNames;
    private readonly List<Rect> _craftNames = [];

    public void Begin()
    {
        _used = _othersUsed = 0;
        _craftNames.Clear();
        _occupied.Clear();
        _craftArea = Rect.Empty;
    }

    /// <summary>Places a label to the right of a screen point.
    /// When <paramref name="force"/> is false the label is skipped if it would overlap an earlier one. A forced label only makes way for the
    /// spacecraft: it moves below the spacecraft's name, or above it at the bottom of the view.</summary>
    public bool TryAdd(string text, Point at, Color color, bool force = false, double fontSize = 12, bool backing = false)
    {
        double w = text.Length * fontSize * 0.55 + 4, h = fontSize + 4;
        if (backing) { w += 2 * BackingPadX; h += 2 * BackingPadY; }
        var rect = new Rect(at.X + 6, at.Y - h / 2, w, h);
        if (rect.Right < 0 || rect.Left > _canvas.ActualWidth || rect.Bottom < 0 || rect.Top > _canvas.ActualHeight) return false;
        if (!force)
            foreach (var r in _occupied)
                if (r.IntersectsWith(rect)) return false;
        if (force && rect.IntersectsWith(_craftArea)) // never true for the empty area
        {
            rect.Y = _craftArea.Bottom + 1;
            if (rect.Bottom > _canvas.ActualHeight) rect.Y = _craftArea.Top - h - 1;
        }
        Place(text, rect, color, fontSize, backing);
        return true;
    }

    /// <summary>
    /// Shows the spacecraft's marker (a white dot in a ring, always the same size) with its name beside it, or hides it for null. Call right
    /// after <see cref="Begin"/>, so that its name comes first. The name goes to the left of the marker where the view ends on the right, and where it would cover the view cube.
    /// </summary>
    /// <param name="landed">Whether it stands on the ground. The marker then has a short upright line, as a pin in a map.</param>
    /// <param name="comesFromLeft">
    /// For a craft coming down to a landing place that is marked: from which side. The name is then on that side, below the path, to leave the way ahead clear.
    /// </param>
    public void ShowCraft(string name, Point? at, bool landed = false, bool? comesFromLeft = null)
    {
        _craftDot.Visibility = _craftRing.Visibility = at is null ? Visibility.Collapsed : Visibility.Visible;
        ShowPin(landed ? at : null, foot: false);
        if (at is not Point p) return;
        foreach (var shape in new[] { _craftDot, _craftRing })
        {
            Canvas.SetLeft(shape, p.X - shape.Width / 2);
            Canvas.SetTop(shape, p.Y - shape.Height / 2);
        }
        const double gap = CraftRingSize / 2 + 5;
        double w = WidthOf(name, CraftFontSize), h = CraftFontSize + 4 + 2 * BackingPadY;
        double y = Math.Clamp(comesFromLeft is null ? p.Y - h / 2 : p.Y + 2, 0, Math.Max(0, _canvas.ActualHeight - h));
        // Drawn, the name is up to a pixel taller than counted here, so it keeps two pixels off.
        const double cubeRoom = ViewCubeSize + 2;
        var cube = new Rect(_canvas.ActualWidth - cubeRoom, _canvas.ActualHeight - cubeRoom, cubeRoom, cubeRoom);
        double left = p.X - gap - w;
        double x = p.X + gap + w > _canvas.ActualWidth || new Rect(p.X + gap, y, w, h).IntersectsWith(cube) || (comesFromLeft == true && left >= 0) ? left : p.X + gap;
        var rect = new Rect(x, y, w, h);
        Place(name, rect, Palette.Mission.ToWpf(), CraftFontSize, backing: true);
        _craftNames.Add(rect);
        _craftArea = Rect.Union(rect, new Rect(p.X - CraftRingSize / 2, p.Y - CraftRingSize / 2, CraftRingSize, CraftRingSize));
        _occupied.Add(_craftArea);
    }

    /// <summary>
    /// Marks the place where the spacecraft will land with a pin: an upright line on a dot, with its name. The spacecraft's name comes first, so call it
    /// after <see cref="ShowCraft"/>; null leaves the pin to that.
    /// </summary>
    /// <param name="comesFromLeft">As for <see cref="ShowCraft"/>. The name goes beyond the pin, away from the spacecraft, if there is room for it.</param>
    public void ShowLandingPlace(Point? at, bool comesFromLeft = true)
    {
        if (at is not Point p) return;
        ShowPin(p, foot: true);
        const string text = "Landing place";
        double toLeft = WidthOf(text, CraftFontSize) + 12; // TryAdd places it 6 to the right of the point
        if (p.X + toLeft - 6 > _canvas.ActualWidth || (!comesFromLeft && p.X + 6 - toLeft >= 0)) p.X -= toLeft;
        TryAdd(text, p, Colors.White, force: true, fontSize: CraftFontSize, backing: true);
    }

    /// <summary>
    /// Shows one of the mission's other craft, which the view does not follow: a smaller ring without the dot, so that it is not told from the followed craft by
    /// its name alone, with its name beside it. Call after <see cref="ShowCraft"/>, which comes first.
    /// </summary>
    public void ShowOtherCraft(string name, Point at)
    {
        if (_othersUsed == _otherRings.Count)
        {
            var made = new Ellipse { Width = OtherRingSize, Height = OtherRingSize, Stroke = Brushes.White, StrokeThickness = 2, Fill = BackingBrush };
            _otherRings.Add(made);
            _canvas.Children.Insert(_canvas.Children.IndexOf(_craftRing), made); // under the followed craft's marker
        }
        var ring = _otherRings[_othersUsed++];
        ring.Visibility = Visibility.Visible;
        Canvas.SetLeft(ring, at.X - OtherRingSize / 2);
        Canvas.SetTop(ring, at.Y - OtherRingSize / 2);
        const double gap = OtherRingSize / 2 + 5;
        double w = WidthOf(name, CraftFontSize), h = CraftFontSize + 4 + 2 * BackingPadY;
        var rect = new Rect(at.X + gap + w > _canvas.ActualWidth ? at.X - gap - w : at.X + gap, Math.Clamp(at.Y - h / 2, 0, Math.Max(0, _canvas.ActualHeight - h)), w, h);
        // Clear of the followed craft and of the names already there: below them if there is room, else above.
        bool Covers() => rect.IntersectsWith(_craftArea) || _craftNames.Exists(n => n.IntersectsWith(rect));
        if (Covers())
        {
            var taken = _craftNames.Append(_craftArea).Where(n => !n.IsEmpty && n.Left < rect.Right && n.Right > rect.Left).ToList();
            double asked = rect.Y;
            var free = taken.Select(n => n.Bottom + 1).Order().Where(y => y > asked && y + h <= _canvas.ActualHeight)
                .Concat(taken.Select(n => n.Top - h - 1).OrderDescending().Where(y => y < asked));
            foreach (double y in free)
            {
                rect.Y = y;
                if (!Covers()) break;
            }
        }
        Place(name, rect, Palette.Mission.ToWpf(), CraftFontSize, backing: true);
        _craftNames.Add(rect);
    }

    /// <summary>The width of a label with a backing.</summary>
    private static double WidthOf(string text, double fontSize) => text.Length * fontSize * 0.55 + 4 + 2 * BackingPadX;

    private void ShowPin(Point? at, bool foot)
    {
        _pin.Visibility = _pinEdge.Visibility = at is null ? Visibility.Collapsed : Visibility.Visible;
        _pinFoot.Visibility = at is not null && foot ? Visibility.Visible : Visibility.Collapsed;
        if (at is not Point p) return;
        double bottom = p.Y - (foot ? 0 : CraftRingSize / 2); // on top of the ring, if that is there
        Canvas.SetLeft(_pin, p.X - PinWidth / 2);
        Canvas.SetTop(_pin, bottom - PinHeight);
        Canvas.SetLeft(_pinEdge, p.X - _pinEdge.Width / 2);
        Canvas.SetTop(_pinEdge, bottom - _pinEdge.Height);
        Canvas.SetLeft(_pinFoot, p.X - PinFootSize / 2);
        Canvas.SetTop(_pinFoot, p.Y - PinFootSize / 2);
    }

    private void Place(string text, Rect rect, Color color, double fontSize, bool backing)
    {
        _occupied.Add(rect);
        Border box;
        TextBlock tb;
        if (_used < _pool.Count) { box = _pool[_used]; tb = _texts[_used]; }
        else
        {
            tb = new TextBlock { FontFamily = new FontFamily("Segoe UI") };
            box = new Border { Child = tb };
            _pool.Add(box);
            _texts.Add(tb);
            _canvas.Children.Add(box);
        }
        _used++;
        tb.Text = text;
        tb.FontSize = fontSize;
        tb.Foreground = BrushFor(color);
        if (backing)
        {
            box.Background = BackingBrush;
            box.CornerRadius = new CornerRadius(3);
            box.Padding = new Thickness(BackingPadX, BackingPadY, BackingPadX, BackingPadY);
        }
        else
        {
            box.Background = null;
            box.CornerRadius = default;
            box.Padding = default;
        }
        box.Visibility = Visibility.Visible;
        Canvas.SetLeft(box, rect.X);
        Canvas.SetTop(box, rect.Y);
    }

    /// <summary>The names shown since <see cref="Begin"/>.</summary>
    internal IEnumerable<string> Texts => _texts.Take(_used).Select(t => t.Text);

    public void End()
    {
        for (int k = _othersUsed; k < _otherRings.Count; k++) _otherRings[k].Visibility = Visibility.Collapsed;
        for (int k = _used; k < _pool.Count; k++)
            if (_pool[k].Visibility != Visibility.Collapsed) _pool[k].Visibility = Visibility.Collapsed;
    }

    public void ShowSelection(Point? at)
    {
        if (at is Point p)
        {
            Canvas.SetLeft(_selectionRing, p.X - _selectionRing.Width / 2);
            Canvas.SetTop(_selectionRing, p.Y - _selectionRing.Height / 2);
            _selectionRing.Visibility = Visibility.Visible;
        }
        else _selectionRing.Visibility = Visibility.Collapsed;
    }

    private SolidColorBrush BrushFor(Color c)
    {
        if (!_brushes.TryGetValue(c, out var b))
        {
            b = new SolidColorBrush(c);
            b.Freeze();
            _brushes[c] = b;
        }
        return b;
    }
}
