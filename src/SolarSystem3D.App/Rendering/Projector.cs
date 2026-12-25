using System.Windows;
using System.Windows.Media.Media3D;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// Snapshot of a perspective camera that projects world points to screen pixels. Used for
/// picking, label placement and level-of-detail decisions.
/// </summary>
public readonly struct Projector
{
    private readonly Point3D _eye;
    private readonly Vector3D _forward, _right, _up;
    private readonly double _focal, _halfW, _halfH;

    public Projector(PerspectiveCamera camera, double width, double height)
    {
        _eye = camera.Position;
        _forward = camera.LookDirection; _forward.Normalize();
        _right = Vector3D.CrossProduct(_forward, camera.UpDirection);
        if (_right.LengthSquared < 1e-20) _right = Vector3D.CrossProduct(_forward, new Vector3D(0, 1, 0));
        _right.Normalize();
        _up = Vector3D.CrossProduct(_right, _forward);
        _halfW = Math.Max(1, width) / 2;
        _halfH = Math.Max(1, height) / 2;
        // WPF's FieldOfView is the horizontal angle.
        _focal = _halfW / Math.Tan(camera.FieldOfView * Math.PI / 360.0);
        Width = width; Height = height;
    }

    public double Width { get; }
    public double Height { get; }
    public Point3D Eye => _eye;

    /// <summary>The size on screen of a small angle in the middle of the view.</summary>
    public double PixelsPerRadian => _focal;

    /// <summary>Distance along the view direction (negative = behind the camera).</summary>
    public double Depth(Point3D p) => Vector3D.DotProduct(p - _eye, _forward);

    /// <summary>Projects a point; returns false if it is behind the camera.</summary>
    public bool TryProject(Point3D p, out Point screen)
    {
        var d = p - _eye;
        double z = Vector3D.DotProduct(d, _forward);
        if (z <= 1e-12) { screen = default; return false; }
        screen = new Point(_halfW + Vector3D.DotProduct(d, _right) / z * _focal,
                           _halfH - Vector3D.DotProduct(d, _up) / z * _focal);
        return true;
    }

    /// <summary>The way from the camera to what is at a place on the screen; of any length.</summary>
    public Vector3D WayTo(Point screen) => _forward + _right * ((screen.X - _halfW) / _focal) + _up * ((_halfH - screen.Y) / _focal);

    public bool IsOnScreen(Point s, double margin = 0) =>
        s.X >= -margin && s.Y >= -margin && s.X <= Width + margin && s.Y <= Height + margin;

    /// <summary>
    /// Whether any part of a ball can be in the picture (or in the circle around it). By angles, and not by where the ball's middle is: near the ground of a planet its middle is far outside the picture, or
    /// behind the camera, while the ground fills the view.
    /// </summary>
    public bool SeesPartOf(Point3D center, double radius)
    {
        double distance = (center - _eye).Length;
        if (distance <= radius) return true; // inside it
        double aside = Math.Acos(Math.Clamp(Depth(center) / distance, -1, 1));
        return aside - Math.Asin(radius / distance) < Math.Atan(Math.Sqrt(_halfW * _halfW + _halfH * _halfH) / _focal);
    }

    /// <summary>Approximate on-screen size in pixels of a length placed at <paramref name="at"/>.</summary>
    public double PixelSize(double worldLength, Point3D at)
    {
        double dist = (at - _eye).Length;
        return dist <= 0 ? double.PositiveInfinity : worldLength / dist * _focal;
    }
}
