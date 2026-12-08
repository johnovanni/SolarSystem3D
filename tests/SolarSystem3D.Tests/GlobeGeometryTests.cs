using AstroCore.Astronomy;
using AstroCore.Bodies;
using SolarSystem3D.Core.Globes;

namespace SolarSystem3D.Tests;

public class GlobeGeometryTests
{
    [Fact]
    public void Catalog_Stage1Bodies()
    {
        Assert.Equal(new[] { "399", "301", "499" }.OrderBy(x => x), GlobeCatalog.All.Select(g => g.BodyId).OrderBy(x => x));
        foreach (var (id, key) in new[] { ("399", "earth"), ("301", "moon"), ("499", "mars") })
        {
            Assert.True(GlobeCatalog.TryGet(id, out var g));
            var (eq, polar) = BodyConstants.Radii(key);
            Assert.Equal(eq, g.EquatorialKm);
            Assert.Equal(polar, g.PolarKm);
            double meanRadius = (2 * eq + polar) / 3;
            Assert.True(2 * meanRadius >= GlobeCatalog.MinDiameterKm);
        }
        Assert.False(GlobeCatalog.TryGet("599", out _));
    }

    [Fact]
    public void Catalog_CaptionsAndCredits()
    {
        string dir = AppContext.BaseDirectory;
        while (dir != null && !File.Exists(Path.Combine(dir, "SolarSystem3D.sln"))) dir = Path.GetDirectoryName(dir)!;
        Assert.NotNull(dir);
        string credits = File.ReadAllText(Path.Combine(dir, "src", "SolarSystem3D.App", "Assets", "Maps", "CREDITS.md"));

        var rotations = new Dictionary<string, IBodyRotation>
        {
            ["399"] = BodyRotations.Earth, ["301"] = BodyRotations.Moon, ["499"] = BodyRotations.Mars,
        };
        foreach (var g in GlobeCatalog.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(g.Caption), g.BodyId);
            Assert.False(string.IsNullOrWhiteSpace(g.Credit), g.BodyId);
            Assert.Contains("## " + g.MapFile, credits);
            Assert.Contains(g.Credit, credits);
            Assert.Same(rotations[g.BodyId], g.Rotation);
        }
    }

    private static void AssertClose(Vector3d expected, Vector3d actual, double rel = 1e-12)
    {
        double tol = rel * Math.Max(1, expected.Length);
        Assert.True(Vector3d.Distance(expected, actual) <= tol, $"expected {expected} actual {actual}");
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(50.0)]
    public void ModelMatrix_MapsBodyFixedAxes(double bodyScale)
    {
        Assert.True(GlobeCatalog.TryGet("499", out var mars));
        IBodyRotation rot = BodyRotations.Mars;
        var m = rot.BodyFixedToEcliptic(new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc));
        var pos = new Vector3d(1, 2, 3);
        var a = GlobeGeometry.ModelMatrix(mars, m, bodyScale, pos);
        Assert.Equal(16, a.Length);
        double r = mars.EquatorialKm / GlobeGeometry.AuKm * bodyScale;

        // Row-vector convention: p' = p * M.
        Vector3d Apply(Vector3d p) => new(
            p.X * a[0] + p.Y * a[4] + p.Z * a[8] + a[12],
            p.X * a[1] + p.Y * a[5] + p.Z * a[9] + a[13],
            p.X * a[2] + p.Y * a[6] + p.Z * a[10] + a[14]);

        AssertClose(pos + r * (m * new Vector3d(1, 0, 0)), Apply(new Vector3d(1, 0, 0)));
        // Uniform scale: body-fixed points are already on the unit-equatorial ellipsoid, so Z is not flattened again.
        AssertClose(pos + r * (m * new Vector3d(0, 0, 1)), Apply(new Vector3d(0, 0, 1)));
        double poleDistance = (Apply(GlobeGeometry.SurfacePoint(mars, 90, 0)) - pos).Length;
        Assert.Equal(r * mars.PolarRatio, poleDistance, 1e-12); // a double flattening would be off by r·b·(1−b) ≈ 1e-7 AU
        Assert.Equal(new[] { 0.0, 0, 0, 1 }, new[] { a[3], a[7], a[11], a[15] });
    }

    public static IEnumerable<object[]> TerminatorCases()
    {
        foreach (var b in new[] { 1.0, 0.9935 })
            foreach (var s in new[] { new Vector3d(1, 0, 0), new Vector3d(0, 0, 1), new Vector3d(0, 0, -1), new Vector3d(1, 2, 3), new Vector3d(-0.3, 0.8, -0.2) })
                yield return new object[] { b, s };
    }

    [Theory]
    [MemberData(nameof(TerminatorCases))]
    public void Terminator_PointsOnEllipsoidAndPerpendicularToSun(double b, Vector3d s)
    {
        const double lift = 1.003;
        var pts = GlobeGeometry.Terminator(s, b, 180, lift);
        Assert.Equal(180, pts.Count);
        foreach (var p in pts)
        {
            double q = p.X * p.X + p.Y * p.Y + (p.Z / b) * (p.Z / b);
            Assert.InRange(q - lift * lift, -1e-9, 1e-9);
            // Surface normal direction at the unlifted point: (x, y, z/b^2) ~ (ux, uy, uz/b).
            var n = new Vector3d(p.X / lift, p.Y / lift, p.Z / (lift * b * b));
            Assert.InRange(Vector3d.Dot(n, s.Normalized()), -1e-9, 1e-9);
        }
        if (b == 1.0 && s == new Vector3d(1, 0, 0))
            Assert.All(pts, p => Assert.InRange(p.X, -1e-12, 1e-12));
    }

    [Fact]
    public void SurfacePoint_EquatorAndPole()
    {
        Assert.True(GlobeCatalog.TryGet("399", out var earth));
        double b = earth.PolarRatio;
        AssertClose(new Vector3d(1, 0, 0), GlobeGeometry.SurfacePoint(earth, 0, 0));
        AssertClose(new Vector3d(0, 0, b), GlobeGeometry.SurfacePoint(earth, 90, 37));
        AssertClose(new Vector3d(0, 1, 0), GlobeGeometry.SurfacePoint(earth, 0, 90));
        var p = GlobeGeometry.SurfacePoint(earth, 45, 100);
        Assert.InRange(p.X * p.X + p.Y * p.Y + (p.Z / b) * (p.Z / b), 1 - 1e-12, 1 + 1e-12);
    }

    [Fact]
    public void SurfacePoint_MidLatitudeDirection()
    {
        double lat = 30 * Math.PI / 180, lon = 60 * Math.PI / 180;
        var dir = new Vector3d(Math.Cos(lat) * Math.Cos(lon), Math.Cos(lat) * Math.Sin(lon), Math.Sin(lat));

        // A sphere (b = 1): the point is exactly the direction.
        var sphere = new GlobeSpec("x", "Sphere", "x.jpg", BodyRotations.Moon, 1000, 1000, "", "", null);
        var q = GlobeGeometry.SurfacePoint(sphere, 30, 60);
        Assert.InRange(q.X - dir.X, -1e-12, 1e-12);
        Assert.InRange(q.Y - dir.Y, -1e-12, 1e-12);
        Assert.InRange(q.Z - dir.Z, -1e-12, 1e-12);

        // Mars: the point stays on the radial line (parallel to the direction) and on the ellipsoid.
        Assert.True(GlobeCatalog.TryGet("499", out var mars));
        double b = mars.PolarRatio;
        var p = GlobeGeometry.SurfacePoint(mars, 30, 60);
        Assert.InRange(Vector3d.Cross(p, dir).Length, 0, 1e-12);
        Assert.InRange(p.X * p.X + p.Y * p.Y + (p.Z / b) * (p.Z / b), 1 - 1e-12, 1 + 1e-12);
    }
}
