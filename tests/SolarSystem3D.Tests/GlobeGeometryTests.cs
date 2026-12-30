using AstroCore.Astronomy;
using AstroCore.Bodies;
using SolarSystem3D.Core.Globes;

namespace SolarSystem3D.Tests;

public class GlobeGeometryTests
{
    [Fact]
    public void Catalog_Stage1Bodies()
    {
        foreach (var id in new[] { "399", "301", "499" }) Assert.Contains(GlobeCatalog.All, g => g.BodyId == id);
        foreach (var (id, key) in new[] { ("399", "earth"), ("301", "moon"), ("499", "mars") })
        {
            Assert.True(GlobeCatalog.TryGet(id, out var g));
            var (eq, polar) = BodyConstants.Radii(key);
            Assert.Equal(eq, g.EquatorialKm);
            Assert.Equal(polar, g.PolarKm);
            double meanRadius = (2 * eq + polar) / 3;
            Assert.True(2 * meanRadius >= GlobeCatalog.MinDiameterKm);
        }
    }

    [Fact]
    public void Catalog_PlutoCaption_HasDegreeSign()
    {
        Assert.True(GlobeCatalog.TryGet("999", out var pluto));
        Assert.Contains("30°S", pluto.Caption);
        foreach (var g in GlobeCatalog.All) Assert.DoesNotContain('�', g.Caption);
    }

    [Fact]
    public void Catalog_Stage2Bodies()
    {
        var ids = new[] { "199", "299", "599", "699", "799", "899", "999", "10", "501", "502", "503", "504", "606", "801", "601", "602", "603", "604", "605", "608", "901" };
        foreach (var id in ids) Assert.Contains(GlobeCatalog.All, g => g.BodyId == id);
        foreach (var g in GlobeCatalog.All.Where(g => ids.Contains(g.BodyId)))
        {
            var (eq, polar) = BodyConstants.Radii(g.Name);
            Assert.Equal(eq, g.EquatorialKm);
            Assert.Equal(polar, g.PolarKm);
            if (g.BodyId == "10")
            {
                Assert.Null(g.MapFile);
                Assert.True(g.Emissive);
                continue;
            }
            Assert.False(string.IsNullOrEmpty(g.MapFile), g.Name);
            Assert.False(g.Emissive);
            Assert.True(2 * (2 * eq + polar) / 3 >= GlobeCatalog.MinDiameterKm, g.Name);
        }
    }

    private static readonly DateTime Dec8 = new(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc);

    private static double AngleDeg(Vector3d a, Vector3d b) =>
        Math.Acos(Math.Clamp(Vector3d.Dot(a, b) / (a.Length * b.Length), -1, 1)) * 180 / Math.PI;

    // Frames.PoleVector returns the J2000 ecliptic frame, the same frame BodyFixedToEcliptic maps into: no conversion needed.
    [Fact]
    public void Saturn_RingPlaneMatchesGlobePole()
    {
        var globePole = ((IBodyRotation)BodyRotations.Saturn).BodyFixedToEcliptic(Dec8) * new Vector3d(0, 0, 1);
        var (ra, dec) = SolarSystem3D.Core.Data.MajorBodyCatalog.Poles["Saturn"];
        double angle = AngleDeg(globePole, Frames.PoleVector(ra, dec));
        Assert.True(angle <= 0.1 || angle >= 179.9, $"angle {angle}");
    }

    [Fact]
    public void Uranus_IauNorthOpposesSpinPole()
    {
        var globePole = ((IBodyRotation)BodyRotations.Uranus).BodyFixedToEcliptic(Dec8) * new Vector3d(0, 0, 1);
        var (ra, dec) = SolarSystem3D.Core.Data.MajorBodyCatalog.Poles["Uranus"];
        Assert.True(AngleDeg(globePole, Frames.PoleVector(ra, dec)) >= 179.9);
    }

    [Fact]
    public void Catalog_CaptionsAndCredits()
    {
        // CREDITS.md is copied into the test output (see the .csproj), so this works wherever bin is (SS-006).
        string credits = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Maps", "CREDITS.md"));

        var rotations = new Dictionary<string, IBodyRotation>
        {
            ["399"] = BodyRotations.Earth, ["301"] = BodyRotations.Moon, ["499"] = BodyRotations.Mars,
            ["199"] = BodyRotations.Mercury, ["299"] = BodyRotations.Venus, ["999"] = BodyRotations.Pluto,
            ["599"] = BodyRotations.Jupiter, ["699"] = BodyRotations.Saturn, ["799"] = BodyRotations.Uranus,
            ["899"] = BodyRotations.Neptune,
            ["501"] = BodyRotations.Io, ["502"] = BodyRotations.Europa, ["503"] = BodyRotations.Ganymede, ["504"] = BodyRotations.Callisto,
            ["606"] = BodyRotations.Titan, ["801"] = BodyRotations.Triton,
            ["601"] = BodyRotations.Mimas, ["602"] = BodyRotations.Enceladus, ["603"] = BodyRotations.Tethys, ["604"] = BodyRotations.Dione,
            ["605"] = BodyRotations.Rhea, ["608"] = BodyRotations.Iapetus, ["901"] = BodyRotations.Charon,
        };
        foreach (var g in GlobeCatalog.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(g.Caption), g.BodyId);
            if (!rotations.TryGetValue(g.BodyId, out var rotation)) continue; // the Sun has no map
            Assert.False(string.IsNullOrWhiteSpace(g.Credit), g.BodyId);
            Assert.Contains("## " + g.MapFile, credits);
            Assert.Contains(g.Credit, credits);
            Assert.Same(rotation, g.Rotation);
        }

        // Hubble OPAL bodies: the credit line names the program's authors and the caption states the map's year.
        foreach (var (id, year) in new[] { ("599", "2025"), ("699", "2026"), ("799", "2026"), ("899", "2026") })
        {
            Assert.True(GlobeCatalog.TryGet(id, out var g));
            Assert.Contains("A. A. Simon", g.Credit);
            Assert.Contains("M. H. Wong", g.Credit);
            Assert.Contains(year, g.Caption);
            // Jupiter uses OPAL's own preview (each filter stretched on its own); Saturn, Uranus and Neptune are built from the FITS
            // with one gain for all three filters, so their color ratios are real and only the brightness is scaled (CREDITS.md).
            if (id == "599")
                Assert.Contains("stretched for display", g.Caption);
            else
            {
                Assert.Contains("one brightness scale for all three filters", g.Caption);
                Assert.DoesNotContain("stretched", g.Caption);
            }
            Assert.Contains("will not match this date", g.Caption);
            int start = credits.IndexOf("## " + g.MapFile, StringComparison.Ordinal);
            int next = credits.IndexOf("\n## ", start + 1, StringComparison.Ordinal);
            Assert.Contains("CC BY 4.0", credits[start..(next < 0 ? credits.Length : next)]);
        }

        // The owner saw gray and black shapes with straight edges on Ganymede, and blurred ones on Io (2026-12-26). They are in the maps themselves, and the notes say so.
        Assert.Contains("gray", GlobeCatalog.All.Single(g => g.Name == "Ganymede").Caption);
        foreach (string moon in new[] { "Ganymede", "Io" }) Assert.Contains("straight edges", GlobeCatalog.All.Single(g => g.Name == moon).Caption);

        // The colors of Saturn's middle-sized moons are stronger than the eye would see, and the notes say so. Half of Iapetus is dark, and that is no gap in the map.
        foreach (string moon in new[] { "Mimas", "Enceladus", "Tethys", "Dione", "Rhea", "Iapetus" })
        {
            var spec = GlobeCatalog.All.Single(g => g.Name == moon);
            Assert.Contains("stronger than the eye would see", spec.Caption);
            Assert.False(spec.HasBlackAreas);
        }
        Assert.Contains("dark as coal", GlobeCatalog.All.Single(g => g.Name == "Iapetus").Caption);
        var charon = GlobeCatalog.All.Single(g => g.Name == "Charon");
        Assert.True(charon.HasBlackAreas);
        Assert.Contains("black", charon.Caption);

        // Venus: plain ball with names off (own note), radar map with names on.
        Assert.True(GlobeCatalog.TryGet("299", out var venus));
        Assert.False(string.IsNullOrWhiteSpace(venus.CaptionWithoutNames));
        Assert.Equal(venus.Caption, venus.CaptionFor(true));
        Assert.Equal(venus.CaptionWithoutNames, venus.CaptionFor(false));
        Assert.Contains("Feature names", venus.CaptionFor(false));
        Assert.Contains("radar", venus.CaptionFor(true));

        // Titan: an orange ball of haze with names off, its surface with names on.
        Assert.True(GlobeCatalog.TryGet("606", out var titan));
        Assert.Contains("haze", titan.CaptionFor(false));
        Assert.Contains("Feature names", titan.CaptionFor(false));
        Assert.Contains("infrared", titan.CaptionFor(true));
        Assert.Equal(2, GlobeCatalog.All.Count(g => g.CaptionWithoutNames != null));
    }

    [Fact]
    public void Catalog_CaptionsHaveNoPlaceholders()
    {
        foreach (var g in GlobeCatalog.All)
        {
            Assert.DoesNotContain("<", g.Caption);
            Assert.DoesNotContain("year", g.Caption, StringComparison.OrdinalIgnoreCase);
            if (g.CaptionWithoutNames is not null) Assert.DoesNotContain("<", g.CaptionWithoutNames);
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
