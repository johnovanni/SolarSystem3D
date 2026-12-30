// The few names of WPF and HelixToolkit that the mission tests use, as they were written for version 1. Places are in AU from the body in the middle.
using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Desktop.Controllers;
using SolarSystem3D.Desktop.Scene;

namespace System.Windows
{
    internal readonly record struct Point(double X, double Y)
    {
        public static Vector operator -(Point a, Point b) => new(a.X - b.X, a.Y - b.Y);
    }

    internal readonly record struct Vector(double X, double Y)
    {
        public double Length => Math.Sqrt(X * X + Y * Y);
        public static double operator *(Vector a, Vector b) => a.X * b.X + a.Y * b.Y;
    }

    internal readonly record struct Size(double Width, double Height);
    internal readonly record struct Rect(double X, double Y, double Width, double Height)
    {
        public Rect(Size size) : this(0, 0, size.Width, size.Height) { }
        public double Left => X;
        public double Top => Y;
        public double Right => X + Width;
        public double Bottom => Y + Height;
        public bool IntersectsWith(Rect other) => other.Left <= Right && other.Right >= Left && other.Top <= Bottom && other.Bottom >= Top;
    }
}

namespace System.Windows.Media.Media3D
{
    internal readonly record struct Point3D(double X, double Y, double Z)
    {
        public static Vector3D operator -(Point3D a, Point3D b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Point3D operator +(Point3D a, Vector3D b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Point3D operator -(Point3D a, Vector3D b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static explicit operator Vector3D(Point3D p) => new(p.X, p.Y, p.Z);
        /// <summary>The same but for what rounding leaves: the new app's camera is kept as angles and a distance, and not as this.</summary>
        public bool Equals(Point3D other) => (this - other).Length <= 1e-13 * ((Vector3D)this).Length;
        public override int GetHashCode() => 0;
    }

    internal sealed class Point3DCollection : List<Point3D>;

    internal record struct Vector3D(double X, double Y, double Z)
    {
        public readonly double Length => Math.Sqrt(LengthSquared);
        public readonly double LengthSquared => X * X + Y * Y + Z * Z;
        public void Normalize() => this /= Length;
        public static Vector3D operator +(Vector3D a, Vector3D b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vector3D operator -(Vector3D a, Vector3D b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vector3D operator -(Vector3D a) => new(-a.X, -a.Y, -a.Z);
        public static Vector3D operator *(Vector3D a, double by) => new(a.X * by, a.Y * by, a.Z * by);
        public static Vector3D operator *(double by, Vector3D a) => a * by;
        public static Vector3D operator /(Vector3D a, double by) => new(a.X / by, a.Y / by, a.Z / by);
        public static explicit operator Point3D(Vector3D v) => new(v.X, v.Y, v.Z);
        public readonly bool Equals(Vector3D other) => (this - other).Length <= 1e-13 * Length;
        public override readonly int GetHashCode() => 0;
        public static double DotProduct(Vector3D a, Vector3D b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public static Vector3D CrossProduct(Vector3D a, Vector3D b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public static double AngleBetween(Vector3D a, Vector3D b) => Math.Atan2(CrossProduct(a, b).Length, DotProduct(a, b)) * 180 / Math.PI;
    }

    internal readonly record struct Quaternion(Vector3D Axis, double Degrees);

    /// <summary>A turn, about (0,0,0) or another place.</summary>
    internal struct Matrix3D
    {
        private Quaternion _by;
        private Point3D _about;
        public void Rotate(Quaternion by) => _by = by;
        public void RotateAt(Quaternion by, Point3D about) => (_by, _about) = (by, about);

        public readonly Vector3D Transform(Vector3D v)
        {
            var axis = _by.Axis / _by.Axis.Length;
            var (sin, cos) = Math.SinCos(_by.Degrees * Math.PI / 180);
            return v * cos + Vector3D.CrossProduct(axis, v) * sin + axis * (Vector3D.DotProduct(axis, v) * (1 - cos));
        }

        public readonly Point3D Transform(Point3D p) => _about + Transform(p - _about);
    }

    /// <summary>The names of what can be asked of the camera.</summary>
    internal enum CameraPart { Position, LookDirection, UpDirection }

    internal class ProjectionCamera
    {
        public const CameraPart PositionProperty = CameraPart.Position, LookDirectionProperty = CameraPart.LookDirection, UpDirectionProperty = CameraPart.UpDirection;
    }

    /// <summary>The new app's camera under WPF's names. The size of the view goes with it, as in the new app.</summary>
    internal sealed class PerspectiveCamera(SceneController control, SceneContent scene) : ProjectionCamera
    {
        internal MissionStage Stage { get; } = new(control, scene);
        internal SceneContent Scene => scene;
        internal SceneController Control => control;

        public Point3D Position { get => (Point3D)Of(Stage.Pose.Position); set => Stage.Pose = Stage.Pose with { Position = new(value.X, value.Y, value.Z) }; }
        public Vector3D LookDirection { get => Of(Stage.Pose.Look); set => LookAlong(new(value.X, value.Y, value.Z), Stage.Pose.Up); }
        public Vector3D UpDirection { get => Of(Stage.Pose.Up); set => LookAlong(Stage.Pose.Look, new(value.X, value.Y, value.Z)); }

        /// <summary>With WPF, up need not be square to the way that the camera looks. The new app's own parts always give it so.</summary>
        private void LookAlong(Vector3d look, Vector3d up)
        {
            var square = up - look * (Vector3d.Dot(up, look) / look.LengthSquared);
            if (square.Length > 1e-6 * up.Length) up = square;
            Stage.Pose = Stage.Pose with { Look = look, Up = up };
        }

        public double FieldOfView => scene.Camera.FieldOfView;
        public bool HasAnimatedProperties => Stage.IsMoving;

        public object GetAnimationBaseValue(CameraPart part)
        {
            var goal = Stage.Goal;
            return part switch { CameraPart.Position => (Point3D)Of(goal.Position), CameraPart.LookDirection => Of(goal.Look), _ => Of(goal.Up) };
        }

        private static Vector3D Of(Vector3d v) => new(v.X, v.Y, v.Z);
    }
}

namespace HelixToolkit.Wpf
{
    using System.Windows.Media.Media3D;

    internal static class CameraHelper
    {
        /// <summary>A move that the app makes of itself, as after a click on the view cube. As with WPF in these tests, it stands still until it is ended.</summary>
        public static void AnimateTo(PerspectiveCamera camera, Point3D position, Vector3D look, Vector3D up, double ms) =>
            camera.Control.FlyTo(new CameraPose(new(position.X, position.Y, position.Z), new(look.X, look.Y, look.Z), new(up.X, up.Y, up.Z)), 1000 * ms);
    }
}

namespace SolarSystem3D.App.Rendering
{
    using System.Windows;
    using System.Windows.Media.Media3D;

    /// <summary>Where places are in a picture of this size, with the camera as it is.</summary>
    internal sealed class Projector
    {
        private const double AuKm = 149_597_870.7;
        private readonly double _width, _height;
        private readonly Vector3d _eye, _ahead, _right, _up;

        public Projector(PerspectiveCamera camera, double width, double height)
        {
            var c = camera.Scene.Camera;
            (_width, _height, _eye, _ahead) = (width, height, c.EyeKm * (1 / AuKm), c.LookKm);
            _right = Vector3d.Cross(_ahead, c.UpKm).Normalized();
            _up = Vector3d.Cross(_right, _ahead);
            PixelsPerRadian = width / 2 / Math.Tan(c.FieldOfView * Math.PI / 360);
        }

        public double PixelsPerRadian { get; }

        public bool TryProject(Point3D au, out Point at)
        {
            var from = new Vector3d(au.X, au.Y, au.Z) - _eye;
            double ahead = Vector3d.Dot(from, _ahead);
            at = ahead > 0 ? new(_width / 2 + PixelsPerRadian * Vector3d.Dot(from, _right) / ahead, _height / 2 - PixelsPerRadian * Vector3d.Dot(from, _up) / ahead) : default;
            return ahead > 0;
        }

        public bool IsOnScreen(Point p, double margin = 0) => p.X >= -margin && p.Y >= -margin && p.X <= _width + margin && p.Y <= _height + margin;
        public double PixelSize(double au, Point3D at) => PixelsPerRadian * au / Vector3d.Dot(new Vector3d(at.X, at.Y, at.Z) - _eye, _ahead);
    }
}
