using System.Windows.Media;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.SmallWorlds;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// Gives the small worlds with a measured shape (<see cref="SmallWorldCatalog"/>) that shape in place of a ball, turned as they were at the time. Plain gray, with smooth
/// shading. A mesh is made when its world is first large enough to see, and kept when a catalog is loaded again. No part of a world throws a shadow on another part: WPF has none.
/// </summary>
public sealed class ShapeRenderer
{
    private sealed class Drawn(GeometryModel3D model, SmallWorld world)
    {
        public GeometryModel3D Model { get; } = model;
        public SmallWorld World { get; } = world;
        public Matrix3d Axes { get; set; } = Matrix3d.Identity;
        public Point3D At { get; set; }
        /// <summary>The world's own km in a unit of the scene, as large as it is drawn.</summary>
        public double KmPerUnit { get; set; }
    }

    private readonly Dictionary<CelestialBody, Drawn> _drawn = new();
    private readonly Dictionary<string, MeshGeometry3D> _meshes = new();
    private readonly Dictionary<string, double> _innerKm = new();

    /// <summary>
    /// Plain gray rock, as dark on the night side as every ball. WPF cuts the sum of all lights on a material off at 1. With the faint light from everywhere in that sum, all the ground
    /// within 30 degrees of the Sun would have one brightness and show no relief. So here the rock glows that much itself.
    /// </summary>
    internal static Material Rock { get; } = MakeRock();

    private static Material MakeRock()
    {
        var rock = new MaterialGroup
        {
            Children =
            {
                new DiffuseMaterial(new SolidColorBrush(Palette.RockBall)) { AmbientColor = Colors.Black },
                new EmissiveMaterial(new SolidColorBrush(Palette.Dim(Palette.RockBall, 0.2))),
            },
        };
        rock.Freeze();
        return rock;
    }

    /// <summary>Forgets all worlds (their models are being replaced).</summary>
    public void Clear() => _drawn.Clear();

    /// <summary>Takes over the model of a body, if that is a world with a shape.</summary>
    public void Attach(CelestialBody body, GeometryModel3D model)
    {
        if (!SmallWorldCatalog.TryGet(body.Id, out var world) || world is not { Shape: not null, Spin: not null }) return;
        model.Material = Rock;
        _drawn[body] = new Drawn(model, world);
    }

    public bool Contains(CelestialBody body) => _drawn.ContainsKey(body);

    /// <summary>Whether the model of a body has its shape now, and not yet the ball it starts with.</summary>
    public bool HasItsShape(CelestialBody body) => _drawn.TryGetValue(body, out var d) && _meshes.TryGetValue(d.World.Id, out var mesh) && ReferenceEquals(d.Model.Geometry, mesh);

    /// <summary>The axes that turn with a world as it is drawn, as a matrix from them to the ecliptic, or null for a body without a shape.</summary>
    public Matrix3d? AxesOf(CelestialBody body) => _drawn.TryGetValue(body, out var d) ? d.Axes : null;

    /// <summary>How far the farthest point of a body is from its center, in km: for a ball, its radius.</summary>
    public double GreatestKm(CelestialBody body) => _drawn.TryGetValue(body, out var d) ? d.World.Shape!.GreatestRadiusKm : body.RadiusKm;

    /// <summary>The radius in km of the largest ball around the center that fits inside a body: what hides things behind it, so that nothing near its edge vanishes wrongly.</summary>
    public double InnerKm(CelestialBody body)
    {
        if (!_drawn.TryGetValue(body, out var d)) return body.RadiusKm;
        if (!_innerKm.TryGetValue(d.World.Id, out double km)) _innerKm[d.World.Id] = km = Math.Max(0, -d.World.Shape!.HeightKm(Vector3d.Zero));
        return km;
    }

    /// <summary>Sets the transform of one body's model. <paramref name="utc"/> says how it is turned.</summary>
    public void Place(CelestialBody body, DateTime utc, double scale, Point3D at)
    {
        var d = _drawn[body];
        (d.Axes, d.At, d.KmPerUnit) = (d.World.Spin!.BodyFixedToEcliptic(utc), at, GlobeGeometry.AuKm / scale);
        // The mesh is in greatest radii, so that its corners are numbers of about 1, as those of a ball.
        double r = (HasItsShape(body) ? d.World.Shape!.GreatestRadiusKm : body.RadiusKm) / GlobeGeometry.AuKm * scale;
        Vector3d x = d.Axes * new Vector3d(r, 0, 0), y = d.Axes * new Vector3d(0, r, 0), z = d.Axes * new Vector3d(0, 0, r);
        d.Model.Transform = new MatrixTransform3D(new Matrix3D(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1));
    }

    /// <summary>
    /// Whether the shape of a world, as it is drawn now, lies between the camera and a point of the scene. Null for a body without a shape, or with the camera inside it.
    /// </summary>
    /// <param name="onTheGround">The point is on the ground of this world, or may be: the ground right at it does not hide it.</param>
    public bool? IsBetween(CelestialBody body, Point3D eye, Point3D point, bool onTheGround)
    {
        if (!_drawn.TryGetValue(body, out var d) || d.KmPerUnit is 0) return null;
        var shape = d.World.Shape!;
        Vector3d Own(Point3D p) => d.Axes.Transpose() * new Vector3d(p.X - d.At.X, p.Y - d.At.Y, p.Z - d.At.Z) * d.KmPerUnit;
        var (from, to) = (Own(eye), Own(point));
        if (from.Length < shape.GreatestRadiusKm && shape.HeightKm(from) < 0) return null;
        return shape.IsBetween(from, to, (onTheGround ? 0.01 : 0.001) * Math.Min(shape.GreatestRadiusKm, (to - from).Length));
    }

    /// <summary>A point of the scene moved straight away from the world's center until it is some part of its greatest radius above the ground, or null if it is that high.</summary>
    public Point3D? Above(CelestialBody body, Point3D point, double clearRadii)
    {
        if (!_drawn.TryGetValue(body, out var d) || d.KmPerUnit is 0) return null;
        var shape = d.World.Shape!;
        double clear = clearRadii * shape.GreatestRadiusKm;
        var own = d.Axes.Transpose() * new Vector3d(point.X - d.At.X, point.Y - d.At.Y, point.Z - d.At.Z) * d.KmPerUnit;
        if (own.Length > shape.GreatestRadiusKm + clear || !(own.Length > 0) || shape.HeightKm(own) >= clear) return null;
        double low = Math.Max(own.Length, shape.GroundBelow(own)?.Length ?? 0), high = shape.GreatestRadiusKm + clear;
        var way = own.Normalized();
        for (int k = 0; k < 30 && high - low > 1e-4 * clear; k++)
        {
            double middle = (low + high) / 2;
            if (shape.HeightKm(way * middle) < clear) low = middle;
            else high = middle;
        }
        var at = d.Axes * way * (high / d.KmPerUnit);
        return new Point3D(d.At.X + at.X, d.At.Y + at.Y, d.At.Z + at.Z);
    }

    /// <summary>Puts the shape of a body in place of its ball. True if it was not there yet: then <see cref="Place"/> it again, as the two are not of one size.</summary>
    public bool ShowShape(CelestialBody body)
    {
        if (!_drawn.TryGetValue(body, out var d) || HasItsShape(body)) return false;
        if (!_meshes.TryGetValue(d.World.Id, out var mesh)) _meshes[d.World.Id] = mesh = MeshOf(d.World.Shape!);
        d.Model.Geometry = mesh;
        return true;
    }

    private static MeshGeometry3D MeshOf(BodyShape shape)
    {
        double part = 1 / shape.GreatestRadiusKm;
        var mesh = new MeshGeometry3D
        {
            Positions = new Point3DCollection(shape.CornersKm.Select(c => new Point3D(c.X * part, c.Y * part, c.Z * part))),
            Normals = new Vector3DCollection(shape.CornerNormals().Select(n => new Vector3D(n.X, n.Y, n.Z))),
            TriangleIndices = new Int32Collection(shape.Triangles),
        };
        mesh.Freeze();
        return mesh;
    }
}
