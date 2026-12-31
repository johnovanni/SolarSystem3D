using System.Numerics;
using System.Runtime.InteropServices;
using AstroCore.Astronomy;

namespace SolarSystem3D.Drawing;

/// <summary>What the graphics card is told about the camera, once for a picture. The order is that of <c>Camera</c> in common.wgsl.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct ViewNumbers
{
    /// <summary>From places relative to the eye, in km.</summary>
    public Matrix4x4 ViewProjection;
    /// <summary>The way through a dot is <see cref="Forward"/> + x <see cref="Right"/> + y <see cref="Up"/>, with x and y from −1 to 1.</summary>
    public Vector4 Right, Up, Forward;
    /// <summary>Width and height in dots, the nearest distance that is drawn in km, and the dots that one radian has in the middle.</summary>
    public Vector4 View;
}

/// <summary>Where the eye is and how it looks: enough to come back to, or to fly to.</summary>
/// <param name="Longitude">Degrees round the ecliptic's north, as seen from the origin.</param>
/// <param name="Look">Where the eye looks, in the directions east, north and away from the origin. (0, 0, −1) is straight at it.</param>
/// <param name="LookUp">What is up then, in the same directions.</param>
public readonly record struct ViewPose(double Longitude, double Latitude, double DistanceKm, Vector3d Look, Vector3d LookUp)
{
    /// <summary>Straight at the origin, north up.</summary>
    public static ViewPose At(double longitude, double latitude, double distanceKm) => new(longitude, latitude, distanceKm, new(0, 0, -1), new(0, 1, 0));
}

/// <summary>
/// An eye that goes round the body in the middle of things, the origin. All places are in km from there, along the axes of the ecliptic.
///
/// A flat picture shows a ball as a circle only where the picture's plane is square to the way to it; elsewhere the ball comes out as an egg. So in space the plane stays square to the body in the
/// middle, and looking aside slides the picture in its plane, as a photograph behind a frame: the ball keeps its shape and size. More than 40 degrees aside, where it is out of the window, the plane
/// turns along. Near the ground, where one looks to the horizon, it always does.
/// </summary>
public sealed class ViewCamera
{
    /// <summary>How wide the view is, in degrees. A much wider one stretches what is near the edge.</summary>
    public const double DefaultFieldOfView = 45;

    private Vector3d _look = new(0, 0, -1), _lookUp = new(0, 1, 0); // east, north and away from the origin
    private double _longitude, _latitude, _distance = 1, _radius, _fieldOfView = DefaultFieldOfView;
    private int _width = 1, _height = 1;

    // Worked out from the above when needed:
    private bool _known;
    private Vector3d _eye, _forward, _right, _up, _east, _north, _out;
    private double _slideX, _slideY; // how far the picture is slid in its plane, in tangents

    /// <summary>The radius of the body in the middle, or 0 for one that is only a dot.</summary>
    public double RadiusKm { get => _radius; set => Set(ref _radius, value); }
    public double DistanceKm { get => _distance; set => Set(ref _distance, value); }
    public double Longitude { get => _longitude; set => Set(ref _longitude, value); }
    /// <summary>Degrees north of the ecliptic, as seen from the origin.</summary>
    public double Latitude { get => _latitude; set => Set(ref _latitude, Math.Clamp(value, -90, 90)); }
    /// <summary>Degrees from the left edge to the right one.</summary>
    public double FieldOfView { get => _fieldOfView; set => Set(ref _fieldOfView, value); }
    public int Width => _width;
    public int Height => _height;

    /// <summary>The eye, from the origin.</summary>
    public Vector3d EyeKm { get { Know(); return _eye; } }
    /// <summary>The way through the middle of the picture, of length 1.</summary>
    public Vector3d LookKm { get { Know(); return Outward(_look); } }
    /// <summary>What is up for the eye, of length 1.</summary>
    public Vector3d UpKm { get { Know(); return Outward(_lookUp); } }
    /// <summary>To the right in the picture, of length 1.</summary>
    public Vector3d Right { get { Know(); return _right; } }

    public ViewPose Pose
    {
        get => new(_longitude, _latitude, _distance, _look, _lookUp);
        set { (_longitude, _latitude, _distance, _look, _lookUp) = (value.Longitude, Math.Clamp(value.Latitude, -90, 90), value.DistanceKm, value.Look, value.LookUp); _known = false; }
    }

    private double Across => Math.Tan(_fieldOfView * Math.PI / 360);
    private double Dot => 2 * Across / _width; // the tangent of one dot in the middle

    /// <summary>The size of the picture in dots.</summary>
    public void Resize(int width, int height) => (_width, _height, _known) = (Math.Max(1, width), Math.Max(1, height), false);

    /// <summary>Goes round the origin, by degrees to the left and up as the picture turns.</summary>
    public void Turn(double leftDeg, double upDeg) => (Longitude, Latitude) = (_longitude - leftDeg, _latitude + upDeg);

    /// <summary>
    /// The picture goes this many dots to the right and down. In space it stays under the mouse; near the ground, where it is far to the horizon, it goes three times as fast.
    /// </summary>
    public void Slide(double dx, double dy)
    {
        double dot = Dot * (1 + 2 * Near);
        var p = Plane();
        var to = (p.Forward + p.Right * (p.X - dx * dot) + p.Up * (p.Y + dy * dot)).Normalized();
        LookRound(-Math.Atan2(Vector3d.Dot(to, Vector3d.Cross(_look, _lookUp)), Vector3d.Dot(to, _look)) * 180 / Math.PI, Math.Asin(Math.Clamp(Vector3d.Dot(to, _lookUp), -1, 1)) * 180 / Math.PI);
    }

    /// <summary>Looks straight at the origin again, north up.</summary>
    public void LookStraight() => Pose = ViewPose.At(_longitude, _latitude, _distance);

    /// <summary>
    /// Puts another body in the middle, at <paramref name="origin"/> from the one before. The eye stays where it is, and so does what is in the middle of the picture.
    /// </summary>
    public void MoveOrigin(Vector3d origin, double radiusKm)
    {
        Vector3d eye = EyeKm - origin;
        _radius = radiusKm;
        Place(eye, LookKm, UpKm);
    }

    /// <summary>Puts the eye at a place, from the origin, and says which way it looks and what is up for it; the two are of any length, but square to each other.</summary>
    public void Place(Vector3d eye, Vector3d look, Vector3d up)
    {
        double far = eye.Length;
        if (far > 0)
        {
            _distance = far;
            _latitude = Math.Asin(Math.Clamp(eye.Z / far, -1, 1)) * 180 / Math.PI;
            if (Math.Abs(eye.X) + Math.Abs(eye.Y) > 1e-12 * far) _longitude = Math.Atan2(eye.Y, eye.X) * 180 / Math.PI;
        }
        _known = false;
        Know();
        Vector3d Inward(Vector3d v) => new(Vector3d.Dot(v, _east), Vector3d.Dot(v, _north), Vector3d.Dot(v, _out));
        (_look, _lookUp, _known) = (Inward(look).Normalized(), Inward(up).Normalized(), false);
    }

    /// <summary>Where a place is in the picture, in dots from its upper left corner; null behind the eye.</summary>
    public (double X, double Y)? Project(Vector3d km)
    {
        Know();
        var from = km - _eye;
        double ahead = Vector3d.Dot(from, _forward);
        if (!(ahead > 0)) return null;
        return (_width / 2.0 + (Vector3d.Dot(from, _right) / ahead - _slideX) / Dot, _height / 2.0 - (Vector3d.Dot(from, _up) / ahead - _slideY) / Dot);
    }

    /// <summary>The way from the eye to what is at a place in the picture, given in dots; of length 1.</summary>
    public Vector3d WayTo(double x, double y)
    {
        Know();
        return (_forward + _right * (_slideX + (x - _width / 2.0) * Dot) + _up * (_slideY + (_height / 2.0 - y) * Dot)).Normalized();
    }

    /// <summary>How far ahead of the eye a place is, square to the picture. Negative behind it.</summary>
    public double AheadKm(Vector3d km) { Know(); return Vector3d.Dot(km - _eye, _forward); }

    /// <summary>
    /// Whether any part of a ball can be in the picture, or in the round window about it. By angles, and not by where its middle is: near the ground of a planet that is far outside the picture, or
    /// behind the eye, while the ground fills the view.
    /// </summary>
    public bool Sees(Vector3d km, double radiusKm)
    {
        Know();
        var way = km - _eye;
        double far = way.Length;
        if (far <= radiusKm) return true;
        double across = Across, high = across * _height / _width, widest = 0;
        var middle = _forward + _right * _slideX + _up * _slideY;
        foreach (var (x, y) in new[] { (-across, -high), (across, -high), (-across, high), (across, high) }) widest = Math.Max(widest, Angle(middle, middle + _right * x + _up * y));
        return Angle(middle, way) - Math.Asin(radiusKm / far) < widest;
        static double Angle(Vector3d a, Vector3d b) => Math.Atan2(Vector3d.Cross(a, b).Length, Vector3d.Dot(a, b));
    }

    /// <summary>Whether a place in the picture (<see cref="Project"/>) is inside it, or not farther than a margin outside.</summary>
    public bool IsInPicture((double X, double Y) dots, double margin = 0) => dots.X >= -margin && dots.Y >= -margin && dots.X <= _width + margin && dots.Y <= _height + margin;

    /// <summary>How many dots a length has at a place, seen from the side.</summary>
    public double DotsAcross(double km, Vector3d at) => km / Math.Max((at - EyeKm).Length, 1e-9) / Dot;

    /// <summary>From a way, seen from the eye, to where it is in the picture: x and y go from −1 to 1 after they are divided by the third.</summary>
    internal (Vector3d X, Vector3d Y, Vector3d W) Rows()
    {
        Know();
        double fx = 1 / Across, fy = fx * _width / _height;
        return ((_right - _forward * _slideX) * fx, (_up - _forward * _slideY) * fy, _forward);
    }

    /// <summary>In the middle of the picture.</summary>
    internal double DotsInARadian => 1 / Dot;

    public ViewNumbers ForTheCard()
    {
        var (r, u, w) = Rows();
        double near = NearestKm;
        return new()
        {
            // Depth goes from 1 at the nearest distance to 0 at infinity.
            ViewProjection = new((float)r.X, (float)u.X, 0, (float)w.X, (float)r.Y, (float)u.Y, 0, (float)w.Y, (float)r.Z, (float)u.Z, 0, (float)w.Z, 0, 0, (float)near, 0),
            Right = To4(_right * Across, 0), Up = To4(_up * (Across * _height / _width), 0), Forward = To4(_forward + _right * _slideX + _up * _slideY, 0),
            View = new(_width, _height, (float)near, (float)(1 / Dot)),
        };
    }

    /// <summary>How far it is from the eye to the ground of the nearest body beside the one in the middle, so that nothing of it is cut away. Infinity: there is none.</summary>
    public double ClearKm { get; set; } = double.PositiveInfinity;

    /// <summary>What is nearer to the eye than this is not drawn. The picture knows as well for any such distance what is before what: see <see cref="ForTheCard"/>.</summary>
    public double NearestKm => Math.Max(Math.Min((_distance - _radius) * 0.01, ClearKm * 0.5), 1e-4);

    // ------------------------------------------------------------------ looking round

    private void Set(ref double field, double value) => (field, _known) = (value, false);

    private static double Smooth(double x, double from, double to) { x = Math.Clamp((x - from) / (to - from), 0, 1); return x * x * (3 - 2 * x); }

    private static Vector3d About(Vector3d axis, Vector3d v, double degrees)
    {
        double a = degrees * Math.PI / 180;
        return v * Math.Cos(a) + Vector3d.Cross(axis, v) * Math.Sin(a) + axis * (Vector3d.Dot(axis, v) * (1 - Math.Cos(a)));
    }

    /// <summary>0 in space (from 1.25 radii), 1 near the ground (to 1.08 radii).</summary>
    private double Near => Smooth(_radius / _distance, 0.8, 0.93);

    /// <summary>The picture's plane, and how far the picture is slid in it, in tangents.</summary>
    private (Vector3d Forward, Vector3d Up, Vector3d Right, double X, double Y) Plane()
    {
        Vector3d down = new(0, 0, -1), axis = Vector3d.Cross(_look, down);
        double aside = Math.Atan2(axis.Length, Vector3d.Dot(_look, down)) * 180 / Math.PI, back = Math.Min(aside, 40) * (1 - Near);
        if (back < 1e-9 || axis.Length < 1e-12) return (_look, _lookUp, Vector3d.Cross(_look, _lookUp), 0, 0);
        axis = axis.Normalized();
        Vector3d forward = About(axis, _look, back), up = About(axis, _lookUp, back), right = Vector3d.Cross(forward, up);
        double ahead = Vector3d.Dot(_look, forward);
        return (forward, up, right, Vector3d.Dot(_look, right) / ahead, Vector3d.Dot(_look, up) / ahead);
    }

    /// <summary>
    /// Turns the eye where it is, by degrees to the left and up, about its own up. In space the ball in the middle stays upright wherever it is in the picture, also after going round in circles. Near
    /// the ground, with the horizon in view and about level, it turns about the plumb line instead, as one turns on one's heels, and a small lean of the horizon goes away little by little.
    /// </summary>
    internal void LookRound(double left, double up)
    {
        Vector3d plumb = new(0, 0, 1);
        double near = Near, level = near * Smooth(Math.Sqrt(Math.Max(0, 1 - _look.Z * _look.Z)), 0.5, 0.85) * (_lookUp.Z > 0 ? 1 - Smooth(Math.Abs(HorizonLeans), 30, 60) : 0);
        var axis = (_lookUp * (1 - level) + plumb * level).Normalized();
        var right = Vector3d.Cross(_look, _lookUp);
        (_look, _lookUp, right) = (About(axis, _look, left), About(axis, _lookUp, left), About(axis, right, left));
        (_look, _lookUp) = (About(right, _look, up), About(right, _lookUp, up));
        double far = Math.Abs(left) + Math.Abs(up), straighten = level * (1 - Math.Exp(-far / 15));
        var wanted = _lookUp * (1 - straighten) + plumb * straighten;
        _look = _look.Normalized();
        _lookUp = (wanted - _look * Vector3d.Dot(wanted, _look)).Normalized();
        double lean = BallLeans * (1 - near) * (1 - Smooth(_look.Z, 0.3, 0.8)) * (1 - Math.Exp(-far / 3)); // not when looking away from it
        _lookUp = About(_look, _lookUp, -lean);
        _known = false;
    }

    /// <summary>The up with which the ball in the middle stands upright, wherever in the picture it is: that of looking straight at it, carried along the shortest way.</summary>
    private Vector3d Upright()
    {
        double w = 1 - _look.Z; // 2 looking straight at it, 0 straight away from it
        return w < 1e-6 ? _lookUp : new Vector3d(0, 1, 0) - (_look - new Vector3d(0, 0, 1)) * (_look.Y / w);
    }

    /// <summary>Degrees that the ball in the middle leans in the picture.</summary>
    internal double BallLeans { get { var up = Upright(); return Math.Atan2(Vector3d.Dot(Vector3d.Cross(up, _lookUp), _look), Vector3d.Dot(up, _lookUp)) * 180 / Math.PI; } }

    /// <summary>Degrees that the horizon leans.</summary>
    internal double HorizonLeans => Math.Asin(Math.Clamp(Vector3d.Cross(_look, _lookUp).Z, -1, 1)) * 180 / Math.PI;

    private Vector3d Outward(Vector3d v) => _east * v.X + _north * v.Y + _out * v.Z;

    private void Know()
    {
        if (_known) return;
        _known = true;
        var (sinLon, cosLon) = Math.SinCos(_longitude * Math.PI / 180);
        var (sinLat, cosLat) = Math.SinCos(_latitude * Math.PI / 180);
        _out = new(cosLat * cosLon, cosLat * sinLon, sinLat);
        _east = new(-sinLon, cosLon, 0); // also straight from a pole
        _north = new(-sinLat * cosLon, -sinLat * sinLon, cosLat);
        _eye = _out * _distance;
        var p = Plane();
        (_forward, _up, _right, _slideX, _slideY) = (Outward(p.Forward), Outward(p.Up), Outward(p.Right), p.X, p.Y);
    }

    internal static Vector4 To4(Vector3d v, double w) => new((float)v.X, (float)v.Y, (float)v.Z, (float)w);
}
