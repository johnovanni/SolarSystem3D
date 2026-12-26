using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.SmallWorlds;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// Gives the small worlds with a measured shape (<see cref="SmallWorldCatalog"/>) that shape in place of a ball, turned as they were at the time. Plain gray, with smooth
/// shading; Vesta and Ceres have a map on it, which is decoded in the background when they are first large enough to see. A mesh is made when its world is first large enough to see, and kept when a catalog is loaded again. No part of a world throws a shadow on another part: WPF has none.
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
                new DiffuseMaterial(new SolidColorBrush(Palette.RockBall.ToWpf())) { AmbientColor = Colors.Black },
                new EmissiveMaterial(new SolidColorBrush(Palette.RockBall.Dim(0.2).ToWpf())),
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

    /// <summary>Sets the transform of one body's model. <paramref name="utc"/> says how it is turned, unless <paramref name="axes"/> does: one that tumbles, in a time lapse.</summary>
    public void Place(CelestialBody body, DateTime utc, double scale, Point3D at, Matrix3d? axes = null)
    {
        var d = _drawn[body];
        (d.Axes, d.At, d.KmPerUnit) = (axes ?? d.World.Spin!.BodyFixedToEcliptic(utc), at, GlobeGeometry.AuKm / scale);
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
        if (d.World.Map is { } map)
        {
            if (_maps.TryGetValue(d.World.Id, out var material)) d.Model.Material = material;
            else if (_asked.Add(d.World.Id)) Decode(d.World, map.File); // until then it is plain gray
        }
        return true;
    }

    // ------------------------------------------------------------------ maps

    private readonly Dictionary<string, Material> _maps = new();
    private readonly HashSet<string> _asked = [];
    private Task _decoding = Task.CompletedTask;

    /// <summary>Raised on the UI thread after a map has been laid on its world.</summary>
    public event EventHandler? MapApplied;

    /// <summary>Completes when no map is being decoded.</summary>
    public Task WhenIdle() => _decoding;

    /// <summary>Reads the map of a world, finds its black parts and makes the mesh that it lies on, all on another thread, and then shows them.</summary>
    private void Decode(SmallWorld world, string file)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var decoded = Task.Run(() =>
        {
            try
            {
                var bitmap = GlobeRenderer.Decode(file, MapWidth);
                return ((BitmapSource Bitmap, BlackAreas Black, MeshGeometry3D Mesh)?)(bitmap, GlobeRenderer.BlackAreasOf(bitmap), MappedMeshOf(world.Shape!));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Map {file} failed to load: {ex}"); // the world stays plain gray
                return null;
            }
        });
        _decoding = Task.WhenAll(_decoding, Laid());

        async Task Laid()
        {
            if (await decoded.ConfigureAwait(false) is not { } map) return;
            await dispatcher.InvokeAsync(() =>
            {
                string id = world.Id;
                var plain = _meshes.GetValueOrDefault(id);
                (_maps[id], _black[id], _meshes[id]) = (Mapped(map.Bitmap), map.Black, map.Mesh);
                foreach (var d in _drawn.Values)
                    if (d.World.Id == id && ReferenceEquals(d.Model.Geometry, plain)) (d.Model.Geometry, d.Model.Material) = (map.Mesh, _maps[id]);
                MapApplied?.Invoke(this, EventArgs.Empty);
            });
        }
    }

    private const int MapWidth = 4096;

    private readonly Dictionary<string, BlackAreas> _black = new();
    private string? _blackShows; // the world of the note

    /// <summary>What to say of a world in view of whose map a clear part is black, or nothing, as of the last <see cref="UpdateView"/>. As for the globes (<see cref="GlobeSpec.MissingNote"/>).</summary>
    public string MissingNote { get; private set; } = "";

    /// <summary>What has to be said of a world in view of whose shape little is known (<see cref="ShapeDoubt"/>), or nothing, as of the last <see cref="UpdateView"/>.</summary>
    public string DoubtNote { get; private set; } = "";

    /// <param name="isDrawn">Whether a body is in the scene with its shape.</param>
    public void UpdateView(Projector proj, Func<CelestialBody, bool> isDrawn, DateTime utc)
    {
        string? shows = null;
        MissingNote = DoubtNote = "";
        foreach (var (body, d) in _drawn)
        {
            if (d.World.Doubt is { } doubt && d.KmPerUnit is not 0 && isDrawn(body) && IsClearlyInView(proj, d, out _)) DoubtNote = doubt.At(AstroTime.ToJulianDayTT(utc));
            if (shows is not null || d.KmPerUnit is 0 || !_black.TryGetValue(d.World.Id, out var black) || !isDrawn(body)) continue;
            if (!IsClearlyInView(proj, d, out double greatest)) continue;
            var eye = d.Axes.Transpose() * new Vector3d(proj.Eye.X - d.At.X, proj.Eye.Y - d.At.Y, proj.Eye.Z - d.At.Z) * (d.KmPerUnit / greatest);
            if (black.PartOfDisk(eye, PolarRatio(d.World)) < (_blackShows == d.World.Id ? BlackAreas.NoteUntil : BlackAreas.NoteFrom)) continue;
            shows = d.World.Id;
            MissingNote = $"Parts of {d.World.Name} are missing from the map and show as black";
        }
        _blackShows = shows;
    }

    /// <summary>Whether a world is on the screen, and large enough there to tell its shape.</summary>
    private static bool IsClearlyInView(Projector proj, Drawn d, out double greatest)
    {
        greatest = d.World.Shape!.GreatestRadiusKm;
        double wide = proj.PixelSize(2 * greatest / d.KmPerUnit, d.At);
        return wide >= GlobeThresholds.TerminatorPx && proj.Depth(d.At) > 0 && proj.TryProject(d.At, out var at) && proj.IsOnScreen(at, wide / 2);
    }

    private readonly Dictionary<string, double> _polarRatios = new();

    private double PolarRatio(SmallWorld world)
    {
        if (!_polarRatios.TryGetValue(world.Id, out double ratio)) _polarRatios[world.Id] = ratio = world.Shape!.CornersKm.Max(c => Math.Abs(c.Z)) / world.Shape.GreatestRadiusKm;
        return ratio;
    }

    /// <summary>The map in place of the plain gray of <see cref="Rock"/>, lit in the same way. Around the edge of the map the next copy of it begins, for the triangles that lie across 180 degrees.</summary>
    private static Material Mapped(BitmapSource bitmap)
    {
        var brush = new ImageBrush(bitmap) { ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 1, 1), TileMode = TileMode.Tile };
        var material = new MaterialGroup
        {
            Children = { new DiffuseMaterial(brush) { AmbientColor = Colors.Black }, new EmissiveMaterial(brush) { Color = Color.FromRgb(51, 51, 51) } },
        };
        material.Freeze();
        return material;
    }

    private readonly Dictionary<string, IReadOnlyList<FeatureName>> _features = new();

    /// <summary>Places the names of the features of every world with a map that is large enough in the view, each where the ground is. Returns where, in the scene, for their dots.</summary>
    /// <param name="isDrawn">Whether a body is in the scene with its shape.</param>
    /// <param name="hidden">True for a point of the scene that something hides, this world included.</param>
    public IEnumerable<Point3D> PlaceFeatureLabels(Projector proj, LabelOverlay labels, Func<CelestialBody, bool> isDrawn, Func<Point3D, bool> hidden)
    {
        var placed = new List<Point3D>();
        foreach (var (body, d) in _drawn)
        {
            if (d.World.Map is not { } map || d.KmPerUnit is 0 || !isDrawn(body)) continue;
            var shape = d.World.Shape!;
            if (proj.PixelSize(2 * shape.GreatestRadiusKm / d.KmPerUnit, d.At) < GlobeThresholds.NamesPx) continue;
            if (!_features.TryGetValue(d.World.Id, out var features)) _features[d.World.Id] = features = FeatureNames.Load(map.FeatureFile);
            var toEye = d.Axes.Transpose() * new Vector3d(proj.Eye.X - d.At.X, proj.Eye.Y - d.At.Y, proj.Eye.Z - d.At.Z) * d.KmPerUnit;
            foreach (var f in FeatureNames.Facing(features, toEye, minCos: 0))
            {
                double latitude = f.LatDeg * Math.PI / 180, longitude = f.LonEastDeg * Math.PI / 180;
                if (shape.GroundBelow(new(Math.Cos(latitude) * Math.Cos(longitude), Math.Cos(latitude) * Math.Sin(longitude), Math.Sin(latitude))) is not { } ground) continue;
                var at = d.Axes * ground * (1.002 / d.KmPerUnit);
                var world = new Point3D(d.At.X + at.X, d.At.Y + at.Y, d.At.Z + at.Z);
                if (!proj.TryProject(world, out var screen) || !proj.IsOnScreen(screen) || shape.IsBetween(toEye, ground, 0.01 * shape.GreatestRadiusKm) || hidden(world)) continue;
                if (labels.TryAdd(f.Name, screen, Palette.FeatureLabel.ToWpf(), force: false, fontSize: 12, backing: true)) placed.Add(world);
            }
        }
        return placed;
    }

    /// <summary>
    /// The same mesh with a place on the map for every corner. A triangle across 180 degrees takes one or two corners from the next copy of the map, and one at a pole, where every longitude meets,
    /// takes the longitude between its other two.
    /// </summary>
    private static MeshGeometry3D MappedMeshOf(BodyShape shape)
    {
        double part = 1 / shape.GreatestRadiusKm;
        var normals = shape.CornerNormals().ToList();
        var (positions, directions, places, triangles) = (new Point3DCollection(), new Vector3DCollection(), new PointCollection(), new Int32Collection());
        var made = new Dictionary<(int Corner, long Across), int>();
        for (int k = 0; k < shape.Triangles.Count; k += 3)
        {
            int[] corners = [shape.Triangles[k], shape.Triangles[k + 1], shape.Triangles[k + 2]];
            var c = corners.Select(i => shape.CornersKm[i]).ToArray();
            var atPole = c.Select(p => Math.Abs(p.Z) > 0.99999 * p.Length).ToArray();
            var across = c.Select(p => Math.Atan2(p.Y, p.X) / (2 * Math.PI) + 0.5).ToArray();
            var others = Enumerable.Range(0, 3).Where(i => !atPole[i]).ToArray();
            if (others.Length > 0 && others.Max(i => across[i]) - others.Min(i => across[i]) > 0.5)
                foreach (int i in others) if (across[i] < 0.5) across[i] += 1;
            for (int i = 0; i < 3; i++) if (atPole[i] && others.Length > 0) across[i] = others.Average(j => across[j]);
            for (int i = 0; i < 3; i++)
            {
                var key = (corners[i], (long)Math.Round(across[i] * 1e6));
                if (!made.TryGetValue(key, out int index))
                {
                    made[key] = index = positions.Count;
                    positions.Add(new Point3D(c[i].X * part, c[i].Y * part, c[i].Z * part));
                    directions.Add(new Vector3D(normals[corners[i]].X, normals[corners[i]].Y, normals[corners[i]].Z));
                    places.Add(new Point(across[i], 0.5 - Math.Asin(Math.Clamp(c[i].Z / c[i].Length, -1, 1)) / Math.PI));
                }
                triangles.Add(index);
            }
        }
        var mesh = new MeshGeometry3D { Positions = positions, Normals = directions, TextureCoordinates = places, TriangleIndices = triangles };
        mesh.Freeze();
        return mesh;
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
