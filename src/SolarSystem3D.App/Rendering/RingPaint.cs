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
    /// <summary>See <see cref="RingTone"/>, which has the numbers.</summary>
    public const double Brightened = RingTone.Brightened, ArcLevel = RingTone.ArcLevel;

    /// <summary>The least and the most dots from the inner to the outer edge.</summary>
    public const int Fewest = 8, Most = 4096;

    /// <summary>The most dots for rings of dust, which have no fine lines: one is some 250 km wide at Jupiter.</summary>
    public const int MostOfDust = 512;

    /// <summary>What a wide ring hides (0 to 1) and how bright it is on the screen, at a distance from the planet, before <see cref="Sunward"/> is counted in.</summary>
    public static (double Hides, double Glows) At(RingSystem rings, double radiusKm, double sinSun, double sinView, bool lit)
    {
        double tau = rings.TauAt(radiusKm);
        return (RingLight.Opacity(tau, sinView), rings.Look == RingLook.Brightened ? Level(tau, rings.GreatestTau) : Shade(rings, radiusKm) * Light(tau, sinSun, sinView, lit));
    }

    /// <summary>The part of a wide ring's brightness on the screen that its place alone decides. The rest is <see cref="Light"/>: the two are multiplied.</summary>
    public static double Shade(RingSystem rings, double radiusKm) => RingTone.OnScreen(RingTone.Exposure * rings.ReflectivityAt(radiusKm));

    /// <summary>The part of the brightness on the screen that the ring's thickness, the Sun and the camera decide.</summary>
    public static double Light(double tau, double sinSun, double sinView, bool lit) => RingTone.OnScreen(RingLight.Bright(tau, sinSun, sinView, lit));

    /// <summary>How many times brighter or darker a ring is on the screen, for the angle between the Sun and the camera: dust shines toward the Sun, and larger bodies show their night sides.</summary>
    public static double Sunward(RingLook look, double phaseDeg) => RingTone.Sunward(look, phaseDeg);

    public static double Level(double tau, double greatest) => RingTone.Level(tau, greatest);

    /// <summary>How bright a narrow ring is on the screen, 0 to 1.</summary>
    public static double Narrow(RingSystem rings, NarrowRing ring, RingView view) => RingTone.Narrow(rings, ring, view.SinSun, view.SinView, view.Lit, view.PhaseDeg);

    /// <summary>How bright the arcs of Neptune are on the screen, 0 to 1.</summary>
    public static double Arc(RingSystem rings, RingView view) => RingTone.Arc(rings, view.PhaseDeg);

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
