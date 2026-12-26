using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Rendering;
using AstroCore.Astronomy;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Views;

/// <summary>
/// A small cube over the picture that turns with the view: it shows from which side one looks, by the axes of the ecliptic. A click on a side looks from there. Only the cube itself takes the
/// mouse, not the corners round it.
/// </summary>
internal sealed class ViewCube : Control, ICustomHitTest
{
    /// <summary>A side: its name, the way out of it, and what is up on it.</summary>
    internal sealed record Side(string Name, Vector3d Out, Vector3d Up);

    public static IReadOnlyList<Side> Sides { get; } =
    [
        new("+X", new(1, 0, 0), new(0, 0, 1)), new("−X", new(-1, 0, 0), new(0, 0, 1)),
        new("+Y", new(0, 1, 0), new(0, 0, 1)), new("−Y", new(0, -1, 0), new(0, 0, 1)),
        new("N", new(0, 0, 1), new(0, 1, 0)), new("S", new(0, 0, -1), new(0, 1, 0)),
    ];

    /// <summary>Half an edge, as a part of the control's width: so that a corner that points to the side is still inside.</summary>
    private const double Half = 0.28;
    /// <summary>A side seen flatter than this cannot be clicked on: the name on it could not be read either.</summary>
    private const double LeastSeen = 0.08;
    private static readonly IBrush Text = new ImmutableSolidColorBrush(Color.FromRgb(0xD8, 0xDE, 0xE9)), Under = new ImmutableSolidColorBrush(Color.FromRgb(0xFF, 0xD8, 0x4D));
    private static readonly IPen Edge = new ImmutablePen(new ImmutableSolidColorBrush(Color.FromRgb(0x87, 0x92, 0xA8)), 1);

    private Vector3d _look = new(0, 1, 0), _up = new(0, 0, 1);
    private Side? _under;

    public ViewCube()
    {
        (Width, Height, Opacity) = (84, 84, 0.75);
        Cursor = new Cursor(StandardCursorType.Hand);
        ToolTip.SetTip(this, "From which side you look: N and S are north and south of the plane of Earth's orbit, +X is the side of the vernal equinox. Click a side to look from there, and again to look from the opposite one.");
        AutomationProperties.SetName(this, "View cube: the keys X, Y and N look from a side");
        ToolTip.SetPlacement(this, PlacementMode.Left); // beside the mouse it would lie over the cube, and take the click
        PointerMoved += (_, e) => Show(SideAt(e.GetPosition(this)));
        PointerExited += (_, _) => Show(null);
        PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || SideAt(e.GetPosition(this)) is not { } side) return;
            e.Handled = true;
            Chosen?.Invoke(side);
        };
    }

    /// <summary>A side was clicked on.</summary>
    public event Action<Side>? Chosen;

    /// <summary>Turns the cube as the camera looks now.</summary>
    public void Follow(ViewCamera camera)
    {
        Vector3d look = camera.LookKm, up = camera.UpKm;
        if ((look - _look).Length + (up - _up).Length < 1e-4) return;
        (_look, _up) = (look, up);
        InvalidateVisual();
    }

    /// <summary>The sides that one sees, and how to put what is drawn on a flat side of 2 x 2 into the picture of the cube.</summary>
    internal IEnumerable<(Side Side, Matrix Place, double Seen)> Seen()
    {
        double size = Half * Bounds.Width;
        Vector3d right = Vector3d.Cross(_look, _up);
        Point On(Vector3d v) => new(Vector3d.Dot(v, right) * size, -Vector3d.Dot(v, _up) * size);
        foreach (var side in Sides)
        {
            double seen = -Vector3d.Dot(side.Out, _look);
            if (seen <= 1e-6) continue;
            Point across = On(Vector3d.Cross(-side.Out, side.Up)), down = On(-side.Up), middle = On(side.Out);
            yield return (side, new(across.X, across.Y, down.X, down.Y, Bounds.Width / 2 + middle.X, Bounds.Height / 2 + middle.Y), seen);
        }
    }

    internal Side? SideAt(Point at)
    {
        foreach (var (side, place, seen) in Seen())
            if (seen >= LeastSeen && place.TryInvert(out var back) && back.Transform(at) is var p && Math.Abs(p.X) <= 1 && Math.Abs(p.Y) <= 1) return side;
        return null;
    }

    public bool HitTest(Point point) => SideAt(point) is not null;

    private void Show(Side? side)
    {
        if (side == _under) return;
        _under = side;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        foreach (var (side, place, seen) in Seen())
        {
            byte light = (byte)(20 + 32 * seen);
            var (a, b, c, d) = (place.Transform(new(-1, -1)), place.Transform(new(1, -1)), place.Transform(new(1, 1)), place.Transform(new(-1, 1)));
            var shape = new StreamGeometry();
            using (var draw = shape.Open())
            {
                draw.BeginFigure(a, true);
                foreach (var p in new[] { b, c, d }) draw.LineTo(p);
                draw.EndFigure(true);
            }
            context.DrawGeometry(new ImmutableSolidColorBrush(Color.FromRgb(light, (byte)(light * 1.3), (byte)(light * 1.9))), Edge, shape);
            if (seen < 0.25) continue;
            var text = new FormattedText(side.Name, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(FontFamily.Default, weight: FontWeight.SemiBold), 20, side == _under ? Under : Text);
            using (context.PushTransform(Matrix.CreateTranslation(-text.Width / 2, -text.Height / 2) * Matrix.CreateScale(1 / (Half * Bounds.Width), 1 / (Half * Bounds.Width)) * place)) context.DrawText(text, default);
        }
    }
}
