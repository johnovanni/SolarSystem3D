namespace SolarSystem3D.Core.Sun;

/// <summary>Turns a flattened Sun picture into an equirectangular map of the Earth-facing hemisphere.</summary>
public static class SunMapBuilder
{
    /// <summary>Beyond this angle from the Earth-facing point the map is 1.0 (neutral).</summary>
    public const double CapDeg = 75;
    /// <summary>The picture fades linearly to 1.0 over this many degrees, ending at <see cref="CapDeg"/>.</summary>
    public const double BlendDeg = 10;
    public const int MapWidth = 2048;

    /// <summary>
    /// <see cref="MapWidth"/> x <see cref="MapWidth"/>/2 values, left edge -180, top +90, longitude increasing to the right
    /// (Carrington longitude wrapped to -180..180). Up to <see cref="CapDeg"/> - <see cref="BlendDeg"/> degrees from the Earth-facing
    /// point the flattened value (bilinear); then a linear blend to 1.0 at <see cref="CapDeg"/>; 1.0 beyond,
    /// and where the picture has nothing (NaN).
    /// </summary>
    public static float[] Build(float[] flat, int width, int height, double cx, double cy, double radiusPx, double b0Deg, double l0Deg)
    {
        const double D2R = Math.PI / 180;
        int mh = MapWidth / 2;
        var map = new float[MapWidth * mh];
        double sinB0 = Math.Sin(b0Deg * D2R), cosB0 = Math.Cos(b0Deg * D2R);
        double cosCap = Math.Cos(CapDeg * D2R);

        Parallel.For(0, mh, j =>
        {
            double lat = 90 - (j + 0.5) * 180.0 / mh;
            double sinLat = Math.Sin(lat * D2R), cosLat = Math.Cos(lat * D2R);
            for (int i = 0; i < MapWidth; i++)
            {
                double lon = -180 + (i + 0.5) * 360.0 / MapWidth;
                double cosD = sinLat * sinB0 + cosLat * cosB0 * Math.Cos((lon - l0Deg) * D2R);
                if (cosD <= cosCap) { map[j * MapWidth + i] = 1f; continue; }
                double ang = Math.Acos(Math.Clamp(cosD, -1, 1)) / D2R;
                var p = SunDisk.ToPixel(lat, lon, cx, cy, radiusPx, b0Deg, l0Deg);
                double v = p is { } q ? Sample(flat, width, height, q.X, q.Y) : 1.0;
                if (double.IsNaN(v)) v = 1.0;
                double t = Math.Clamp((ang - (CapDeg - BlendDeg)) / BlendDeg, 0, 1);
                map[j * MapWidth + i] = (float)(v * (1 - t) + t);
            }
        });
        return map;
    }

    /// <summary>Bilinear sample; pixel (x, y) has its center at integer coordinates. NaN if any of the four neighbors is NaN or outside.</summary>
    // Samples within 75 degrees lie within about 0.966 R, so NaN neighbors should not occur when the radius is right, except in a part that never came (SunGaps).
    private static double Sample(float[] a, int w, int h, double x, double y)
    {
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        if (x0 < 0 || y0 < 0 || x0 + 1 >= w || y0 + 1 >= h) return double.NaN;
        double fx = x - x0, fy = y - y0;
        double top = a[y0 * w + x0] * (1 - fx) + a[y0 * w + x0 + 1] * fx;
        double bot = a[(y0 + 1) * w + x0] * (1 - fx) + a[(y0 + 1) * w + x0 + 1] * fx;
        return top * (1 - fy) + bot * fy;
    }
}
