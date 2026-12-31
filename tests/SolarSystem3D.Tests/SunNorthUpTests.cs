using System.Buffers.Binary;
using System.IO.Compression;
using AstroCore.Astronomy;
using AstroCore.Orbits;
using SolarSystem3D.Core.Sun;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>
/// Checks two real Helioviewer pictures (512 x 512 at 4.8 arcsec per pixel, stored in Data/Sun with their getClosestImage
/// replies) against NOAA SWPC's Solar Region Summary: the largest sunspot group must sit at the latitude and Carrington
/// longitude NOAA gives, when the picture is read the way the app reads it (solar north up, solar west to the right,
/// the Sun centered, radius <see cref="SunPictureInfo.RadiusPx"/>). The MDI date falls in late 2003, when SOHO flew rolled
/// by 180 degrees, so it also checks that the served picture has been turned back to north up.
/// </summary>
public class SunNorthUpTests
{
    private readonly ITestOutputHelper _out;
    public SunNorthUpTests(ITestOutputHelper output) => _out = output;

    private const int Size = 512;
    private const double ImageScale = 4.8;
    private const double Center = 255.5;
    private const float DarkBelow = 0.85f;   // flattened brightness of sunspot pixels (penumbra and umbra)
    private const double InnerDisk = 0.97;   // the flattening is noisy at the extreme limb

    /// <summary>
    /// NOAA SWPC's Solar Region Summary gives preliminary positions, in whole degrees, compiled from up to six observatories and
    /// rotated to 00 UT of the issue date. For AR 10486 on 2003-10-28 it is 1.7 degrees (latitude) and 2.6 degrees (longitude) from
    /// the precise Debrecen position below, so it is checked at 3 degrees (controller ruling R14; the plan had 2 degrees).
    /// </summary>
    private const double SrsToleranceDeg = 3;

    /// <summary>The Debrecen Photoheliographic Data give area-weighted group positions to 0.01 degree, from ground-based pictures.</summary>
    private const double DpdToleranceDeg = 1;

    /// <summary>One sunspot region from an SRS (positions valid at 00 UT of the issue date), and its DPD position if DPD covers the date.</summary>
    /// <param name="ExtentDeg">The SRS "LL" column: the group's longitudinal extent in degrees.</param>
    public sealed record SrsRegion(string File, int Number, double LatDeg, double LoDeg, double ExtentDeg, string SrsUrl,
        double? DpdLatDeg = null, double? DpdLoDeg = null, string? DpdUrl = null);

    // The largest region (by area) in each summary.
    // 2003-10-28: "0486 S16E18   283  2180 Fkc  19   74 Beta-Gamma-Delta" (SRS Number 301, issued 0030Z 28 Oct 2003).
    // 2024-05-10: "3664 S19W34   348  1090 Fkc  20   81 Beta-Gamma-Delta" (SRS Number 131, issued 0030Z 10 May 2024).
    // DPD, 2003-10-28 11:02:43 UT (Gyula observatory), line
    //   "g 2003 10 28 11 02 43  10486 611 5865 334 3193 -17.68 285.56 -9.62 157.70 0.4162" (lat, Carrington lon, CMD, ...).
    //   DPD ends before 2024 (DPD2024.txt does not exist, checked 2026-12-08), so the HMI date has the SRS check only.
    public static readonly TheoryData<string> Pictures = new() { "mdi-2003-10-28T12", "hmi-2024-05-10T12" };

    private static SrsRegion Region(string file) => file switch
    {
        "mdi-2003-10-28T12" => new(file, 10486, -16, 283, 19,
            "https://www.ngdc.noaa.gov/stp/space-weather/swpc-products/daily_reports/solar_region_summaries/2003/10/20031028SRS.txt",
            -17.68, 285.56, "http://fenyi.solarobs.epss.hun-ren.hu/ftp/pub/DPD/data/DPD2003.txt"),
        "hmi-2024-05-10T12" => new(file, 13664, -19, 348, 20,
            "https://www.ngdc.noaa.gov/stp/space-weather/swpc-products/daily_reports/solar_region_summaries/2024/05/20240510SRS.txt"),
        _ => throw new ArgumentException(file),
    };

    private static string DataPath(string name) => Path.Combine(AppContext.BaseDirectory, "Data", "Sun", name);

    private static (SunPictureInfo Info, byte[] Gray) Load(string file)
    {
        var info = SunPictureInfo.Parse(File.ReadAllText(DataPath(file + ".json")));
        var (w, h, gray) = MiniPng.ReadFirstChannel(File.ReadAllBytes(DataPath(file + ".png")));
        Assert.Equal((Size, Size), (w, h));
        return (info, gray);
    }

    [Fact]
    public void MiniPng_MatchesAnIndependentDecoder()
    {
        // Reference values read once with Pillow 11 (Python) from the same files: sum of the R channel and four pixels [y, x].
        var (_, mdi) = Load("mdi-2003-10-28T12");
        Assert.Equal(25396827L, mdi.Sum(b => (long)b));
        Assert.Equal(new byte[] { 238, 195, 139, 0 }, new[] { mdi[256 * Size + 256], mdi[100 * Size + 300], mdi[400 * Size + 123], mdi[3 * Size + 511] });
        var (_, hmi) = Load("hmi-2024-05-10T12");
        Assert.Equal(23086770L, hmi.Sum(b => (long)b));
        Assert.Equal(new byte[] { 226, 178, 119, 0 }, new[] { hmi[256 * Size + 256], hmi[100 * Size + 300], hmi[400 * Size + 123], hmi[3 * Size + 511] });
    }

    [Theory]
    [MemberData(nameof(Pictures))]
    public void DiskEdge_CenteredWithTheComputedRadius(string file)
    {
        var (info, gray) = Load(file);
        double centerLevel = Mean(gray, 246, 266);
        var edges = new double[8];
        for (int k = 0; k < 8; k++)
        {
            double a = k * Math.PI / 4;
            edges[k] = EdgeAlong(gray, Math.Cos(a), Math.Sin(a), centerLevel);
        }
        // Opposite directions give the center offset; the mean of the eight gives the radius.
        double cx = Center + (edges[0] - edges[4]) / 2, cy = Center + (edges[2] - edges[6]) / 2;
        double dx45 = (edges[1] - edges[5]) / 2, dx135 = (edges[3] - edges[7]) / 2;
        double radius = edges.Average();
        double expected = info.RadiusPx(ImageScale);
        _out.WriteLine($"{file}: edges {string.Join(", ", edges.Select(e => e.ToString("F2")))}");
        _out.WriteLine($"center ({cx:F2}, {cy:F2}), diagonal offsets {dx45:F2} / {dx135:F2}; radius {radius:F2} vs RadiusPx {expected:F2}");
        Assert.InRange(cx, Center - 1, Center + 1);
        Assert.InRange(cy, Center - 1, Center + 1);
        Assert.InRange(Math.Abs(dx45), 0, 1);
        Assert.InRange(Math.Abs(dx135), 0, 1);
        Assert.InRange(radius, expected - 1, expected + 1);
    }

    /// <summary>The great spots of 2003 and 2024 are no missing parts, and a real picture that is cut off is found out (SS-089).</summary>
    [Theory]
    [MemberData(nameof(Pictures))]
    public void GreatSpotsAreNoGaps_ACutIs(string file)
    {
        var (info, gray) = Load(file);
        double radius = info.RadiusPx(ImageScale);
        Assert.Null(SunGaps.Find(gray, Size, Size, Center, Center, radius));
        int cut = 156;
        Array.Clear(gray, 0, cut * Size);
        var gaps = SunGaps.Find(gray, Size, Size, Center, Center, radius)!;
        int middle = (int)Center;
        Assert.True(gaps[(cut - 1) * Size + middle]);
        Assert.False(gaps[(cut + 4) * Size + middle]);
    }

    [Theory]
    [MemberData(nameof(Pictures))]
    public void LargestGroup_IsWhereNoaaPutsIt(string file)
    {
        var (info, gray) = Load(file);
        var region = Region(file);
        double radius = info.RadiusPx(ImageScale);
        var earth = EarthMoonSystem.Earth.PositionAt(AstroTime.ToJulianDayTT(info.TakenUtc));
        var (b0, l0) = SunDisk.EarthView(info.TakenUtc, earth);
        var flat = SunFlattening.Flatten(gray, Size, Size, Center, Center, radius);

        // Sunspot pixels, each with its unit vector on the Sun (Carrington frame).
        var dark = new bool[Size * Size];
        var vec = new (double X, double Y, double Z)[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int i = y * Size + x;
                double dx = x - Center, dy = y - Center;
                if (dx * dx + dy * dy > InnerDisk * InnerDisk * radius * radius || !(flat[i] < DarkBelow)) continue;
                dark[i] = true;
                var (lat, lon) = SunDisk.ToHeliographic(x, y, Center, Center, radius, b0, l0)!.Value;
                vec[i] = Unit(lat, lon);
            }

        // Seed: the largest connected patch of dark pixels on the disk, found without using NOAA's position.
        var seed = LargestComponent(dark);
        var (sx, sy) = Centroid(seed);

        // Group: the dark pixels within half the region's extent (SRS "LL") of the centroid, repeated until it settles.
        double cosLimit = Math.Cos(region.ExtentDeg / 2 * Math.PI / 180);
        List<int> group = seed;
        for (int iter = 0; iter < 20; iter++)
        {
            var c = SunDisk.ToHeliographic(sx, sy, Center, Center, radius, b0, l0)!.Value;
            var u = Unit(c.LatDeg, c.LonDeg);
            var next = Enumerable.Range(0, Size * Size)
                .Where(i => dark[i] && vec[i].X * u.X + vec[i].Y * u.Y + vec[i].Z * u.Z >= cosLimit).ToList();
            bool settled = next.SequenceEqual(group);
            group = next;
            (sx, sy) = Centroid(group);
            if (settled) break;
        }

        var (gLat, gLon) = SunDisk.ToHeliographic(sx, sy, Center, Center, radius, b0, l0)!.Value;
        double dLat = gLat - region.LatDeg;
        double dLon = Math.IEEERemainder(gLon - region.LoDeg, 360);
        _out.WriteLine($"{file}: taken {info.TakenUtc:u}, {info.Source}, B0 {b0:F2}, L0 {l0:F2}, radius {radius:F2} px");
        _out.WriteLine($"seed {seed.Count} px at ({Centroid(seed).X:F1}, {Centroid(seed).Y:F1}); group {group.Count} px at ({sx:F1}, {sy:F1})");
        _out.WriteLine($"group lat {gLat:F2}, Carrington lon {gLon:F2}, central-meridian distance {Math.IEEERemainder(gLon - l0, 360):+0.0;-0.0}");
        _out.WriteLine($"AR {region.Number} (SRS): lat {region.LatDeg}, Lo {region.LoDeg}; difference lat {dLat:+0.00;-0.00}, lon {dLon:+0.00;-0.00}");

        Assert.Equal(file.StartsWith("mdi") ? SunSource.SohoMdi : SunSource.SdoHmi, info.Source);
        Assert.InRange(dLat, -SrsToleranceDeg, SrsToleranceDeg);
        Assert.InRange(dLon, -SrsToleranceDeg, SrsToleranceDeg);

        if (region.DpdLatDeg is { } dpdLat && region.DpdLoDeg is { } dpdLo)
        {
            double eLat = gLat - dpdLat, eLon = Math.IEEERemainder(gLon - dpdLo, 360);
            _out.WriteLine($"AR {region.Number} (DPD): lat {dpdLat}, Lo {dpdLo}; difference lat {eLat:+0.00;-0.00}, lon {eLon:+0.00;-0.00}");
            Assert.InRange(eLat, -DpdToleranceDeg, DpdToleranceDeg);
            Assert.InRange(eLon, -DpdToleranceDeg, DpdToleranceDeg);
        }
    }

    // ------------------------------------------------------------------ helpers

    private static (double X, double Y, double Z) Unit(double latDeg, double lonDeg)
    {
        double la = latDeg * Math.PI / 180, lo = lonDeg * Math.PI / 180;
        return (Math.Cos(la) * Math.Cos(lo), Math.Cos(la) * Math.Sin(lo), Math.Sin(la));
    }

    private static (double X, double Y) Centroid(List<int> pixels) =>
        (pixels.Average(i => (double)(i % Size)), pixels.Average(i => (double)(i / Size)));

    private static double Mean(byte[] gray, int from, int to)
    {
        double s = 0; int n = 0;
        for (int y = from; y < to; y++)
            for (int x = from; x < to; x++) { s += gray[y * Size + x]; n++; }
        return s / n;
    }

    private static double Sample(byte[] g, double x, double y)
    {
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        double fx = x - x0, fy = y - y0;
        double P(int xx, int yy) => xx < 0 || yy < 0 || xx >= Size || yy >= Size ? 0 : g[yy * Size + xx];
        return P(x0, y0) * (1 - fx) * (1 - fy) + P(x0 + 1, y0) * fx * (1 - fy) + P(x0, y0 + 1) * (1 - fx) * fy + P(x0 + 1, y0 + 1) * fx * fy;
    }

    /// <summary>
    /// Distance from the image center to the disk edge along (dx, dy), to 0.05 px. Coming in from outside, it finds where the
    /// brightness first reaches a quarter of the center's (inside the sharp step at the limb), then puts the edge at the
    /// step's half height: the mean of the brightness 3 px inside and 3 px outside.
    /// The plan's "half the center's brightness" is not used: with limb darkening the last pixels on the disk are only 0.36 to
    /// 0.43 of the center's, so half the center's brightness falls 2 to 3 px inside the edge (197.3 px instead of 199.8 px on
    /// the HMI picture, which would wrongly have matched the radius with Helioviewer's scaleCorrection applied).
    /// </summary>
    private static double EdgeAlong(byte[] g, double dx, double dy, double centerLevel)
    {
        double Outermost(double level)
        {
            for (double r = 250; r > 100; r -= 0.05)
                if (Sample(g, Center + r * dx, Center + r * dy) >= level) return r;
            throw new InvalidOperationException("no disk edge found");
        }
        double coarse = Outermost(centerLevel / 4);
        double inside = Sample(g, Center + (coarse - 3) * dx, Center + (coarse - 3) * dy);
        double outside = Sample(g, Center + (coarse + 3) * dx, Center + (coarse + 3) * dy);
        return Outermost((inside + outside) / 2);
    }

    private static List<int> LargestComponent(bool[] mask)
    {
        var label = new int[mask.Length];
        List<int> best = [];
        int next = 0;
        for (int start = 0; start < mask.Length; start++)
        {
            if (!mask[start] || label[start] != 0) continue;
            next++;
            var members = new List<int>();
            var stack = new Stack<int>();
            stack.Push(start);
            label[start] = next;
            while (stack.Count > 0)
            {
                int i = stack.Pop();
                members.Add(i);
                int x = i % Size, y = i / Size;
                for (int ny = y - 1; ny <= y + 1; ny++)
                    for (int nx = x - 1; nx <= x + 1; nx++)
                    {
                        if (nx < 0 || ny < 0 || nx >= Size || ny >= Size) continue;
                        int j = ny * Size + nx;
                        if (mask[j] && label[j] == 0) { label[j] = next; stack.Push(j); }
                    }
            }
            if (members.Count > best.Count) best = members;
        }
        best.Sort();
        return best;
    }
}

/// <summary>
/// A minimal PNG reader for the reference pictures only: 8 bits per channel, gray, gray + alpha, RGB or RGBA, plain or
/// Adam7-interlaced. Returns the first channel (gray, or red; Helioviewer's pictures have R = G = B). It keeps the test
/// project free of WPF and of image packages.
/// </summary>
internal static class MiniPng
{
    public static (int Width, int Height, byte[] Channel0) ReadFirstChannel(byte[] png)
    {
        ReadOnlySpan<byte> sig = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        if (png.Length < 8 || !png.AsSpan(0, 8).SequenceEqual(sig)) throw new InvalidDataException("not a PNG");
        int width = 0, height = 0, colorType = -1, interlace = 0;
        using var idat = new MemoryStream();
        for (int p = 8; p + 8 <= png.Length;)
        {
            int len = (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(p, 4));
            string type = System.Text.Encoding.ASCII.GetString(png, p + 4, 4);
            var data = png.AsSpan(p + 8, len);
            if (type == "IHDR")
            {
                width = (int)BinaryPrimitives.ReadUInt32BigEndian(data[..4]);
                height = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(4, 4));
                if (data[8] != 8) throw new NotSupportedException("only 8-bit channels");
                colorType = data[9];
                interlace = data[12];
            }
            else if (type == "IDAT") idat.Write(data);
            else if (type == "IEND") break;
            p += 12 + len;
        }
        int bpp = colorType switch { 0 => 1, 4 => 2, 2 => 3, 6 => 4, _ => throw new NotSupportedException($"color type {colorType}") };

        idat.Position = 0;
        using var z = new ZLibStream(idat, CompressionMode.Decompress);
        using var raw = new MemoryStream();
        z.CopyTo(raw);
        var bytes = raw.ToArray();

        var result = new byte[width * height];
        (int X0, int Y0, int Dx, int Dy)[] passes = interlace == 1
            ? [(0, 0, 8, 8), (4, 0, 8, 8), (0, 4, 4, 8), (2, 0, 4, 4), (0, 2, 2, 4), (1, 0, 2, 2), (0, 1, 1, 2)]
            : [(0, 0, 1, 1)];
        int pos = 0;
        foreach (var (x0, y0, dx, dy) in passes)
        {
            int pw = (width - x0 + dx - 1) / dx, ph = (height - y0 + dy - 1) / dy;
            if (pw <= 0 || ph <= 0) continue;
            int stride = pw * bpp;
            var prev = new byte[stride];
            var cur = new byte[stride];
            for (int row = 0; row < ph; row++)
            {
                byte filter = bytes[pos++];
                Array.Copy(bytes, pos, cur, 0, stride);
                pos += stride;
                Unfilter(filter, cur, prev, bpp);
                for (int col = 0; col < pw; col++)
                    result[(y0 + row * dy) * width + x0 + col * dx] = cur[col * bpp];
                (prev, cur) = (cur, prev);
            }
        }
        return (width, height, result);
    }

    private static void Unfilter(byte filter, byte[] cur, byte[] prev, int bpp)
    {
        for (int i = 0; i < cur.Length; i++)
        {
            int a = i >= bpp ? cur[i - bpp] : 0, b = prev[i], c = i >= bpp ? prev[i - bpp] : 0;
            int add = filter switch
            {
                0 => 0,
                1 => a,
                2 => b,
                3 => (a + b) / 2,
                4 => Paeth(a, b, c),
                _ => throw new InvalidDataException($"filter {filter}"),
            };
            cur[i] = (byte)(cur[i] + add);
        }
    }

    private static int Paeth(int a, int b, int c)
    {
        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }
}
