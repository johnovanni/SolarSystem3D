namespace SolarSystem3D.Core.Viewing;

/// <summary>A color without transparency. It belongs to no window library, so that every app and the drawing can use it.</summary>
public readonly record struct Rgb(byte R, byte G, byte B)
{
    /// <summary>From 0xAARRGGBB, as the catalog has it. The transparency is not used: every body is solid.</summary>
    public static Rgb FromArgb(uint argb) => new((byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);

    /// <summary>The same color with <paramref name="part"/> of its light, from 0 to 1.</summary>
    public Rgb Dim(double part) => new((byte)(R * part), (byte)(G * part), (byte)(B * part));
}
