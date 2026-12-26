namespace SolarSystem3D.Core.Rings;

/// <summary>
/// How bright rings are on the screen, from <see cref="RingLight"/>: values from 0 to 1 for black to white, before the color of the rings is counted in. Some are chosen, so that the rings can be seen;
/// the notes of <see cref="RingSystem"/> say so. The drawing program rings.wgsl reckons with the same numbers.
/// </summary>
public static class RingTone
{
    /// <summary>What a ring that sends back all light would look like, against white on the screen. Chosen: the B ring is then a little brighter than Saturn's face, as in pictures.</summary>
    public const double Exposure = 2.7;

    /// <summary>The brightest ring of a planet whose rings are drawn far brighter than they are, of white, seen from the front; and how the fainter ones are kept from vanishing beside it. Wide rings need less: see <see cref="RingSystem.Shine"/>.</summary>
    public const double Brightened = 0.35, Evened = 0.25;

    /// <summary>The arcs of Neptune, of white.</summary>
    public const double ArcLevel = 0.6;

    /// <summary>How much of its light a narrow dark ring keeps at least on the side away from the Sun. Chosen, so that it can still be seen.</summary>
    public const double UnlitAtLeast = 0.25;

    /// <summary>How much of their light the bodies in Saturn's rings keep at least when their night sides face the camera. Chosen, so that the rings never vanish.</summary>
    public const double BacklitAtLeast = 0.1;

    /// <summary>The value on the screen for a part of the light that a white surface sends back: screens show twice the light as less than twice the number.</summary>
    public static double OnScreen(double light) => Math.Pow(Math.Max(light, 0), 1 / 2.2);

    /// <summary>How bright a ring of dust is, by how thick it is beside the thickest of its planet.</summary>
    public static double Level(RingSystem rings, double tau) => tau <= 0 ? 0 : rings.Shine.Brightest * Math.Pow(tau / rings.GreatestTau, rings.Shine.Evened);

    /// <summary>How many times brighter or darker a ring is on the screen, for the angle between the Sun and the camera: dust shines toward the Sun, and larger bodies show their night sides.</summary>
    public static double Sunward(RingLook look, double phaseDeg) => look switch
    {
        RingLook.Brightened => 1 + 0.5 * Math.Log10(RingLight.AgainstSun(phaseDeg)),
        RingLook.AsTheyAre => OnScreen(Math.Max(BacklitAtLeast, RingLight.Balls(phaseDeg))),
        _ => 1,
    };

    /// <summary>What a wide ring hides (0 to 1) and how bright it is, at a distance from the planet.</summary>
    /// <param name="sinSun">The sine of the Sun's height above the plane of the rings, on its own side: 0 or more. <paramref name="sinView"/> is that of the camera.</param>
    /// <param name="lit">Whether both are on the same side.</param>
    public static (double Hides, double Value) Wide(RingSystem rings, double radiusKm, double sinSun, double sinView, bool lit, double phaseDeg)
    {
        double tau = rings.TauAt(radiusKm);
        double value = rings.Look == RingLook.Brightened ? Level(rings, tau) : OnScreen(Exposure * rings.ReflectivityAt(radiusKm) * RingLight.Bright(tau, sinSun, sinView, lit));
        return (RingLight.Opacity(tau, sinView), Math.Min(1, value * Sunward(rings.Look, phaseDeg)));
    }

    /// <summary>How bright a narrow ring is.</summary>
    public static double Narrow(RingSystem rings, NarrowRing ring, double sinSun, double sinView, bool lit, double phaseDeg)
    {
        double sunward = Sunward(rings.Look, phaseDeg);
        if (rings.Look == RingLook.Brightened) return Math.Min(1, Level(rings, ring.Tau) * sunward);
        double bright = RingLight.Bright(ring.Tau, sinSun, sinView, lit);
        if (rings.Look == RingLook.AsTheyAre) return Math.Min(1, OnScreen(Exposure * ring.Reflectivity * bright) * sunward);
        double front = RingLight.Bright(ring.Tau, sinSun, sinView, lit: true);
        return Math.Min(1, OnScreen(Exposure * ring.Reflectivity * (lit ? 1 : front > 0 ? Math.Clamp(bright / front, UnlitAtLeast, 1) : UnlitAtLeast)));
    }

    /// <summary>How bright the arcs of Neptune are. They are dust too, and stay brighter than the ring that they are in.</summary>
    public static double Arc(RingSystem rings, double phaseDeg) => Math.Min(1, ArcLevel * Sunward(rings.Look, phaseDeg));
}
