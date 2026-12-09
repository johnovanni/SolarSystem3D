namespace SolarSystem3D.Core.Sun;

/// <summary>The sRGB transfer function (IEC 61966-2-1).</summary>
public static class Srgb
{
    /// <summary>Linear light (0..1) to display value (0..1); input outside 0..1 is clamped.</summary>
    public static double Encode(double linear)
    {
        linear = Math.Clamp(linear, 0, 1);
        return linear <= 0.0031308 ? 12.92 * linear : 1.055 * Math.Pow(linear, 1 / 2.4) - 0.055;
    }
}
