using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using SolarSystem3D.Core.Rings;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// The colors of a planet's rings, worked out from <see cref="RingLight"/>. A wide ring is a line of dots from its inner to its outer edge: a black surface that hides as much as the ring does, and the ring's
/// light added to that, so that WPF's own light plays no part.
/// </summary>
internal static class RingPaint
{
    /// <summary>
    /// What a ring that sends back all light would look like, against white on the screen. Chosen: the B ring is then a little brighter than Saturn's face, as in pictures.
    /// </summary>
    private const double Exposure = 2.7;

    /// <summary>The brightest ring of a planet whose rings are drawn far brighter than they are, of white, seen from the front; and how the fainter ones are kept from vanishing beside it.</summary>
    public const double Brightened = 0.35;
    private const double Evened = 0.25;

    /// <summary>The arcs of Neptune, of white.</summary>
    public const double ArcLevel = 0.6;

    /// <summary>How much of its light a narrow dark ring keeps at least on the side away from the Sun. Chosen, so that it can still be seen.</summary>
    private const double UnlitAtLeast = 0.25;

    /// <summary>How much of their light the bodies in Saturn's rings keep at least when their night sides face the camera. Chosen, so that the rings never vanish.</summary>
    private const double BacklitAtLeast = 0.1;

    /// <summary>The least and the most dots from the inner to the outer edge.</summary>
    public const int Fewest = 8, Most = 4096;

    /// <summary>
    /// The number of dots for a part of the ring that is <paramref name="px"/> dots wide on the screen, from edge to edge: half as many to as many. Not more: WPF would pick some of them and leave out the rest, and the ring would glitter.
    /// </summary>
    public static int WidthFor(double px)
    {
        int width = Fewest;
        while (width < Most && width < 0.5 * px) width *= 2;
        return width;
    }

    /// <summary>Light on the screen, 0 to 1, for a part of the light that a white surface sends back: screens show twice the light as less than twice the number.</summary>
    public static double OnScreen(double light) => Math.Pow(Math.Clamp(light, 0, 1), 1 / 2.2);

    /// <summary>What a ring hides (0 to 1) and how bright it is on the screen (0 to 1), at a distance from the planet.</summary>
    public static (double Hides, double Glows) At(RingSystem rings, double radiusKm, RingView view)
    {
        double tau = rings.TauAt(radiusKm);
        double hides = RingLight.Opacity(tau, view.SinView);
        return (hides, rings.Look == RingLook.Brightened
            ? Level(tau, rings.GreatestTau, view)
            : OnScreen(Exposure * rings.ReflectivityAt(radiusKm) * Math.Max(BacklitAtLeast, RingLight.Balls(view.PhaseDeg)) * RingLight.Bright(tau, view.SinSun, view.SinView, view.Lit)));
    }

    private static double Level(double tau, double greatest, RingView view) =>
        tau <= 0 ? 0 : Math.Min(1, Brightened * Math.Pow(tau / greatest, Evened) * (1 + 0.5 * Math.Log10(RingLight.AgainstSun(view.PhaseDeg))));

    /// <summary>How bright a narrow ring is on the screen, 0 to 1.</summary>
    public static double Narrow(RingSystem rings, NarrowRing ring, RingView view)
    {
        if (rings.Look == RingLook.Brightened) return Level(ring.Tau, rings.GreatestTau, view);
        double bright = RingLight.Bright(ring.Tau, view.SinSun, view.SinView, view.Lit);
        if (rings.Look == RingLook.AsTheyAre) return OnScreen(Exposure * ring.Reflectivity * bright);
        double front = RingLight.Bright(ring.Tau, view.SinSun, view.SinView, lit: true);
        return OnScreen(Exposure * ring.Reflectivity * (view.Lit ? 1 : front > 0 ? Math.Clamp(bright / front, UnlitAtLeast, 1) : UnlitAtLeast));
    }

    /// <summary>A surface that hides what is behind it and sends out light of its own; without <paramref name="glows"/> it is dark.</summary>
    public static Material Surface(Brush hides, Brush? glows)
    {
        var group = new MaterialGroup();
        group.Children.Add(new DiffuseMaterial(hides));
        if (glows is not null) group.Children.Add(new EmissiveMaterial(glows));
        group.Freeze();
        return group;
    }

    /// <summary>One color, <paramref name="alpha"/> opaque.</summary>
    public static Material Plain(RingSystem rings, double level, double alpha) =>
        Surface(new SolidColorBrush(Color.FromArgb(ToByte(alpha), 0, 0, 0)), new SolidColorBrush(Color.FromArgb(ToByte(alpha), ToByte(level * rings.Color.Red), ToByte(level * rings.Color.Green), ToByte(level * rings.Color.Blue))));

    public static byte ToByte(double part) => (byte)Math.Round(255 * Math.Clamp(part, 0, 1));

    internal static ImageBrush Stretched(BitmapSource line)
    {
        line.Freeze();
        var brush = new ImageBrush(line) { ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 1, 1), Stretch = Stretch.Fill, TileMode = TileMode.None };
        brush.Freeze();
        return brush;
    }
}

/// <summary>From where a planet's rings are lit and seen.</summary>
/// <param name="SinSun">The sine of the Sun's height above the plane of the rings, on its own side: 0 or more.</param>
/// <param name="SinView">The same for the camera.</param>
/// <param name="Lit">Whether both are on the same side.</param>
/// <param name="PhaseDeg">The angle at the planet between the Sun and the camera: 180 looking straight at the Sun.</param>
internal readonly record struct RingView(double SinSun, double SinView, bool Lit, double PhaseDeg)
{
    /// <summary>Whether another view looks the same: within 1% in height, and half a degree.</summary>
    public bool LooksLike(RingView other) =>
        Lit == other.Lit && Near(SinSun, other.SinSun) && Near(SinView, other.SinView) && Math.Abs(PhaseDeg - other.PhaseDeg) < (Math.Max(PhaseDeg, other.PhaseDeg) > 170 ? 0.1 : 0.5);

    private static bool Near(double a, double b) => Math.Abs(a - b) <= 0.01 * Math.Max(Math.Max(a, b), 1e-3);
}

/// <summary>
/// The surface of a planet's wide rings, seen and lit from one direction: a line of dots from the inner to the outer edge, for each number of dots (<see cref="RingPaint.WidthFor"/>) that is asked for.
/// </summary>
internal sealed class RingSurface
{
    // For the finest dots: what they hide, and how bright they are.
    private readonly float[] _hides = new float[RingPaint.Most], _glows = new float[RingPaint.Most];
    private readonly RingSystem _rings;
    private readonly Dictionary<int, (Material Lit, Material Shaded)> _made = [];

    /// <param name="alpha">How much of the ring is there, 0 to 1, while it fades in.</param>
    public RingSurface(RingSystem rings, double innerKm, double outerKm, RingView view, double alpha)
    {
        _rings = rings;
        double step = (outerKm - innerKm) / RingPaint.Most;
        for (int k = 0; k < RingPaint.Most; k++)
        {
            var (hides, glows) = RingPaint.At(rings, innerKm + (k + 0.5) * step, view);
            (_hides[k], _glows[k]) = ((float)(alpha * hides), (float)(alpha * glows));
        }
    }

    /// <summary>The ring in the Sun, and in the shadow of its planet, where it only hides what is behind it.</summary>
    public (Material Lit, Material Shaded) Of(int width)
    {
        if (_made.TryGetValue(width, out var made)) return made;
        int each = RingPaint.Most / width; // every dot is the average of the finest ones in it
        var hides = new byte[4 * width];
        var glows = new byte[4 * width];
        for (int x = 0; x < width; x++)
        {
            double hidden = 0, light = 0;
            for (int k = x * each; k < (x + 1) * each; k++)
            {
                hidden += _hides[k];
                light += _glows[k];
            }
            hides[4 * x + 3] = RingPaint.ToByte(hidden / each);
            glows[4 * x] = RingPaint.ToByte(light / each * _rings.Color.Blue);
            glows[4 * x + 1] = RingPaint.ToByte(light / each * _rings.Color.Green);
            glows[4 * x + 2] = RingPaint.ToByte(light / each * _rings.Color.Red);
        }
        var dark = RingPaint.Stretched(BitmapSource.Create(width, 1, 96, 96, PixelFormats.Pbgra32, null, hides, 4 * width));
        var bright = RingPaint.Stretched(BitmapSource.Create(width, 1, 96, 96, PixelFormats.Bgr32, null, glows, 4 * width));
        return _made[width] = (RingPaint.Surface(dark, bright), RingPaint.Surface(dark, null));
    }
}
