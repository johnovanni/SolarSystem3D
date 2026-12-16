using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// HelixToolkit's squares of the same size everywhere on the screen, made several times quicker: there are about 10,000 for the asteroids and comets, and
/// each change of the camera has them all made again. Those out of view are left out.
/// <para>To show other points, set a new list. A list that is changed in place is not drawn again.</para>
/// </summary>
public sealed class QuickPoints : PointsVisual3D
{
    private readonly ScreenQuads _quads = new();
    private Point3DCollection? _read;
    private Point3D[] _points = [];

    protected override bool UpdateTransforms() => _quads.Update(this);

    protected override void UpdateGeometry()
    {
        if (!ReferenceEquals(Points, _read)) (_read, _points) = (Points, Points is null ? [] : [.. Points]);
        _quads.Take(this);
        var s = _quads.ToScreen;
        double near = _quads.Near, half = Size / 2, outside = half + _quads.Margin, width = _quads.Width + outside, height = _quads.Height + outside;
        Vector3D up = (_quads.Right + _quads.Down) * half, down = (_quads.Right - _quads.Down) * half; // the two diagonals
        _quads.Begin();
        double nearest = double.PositiveInfinity;
        if (_quads.Width > 0)
            foreach (var p in _points)
            {
                nearest = Math.Min(nearest, (p - _quads.Eye).LengthSquared);
                double w = p.X * s.M14 + p.Y * s.M24 + p.Z * s.M34 + s.M44;
                if (w < near) continue;
                double x = (p.X * s.M11 + p.Y * s.M21 + p.Z * s.M31 + s.OffsetX) / w, y = (p.X * s.M12 + p.Y * s.M22 + p.Z * s.M32 + s.OffsetY) / w;
                if (x < -outside || y < -outside || x > width || y > height) continue;
                _quads.Add(p - down * w, p - up * w, p + up * w, p + down * w);
            }
        _quads.Nearest = Math.Sqrt(nearest);
        _quads.Put(Mesh);
    }
}
