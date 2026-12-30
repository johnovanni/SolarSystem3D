using Avalonia;
using Avalonia.Input;

namespace SolarSystem3D.Desktop.Controllers;

/// <summary>
/// What mouse, fingers and arrow keys mean on the picture. Left button or one finger: turn. Right or middle button: slide the picture. Wheel, or two fingers: nearer and farther. A press that does
/// not move is a click.
/// </summary>
internal sealed class Gestures
{
    /// <summary>A press that moves no farther than this is a click.</summary>
    private const double Still = 4;
    /// <summary>The speed of a drag is taken from its last part, this long; slower than the least, it does not turn on.</summary>
    private const double LastPartMs = 100, LeastSpeed = 250, MostSpeed = 4000;
    /// <summary>What a press of an arrow key adds to the speed of turning, and moves with Shift.</summary>
    private const double KeySpeed = 57, KeySlide = 25;

    /// <summary>When something happened, in ms. Tests, whose pictures take long, have a clock of their own.</summary>
    internal Func<PointerEventArgs, ulong> Time { get; set; } = e => e.Timestamp;

    private readonly InputElement _view;
    private readonly SceneController _to;
    private readonly Dictionary<IPointer, Point> _fingers = [];
    private readonly Queue<(ulong Ms, Point At)> _trail = new();
    private (IPointer Pointer, Point From, bool Turns)? _press;
    private bool _dragged, _again; // _again: the second press of a double-click
    private Point _last;

    public Gestures(InputElement view, SceneController to)
    {
        (_view, _to) = (view, to);
        view.Focusable = true;
        view.PointerPressed += OnPressed;
        view.PointerMoved += OnMoved;
        view.PointerReleased += OnReleased;
        view.PointerCaptureLost += (_, e) =>
        {
            _fingers.Remove(e.Pointer);
            if (_press?.Pointer == e.Pointer) _press = null;
            LetGo();
        };
        view.PointerWheelChanged += (_, e) => { _to.Wheel(e.Delta.Y); e.Handled = true; };
        view.PointerTouchPadGestureMagnify += (_, e) => { _to.Pinch(1 / Math.Max(0.1, 1 + e.Delta.X)); e.Handled = true; };
        view.KeyDown += OnKey;
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        _view.Focus();
        var point = e.GetCurrentPoint(_view);
        e.Pointer.Capture(_view);
        e.Handled = true;
        _to.Press();
        if (e.Pointer.Type == PointerType.Touch)
        {
            _fingers[e.Pointer] = point.Position;
            if (_fingers.Count > 1) { _press = null; return; }
        }
        else if (_press is not null) return; // a second button during a drag means nothing
        bool left = point.Properties.IsLeftButtonPressed;
        if (!left && !point.Properties.IsRightButtonPressed && !point.Properties.IsMiddleButtonPressed) return;
        _press = (e.Pointer, point.Position, left);
        (_dragged, _again, _last) = (false, e.ClickCount > 1, point.Position);
        _trail.Clear();
        _trail.Enqueue((Time(e), point.Position));
        if (left && e.ClickCount == 2) _to.DoubleClick(point.Position);
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        var at = e.GetPosition(_view);
        if (_fingers.Count > 1 && _fingers.ContainsKey(e.Pointer))
        {
            var (middle, apart) = Span();
            _fingers[e.Pointer] = at;
            var (now, then) = Span();
            _to.Slide(now.X - middle.X, now.Y - middle.Y);
            if (apart > 1 && then > 1) _to.Pinch(apart / then);
            return;
        }
        if (_fingers.ContainsKey(e.Pointer)) _fingers[e.Pointer] = at;
        if (_press is not { } press || press.Pointer != e.Pointer) return;
        if (!_dragged && Length(at - press.From) <= Still) return;
        _dragged = true; // and the way so far counts
        if (press.Turns) _to.Turn(at.X - _last.X, at.Y - _last.Y);
        else _to.Slide(at.X - _last.X, at.Y - _last.Y);
        _last = at;
        _trail.Enqueue((Time(e), at));
    }

    private void LetGo() { if (_press is null && _fingers.Count == 0) _to.Release(); }

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        LiftOff(e);
        LetGo();
    }

    private void LiftOff(PointerReleasedEventArgs e)
    {
        _fingers.Remove(e.Pointer);
        if (_press is not { } press || press.Pointer != e.Pointer) return;
        var held = e.GetCurrentPoint(_view).Properties;
        if (press.Turns ? held.IsLeftButtonPressed : held.IsRightButtonPressed || held.IsMiddleButtonPressed) return; // another button was let go
        _press = null;
        e.Handled = true;
        var at = e.GetPosition(_view);
        if (!_dragged)
        {
            if (press.Turns && !_again) _to.Click(at); // the camera flies already after a double-click: something else is under the mouse
            return;
        }
        if (!press.Turns) return;
        if (_trail.Count < 2 || Time(e) - _trail.Last().Ms > LastPartMs) return; // it was held still before
        while (_trail.Count > 2 && Time(e) - _trail.Peek().Ms > LastPartMs) _trail.Dequeue(); // two at least, for a computer that is slow
        var (from, where) = _trail.Peek();
        double seconds = Math.Max(Time(e) - from, 10) / 1000.0;
        var speed = (at - where) / seconds;
        if (Length(speed) is var fast && fast >= LeastSpeed) _to.TurnOn(speed.X * Math.Min(1, MostSpeed / fast), speed.Y * Math.Min(1, MostSpeed / fast));
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers is not (KeyModifiers.None or KeyModifiers.Shift)) return;
        Point way = e.Key switch { Key.Left => new(-1, 0), Key.Right => new(1, 0), Key.Up => new(0, -1), Key.Down => new(0, 1), _ => default };
        if (way != default && e.KeyModifiers == KeyModifiers.Shift) _to.Slide(way.X * KeySlide, way.Y * KeySlide);
        else if (way != default) _to.TurnOn(way.X * KeySpeed, way.Y * KeySpeed);
        else if (e.Key is Key.PageUp or Key.Add or Key.OemPlus || e.KeySymbol == "+") _to.Wheel(1);
        else if (e.Key is Key.PageDown or Key.Subtract or Key.OemMinus || e.KeySymbol == "-") _to.Wheel(-1);
        else return;
        e.Handled = true;
    }

    /// <summary>The point between the first two fingers, and how far apart they are.</summary>
    private (Point Middle, double Apart) Span()
    {
        var two = _fingers.Values.Take(2).ToArray();
        return ((two[0] + two[1]) / 2, Length(two[1] - two[0]));
    }

    private static double Length(Point p) => Math.Sqrt(p.X * p.X + p.Y * p.Y);
}
