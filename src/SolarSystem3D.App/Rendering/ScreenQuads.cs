using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// Four-sided shapes that keep their size on the screen, as HelixToolkit's lines and points are made of: where the camera is, and the mesh.
/// <para>
/// HelixToolkit makes every shape in the scene again, over 20,000 of them, whenever the camera has moved at all. But the shapes are in the right
/// place from anywhere. Only their size and the way they face are made for one place of the camera. So here they are kept until the camera has moved by
/// a twentieth of its distance from the nearest of them, or has turned by a degree: until then they are at most a twentieth too thick or too thin, a small
/// part of a pixel. Once it stands still they are made again, exactly for where it is.
/// </para>
/// <para>
/// Known fault: with the camera very close to something, WPF rounds the depth of what is far away, and parts of thin lines there are missing. That is so
/// with HelixToolkit's lines too, but up to two and a half times as much with shapes that are kept. A nearest distance some 300 times as large cures it, but cuts
/// off what is near.
/// </para>
/// </summary>
internal sealed class ScreenQuads
{
    /// <summary>A mesh is made for at least this many shapes.</summary>
    private const int Fewest = 256;

    /// <summary>How far the camera may move, as a part of its distance from the nearest shape, and turn, before the shapes are made again.</summary>
    public const double MayMove = 0.05;
    private const double MayTurnDegrees = 1;

    /// <summary>The camera stands still when it has not moved for this long. The bodies, and with them the camera, can be 40 ms between two moves.</summary>
    private static readonly TimeSpan Still = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// The lists of corners that were needed so far, by the number of shapes, to be used again and again. There are only a few: see <see cref="RoundUp"/>.
    /// With 200,000 shapes they take about 40 MB at most.
    /// </summary>
    private static readonly Dictionary<int, Int32Collection> Corners = [];

    /// <summary>How many lists of corners are kept, and for how many shapes in all.</summary>
    internal static (int Lists, long Shapes) Kept => (Corners.Count, Corners.Keys.Sum(n => (long)n));

    private readonly List<Point3D> _positions = [];

    /// <summary>The camera and the view at one time.</summary>
    private sealed record Seen(Matrix3D ToScreen, double Near, double Width, double Height, double FieldOfView, Vector3D Look, Vector3D Up);

    private Matrix3D _toScreen;
    private Seen? _seen, _made;
    private Point3D _eye;
    private double _nearest;
    private bool _outOfDate;
    private long _changed;

    /// <summary>From the points of the visual to the screen; dividing by the depth is still to be done.</summary>
    public Matrix3D ToScreen => _toScreen;

    /// <summary>One pixel to the right and one down on the screen, at a depth of 1.</summary>
    public Vector3D Right { get; private set; }
    public Vector3D Down { get; private set; }

    /// <summary>Nothing nearer to the camera than this shows.</summary>
    public double Near { get; private set; }
    public double Width { get; private set; }
    public double Height { get; private set; }

    /// <summary>
    /// How far outside the view a shape must be to be left out, in pixels. It is more than a shape can come nearer before all are made again: by the
    /// move and the turn allowed above, a little more at the edges of the view than in the middle, and by the same turn of the view about its middle.
    /// </summary>
    public double Margin { get; private set; }

    /// <summary>Where the camera is, in the coordinates of the points.</summary>
    public Point3D Eye => _eye;

    /// <summary>Call in every frame. Returns true if the shapes must be made again: see the class.</summary>
    public bool Update(Visual3D visual)
    {
        if (!See(visual, out var now)) return false;
        if (now == _seen)
        {
            if (!_outOfDate || Stopwatch.GetElapsedTime(_changed) < Still) return false;
            Use(visual, now);
            return true;
        }
        (_seen, _changed) = (now, Stopwatch.GetTimestamp());
        // What was nearer than the near limit was cut away. When a flight from far off ends near a craft, the limit drops after the camera has come, and that must be made again at once.
        if (_made is not null && now.Near >= _made.Near / 2 && (now.Width, now.Height, now.FieldOfView) == (_made.Width, _made.Height, _made.FieldOfView) && (EyeOf(visual) - _eye).Length <= MayMove * _nearest &&
            Vector3D.AngleBetween(now.Look, _made.Look) <= MayTurnDegrees && Vector3D.AngleBetween(now.Up, _made.Up) <= MayTurnDegrees)
        {
            _outOfDate = true;
            return false;
        }
        Use(visual, now);
        return true;
    }

    /// <summary>Takes the camera as it is now. Call before making the shapes.</summary>
    public void Take(Visual3D visual)
    {
        if (!See(visual, out var now)) return;
        if (now != _seen) (_seen, _changed) = (now, Stopwatch.GetTimestamp());
        Use(visual, now);
    }

    private static bool See(Visual3D visual, out Seen now)
    {
        now = null!;
        if (visual.GetViewport3D() is not { Camera: ProjectionCamera camera } view) return false;
        var toScreen = visual.GetViewportTransform();
        if (double.IsNaN(toScreen.M11) || !toScreen.HasInverse) return false;
        now = new Seen(toScreen, camera.NearPlaneDistance, view.ActualWidth, view.ActualHeight, (camera as PerspectiveCamera)?.FieldOfView ?? 0, camera.LookDirection, camera.UpDirection);
        return true;
    }

    private void Use(Visual3D visual, Seen now)
    {
        (_made, _outOfDate, _eye) = (now, false, EyeOf(visual));
        (_toScreen, Near, Width, Height) = (now.ToScreen, now.Near, now.Width, now.Height);
        double pixelsPerRadian = now.FieldOfView > 0 ? now.Width / 2 / Math.Tan(now.FieldOfView * Math.PI / 360) : now.Width;
        Margin = 1.5 * pixelsPerRadian * (MayMove + MayTurnDegrees * Math.PI / 180);
        var back = now.ToScreen;
        back.Invert();
        (Right, Down) = (new Vector3D(back.M11, back.M12, back.M13), new Vector3D(back.M21, back.M22, back.M23));
    }

    private static Point3D EyeOf(Visual3D visual)
    {
        var camera = (ProjectionCamera)visual.GetViewport3D()!.Camera;
        return !visual.Transform.Value.IsIdentity ? visual.Transform.Inverse!.Transform(camera.Position) : camera.Position;
    }

    public void Begin()
    {
        _positions.Clear();
        _nearest = double.PositiveInfinity;
    }

    /// <summary>The distance of the nearest shape to the camera so far, whether it is in view or not.</summary>
    public double Nearest
    {
        get => _nearest;
        set => _nearest = Math.Min(_nearest, value);
    }

    public void Add(Point3D a, Point3D b, Point3D c, Point3D d)
    {
        _positions.Add(a);
        _positions.Add(b);
        _positions.Add(c);
        _positions.Add(d);
    }

    /// <summary>Puts what was added since <see cref="Begin"/> into a mesh.</summary>
    public void Put(MeshGeometry3D mesh)
    {
        if (_positions.Count == 0)
        {
            mesh.Positions = null;
            return;
        }
        int shapes = RoundUp(_positions.Count / 4);
        while (_positions.Count < 4 * shapes) _positions.Add(_positions[0]); // triangles of no size
        var corners = CornersFor(shapes);
        if (!ReferenceEquals(mesh.TriangleIndices, corners))
        {
            mesh.Positions = null; // never corners without a point
            mesh.TriangleIndices = corners;
        }
        var made = new Point3DCollection(_positions);
        made.Freeze();
        mesh.Positions = made;
    }

    /// <summary>
    /// The next of 256, 320, 384, 448, 512, 640, 768 and so on: four sizes for each doubling. The number in view changes with every turn and zoom, so a
    /// list for each number would fill the memory. Only powers of two would leave fewer lists, but up to twice as many corners as needed to draw.
    /// </summary>
    private static int RoundUp(int shapes)
    {
        int size = Fewest;
        while (2 * size < shapes) size *= 2;
        int step = size / 4;
        return Math.Max(size, (shapes + step - 1) / step * step);
    }

    /// <summary>Two triangles for each, in HelixToolkit's order.</summary>
    private static Int32Collection CornersFor(int shapes)
    {
        if (Corners.TryGetValue(shapes, out var corners)) return corners;
        corners = new Int32Collection(6 * shapes);
        for (int k = 0; k < 4 * shapes; k += 4)
            foreach (int corner in (ReadOnlySpan<int>)[2, 1, 0, 2, 3, 1]) corners.Add(k + corner);
        corners.Freeze();
        return Corners[shapes] = corners;
    }
}
