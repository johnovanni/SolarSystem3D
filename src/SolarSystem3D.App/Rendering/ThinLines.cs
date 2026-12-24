using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// HelixToolkit's lines of the same width everywhere on the screen, with two differences. They stay thin where they pass the camera: HelixToolkit makes
/// two triangles for a straight piece, and if one end of it is behind the camera these cross over, which shows as a wide band. Here such a piece is
/// cut off just in front of the camera. And pieces that are out of view are left out, so that a change of the camera costs less.
/// <para>To show other lines, set a new list as the points. A list that is changed in place is not drawn again.</para>
/// </summary>
public sealed class ThinLines : LinesVisual3D
{
    /// <summary>The near plane is a thousandth of the distance to what the camera looks at (SceneRenderer), so this is a thousand times that distance.</summary>
    private const double StillTold = 1e6;

    /// <summary>The camera may move by this part of the distance of parts drawn nearer before all is made again: under a third of a pixel on the screen.</summary>
    private const double NearerMayShift = 2e-4;

    private readonly ScreenQuads _quads = new();
    private Point3DCollection? _read;
    private Point3D[] _points = [];

    /// <summary>
    /// How far from the camera everything is that these lines can go behind, as far as it matters; infinite if that is not known. Parts farther than
    /// that, and more than a thousand times as far as what the camera looks at, are drawn nearer, in the same place on the screen: WPF cannot tell their
    /// depth from the end of the world, and leaves out bits of them. Takes effect when the lines are made again.
    /// </summary>
    public double ClearFrom { get; set; } = double.PositiveInfinity;

    /// <summary>Gives the lines a surface of their own in place of a color, as for one that can be partly seen through.</summary>
    public void SetPaint(Material paint) => Model.Material = paint;

    protected override bool UpdateTransforms() => _quads.Update(this);

    protected override void UpdateGeometry()
    {
        if (!ReferenceEquals(Points, _read)) (_read, _points) = (Points, Points is null ? [] : [.. Points]);
        _quads.Take(this);
        var s = _quads.ToScreen;
        var (right, down) = (_quads.Right, _quads.Down);
        double near = _quads.Near, half = Thickness / 2, outside = half + _quads.Margin, width = _quads.Width + outside, height = _quads.Height + outside;
        double farthest = Math.Max(StillTold * near, ClearFrom);
        _quads.Begin();
        for (int k = 0; k + 1 < _points.Length && _quads.Width > 0; k += 2)
        {
            var (a, b) = (_points[k], _points[k + 1]);
            // How far in front of the camera the ends are.
            double wa = a.X * s.M14 + a.Y * s.M24 + a.Z * s.M34 + s.M44, wb = b.X * s.M14 + b.Y * s.M24 + b.Z * s.M34 + s.M44;
            if (Math.Min(Math.Abs(wa), Math.Abs(wb)) is var depth && (depth < _quads.Nearest || wa < 0 != wb < 0)) _quads.Nearest = Distance(_quads.Eye, a, b);
            if (wa < near && wb < near) continue;
            if (wa < near)
            {
                a = b + (a - b) * ((wb - near) / (wb - wa));
                wa = near;
            }
            else if (wb < near)
            {
                b = a + (b - a) * ((wa - near) / (wa - wb));
                wb = near;
            }

            double ax = (a.X * s.M11 + a.Y * s.M21 + a.Z * s.M31 + s.OffsetX) / wa, ay = (a.X * s.M12 + a.Y * s.M22 + a.Z * s.M32 + s.OffsetY) / wa;
            double bx = (b.X * s.M11 + b.Y * s.M21 + b.Z * s.M31 + s.OffsetX) / wb, by = (b.X * s.M12 + b.Y * s.M22 + b.Z * s.M32 + s.OffsetY) / wb;
            if ((ax < -outside && bx < -outside) || (ay < -outside && by < -outside) || (ax > width && bx > width) || (ay > height && by > height)) continue;

            if (wa > farthest || wb > farthest)
            {
                if (wa > farthest) (a, wa) = (_quads.Eye + (a - _quads.Eye) * (farthest / wa), farthest);
                if (wb > farthest) (b, wb) = (_quads.Eye + (b - _quads.Eye) * (farthest / wb), farthest);
                _quads.Nearest = farthest * NearerMayShift / ScreenQuads.MayMove;
            }

            double lx = bx - ax, ly = by - ay, length = Math.Sqrt(lx * lx + ly * ly);
            if (length > 0)
            {
                var side = (right * -ly + down * lx) * (half / length);
                _quads.Add(a + side * wa, a - side * wa, b + side * wb, b - side * wb);
            }
            else // seen from its end: a dot
            {
                _quads.Add(a - (right + down) * (half * wa), a - (right - down) * (half * wa), b + (right - down) * (half * wb), b + (right + down) * (half * wb));
            }
        }
        _quads.Put(Mesh);
    }

    /// <summary>From a point to the nearest part of a straight piece of line.</summary>
    private static double Distance(Point3D from, Point3D a, Point3D b)
    {
        Vector3D along = b - a, to = from - a;
        double length = along.LengthSquared, part = length > 0 ? Math.Clamp(Vector3D.DotProduct(to, along) / length, 0, 1) : 0;
        return (to - along * part).Length;
    }
}
