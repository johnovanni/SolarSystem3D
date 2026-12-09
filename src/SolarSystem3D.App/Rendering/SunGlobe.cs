using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using AstroCore.Astronomy;
using AstroCore.Orbits;
using SolarSystem3D.Core.Sun;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// The Sun's two extras over its plain emissive ball (spec §5.13):
/// <list type="bullet">
/// <item>the <b>edge darkening</b>: a camera-facing disk with a radial gradient, black with alpha 1 − <see cref="LimbDarkening.Relative"/>(μ),
/// placed just in front of the Sun's near surface and sized so its edge lies on the Sun's visible limb;</item>
/// <item>the <b>white-light picture</b> for the clock's date: <see cref="SunDownloadPolicy"/> decides when to ask,
/// <see cref="SunPictureService"/> fetches, and the PNG is decoded, flattened, wrapped onto the map and tinted off the UI thread.</item>
/// </list>
/// UI thread only, except the background picture job, which touches no field.
/// </summary>
public sealed class SunGlobe
{
    /// <summary>Ring vertices of the disk mesh. The polygon is inscribed in the limb circle; its edges sag 7.5e-5 of the radius.</summary>
    private const int DiskSegments = 256;
    private const int GradientStops = 16;
    /// <summary>Least gap between the disk and the Sun's near surface, as a fraction of the drawn radius.</summary>
    private const double MinGapFraction = 0.05;
    /// <summary>The disk is placed at least this many depth-buffer steps in front of the surface (24-bit buffer, far plane at infinity).</summary>
    private const double DepthSteps = 8;
    /// <summary>The brush is rebuilt when sin α (α: the Sun's angular radius from the camera) changes by more than this.</summary>
    private const double BrushSinTolerance = 0.002;

    private static readonly MeshGeometry3D DiskMesh = CreateDiskMesh();

    private readonly SunPictureService? _service;
    private readonly Dispatcher _dispatcher;
    private readonly Action<Material?> _setPicture;
    private readonly SunDownloadPolicy _policy = new();
    private readonly DispatcherTimer _poll;
    /// <summary>The last result for each request time (key), for the status line.</summary>
    private readonly Dictionary<DateTime, SunPictureStatus> _outcomes = new();
    private bool _offline;
    private DateTime? _inFlightKey;
    private SunPictureInfo? _pictureInfo;
    /// <summary>The request time the shown picture was fetched for.</summary>
    private DateTime? _pictureKey;
    private Material? _pictureMaterial;
    private DateTime _clockUtc;
    private double _requestDiameterPx;
    private double _brushSinA = double.NaN;
    private TaskCompletionSource? _idle;

    /// <param name="service">Null: no pictures (the plain Sun only).</param>
    /// <param name="setPicture">Puts a frozen picture material on the Sun's globe, or null for its plain material.</param>
    public SunGlobe(SunPictureService? service, Dispatcher dispatcher, Action<Material?> setPicture)
    {
        _service = service;
        _dispatcher = dispatcher;
        _setPicture = setPicture;
        LimbDisk = new GeometryModel3D { Geometry = DiskMesh };
        _poll = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = SunDownloadPolicy.Settle };
        _poll.Tick += (_, _) => { Drive(); Refresh(); CheckIdle(); };
    }

    /// <summary>The edge-darkening disk. Transparent: the scene must draw it last, after every ball, line and marker.</summary>
    public GeometryModel3D LimbDisk { get; }

    /// <summary>The Sun's display color, used to tint pictures (value × color, clamped).</summary>
    public Color Color { get; set; } = Color.FromRgb(255, 216, 77);

    /// <summary>The "Sun picture" info row, or null while a picture is downloading (no loading message).</summary>
    public string? StatusText { get; private set; }

    /// <summary>The credit of the picture shown, or "" when none is shown.</summary>
    public string Credit { get; private set; } = "";

    /// <summary>Raised on the UI thread when <see cref="StatusText"/> or <see cref="Credit"/> changed.</summary>
    public event EventHandler? Changed;

    /// <summary>Puts the current picture (if any) back on the Sun's globe after the scene's models were rebuilt.</summary>
    public void Reapply() => _setPicture(_pictureMaterial);

    /// <summary>
    /// Places the edge-darkening disk for the camera, drops a picture the clock has moved more than a day away from, asks for a new
    /// picture when the policy allows, and updates the status line. Returns whether the disk should be drawn.
    /// </summary>
    /// <param name="center">The Sun's center in scene coordinates.</param>
    /// <param name="radiusAu">The Sun's drawn radius (scene units).</param>
    /// <param name="nearPlane">The camera's near-plane distance, for the depth-buffer step.</param>
    public bool Update(Projector proj, double nearPlane, Point3D center, double radiusAu, DateTime clockUtc)
    {
        _clockUtc = clockUtc;
        double diameterPx = proj.PixelSize(2 * radiusAu, center);
        bool inView = proj.Depth(center) > 0 && proj.TryProject(center, out var c) && proj.IsOnScreen(c, diameterPx / 2);
        bool big = inView && diameterPx >= SunDownloadPolicy.MinDiameterPx;
        _requestDiameterPx = inView ? diameterPx : 0; // no download for a Sun that is off screen

        // Ruling R12 (Task 8 review): a picture stays while it is usable (within ±1 day of the clock), also while the next hour's
        // picture downloads, so the Sun does not go plain every clock hour. Only an unusable picture is taken off here.
        if (_pictureInfo is { } shown && !SunPictureSources.IsUsable(clockUtc, shown.TakenUtc))
        {
            if (_pictureKey is { } hiddenKey) _policy.Hidden(hiddenKey); // so it is asked for again if the clock comes back
            ShowPicture(null, null);
        }
        Drive();
        Refresh();
        CheckIdle();
        return big && PlaceDisk(proj.Eye, center, radiusAu, nearPlane);
    }

    /// <summary>
    /// Completes when no picture is downloading or being built, and none is still due for the clock's request time (a request
    /// waiting for the clock to settle counts as due). For the <c>--snapshot</c> option.
    /// </summary>
    public Task WhenIdle()
    {
        if (IsIdle()) return Task.CompletedTask;
        _idle ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        return _idle.Task;
    }

    // ------------------------------------------------------------------ edge darkening

    /// <summary>
    /// Puts the disk between the camera and the Sun, perpendicular to the line of sight, a little in front of the Sun's near
    /// surface. Every plane across the line of sight cuts the cone of rays that graze the Sun in a circle; the disk is that circle,
    /// so its edge covers the visible limb exactly from this camera, in perspective too. Returns false if the camera is inside.
    /// </summary>
    private bool PlaceDisk(Point3D eye, Point3D center, double r, double nearPlane)
    {
        var toCenter = center - eye;
        double d = toCenter.Length;
        if (!(d > r * 1.0001)) return false;
        var u = toCenter / d;
        double sinA = r / d, tanA = sinA / Math.Sqrt(1 - sinA * sinA);

        // A 24-bit depth buffer with the far plane at infinity resolves depth z to about z² / (near · 2^24).
        double surface = d - r;
        double step = surface * surface / Math.Max(nearPlane, 1e-30) / (1 << 24);
        double gap = Math.Max(MinGapFraction * r, DepthSteps * step);
        double z = Math.Max(surface - gap, surface / 2); // never more than halfway back to the camera
        double radius = z * tanA;

        var helper = Math.Abs(u.Z) < 0.9 ? new Vector3D(0, 0, 1) : new Vector3D(1, 0, 0);
        var right = Vector3D.CrossProduct(u, helper);
        right.Normalize();
        var up = Vector3D.CrossProduct(right, u);
        var p = eye + u * z;
        LimbDisk.Transform = new MatrixTransform3D(new Matrix3D(
            right.X * radius, right.Y * radius, right.Z * radius, 0,
            up.X * radius, up.Y * radius, up.Z * radius, 0,
            -u.X, -u.Y, -u.Z, 0,
            p.X, p.Y, p.Z, 1));

        if (double.IsNaN(_brushSinA) || Math.Abs(sinA - _brushSinA) > BrushSinTolerance)
        {
            var material = new DiffuseMaterial(LimbBrush(sinA));
            material.Freeze();
            LimbDisk.Material = material;
            LimbDisk.BackMaterial = material;
            _brushSinA = sinA;
        }
        return true;
    }

    /// <summary>
    /// The darkening brush for a Sun of angular radius α (sin α = <paramref name="sinA"/>): black with alpha a chosen so that the
    /// displayed <b>light</b> follows I(μ)/I(1) (<see cref="LimbDarkening.Relative"/>). WPF blends in display (sRGB-encoded) values:
    /// black at alpha a over code value c gives c(1 − a), whose light is decode(c(1 − a)). So 1 − a = encode(I), the exact sRGB
    /// transfer function (IEC 61966-2-1), which is exact for a channel at full value (the Sun's red) and within 1.5 % in light
    /// for its green; its weak blue channel comes out up to 18 % too bright at the very limb, where blue carries little light.
    /// (Plain 1 − a = I, as first built, made the light fall as about I^2.2: 39 % too dark at ρ 0.9.)
    /// Stop k is at incidence angle θ = 90° · k / 15 (μ = cos θ), so the stops crowd toward the limb, where the law changes fastest.
    /// A ray at angle β from the line to the Sun's center meets the surface at incidence i with sin i = sin β / sin α (law of sines),
    /// so μ = √(1 − ρ²) with ρ = sin β / sin α, the fraction of the visible radius. On the disk the radial fraction is
    /// tan β / tan α, which is where the stop is put; for a distant Sun the two fractions are equal.
    /// </summary>
    public static RadialGradientBrush LimbBrush(double sinA)
    {
        double tanA = sinA / Math.Sqrt(1 - sinA * sinA);
        var stops = new GradientStopCollection(GradientStops);
        for (int k = 0; k < GradientStops; k++)
        {
            double theta = Math.PI / 2 * k / (GradientStops - 1);
            double mu = Math.Cos(theta);
            double sinB = Math.Sin(theta) * sinA;
            double offset = k == GradientStops - 1 ? 1 : Math.Tan(Math.Asin(sinB)) / tanA;
            double alpha = 1 - Srgb.Encode(LimbDarkening.Relative(mu));
            stops.Add(new GradientStop(Color.FromArgb((byte)Math.Round(255 * Math.Clamp(alpha, 0, 1)), 0, 0, 0), offset));
        }
        var brush = new RadialGradientBrush(stops); // centered, radius 0.5 of the texture-coordinate box: the disk's edge
        brush.Freeze();
        return brush;
    }

    /// <summary>A unit disk in the XY plane (center plus ring), texture coordinates filling [0, 1]² (the ring touches all four sides).</summary>
    private static MeshGeometry3D CreateDiskMesh()
    {
        var mesh = new MeshGeometry3D();
        mesh.Positions.Add(new Point3D(0, 0, 0));
        mesh.TextureCoordinates.Add(new Point(0.5, 0.5));
        for (int i = 0; i < DiskSegments; i++)
        {
            double t = 2 * Math.PI * i / DiskSegments;
            double x = Math.Cos(t), y = Math.Sin(t);
            mesh.Positions.Add(new Point3D(x, y, 0));
            mesh.TextureCoordinates.Add(new Point(0.5 + 0.5 * x, 0.5 - 0.5 * y));
        }
        for (int i = 0; i < DiskSegments; i++)
        {
            mesh.TriangleIndices.Add(0);
            mesh.TriangleIndices.Add(1 + i);
            mesh.TriangleIndices.Add(1 + (i + 1) % DiskSegments);
        }
        mesh.Freeze();
        return mesh;
    }

    // ------------------------------------------------------------------ the picture

    /// <summary>
    /// Starts a download if the policy asks for it. A download the clock has left is not cancelled (ruling R15): it runs to
    /// the end (the service's 20 s timeout bounds it), its real outcome goes to the policy, so an Offline result still starts
    /// the minute's pause, and <see cref="Finish"/> does not show a stale picture. Only one runs at a time, so a stale download
    /// only delays the next key. (Task 8 cancelled it, and a cancelled download never reported Offline, so stepping through
    /// dates while offline started a new request every second or two.)
    /// </summary>
    private void Drive()
    {
        if (_service is null) return;
        var now = DateTime.UtcNow;
        var next = _policy.NextRequest(_requestDiameterPx, _clockUtc, now); // also tells the policy the current key
        if (next is { } key) Start(key);
        bool waiting = _inFlightKey is null && Due(now);
        if (waiting != _poll.IsEnabled) _poll.IsEnabled = waiting; // the policy only says yes once the clock has settled
    }

    /// <summary>True when a picture is wanted for the clock's request time and has not been tried yet (or may be retried).</summary>
    private bool Due(DateTime now)
    {
        if (_service is null || _requestDiameterPx < SunDownloadPolicy.MinDiameterPx) return false;
        if (SunPictureSources.For(_clockUtc, now) == SunSource.None) return false;
        var key = SunPictureSources.RequestTime(_clockUtc, now);
        if (_pictureInfo != null && _pictureKey == key) return false;
        if (_outcomes.TryGetValue(key, out var o))
            return o is SunPictureStatus.Failed or SunPictureStatus.Offline
                   || o == SunPictureStatus.Picture // fetched before but not shown now (the clock came back): the disk cache answers
                   || (o == SunPictureStatus.NoPictureForDate && now - key <= SunDownloadPolicy.RecentNoPicture);
        return true;
    }

    private bool IsIdle()
    {
        if (_inFlightKey != null) return false;
        if (!Due(DateTime.UtcNow)) return true;
        // Already tried and failed (a retry waits a minute), or every download is paused after going offline. A key whose picture
        // was fetched before but is not shown now is still due: it comes back from the disk cache.
        var key = SunPictureSources.RequestTime(_clockUtc, DateTime.UtcNow);
        return (_outcomes.TryGetValue(key, out var o) && o != SunPictureStatus.Picture) || _offline;
    }

    private void CheckIdle()
    {
        if (_idle is { } idle && IsIdle())
        {
            _idle = null;
            idle.SetResult();
        }
    }

    private void Start(DateTime key)
    {
        _policy.Started(key);
        _inFlightKey = key;
        var service = _service!;
        var color = Color;
        Task.Run(async () =>
        {
            SunPictureResult result;
            Material? material = null;
            try
            {
                // Never cancelled (ruling R15). At app exit the HTTP client is disposed, which ends the request; Finish is then a no-op.
                result = await service.GetAsync(key, CancellationToken.None).ConfigureAwait(false);
                // Build only a picture the UI will show: the key is still current and the picture is within a day of the clock
                // (a lagging Helioviewer can return one that is not, and building it, flatten plus map, would be wasted).
                if (result.Status == SunPictureStatus.Picture && result.Info is { } takenInfo
                    && await _dispatcher.InvokeAsync(() => _policy.IsCurrent(key) && SunPictureSources.IsUsable(_clockUtc, takenInfo.TakenUtc)))
                {
                    try { material = BuildPicture(result.Png!, result.Info!, color, CancellationToken.None); }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Sun picture for {key:u} could not be built: {ex}");
                        result = new SunPictureResult(SunPictureStatus.Failed, null, null);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Sun picture for {key:u} failed: {ex}");
                result = new SunPictureResult(SunPictureStatus.Failed, null, null);
            }
            _ = _dispatcher.InvokeAsync(() => Finish(key, result, material));
        });
    }

    /// <summary>
    /// UI thread: records the real outcome, also for a key the clock has left (ruling R15), and shows the picture only if the
    /// clock still wants it.
    /// </summary>
    private void Finish(DateTime key, SunPictureResult result, Material? material)
    {
        try
        {
            _inFlightKey = null;
            var now = DateTime.UtcNow;
            var status = result.Status;
            if (status == SunPictureStatus.Picture && result.Info is { } info)
            {
                if (!_policy.IsCurrent(key))
                {
                    _policy.Finished(key, SunPictureStatus.Picture, now); // the clock has left this key: kept in the disk cache, not shown
                }
                else if (!SunPictureSources.IsUsable(_clockUtc, info.TakenUtc))
                {
                    status = SunPictureStatus.NoPictureForDate;
                    _policy.Finished(key, status, now);
                }
                else if (material is null)
                {
                    _policy.Finished(key, status, now); // the clock moved back after the check: the disk cache rebuilds it
                }
                else
                {
                    _policy.Finished(key, status, now);
                    _pictureKey = key;
                    ShowPicture(info, material);
                }
            }
            else
            {
                if (status == SunPictureStatus.Picture) status = SunPictureStatus.Failed; // no material: cannot happen, but never show a broken state
                _policy.Finished(key, status, now);
            }
            _outcomes[key] = status;
            _offline = status == SunPictureStatus.Offline;
        }
        finally
        {
            Drive();
            Refresh();
            CheckIdle();
        }
    }

    private void ShowPicture(SunPictureInfo? info, Material? material)
    {
        _pictureInfo = info;
        _pictureMaterial = material;
        if (info is null) _pictureKey = null;
        _setPicture(material);
    }

    /// <summary>Recomputes the status line and credit, and raises <see cref="Changed"/> if either changed.</summary>
    private void Refresh()
    {
        var now = DateTime.UtcNow;
        var source = SunPictureSources.For(_clockUtc, now);
        string? status;
        string credit = "";
        if (_pictureInfo is { } info)
        {
            status = SunCaption.Status(SunPictureStatus.Picture, source, _clockUtc, info);
            credit = SunCaption.Credit(info.Source != SunSource.None ? info.Source : source);
        }
        else if (source == SunSource.None)
            status = SunCaption.Status(SunPictureStatus.NoPictureForDate, SunSource.None, _clockUtc, null);
        else if (_service is null)
            status = SunCaption.Status(SunPictureStatus.Failed, source, _clockUtc, null);
        else if (_inFlightKey != null)
            status = null; // downloading: the plain Sun shows, with no message (owner)
        else if (_outcomes.TryGetValue(SunPictureSources.RequestTime(_clockUtc, now), out var o) && o != SunPictureStatus.Picture)
            status = SunCaption.Status(o, source, _clockUtc, null);
        else if (_offline)
            status = SunCaption.Status(SunPictureStatus.Offline, source, _clockUtc, null);
        else
            status = null; // not asked yet: waiting for the clock to settle, or the Sun is too small on screen

        if (status != StatusText || credit != Credit)
        {
            StatusText = status;
            Credit = credit;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    // ------------------------------------------------------------------ building a picture (background thread)

    /// <summary>
    /// Decodes the PNG, removes its limb darkening, wraps it onto the Carrington map for Earth's view at the picture's time, and tints
    /// it to the Sun's color. Returns a frozen material: the map as emissive light over black diffuse (the Sun is not lit by the
    /// point light at its own center).
    /// </summary>
    public static Material BuildPicture(byte[] png, SunPictureInfo info, Color color, CancellationToken ct)
    {
        var gray = DecodeGray(png, out int w, out int h);
        ct.ThrowIfCancellationRequested();
        // takeScreenshot is centered on the Sun (x0 = y0 = 0): the center falls between the two middle pixels.
        double cx = (w - 1) / 2.0, cy = (h - 1) / 2.0;
        double radiusPx = info.RadiusPx(SunPictureService.ImageScale);
        var flat = SunFlattening.Flatten(gray, w, h, cx, cy, radiusPx);
        ct.ThrowIfCancellationRequested();
        var earth = EarthMoonSystem.Earth.PositionAt(AstroTime.ToJulianDayTT(info.TakenUtc));
        var (b0, l0) = SunDisk.EarthView(info.TakenUtc, earth);
        var map = SunMapBuilder.Build(flat, w, h, cx, cy, radiusPx, b0, l0);
        ct.ThrowIfCancellationRequested();

        int mw = SunMapBuilder.MapWidth, mh = mw / 2;
        var pixels = new byte[mw * mh * 4];
        for (int i = 0; i < map.Length; i++)
        {
            double v = map[i];
            pixels[4 * i] = Tint(v, color.B);
            pixels[4 * i + 1] = Tint(v, color.G);
            pixels[4 * i + 2] = Tint(v, color.R);
            pixels[4 * i + 3] = 255;
        }
        var bitmap = BitmapSource.Create(mw, mh, 96, 96, PixelFormats.Bgr32, null, pixels, mw * 4);
        bitmap.Freeze();
        var brush = new ImageBrush(bitmap);
        brush.Freeze();
        var material = new MaterialGroup { Children = { new DiffuseMaterial(Brushes.Black), new EmissiveMaterial(brush) } };
        material.Freeze();
        return material;
    }

    private static byte Tint(double value, byte channel) => (byte)Math.Round(Math.Clamp(value * channel, 0, 255));

    /// <summary>Decodes a PNG with WPF and returns its red channel (the pictures are gray, stored as RGBA).</summary>
    public static byte[] DecodeGray(byte[] png, out int width, out int height)
    {
        using var stream = new MemoryStream(png, writable: false);
        var decoder = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        BitmapSource frame = decoder.Frames[0];
        if (frame.Format != PixelFormats.Bgra32) frame = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        if (frame.CanFreeze) frame.Freeze();
        width = frame.PixelWidth;
        height = frame.PixelHeight;
        var bgra = new byte[width * height * 4];
        frame.CopyPixels(bgra, width * 4, 0);
        var gray = new byte[width * height];
        for (int i = 0; i < gray.Length; i++) gray[i] = bgra[4 * i + 2];
        return gray;
    }
}
