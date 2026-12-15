using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// 2D overlay drawn on top of the 3D viewport: object name labels (with simple collision avoidance),
/// the selection ring, and the spacecraft's marker. TextBlocks are pooled so per-frame updates do not allocate.
/// </summary>
public sealed class LabelOverlay
{
    private readonly Canvas _canvas;
    private readonly List<Border> _pool = new();
    private readonly List<TextBlock> _texts = new();
    private readonly List<Rect> _occupied = new();
    private readonly Dictionary<Color, SolidColorBrush> _brushes = new();
    private readonly Ellipse _selectionRing, _craftDot, _craftRing;
    /// <summary>The spacecraft's marker and name, which even forced labels keep clear of.</summary>
    private Rect _craftArea = Rect.Empty;
    private int _used;
    private const double BackingPadX = 3, BackingPadY = 1;
    private const double CraftRingSize = 16, CraftDotSize = 7, CraftFontSize = 14;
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
            Width = 22, Height = 22, Stroke = new SolidColorBrush(Palette.Selection), StrokeThickness = 1.5,
            Visibility = Visibility.Collapsed,
        };
        _canvas.Children.Add(_selectionRing);
        // The dark filling keeps the marker visible in front of a bright planet.
        _craftRing = new Ellipse { Width = CraftRingSize, Height = CraftRingSize, Stroke = Brushes.White, StrokeThickness = 2, Fill = BackingBrush, Visibility = Visibility.Collapsed };
        _craftDot = new Ellipse { Width = CraftDotSize, Height = CraftDotSize, Fill = Brushes.White, Visibility = Visibility.Collapsed };
        _canvas.Children.Add(_craftRing);
        _canvas.Children.Add(_craftDot);
    }

    public void Begin()
    {
        _used = 0;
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
    /// after <see cref="Begin"/>, so that its name comes first. The name goes to the left of the marker where the view ends on the right.
    /// </summary>
    public void ShowCraft(string name, Point? at)
    {
        _craftDot.Visibility = _craftRing.Visibility = at is null ? Visibility.Collapsed : Visibility.Visible;
        if (at is not Point p) return;
        foreach (var shape in new[] { _craftDot, _craftRing })
        {
            Canvas.SetLeft(shape, p.X - shape.Width / 2);
            Canvas.SetTop(shape, p.Y - shape.Height / 2);
        }
        const double gap = CraftRingSize / 2 + 5;
        double w = name.Length * CraftFontSize * 0.55 + 4 + 2 * BackingPadX, h = CraftFontSize + 4 + 2 * BackingPadY;
        double x = p.X + gap + w <= _canvas.ActualWidth ? p.X + gap : p.X - gap - w;
        double y = Math.Clamp(p.Y - h / 2, 0, Math.Max(0, _canvas.ActualHeight - h));
        var rect = new Rect(x, y, w, h);
        Place(name, rect, Palette.Mission, CraftFontSize, backing: true);
        _craftArea = Rect.Union(rect, new Rect(p.X - CraftRingSize / 2, p.Y - CraftRingSize / 2, CraftRingSize, CraftRingSize));
        _occupied.Add(_craftArea);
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

    public void End()
    {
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
