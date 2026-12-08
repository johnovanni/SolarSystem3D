using System.Diagnostics;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// Turns the plain balls of bodies with a real global map (<see cref="GlobeCatalog"/>) into textured globes:
/// gives each one GlobeCore's ellipsoid mesh from the start, orients and sizes it with <see cref="GlobeGeometry.ModelMatrix"/>,
/// and decodes its map in the background once it is big enough on screen (<see cref="MapLoadPolicy"/>). Until a map
/// lands the globe keeps its plain material; loading a map swaps only the material, so the shape never changes.
/// </summary>
public sealed class GlobeRenderer
{
    /// <summary>Width of the bundled maps (all 4096×2048).</summary>
    private const int MapFullWidth = 4096;
    private const int MeshLonSegments = 180, MeshLatSegments = 90;

    private sealed class Globe(CelestialBody body, GeometryModel3D model, GlobeSpec spec)
    {
        public CelestialBody Body { get; } = body;
        public GeometryModel3D Model { get; } = model;
        public GlobeSpec Spec { get; } = spec;
        public MapLoadPolicy Policy { get; } = new();
        public Matrix3d? Orientation { get; set; }
        public Point3D ScenePosition { get; set; }
        public double RadiusAu { get; set; }
    }

    private readonly Dispatcher _dispatcher;
    private readonly Dictionary<CelestialBody, Globe> _globes = new();
    private readonly Dictionary<double, MeshGeometry3D> _meshes = new();
    private int _decodesInFlight;
    private TaskCompletionSource? _idle;

    public GlobeRenderer(Dispatcher dispatcher) => _dispatcher = dispatcher;

    /// <summary>Raised on the UI thread after a map has been applied to a globe.</summary>
    public event EventHandler? MapApplied;

    /// <summary>Forgets all globes (their models are being replaced). Decodes still running finish harmlessly.</summary>
    public void Clear() => _globes.Clear();

    /// <summary>Makes <paramref name="model"/> a globe: it gets the shared ellipsoid mesh now and its map later.</summary>
    public void Attach(CelestialBody body, GeometryModel3D model, GlobeSpec spec)
    {
        model.Geometry = MeshFor(spec.PolarRatio);
        _globes[body] = new Globe(body, model, spec);
    }

    public bool Contains(CelestialBody body) => _globes.ContainsKey(body);

    /// <summary>Sets each globe's transform: orientation at <paramref name="utc"/>, size and scene position.</summary>
    public void UpdateWorld(DateTime utc, double bodyScale, Func<CelestialBody, Point3D> toScene)
    {
        foreach (var g in _globes.Values)
        {
            var orientation = g.Spec.Rotation.BodyFixedToEcliptic(utc);
            var p = toScene(g.Body);
            var m = GlobeGeometry.ModelMatrix(g.Spec, orientation, bodyScale, new Vector3d(p.X, p.Y, p.Z));
            g.Model.Transform = new MatrixTransform3D(new Matrix3D(
                m[0], m[1], m[2], m[3], m[4], m[5], m[6], m[7],
                m[8], m[9], m[10], m[11], m[12], m[13], m[14], m[15]));
            g.Orientation = orientation;
            g.ScenePosition = p;
            g.RadiusAu = g.Spec.EquatorialKm / GlobeGeometry.AuKm * bodyScale;
        }
    }

    /// <summary>Starts map decodes for globes that have become big enough on screen.</summary>
    public void UpdateView(Projector proj)
    {
        foreach (var g in _globes.Values)
        {
            if (g.Orientation is null) continue; // not placed yet
            double diameterPx = proj.PixelSize(2 * g.RadiusAu, g.ScenePosition);
            if (g.Policy.NextRequest(diameterPx, MapFullWidth) is int width) StartDecode(g, width);
        }
    }

    /// <summary>Completes when no map decode is running (each finished decode has been applied or failed).</summary>
    public Task WhenIdle()
    {
        if (_decodesInFlight == 0) return Task.CompletedTask;
        _idle ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        return _idle.Task;
    }

    /// <summary>The body-fixed → ecliptic rotation last used for <paramref name="body"/>, or null if it is not a placed globe.</summary>
    public Matrix3d? OrientationOf(CelestialBody body) => _globes.TryGetValue(body, out var g) ? g.Orientation : null;

    private void StartDecode(Globe globe, int width)
    {
        _decodesInFlight++;
        string file = globe.Spec.MapFile;
        Task.Run(() =>
        {
            BitmapSource? bitmap = null;
            Exception? error = null;
            try { bitmap = Decode(file, width); }
            catch (Exception ex) { error = ex; }
            _dispatcher.InvokeAsync(() => Finish(globe, width, bitmap, error));
        });
    }

    private static BitmapSource Decode(string file, int width)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = new Uri($"pack://application:,,,/Assets/Maps/{file}", UriKind.Absolute);
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        if (width < MapFullWidth) bitmap.DecodePixelWidth = width;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>UI thread: applies a decoded map to the model the request was made for, or records the failure.</summary>
    private void Finish(Globe globe, int width, BitmapSource? bitmap, Exception? error)
    {
        try
        {
            if (bitmap is null)
            {
                globe.Policy.Failed();
                Debug.WriteLine($"Globe map {globe.Spec.MapFile} ({width} px) failed to load: {error}");
                return;
            }
            var material = new DiffuseMaterial(new ImageBrush(bitmap));
            material.Freeze();
            globe.Model.Material = material;
            globe.Policy.Completed(width);
            MapApplied?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            globe.Policy.Failed();
            Debug.WriteLine($"Globe map {globe.Spec.MapFile} ({width} px) could not be applied: {ex}");
        }
        finally
        {
            if (--_decodesInFlight == 0 && _idle is { } idle)
            {
                _idle = null;
                idle.SetResult();
            }
        }
    }

    /// <summary>One shared mesh per polar ratio (vertices on x²+y²+(z/b)²=1, with map coordinates).</summary>
    private MeshGeometry3D MeshFor(double polarRatio)
    {
        if (!_meshes.TryGetValue(polarRatio, out var mesh))
        {
            mesh = GlobeCore.Wpf.Viewport.BodyMesh.Create(polarRatio, MeshLonSegments, MeshLatSegments);
            mesh.Freeze();
            _meshes[polarRatio] = mesh;
        }
        return mesh;
    }
}
