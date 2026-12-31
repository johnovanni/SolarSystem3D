namespace SolarSystem3D.Core.Sun;

/// <summary>Removes the limb darkening from a Sun picture by dividing each pixel by the median of its radius bin.</summary>
public static class SunFlattening
{
    /// <summary>
    /// Each on-disk pixel is divided by the median of the pixels in its 1-px radius bin (bin k holds radii in [k - 0.5, k + 0.5)).
    /// Pixels beyond <paramref name="radiusPx"/> are NaN, and so are those of <paramref name="missing"/> (<see cref="SunGaps"/>), which count in no median. A bin whose median is zero gives 1 (no signal to divide by).
    /// </summary>
    public static float[] Flatten(byte[] gray, int width, int height, double cx, double cy, double radiusPx, bool[]? missing = null)
    {
        if (gray.Length < width * height) throw new ArgumentException("gray is smaller than width x height", nameof(gray));
        if (radiusPx <= 0) throw new ArgumentOutOfRangeException(nameof(radiusPx));
        int bins = (int)Math.Ceiling(radiusPx) + 2;
        var lists = new List<byte>[bins];
        int Bin(double dx, double dy) => (int)Math.Floor(Math.Sqrt(dx * dx + dy * dy) + 0.5);

        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                double dx = x - cx, dy = y - cy;
                if (dx * dx + dy * dy > radiusPx * radiusPx || missing?[y * width + x] == true) continue;
                int b = Bin(dx, dy);
                (lists[b] ??= new List<byte>()).Add(gray[y * width + x]);
            }

        var median = new double[bins];
        for (int b = 0; b < bins; b++)
        {
            var l = lists[b];
            if (l == null || l.Count == 0) { median[b] = 0; continue; }
            l.Sort();
            int n = l.Count;
            median[b] = n % 2 == 1 ? l[n / 2] : (l[n / 2 - 1] + l[n / 2]) / 2.0;
        }

        var result = new float[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                double dx = x - cx, dy = y - cy;
                int i = y * width + x;
                if (dx * dx + dy * dy > radiusPx * radiusPx || missing?[i] == true) { result[i] = float.NaN; continue; }
                double m = median[Bin(dx, dy)];
                result[i] = m <= 0 ? 1f : (float)(gray[i] / m);
            }
        return result;
    }
}
