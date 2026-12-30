namespace SolarSystem3D.Drawing;

/// <summary>A picture to lay on a globe, with smaller and smaller copies of itself for a globe that is far away. They are averaged in real light: half the dots white is half the light, not less.</summary>
public sealed class MapPicture
{
    private static readonly float[] Light = [.. Enumerable.Range(0, 256).Select(v => (float)Decode(v / 255.0))];
    private static readonly byte[] Value = [.. Enumerable.Range(0, 8192).Select(l => (byte)Math.Round(255 * Core.Sun.Srgb.Encode(l / 8191.0)))];

    private MapPicture(int width, int height, IReadOnlyList<byte[]> levels) => (Width, Height, Levels) = (width, height, levels);

    public int Width { get; }
    public int Height { get; }
    /// <summary>The picture, and then each time one of half the width and height, down to a single dot: blue, green, red and 255.</summary>
    public IReadOnlyList<byte[]> Levels { get; }

    /// <param name="pixels">Four bytes for each dot, blue, green and red first, from the upper left corner. They are kept, not copied.</param>
    public static MapPicture FromBgra(byte[] pixels, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        if (width < 1 || height < 1 || pixels.Length != 4 * width * height) throw new ArgumentException("The size does not fit the pixels.", nameof(pixels));
        List<byte[]> levels = [pixels];
        for (var (w, h) = (width, height); w > 1 || h > 1; (w, h) = (Math.Max(1, w / 2), Math.Max(1, h / 2))) levels.Add(Half(levels[^1], w, h));
        return new(width, height, levels);
    }

    /// <summary>The same picture, no wider than this. It keeps nothing of the larger ones.</summary>
    public MapPicture Smaller(int width)
    {
        int k = 0;
        while (Width >> k > width && k < Levels.Count - 1) k++;
        return k == 0 ? this : new(Math.Max(1, Width >> k), Math.Max(1, Height >> k), [.. Levels.Skip(k)]);
    }

    /// <summary>What a value of a picture file is in light, from 0 to 1 (IEC 61966-2-1).</summary>
    public static double Decode(double value) => value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);

    private static byte[] Half(byte[] from, int width, int height)
    {
        int w = Math.Max(1, width / 2), h = Math.Max(1, height / 2);
        var made = new byte[4 * w * h];
        Parallel.For(0, h, y =>
        {
            int above = Math.Min(2 * y, height - 1) * width, below = Math.Min(2 * y + 1, height - 1) * width;
            for (int x = 0; x < w; x++)
            {
                int left = Math.Min(2 * x, width - 1), right = Math.Min(2 * x + 1, width - 1), to = 4 * (y * w + x);
                for (int c = 0; c < 3; c++)
                {
                    float sum = Light[from[4 * (above + left) + c]] + Light[from[4 * (above + right) + c]] + Light[from[4 * (below + left) + c]] + Light[from[4 * (below + right) + c]];
                    made[to + c] = Value[(int)(sum / 4 * 8191 + 0.5f)];
                }
                made[to + 3] = 255;
            }
        });
        return made;
    }
}
