using System.Diagnostics;
using System.Text.Json;
using AstroCore.Astronomy;
using SolarSystem3D.Core.SmallWorlds;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>The measured shapes of the small worlds, and the heights above them. References: tools/shapes/build_shapes.py reference, with NASA's toolkit.</summary>
public class ShapeTests(ITestOutputHelper output)
{
    internal static readonly JsonElement Reference =
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "shapes-reference.json"))).RootElement;

    internal static Vector3d Vector(JsonElement e) => new(e[0].GetDouble(), e[1].GetDouble(), e[2].GetDouble());

    private static IEnumerable<SmallWorld> Shaped => SmallWorldCatalog.All.Where(w => w.Shape is not null && !w.IsSmooth);

    private static SmallWorld World(string id) => SmallWorldCatalog.TryGet(id, out var w) ? w : throw new InvalidOperationException(id);

    [Fact]
    public void EighteenWorldsHaveAShape() => Assert.Equal(
        ["Arrokoth", "Bennu", "Comet 67P", "Deimos", "Didymos", "Dimorphos", "Donaldjohanson", "Eros", "Gaspra", "Halley's Comet", "Ida", "Lutetia", "Mathilde", "Phobos", "Psyche", "Ryugu", "Steins", "Vesta"],
        Shaped.Select(w => w.Name).Order(StringComparer.Ordinal));

    [Fact]
    public void EveryShapeIsClosedAndFacesOutward()
    {
        Assert.All(Shaped, w =>
        {
            var t = w.Shape!.Triangles;
            var sides = new HashSet<(int, int)>();
            for (int k = 0; k < t.Count; k += 3)
                for (int s = 0; s < 3; s++) Assert.True(sides.Add((t[k + s], t[k + (s + 1) % 3])), $"{w.Name}: a side is used twice the same way");
            Assert.All(sides, s => Assert.Contains((s.Item2, s.Item1), sides));
            Assert.True(Volume(w.Shape) > 0, $"{w.Name} is inside out");
            Assert.InRange(t.Count / 3, 1000, w.Id is "1000012" or "20000433" ? 25_000 : 12_000);
            Assert.Equal(w.Shape.CornersKm.Max(c => c.Length), w.Shape.GreatestRadiusKm, 1e-3 * w.Shape.GreatestRadiusKm);
        });
    }

    private static double Volume(BodyShape s)
    {
        double six = 0;
        for (int k = 0; k < s.Triangles.Count; k += 3)
            six += Vector3d.Dot(s.CornersKm[s.Triangles[k]], Vector3d.Cross(s.CornersKm[s.Triangles[k + 1]], s.CornersKm[s.Triangles[k + 2]]));
        return six / 6;
    }

    /// <summary>Volume in km³, or the diameter of a ball of the same volume, as published; sources in SHAPES-CREDITS.md.</summary>
    [Theory]
    [InlineData("1000012", 18.8, 0.01)]
    [InlineData("20162173", 0.377, 0.01)]
    [InlineData("20101955", 0.0615, 0.01)]
    [InlineData("20000004", 7.49e7, 0.01)]
    [InlineData("20000021", 5.0e5, 0.01)]
    [InlineData("401", 5740, 0.01)]
    [InlineData("402", 1033, 0.02)]      // Ernst et al. 2023, plus or minus 19; this shape is of 1993
    [InlineData("20000253", 78_000, 0.16)] // plus 12,000 or minus 11,000: only one side was seen, and here the edge of that side runs on smoothly into the rest
    [InlineData("20000433", 2500.5, 0.01)] // a ball 16.84 km across
    [InlineData("20002867", 76.2, 0.01)]   // 5.26 km
    [InlineData("20486958", 4123.8, 0.01)] // 19.896 km
    [InlineData("20000951", 950.8, 0.01)]  // 12.2 km
    [InlineData("20000243", 16_210, 0.01)] // 31.4 km
    [InlineData("20065803", 0.2037, 0.01)]   // Didymos, 730 m
    [InlineData("120065803", 0.0018027, 0.03)] // Dimorphos, 151 m
    [InlineData("20052246", 62.9, 0.08)]   // Donaldjohanson: an egg of 8.8 by 4.4 by 3.1 km, and the shape has a waist
    [InlineData("20000016", 5.729e6, 0.01)] // Psyche, 222 km
    [InlineData("1000036", 365, 0.12)]     // Merenyi et al. 1990, from the same pictures: they put the length and width at 15.3 and 7.2 km. A blurred sight in dust: the two differ by a tenth
    public void VolumesMatchThePublished(string id, double km3, double part)
    {
        double ours = Volume(World(id).Shape!);
        output.WriteLine($"{World(id).Name}: {ours:G5} km3, published {km3:G5}, {100 * (ours / km3 - 1):F2}%");
        Assert.InRange(ours / km3, 1 - part, 1 + part);
        // The radius the app gives the world is that of a ball of its shape's volume.
        Assert.Equal(Math.Cbrt(3 * ours / 4 / Math.PI), World(id).MeanRadiusKm, 0.006 * World(id).MeanRadiusKm);
    }

    /// <summary>Halley's model has its long axis as the axis of its latitudes, the big end north. It is about 15 km long and half as wide.</summary>
    [Fact]
    public void HalleyIsLongAlongItsAxis()
    {
        var corners = World("1000036").Shape!.CornersKm;
        double Size(Func<Vector3d, double> along) => corners.Max(along) - corners.Min(along);
        output.WriteLine($"{Size(c => c.X):F2} x {Size(c => c.Y):F2} x {Size(c => c.Z):F2} km; north to {corners.Max(c => c.Z):F2}, south to {corners.Min(c => c.Z):F2}");
        Assert.InRange(Size(c => c.Z), 14, 16);
        Assert.InRange(Size(c => c.X), 7, 8.5);
        Assert.InRange(Size(c => c.Y), 7, 8.5);
        // The big end: what is north of the middle of the length holds more than what is south of it.
        double middle = (corners.Max(c => c.Z) + corners.Min(c => c.Z)) / 2;
        double Width(Func<Vector3d, bool> part) => corners.Where(part).Max(c => Math.Sqrt(c.X * c.X + c.Y * c.Y));
        Assert.True(Width(c => c.Z > middle) > Width(c => c.Z < middle));
        // A corner of the file as it stands there, by its longitude and latitude, east positive: a table read the wrong way would be a mirror image.
        foreach (var (longitude, latitude, km) in new[] { (270.0, 0.0, 3.850000), (200.0, -60.0, 5.000000), (90.0, 0.0, 3.270000), (30.0, 45.0, 4.830000), (0.0, -90.0, 8.800000), (0.0, 90.0, 5.750000) })
        {
            var place = new Vector3d(Math.Cos(latitude * Frames.Deg) * Math.Cos(longitude * Frames.Deg), Math.Cos(latitude * Frames.Deg) * Math.Sin(longitude * Frames.Deg), Math.Sin(latitude * Frames.Deg)) * km;
            Assert.InRange(corners.Min(c => (c - place).Length), 0, 0.002);
        }
    }

    [Fact]
    public void HeightAboveABallAndACubeIsRight()
    {
        var cube = Cube(1);
        Assert.Equal(1, cube.HeightKm(new(2, 0, 0)), 1e-12);
        Assert.Equal(Math.Sqrt(2), cube.HeightKm(new(2, 2, 0)), 1e-12);   // nearest to an edge
        Assert.Equal(Math.Sqrt(3), cube.HeightKm(new(2, 2, 2)), 1e-12);   // nearest to a corner
        Assert.Equal(-0.25, cube.HeightKm(new(0.1, -0.75, 0.2)), 1e-12);
        Assert.Equal(-1, cube.HeightKm(Vector3d.Zero), 1e-12);
        Assert.Equal(1, cube.GroundBelow(new(5, 0.3, 0.2))!.Value.X, 1e-12);
        Assert.Null(cube.GroundBelow(Vector3d.Zero));

        var ball = Ball(3, 64);
        var random = new Random(1);
        for (int k = 0; k < 200; k++)
        {
            var d = new Vector3d(random.NextDouble() - 0.5, random.NextDouble() - 0.5, random.NextDouble() - 0.5).Normalized();
            double r = 1 + 6 * random.NextDouble();
            Assert.Equal(r - 3, ball.HeightKm(d * r), 0.01);
            Assert.Equal(3, ball.GroundBelow(d * r)!.Value.Length, 0.01);
        }
    }

    internal static BodyShape Cube(double half)
    {
        var corners = Enumerable.Range(0, 8).Select(k => new Vector3d((k & 1) == 0 ? -half : half, (k & 2) == 0 ? -half : half, (k & 4) == 0 ? -half : half)).ToList();
        int[] quads = [0, 2, 3, 1, 4, 5, 7, 6, 0, 1, 5, 4, 2, 6, 7, 3, 0, 4, 6, 2, 1, 3, 7, 5];
        var triangles = new List<int>();
        for (int q = 0; q < quads.Length; q += 4) triangles.AddRange([quads[q], quads[q + 1], quads[q + 2], quads[q], quads[q + 2], quads[q + 3]]);
        return new BodyShape(corners, triangles);
    }

    internal static BodyShape Ball(double radius, int rings)
    {
        int n = 2 * rings;
        var corners = new List<Vector3d> { new(0, 0, -radius) };
        for (int i = 1; i < rings; i++)
            for (int j = 0; j < n; j++)
            {
                double lat = Math.PI * i / rings - Math.PI / 2, lon = 2 * Math.PI * j / n;
                corners.Add(new Vector3d(Math.Cos(lat) * Math.Cos(lon), Math.Cos(lat) * Math.Sin(lon), Math.Sin(lat)) * radius);
            }
        corners.Add(new(0, 0, radius));
        int At(int i, int j) => 1 + (i - 1) * n + j % n;
        var t = new List<int>();
        for (int j = 0; j < n; j++)
        {
            t.AddRange([0, At(1, j + 1), At(1, j), corners.Count - 1, At(rings - 1, j), At(rings - 1, j + 1)]);
            for (int i = 1; i < rings - 1; i++) t.AddRange([At(i, j), At(i, j + 1), At(i + 1, j + 1), At(i, j), At(i + 1, j + 1), At(i + 1, j)]);
        }
        return new BodyShape(corners, t);
    }

    [Fact]
    public void HeightAboveTheCometIsRight()
    {
        var comet = World("1000012").Shape!;
        double ground = 0, height = 0;
        foreach (var g in Reference.GetProperty("cometGround").EnumerateArray())
            ground = Math.Max(ground, Math.Abs(comet.GroundBelow(Vector(g.GetProperty("direction")) * 9)!.Value.Length - g.GetProperty("radiusKm").GetDouble()));
        foreach (var h in Reference.GetProperty("cometHeights").EnumerateArray())
            height = Math.Max(height, Math.Abs(comet.HeightKm(Vector(h.GetProperty("km"))) - h.GetProperty("heightKm").GetDouble()));
        output.WriteLine($"ground within {1000 * ground:F2} m, heights within {1000 * height:F2} m");
        Assert.InRange(ground, 0, 0.001);
        Assert.InRange(height, 0, 0.001);
    }

    [Fact]
    public void HeightsAreQuick()
    {
        var comet = World("1000012").Shape!;
        comet.HeightKm(new(5, 0, 0)); // sorts the triangles
        var random = new Random(2);
        var points = Enumerable.Range(0, 4000).Select(_ => new Vector3d(random.NextDouble() - 0.5, random.NextDouble() - 0.5, random.NextDouble() - 0.5) * 8).ToArray();
        double best = double.MaxValue;
        for (int round = 0; round < 5; round++)
        {
            var clock = Stopwatch.StartNew();
            foreach (var p in points) comet.HeightKm(p);
            best = Math.Min(best, clock.Elapsed.TotalMilliseconds / points.Length);
        }
        output.WriteLine($"{1000 * best:F1} microseconds each");
#if DEBUG
        Assert.InRange(best, 0, 0.4); // the compiler leaves everything slow here, and other tests run beside it
#else
        Assert.InRange(best, 0, 0.05);
#endif
    }

    [Fact]
    public void ADamagedFileIsRefused()
    {
        using var stream = typeof(BodyShape).Assembly.GetManifestResourceStream("SolarSystem3D.Core.Data.Embedded.Shapes.shapes.bin")!;
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        Assert.Equal(18, ShapeData.Load(new MemoryStream(bytes)).Shapes.Count);
        bytes[5000] ^= 1;
        Assert.Contains("damaged", Assert.Throws<InvalidDataException>(() => ShapeData.Load(new MemoryStream(bytes))).Message);
        Assert.Throws<InvalidDataException>(() => ShapeData.Load(new MemoryStream(new byte[10])));
    }
}
