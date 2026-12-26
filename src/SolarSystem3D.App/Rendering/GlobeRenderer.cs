using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using AstroCore.Astronomy;
using HelixToolkit.Wpf;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// Turns the plain balls of bodies with a real global map (<see cref="GlobeCatalog"/>) into textured globes:
/// gives each one GlobeCore's ellipsoid mesh from the start, orients and sizes it with <see cref="GlobeGeometry.ModelMatrix"/>,
/// and decodes its map in the background once it is big enough on screen (<see cref="MapLoadPolicy"/>). Until a map
/// lands the globe keeps its plain material; loading a map swaps only the material, so the shape never changes.
/// A globe whose map shows only with feature names (Venus, <see cref="GlobeLayers.ShowSurfaceMap"/>) is a plain ball while
/// names are off: its map is decoded only once names are first on, and kept for the next time they are.
/// The Sun (<see cref="GlobeSpec.Emissive"/>) has no bundled map and no day/night line: its picture is set from outside
/// (<see cref="SetPicture"/>, by <see cref="SunGlobe"/>), and it is drawn at the Sun's capped scale (<see cref="DrawScale"/>).
/// </summary>
public sealed class GlobeRenderer
{
    /// <summary>Width of the bundled maps (all 4096×2048).</summary>
    private const int MapFullWidth = 4096;
    private const int MeshLonSegments = 180, MeshLatSegments = 90;
    private const int TerminatorPoints = 180;
    private const double TerminatorLift = 1.003, DotLift = 1.001;

    private sealed class Globe(CelestialBody body, GeometryModel3D model, GlobeSpec spec)
    {
        public CelestialBody Body { get; } = body;
        public GeometryModel3D Model { get; } = model;
        public GlobeSpec Spec { get; } = spec;
        public MapLoadPolicy Policy { get; } = new();
        /// <summary>The ball's own plain material, shown until a map lands and while the map is not wanted.</summary>
        public Material PlainMaterial { get; } = model.Material;
        /// <summary>The latest decoded map, kept while the map is not wanted so it is not decoded again.</summary>
        public Material? MapMaterial { get; set; }
        /// <summary>Where the map has no picture, worked out when it is first decoded, if it has such areas (<see cref="GlobeSpec.HasBlackAreas"/>).</summary>
        public BlackAreas? Black { get; set; }
        /// <summary>Whether they are a clear part of what the camera sees.</summary>
        public bool BlackShows { get; set; }
        /// <summary>Whether the map layer is wanted now (<see cref="GlobeLayers.ShowSurfaceMap"/>).</summary>
        public bool MapWanted { get; set; } = !spec.SurfaceMapOnlyWithNames;
        public Matrix3d? Orientation { get; set; }
        public Point3D ScenePosition { get; set; }
        public double RadiusAu { get; set; }
        public Matrix3D Matrix { get; set; } = Matrix3D.Identity;
        public Vector3d SunDirBodyFixed { get; set; }
        /// <summary>
        /// The day/night line, in scene coordinates. Its points are put through the globe's model matrix here rather than
        /// given it as a Transform: HelixToolkit's screen-space lines drew a transformed line as a wide band near the limb
        /// once the camera was close.
        /// </summary>
        public ThinLines Terminator { get; } = new() { Color = Palette.Terminator.ToWpf(), Thickness = 1.2 };
        /// <summary>The line in body-fixed unit-ellipsoid coordinates, for <see cref="TerminatorSunDir"/>.</summary>
        public IReadOnlyList<Vector3d>? TerminatorRing { get; set; }
        public Vector3d? TerminatorSunDir { get; set; }
        /// <summary>The model matrix the line's scene points were made with.</summary>
        public Matrix3D? TerminatorMatrix { get; set; }
        public IReadOnlyList<FeatureName>? Features { get; set; }
    }

    private readonly HelixViewport3D _viewport;
    private readonly Dispatcher _dispatcher;
    private readonly QuickPoints _featureDotOutlines = new() { Color = Color.FromRgb(8, 12, 20), Size = 5.5 };
    private readonly QuickPoints _featureDots = new() { Color = Palette.FeatureLabel.ToWpf(), Size = 3 };
    private readonly Dictionary<CelestialBody, Globe> _globes = new();
    private readonly Dictionary<double, MeshGeometry3D> _meshes = new();
    private int _decodesInFlight;
    private TaskCompletionSource? _idle;

    public GlobeRenderer(HelixViewport3D viewport)
    {
        _viewport = viewport;
        _dispatcher = viewport.Dispatcher;
        _viewport.Children.Add(_featureDotOutlines); // under the dots, so each dot has a dark rim
        _viewport.Children.Add(_featureDots);
    }

    /// <summary>The Sun is drawn at most 10 times its true size, whatever the body-scale slider says; every other body at the slider's scale.</summary>
    public const double StarScaleCap = 10;

    /// <summary>The scale <paramref name="body"/> is drawn at for the slider value <paramref name="bodyScale"/>.</summary>
    public static double DrawScale(CelestialBody body, double bodyScale) => body is Star ? Math.Min(bodyScale, StarScaleCap) : bodyScale;

    /// <summary>Raised on the UI thread after a map has been applied to a globe.</summary>
    public event EventHandler? MapApplied;

    /// <summary>Forgets all globes (their models are being replaced). Decodes still running finish harmlessly.</summary>
    public void Clear()
    {
        foreach (var g in _globes.Values) _viewport.Children.Remove(g.Terminator);
        _globes.Clear();
        _featureDots.Points = new Point3DCollection();
        _featureDotOutlines.Points = new Point3DCollection();
    }

    /// <summary>Makes <paramref name="model"/> a globe: it gets the shared ellipsoid mesh now and its map later.</summary>
    public void Attach(CelestialBody body, GeometryModel3D model, GlobeSpec spec)
    {
        model.Geometry = MeshFor(spec.PolarRatio);
        var globe = new Globe(body, model, spec);
        _globes[body] = globe;
        _viewport.Children.Add(globe.Terminator);
    }

    /// <summary>
    /// The largest globe in view of which a clear part has no picture in its map (<see cref="BlackAreas"/>), or null. As of the
    /// last <see cref="UpdateView"/>.
    /// </summary>
    public GlobeSpec? BlackAreasInView { get; private set; }

    public bool Contains(CelestialBody body) => _globes.ContainsKey(body);

    /// <summary>
    /// Sets each globe's transform: orientation at <paramref name="utc"/>, size and scene position.
    /// <paramref name="sunHelio"/> is the Sun's heliocentric position, for the day/night line.
    /// </summary>
    public void UpdateWorld(DateTime utc, double bodyScale, Func<CelestialBody, Point3D> toScene, Vector3d sunHelio)
    {
        foreach (var g in _globes.Values)
        {
            var orientation = g.Spec.Rotation.BodyFixedToEcliptic(utc);
            var p = toScene(g.Body);
            double scale = DrawScale(g.Body, bodyScale);
            var m = GlobeGeometry.ModelMatrix(g.Spec, orientation, scale, new Vector3d(p.X, p.Y, p.Z));
            var matrix = new Matrix3D(
                m[0], m[1], m[2], m[3], m[4], m[5], m[6], m[7],
                m[8], m[9], m[10], m[11], m[12], m[13], m[14], m[15]);
            g.Model.Transform = new MatrixTransform3D(matrix);
            g.Matrix = matrix;
            g.SunDirBodyFixed = orientation.Transpose() * (sunHelio - g.Body.Position);
            g.Orientation = orientation;
            g.ScenePosition = p;
            g.RadiusAu = g.Spec.EquatorialKm / GlobeGeometry.AuKm * scale;
        }
    }

    /// <summary>
    /// Shows each globe's map or plain material (<see cref="GlobeLayers.ShowSurfaceMap"/>), starts map decodes for shown globes
    /// that have become big enough on screen, and shows or hides each day/night line. A globe hidden by the display options
    /// (<see cref="GlobeLayers.IsShown"/>) gets no decode and no line.
    /// </summary>
    public void UpdateView(Projector proj, bool showMoons, bool showDwarfPlanets, bool labelFeatures)
    {
        BlackAreasInView = null;
        double widest = 0;
        foreach (var g in _globes.Values)
        {
            if (g.Orientation is null) continue; // not placed yet
            g.MapWanted = GlobeLayers.ShowSurfaceMap(g.Spec, labelFeatures);
            ApplyMaterial(g);
            bool shown = GlobeLayers.IsShown(g.Body, showMoons, showDwarfPlanets);
            double diameterPx = proj.PixelSize(2 * g.RadiusAu, g.ScenePosition);
            if (shown && g.MapWanted && g.Spec.MapFile != null && proj.SeesPartOf(g.ScenePosition, g.RadiusAu) && g.Policy.NextRequest(diameterPx, MapFullWidth) is int width)
                StartDecode(g, width);
            g.BlackShows = g.Black is { } black && shown && diameterPx >= GlobeThresholds.TerminatorPx && g.MapMaterial is { } map &&
                ReferenceEquals(g.Model.Material, map) && proj.SeesPartOf(g.ScenePosition, g.RadiusAu) &&
                black.PartOfDisk(FromGlobe(g, proj.Eye), g.Spec.PolarRatio) >= (g.BlackShows ? BlackAreas.NoteUntil : BlackAreas.NoteFrom);
            if (g.BlackShows && diameterPx > widest) (BlackAreasInView, widest) = (g.Spec, diameterPx);
            UpdateTerminator(g, diameterPx >= GlobeThresholds.TerminatorPx && shown && !g.Spec.Emissive); // the Sun has no night side
        }
    }

    /// <summary>
    /// Sets the picture of a globe that has no bundled map (the Sun), or null for its plain material. The material must be frozen.
    /// Does nothing if <paramref name="body"/> is not a globe (for example with <c>--no-globes</c>).
    /// </summary>
    public void SetPicture(CelestialBody body, Material? material)
    {
        if (_globes.TryGetValue(body, out var g))
        {
            g.MapMaterial = material;
            ApplyMaterial(g);
        }
    }

    /// <summary>Puts the map on the globe if it is wanted and decoded, otherwise the plain material. Changes nothing if already so.</summary>
    private static void ApplyMaterial(Globe g)
    {
        var material = g.MapWanted && g.MapMaterial is { } map ? map : g.PlainMaterial;
        if (!ReferenceEquals(g.Model.Material, material)) g.Model.Material = material;
    }

    /// <summary>A point of the scene from the globe's center, in its own turning axes and in its equatorial radii.</summary>
    private static Vector3d FromGlobe(Globe g, Point3D p) =>
        g.Orientation!.Value.Transpose() * new Vector3d(p.X - g.ScenePosition.X, p.Y - g.ScenePosition.Y, p.Z - g.ScenePosition.Z) * (1 / g.RadiusAu);

    /// <summary>
    /// Shows the day/night line when <paramref name="visible"/>. The ring is recomputed only when the Sun's body-fixed
    /// direction changed, and its scene points only when that or the globe's model matrix changed.
    /// </summary>
    private static void UpdateTerminator(Globe g, bool visible)
    {
        if (!visible)
        {
            if (g.Terminator.Points.Count > 0) g.Terminator.Points = new Point3DCollection();
            g.TerminatorSunDir = null;
            g.TerminatorMatrix = null;
            return;
        }
        if (g.TerminatorRing is null || g.TerminatorSunDir != g.SunDirBodyFixed)
        {
            g.TerminatorRing = GlobeGeometry.Terminator(g.SunDirBodyFixed, g.Spec.PolarRatio, TerminatorPoints, TerminatorLift);
            g.TerminatorSunDir = g.SunDirBodyFixed;
            g.TerminatorMatrix = null;
        }
        if (g.TerminatorMatrix == g.Matrix) return;
        var ring = g.TerminatorRing;
        var m = g.Matrix;
        var pts = new Point3DCollection(2 * ring.Count);
        for (int i = 0; i < ring.Count; i++)
        {
            var a = ring[i];
            var b = ring[(i + 1) % ring.Count];
            pts.Add(m.Transform(new Point3D(a.X, a.Y, a.Z)));
            pts.Add(m.Transform(new Point3D(b.X, b.Y, b.Z)));
        }
        g.Terminator.Points = pts;
        g.TerminatorMatrix = m;
    }

    /// <summary>
    /// Adds feature-name labels (and a dot for each one placed) for globes that are big enough and shown.
    /// Call after planet and moon labels so those keep priority. With <paramref name="enabled"/> false it only clears the dots.
    /// </summary>
    /// <param name="hidden">True for a scene point hidden behind another ball (a globe's own face is handled by the horizon test).</param>
    /// <param name="others">Places the names of the small worlds that have a map, and says where (<see cref="ShapeRenderer.PlaceFeatureLabels"/>).</param>
    public void PlaceFeatureLabels(Projector proj, LabelOverlay labels, bool enabled, bool showMoons, bool showDwarfPlanets, Func<Point3D, bool> hidden, Func<IEnumerable<Point3D>>? others = null)
    {
        var dots = new Point3DCollection();
        WithoutNames = null;
        double widest = 0;
        if (enabled)
        {
            foreach (var at in others?.Invoke() ?? []) dots.Add(at);
            foreach (var g in _globes.Values)
            {
                if (g.Orientation is not { } orientation || !GlobeLayers.IsShown(g.Body, showMoons, showDwarfPlanets)) continue;
                double diameterPx = proj.PixelSize(2 * g.RadiusAu, g.ScenePosition);
                if (diameterPx < GlobeThresholds.NamesPx) continue;
                g.Features ??= FeatureNames.Load(g.Spec.FeatureFile);
                if (g.Features.Count == 0) continue;
                var eye = proj.Eye;
                var camDir = orientation.Transpose() * new Vector3d(eye.X - g.ScenePosition.X, eye.Y - g.ScenePosition.Y, eye.Z - g.ScenePosition.Z);
                double minCos = FeatureNames.MinCosForCamera(camDir.Length / g.RadiusAu); // only names this side of the horizon
                int placed = dots.Count;
                foreach (var f in FeatureNames.Facing(g.Features, camDir, minCos: minCos))
                {
                    var sp = GlobeGeometry.SurfacePoint(g.Spec, f.LatDeg, f.LonEastDeg) * DotLift;
                    var world = g.Matrix.Transform(new Point3D(sp.X, sp.Y, sp.Z));
                    if (!proj.TryProject(world, out var screen) || !proj.IsOnScreen(screen) || hidden(world)) continue;
                    if (labels.TryAdd(f.Name, screen, Palette.FeatureLabel.ToWpf(), force: false, fontSize: 12, backing: true)) dots.Add(world);
                }
                if (diameterPx > widest && camDir.Length > g.RadiusAu && proj.SeesPartOf(g.ScenePosition, g.RadiusAu)) // the one that fills the view, unless the camera is inside it
                    (WithoutNames, widest) = (dots.Count == placed ? (g.Body, FeatureNames.Nearest(g.Features, camDir)!.Name) : null, diameterPx);
            }
        }
        if (dots.Count > 0 || _featureDots.Points.Count > 0)
        {
            _featureDots.Points = dots;
            _featureDotOutlines.Points = dots;
        }
    }

    /// <summary>As of the last <see cref="PlaceFeatureLabels"/>: see <see cref="SceneRenderer.WithoutNames"/>.</summary>
    public (CelestialBody World, string Nearest)? WithoutNames { get; private set; }

    /// <summary>Completes when no map decode is running (each finished decode has been applied or failed).</summary>
    public Task WhenIdle()
    {
        if (_decodesInFlight == 0) return Task.CompletedTask;
        _idle ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        return _idle.Task;
    }

    /// <summary>The width of the map that a globe shows now, or 0 while it is plain.</summary>
    internal int MapWidthShown(CelestialBody body) => _globes.TryGetValue(body, out var g) && g.MapMaterial is { } map && ReferenceEquals(g.Model.Material, map) ? g.Policy.LoadedWidth : 0;

    /// <summary>The material that a globe shows now, or null if it is no globe.</summary>
    internal Material? MaterialShown(CelestialBody body) => _globes.TryGetValue(body, out var g) ? g.Model.Material : null;

    /// <summary>The body-fixed → ecliptic rotation last used for <paramref name="body"/>, or null if it is not a placed globe.</summary>
    public Matrix3d? OrientationOf(CelestialBody body) => _globes.TryGetValue(body, out var g) ? g.Orientation : null;

    private void StartDecode(Globe globe, int width)
    {
        _decodesInFlight++;
        string? file = globe.Spec.MapFile;
        bool findBlack = globe.Spec.HasBlackAreas && globe.Black is null;
        Task.Run(() =>
        {
            BitmapSource? bitmap = null;
            BlackAreas? black = null;
            Exception? error = null;
            try
            {
                bitmap = Decode(file ?? throw new System.IO.FileNotFoundException("This globe has no map file."), width);
                if (findBlack) black = BlackAreasOf(bitmap, globe.Spec.FilledNorthOf, globe.Spec.PlainColor);
            }
            catch (Exception ex) { error = ex; }
            _dispatcher.InvokeAsync(() =>
            {
                globe.Black ??= black;
                Finish(globe, width, bitmap, error);
            });
        });
    }

    internal static BlackAreas BlackAreasOf(BitmapSource bitmap, double? filledNorthOf = null, int? plainColor = null)
    {
        var plain = new FormatConvertedBitmap(bitmap, PixelFormats.Bgr32, null, 0);
        var pixels = new byte[4 * plain.PixelWidth * plain.PixelHeight];
        plain.CopyPixels(pixels, 4 * plain.PixelWidth, 0);
        return new BlackAreas(pixels, plain.PixelWidth, plain.PixelHeight, filledNorthOf, plainColor);
    }

    internal static BitmapSource Decode(string file, int width)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = new Uri($"pack://application:,,,/SolarSystem3D.App;component/Assets/Maps/{file}", UriKind.Absolute);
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
            var material = MapMaterial(bitmap, globe.Spec.OwnLight);
            globe.MapMaterial = material;
            ApplyMaterial(globe); // the map may have been turned off while it decoded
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

    /// <summary>The map as the Sun lights it. With light of its own the rest of its brightness is the Sun's, so that the day side is no brighter than that of another map.</summary>
    private static Material MapMaterial(BitmapSource bitmap, double ownLight)
    {
        var brush = new ImageBrush(bitmap);
        Material material = new DiffuseMaterial(brush);
        if (ownLight > 0)
        {
            static Color Gray(double part) { byte b = (byte)Math.Round(255 * part); return Color.FromRgb(b, b, b); }
            material = new MaterialGroup { Children = { new DiffuseMaterial(brush) { Color = Gray(1 - ownLight), AmbientColor = Gray(1 - ownLight) }, new EmissiveMaterial(brush) { Color = Gray(ownLight) } } };
        }
        material.Freeze();
        return material;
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
