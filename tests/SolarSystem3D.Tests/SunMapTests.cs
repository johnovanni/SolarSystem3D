using SolarSystem3D.Core.Sun;

namespace SolarSystem3D.Tests;

public class SunMapTests
{
    [Fact]
    public void Flatten_SyntheticDisk()
    {
        const int N = 512; const double R = 200, C = 255.5;
        var gray = new byte[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                double dx = x - C, dy = y - C, r = Math.Sqrt(dx * dx + dy * dy);
                if (r > R) continue;
                double mu = Math.Sqrt(1 - (r / R) * (r / R));
                gray[y * N + x] = (byte)Math.Round(LimbDarkening.Relative(mu) * 200);
            }
        // 6-px spot at 0.3 of the local intensity, centered at (300, 255)
        const double sx = 300, sy = 255;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
                if (Math.Sqrt((x - sx) * (x - sx) + (y - sy) * (y - sy)) <= 3) gray[y * N + x] = (byte)(gray[y * N + x] * 0.3);

        var flat = SunFlattening.Flatten(gray, N, N, C, C, R);
        int spot = 0, good = 0;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                double dx = x - C, dy = y - C, r = Math.Sqrt(dx * dx + dy * dy);
                float v = flat[y * N + x];
                if (r > R) { Assert.True(float.IsNaN(v), $"({x},{y}) should be NaN"); continue; }
                bool inSpot = Math.Sqrt((x - sx) * (x - sx) + (y - sy) * (y - sy)) <= 3;
                if (inSpot) { Assert.True(v < 0.5f, $"spot ({x},{y}) = {v}"); spot++; }
                else if (r <= 0.97 * R && Math.Sqrt((x - sx) * (x - sx) + (y - sy) * (y - sy)) > 5)
                { Assert.InRange(v, 0.98f, 1.02f); good++; }
            }
        Assert.True(spot > 20 && good > 100000);
    }

    [Fact]
    public void Build_PlacesSpotAndBlends()
    {
        const int N = 1024; const double R = 480, C = 511.5, B0 = 3, L0 = 200;
        var flat = new float[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
                flat[y * N + x] = Math.Sqrt((x - C) * (x - C) + (y - C) * (y - C)) <= R ? 1f : float.NaN;

        void Spot(double lat, double lon, double rad)
        {
            var p = SunDisk.ToPixel(lat, lon, C, C, R, B0, L0)!.Value;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    if ((x - p.X) * (x - p.X) + (y - p.Y) * (y - p.Y) <= rad * rad) flat[y * N + x] = 0.2f;
        }
        // Carrington longitude increases toward the WEST limb (right of the picture): L0 + 30 is west of center.
        Spot(10, L0 + 30, 6);
        Spot(B0 + 70, L0, 14);      // 70 degrees from the Earth-facing point, straight north along the L0 meridian

        var map = SunMapBuilder.Build(flat, N, N, C, C, R, B0, L0);
        Assert.Equal(SunMapBuilder.MapWidth * SunMapBuilder.MapWidth / 2, map.Length);
        float At(double lat, double lon)
        {
            int i = (int)Math.Floor((lon + 180) / 360 * SunMapBuilder.MapWidth) % SunMapBuilder.MapWidth;
            int j = (int)Math.Floor((90 - lat) / 180 * (SunMapBuilder.MapWidth / 2));
            return map[j * SunMapBuilder.MapWidth + i];
        }
        Assert.True(At(10, 230 - 360) < 0.5f);                      // 230 deg E, wrapped to -130
        Assert.InRange(At(B0 + 70, L0 - 360), 0.55f, 0.65f);        // blended: 0.2 + 0.8 * 0.5
        Assert.Equal(1f, At(B0 + 80, L0 - 360));                    // beyond the cap
        Assert.Equal(1f, At(-B0, L0 - 180));                        // far side
        Assert.InRange(At(B0, L0 - 360), 0.99f, 1.01f);             // flat disk center stays 1
    }
}
