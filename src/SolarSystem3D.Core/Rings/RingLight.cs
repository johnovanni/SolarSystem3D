namespace SolarSystem3D.Core.Rings;

/// <summary>
/// How bright and how opaque a flat ring of many small bodies looks. Angles are given as the sine of the height above the ring's plane, for the Sun and for the camera.
/// Light is scattered once: what goes from one body to the next, and Saturn's own shine on the rings, is left out.
/// </summary>
public static class RingLight
{
    /// <summary>Lower than this above the plane is in the plane.</summary>
    private const double InPlane = 1e-6;

    /// <summary>The part of what is behind the ring that it hides, 0 to 1.</summary>
    /// <param name="tau">The optical depth, seen straight down.</param>
    public static double Opacity(double tau, double sinView) => tau <= 0 ? 0 : sinView < InPlane ? 1 : 1 - Math.Exp(-tau / sinView);

    /// <summary>The light that comes from the ring, 0 to 1, for bodies that send back all of it alike in every direction.</summary>
    /// <param name="lit">Whether the Sun and the camera are on the same side of the ring.</param>
    public static double Bright(double tau, double sinSun, double sinView, bool lit)
    {
        if (tau <= 0 || sinSun < InPlane) return 0;
        if (sinView < InPlane) sinView = 0;
        if (lit)
        {
            double share = sinSun / (sinSun + sinView);
            return sinView == 0 ? share : share * (1 - Math.Exp(-tau / sinSun - tau / sinView));
        }
        if (sinView == 0) return Math.Exp(-tau / sinSun);
        // sinSun / (sinSun - sinView) * (exp(-tau / sinSun) - exp(-tau / sinView)), written so that it has a value where the two are equal.
        double more = tau * (sinSun - sinView) / (sinSun * sinView);
        double through = tau / sinView * Math.Exp(-tau / sinSun);
        if (Math.Abs(more) < 1e-8) return through;
        // For a large negative "more" the two factors would be 0 and infinity.
        return more > 0
            ? sinSun / (sinSun - sinView) * Math.Exp(-tau / sinSun) * -Expm1(-more)
            : sinSun / (sinView - sinSun) * Math.Exp(-tau / sinView) * -Expm1(more);
    }

    // The middle of the main ring of Jupiter: how much light it sends on at each angle between the Sun and the camera, read off figure 4 of Throop et al. (2004). In parts of what it sends at 90 degrees.
    private static readonly (double Phase, double Times)[] Dust = [(90, 1), (120, 2), (150, 9), (172, 43), (174, 83), (177.5, 520), (178.5, 2200)];

    /// <summary>
    /// How much brighter fine dust is than seen from the side, at an angle at the ring between the Sun and the camera: 0 with the Sun behind the camera, 180 looking straight at the Sun. Never under 1:
    /// from the front it is somewhat brighter too, which is left out.
    /// </summary>
    public static double AgainstSun(double phaseDeg)
    {
        if (!(phaseDeg > Dust[0].Phase)) return 1;
        for (int k = 1; k < Dust.Length; k++)
        {
            if (phaseDeg > Dust[k].Phase) continue;
            var (a, b) = (Dust[k - 1], Dust[k]);
            return a.Times * Math.Pow(b.Times / a.Times, (phaseDeg - a.Phase) / (b.Phase - a.Phase));
        }
        return Dust[^1].Times;
    }

    /// <summary>
    /// How bright balls that scatter light evenly from every bit of their ground are, at an angle at the ring between the Sun and the camera, in parts of what they are when seen full: 1 at 0 degrees, 0 at 180.
    /// They show more and more of their night sides.
    /// </summary>
    public static double Balls(double phaseDeg)
    {
        double a = Math.Clamp(phaseDeg, 0, 180) * Math.PI / 180;
        return Math.Max(0, (Math.Sin(a) + (Math.PI - a) * Math.Cos(a)) / Math.PI);
    }

    private static double Expm1(double x) => Math.Abs(x) < 1e-5 ? x * (1 + x / 2) : Math.Exp(x) - 1;
}
