namespace SolarSystem3D.Core.Eclipses;

/// <summary>How much of the Sun a body covers, for an eye that sees both as round disks. The Sun counts as evenly bright, though in truth its edge is darker: that changes the soft part of a shadow a little, and not its size.</summary>
public static class SunCover
{
    /// <summary>The part of the Sun's disk that is still seen, from 0 to 1. shade.wgsl reckons the same on the card.</summary>
    /// <param name="sun">The radius of the Sun as it is seen, as an angle; <paramref name="body"/> that of the body before it.</param>
    /// <param name="apart">The angle between the middles of the two.</param>
    public static double Open(double sun, double body, double apart)
    {
        double b = body / sun, d = apart / sun; // in radii of the Sun
        if (d >= 1 + b) return 1;
        if (d <= Math.Abs(b - 1)) return b >= 1 ? 0 : 1 - b * b; // all of it, or a ring is left
        // Two pieces of disks lie over each other. Four times the area of the triangle between the middles and a place where the edges cross:
        double four = Math.Sqrt(Math.Max((1 + b - d) * (d + 1 - b) * (d + b - 1) * (d + 1 + b), 0));
        double covered = Math.Atan2(four, d * d + 1 - b * b) + b * b * Math.Atan2(four, d * d + b * b - 1) - 0.5 * four;
        return Math.Clamp(1 - covered / Math.PI, 0, 1);
    }
}
