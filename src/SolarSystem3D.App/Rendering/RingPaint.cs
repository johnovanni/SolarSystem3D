using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using SolarSystem3D.Core.Rings;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// The colors of a planet's rings, worked out from <see cref="RingLight"/>. A wide ring is a black surface that hides as much as the ring does, and the ring's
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

    /// <summary>The most dots for rings of dust, which have no fine lines: one is some 250 km wide at Jupiter.</summary>
    public const int MostOfDust = 512;

    /// <summary>Light on the screen, 0 to 1 for black to white, for a part of the light that a white surface sends back: screens show twice the light as less than twice the number.</summary>
    private static double OnScreen(double light) => Math.Pow(Math.Max(light, 0), 1 / 2.2);

    /// <summary>What a wide ring hides (0 to 1) and how bright it is on the screen, at a distance from the planet, before <see cref="Sunward"/> is counted in.</summary>
    public static (double Hides, double Glows) At(RingSystem rings, double radiusKm, double sinSun, double sinView, bool lit)
    {
        double tau = rings.TauAt(radiusKm);
        return (RingLight.Opacity(tau, sinView), rings.Look == RingLook.Brightened ? Level(tau, rings.GreatestTau) : Shade(rings, radiusKm) * Light(tau, sinSun, sinView, lit));
    }

    /// <summary>The part of a wide ring's brightness on the screen that its place alone decides. The rest is <see cref="Light"/>: the two are multiplied.</summary>
    public static double Shade(RingSystem rings, double radiusKm) => OnScreen(Exposure * rings.ReflectivityAt(radiusKm));

    /// <summary>The part of the brightness on the screen that the ring's thickness, the Sun and the camera decide.</summary>
    public static double Light(double tau, double sinSun, double sinView, bool lit) => OnScreen(RingLight.Bright(tau, sinSun, sinView, lit));

    /// <summary>How many times brighter or darker a ring is on the screen, for the angle between the Sun and the camera: dust shines toward the Sun, and larger bodies show their night sides.</summary>
    public static double Sunward(RingLook look, double phaseDeg) => look switch
    {
        RingLook.Brightened => 1 + 0.5 * Math.Log10(RingLight.AgainstSun(phaseDeg)),
        RingLook.AsTheyAre => OnScreen(Math.Max(BacklitAtLeast, RingLight.Balls(phaseDeg))),
        _ => 1,
    };

    public static double Level(double tau, double greatest) => tau <= 0 ? 0 : Brightened * Math.Pow(tau / greatest, Evened);

    /// <summary>How bright a narrow ring is on the screen, 0 to 1.</summary>
    public static double Narrow(RingSystem rings, NarrowRing ring, RingView view)
    {
        double sunward = Sunward(rings.Look, view.PhaseDeg);
        if (rings.Look == RingLook.Brightened) return Math.Min(1, Level(ring.Tau, rings.GreatestTau) * sunward);
        double bright = RingLight.Bright(ring.Tau, view.SinSun, view.SinView, view.Lit);
        if (rings.Look == RingLook.AsTheyAre) return Math.Min(1, OnScreen(Exposure * ring.Reflectivity * bright) * sunward);
        double front = RingLight.Bright(ring.Tau, view.SinSun, view.SinView, lit: true);
        return Math.Min(1, OnScreen(Exposure * ring.Reflectivity * (view.Lit ? 1 : front > 0 ? Math.Clamp(bright / front, UnlitAtLeast, 1) : UnlitAtLeast)));
    }

    /// <summary>How bright the arcs of Neptune are on the screen, 0 to 1. They are dust too, and stay brighter than the ring that they are in.</summary>
    public static double Arc(RingSystem rings, RingView view) => Math.Min(1, ArcLevel * Sunward(rings.Look, view.PhaseDeg));

    /// <summary>A surface that hides what is behind it and sends out light of its own; without <paramref name="glows"/> it is dark.</summary>
    public static Material Surface(Brush hides, Brush? glows)
    {
        var group = new MaterialGroup();
        group.Children.Add(new DiffuseMaterial(hides));
        if (glows is not null) group.Children.Add(new EmissiveMaterial(glows));
        return group;
    }

    /// <summary>One color, <paramref name="alpha"/> opaque.</summary>
    public static Material Plain(RingSystem rings, double level, double alpha)
    {
        var glow = Color.FromArgb(ToByte(alpha), ToByte(level * rings.Color.Red), ToByte(level * rings.Color.Green), ToByte(level * rings.Color.Blue));
        var surface = Surface(new SolidColorBrush(Color.FromArgb(ToByte(alpha), 0, 0, 0)), new SolidColorBrush(glow));
        surface.Freeze();
        return surface;
    }

    public static byte ToByte(double part) => (byte)Math.Round(255 * Math.Clamp(part, 0, 1));

    /// <summary>A brush that fills a surface with a picture that is still to come.</summary>
    internal static ImageBrush Stretched() => new() { ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 1, 1), Stretch = Stretch.Fill, TileMode = TileMode.None };
}

/// <summary>From where a planet's narrow rings are lit and seen, by the angles at the planet.</summary>
/// <param name="SinSun">The sine of the Sun's height above the plane of the rings, on its own side: 0 or more.</param>
/// <param name="SinView">The same for the camera.</param>
/// <param name="Lit">Whether both are on the same side.</param>
/// <param name="PhaseDeg">The angle at the planet between the Sun and the camera: 180 looking straight at the Sun.</param>
internal readonly record struct RingView(double SinSun, double SinView, bool Lit, double PhaseDeg);
