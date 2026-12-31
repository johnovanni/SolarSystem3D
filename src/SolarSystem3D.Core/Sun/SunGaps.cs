namespace SolarSystem3D.Core.Sun;

/// <summary>
/// Finds the parts of a Sun picture that never came: SOHO's of 2008-05-17 06:43 has nothing in the top fifth of the Sun's face (SS-089). Such a part is nearly black and large. The dark middle of a
/// great spot can be as black, but is far smaller: the largest groups since SOHO's launch covered about half a percent of the face, most of that not black.
/// </summary>
public static class SunGaps
{
    /// <summary>Darker than this (of 255) may be missing. The quiet Sun is above 100, also near its edge.</summary>
    public const byte Dark = 24;
    /// <summary>The least part of the Sun's face that a dark patch must cover to count as missing.</summary>
    public const double LeastPart = 0.01;
    /// <summary>A gap is taken this much wider, in pixels: a compressed picture is smeared there.</summary>
    private const int Margin = 3;
    /// <summary>Patches are looked for within this part of the radius, so that the dark sky round the Sun joins none.</summary>
    private const double Within = 0.97;

    /// <summary>Lets a flattened picture go over into the plain Sun (1.0) over <paramref name="over"/> pixels next to its missing parts, as <see cref="SunMapBuilder"/> does at its edge.</summary>
    public static void Fade(float[] flat, bool[] missing, int width, int height, double over)
    {
        // How far each pixel is from the nearest missing one: along rows, columns and diagonals, once down and once up. It is right to some percent, which is enough here.
        const float slant = 1.4142f;
        var far = new float[missing.Length];
        for (int at = 0; at < far.Length; at++) far[at] = missing[at] ? 0 : float.MaxValue;
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++) { Near(x, y, -1, 0, 1); Near(x, y, 0, -1, 1); Near(x, y, -1, -1, slant); Near(x, y, 1, -1, slant); }
        for (int y = height - 1; y >= 0; y--)
            for (int x = width - 1; x >= 0; x--) { Near(x, y, 1, 0, 1); Near(x, y, 0, 1, 1); Near(x, y, 1, 1, slant); Near(x, y, -1, 1, slant); }
        for (int at = 0; at < flat.Length; at++) if (far[at] < over) flat[at] = (float)(1 + (flat[at] - 1) * (far[at] / over)); // NaN stays

        void Near(int x, int y, int dx, int dy, float step)
        {
            if (x + dx < 0 || x + dx >= width || y + dy < 0 || y + dy >= height) return;
            ref float to = ref far[y * width + x];
            to = Math.Min(to, far[(y + dy) * width + x + dx] + step);
        }
    }

    /// <summary>For each pixel whether it is in a missing part, or null if nothing is missing.</summary>
    public static bool[]? Find(byte[] gray, int width, int height, double cx, double cy, double radiusPx)
    {
        if (gray.Length < width * height) throw new ArgumentException("gray is smaller than width x height", nameof(gray));
        if (radiusPx <= 0) throw new ArgumentOutOfRangeException(nameof(radiusPx));
        bool IsIn(int x, int y, double radius) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= radius * radius;
        var seen = new bool[width * height];
        var patch = new List<int>();
        bool[]? missing = null;
        for (int start = 0; start < seen.Length; start++)
        {
            if (!Take(start % width, start / width)) continue;
            patch.Clear();
            patch.Add(start);
            for (int k = 0; k < patch.Count; k++)
            {
                var (x, y) = (patch[k] % width, patch[k] / width);
                if (x > 0 && Take(x - 1, y)) patch.Add(patch[k] - 1);
                if (x + 1 < width && Take(x + 1, y)) patch.Add(patch[k] + 1);
                if (y > 0 && Take(x, y - 1)) patch.Add(patch[k] - width);
                if (y + 1 < height && Take(x, y + 1)) patch.Add(patch[k] + width);
            }
            if (patch.Count < LeastPart * Math.PI * radiusPx * radiusPx) continue;
            missing ??= new bool[width * height];
            foreach (int at in patch)
                for (int y = Math.Max(0, at / width - Margin); y <= Math.Min(height - 1, at / width + Margin); y++)
                    for (int x = Math.Max(0, at % width - Margin); x <= Math.Min(width - 1, at % width + Margin); x++) missing[y * width + x] = true;
        }
        if (missing is not null) // its share of the Sun's very edge
            for (int at = 0; at < missing.Length; at++)
                if (gray[at] < Dark && !IsIn(at % width, at / width, Within * radiusPx) && IsIn(at % width, at / width, radiusPx)) missing[at] = true;
        return missing;

        bool Take(int x, int y)
        {
            int at = y * width + x;
            return !seen[at] && gray[at] < Dark && IsIn(x, y, Within * radiusPx) && (seen[at] = true);
        }
    }
}
