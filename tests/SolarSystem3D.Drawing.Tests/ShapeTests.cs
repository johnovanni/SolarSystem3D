using AstroCore.Astronomy;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.SmallWorlds;
using SolarSystem3D.Core.Viewing;
using Xunit.Abstractions;

namespace SolarSystem3D.Drawing.Tests;

/// <summary>Worlds with measured shapes, their shadows on themselves, and dust.</summary>
public class ShapeTests(Drawn drawn, ITestOutputHelper output) : IClassFixture<Drawn>
{
    private static readonly Rgb White = new(255, 255, 255), Gray = new(150, 150, 150);
    private static readonly Matrix3d Turned = Frames.EclipticFromPlaneWithPole(100, 35);

    private static BodyShape ShapeOf(string id) => SmallWorldCatalog.TryGet(id, out var world) ? world.Shape! : throw new ArgumentException(id);
    private static ShapeMesh MeshOf(BodyShape shape) => new(shape.CornersKm, shape.CornerNormals(), shape.Triangles);

    private static ViewCamera Camera(double radiusKm, double radii, double longitude, double latitude, double slideX = 0, double slideY = 0)
    {
        var camera = new ViewCamera { RadiusKm = radiusKm, DistanceKm = radiusKm * radii, Longitude = longitude, Latitude = latitude };
        camera.Resize(Drawn.Width, Drawn.Height);
        for (int k = 0; k < 50; k++) camera.Slide(slideX / 50, slideY / 50);
        return camera;
    }

    private Picture Draw(ViewCamera camera, Vector3d? light, params Shape[] shapes)
    {
        drawn.Shapes.Set(shapes, light);
        drawn.Globes.Set([], light);
        var picture = drawn.Draw(camera, 0, drawn.Globes, drawn.Shapes);
        while (drawn.Globes.IsLoading) picture = drawn.Draw(camera, 0, drawn.Globes, drawn.Shapes);
        drawn.Card.ThrowIfRefused();
        return picture;
    }

    /// <summary>The nearest ground on the way through a place in the picture, in the world's own axes and km, or null.</summary>
    private static Vector3d? Hit(BodyShape shape, Shape drawnAs, ViewCamera camera, double x, double y)
    {
        var from = drawnAs.Turn.Transpose() * (camera.EyeKm - drawnAs.Km) * (1 / drawnAs.Scale);
        var way = drawnAs.Turn.Transpose() * camera.WayTo(x, y).Normalized();
        (double Far, Vector3d At)? best = null;
        var t = shape.Triangles;
        for (int k = 0; k < t.Count; k += 3)
        {
            Vector3d a = shape.CornersKm[t[k]], u = shape.CornersKm[t[k + 1]] - a, v = shape.CornersKm[t[k + 2]] - a, h = Vector3d.Cross(way, v);
            double det = Vector3d.Dot(u, h);
            if (Math.Abs(det) < 1e-15) continue;
            var s = from - a;
            double p = Vector3d.Dot(s, h) / det;
            if (p is < 0 or > 1) continue;
            var q = Vector3d.Cross(s, u);
            double r = Vector3d.Dot(way, q) / det, far = Vector3d.Dot(v, q) / det;
            if (r < 0 || p + r > 1 || far <= 0 || best is { } b && far >= b.Far) continue;
            best = (far, from + way * far);
        }
        return best?.At;
    }

    // ------------------------------------------------------------------ where it is

    [Theory]
    [InlineData("20000433", 5, 0, 0), InlineData("1000036", 6, 400, -150), InlineData("402", 2, 0, 0), InlineData("20000001", 4, 0, 0)]
    public void TheEdgeIsThatOfTheOutermostCorners(string id, double radii, double dx, double dy)
    {
        var body = ShapeOf(id);
        var shape = new Shape(MeshOf(body), new Vector3d(3, -2, 1) * (0.3 * body.GreatestRadiusKm), 10, Turned, White) { Night = 1 };
        foreach (double longitude in new[] { 20.0, 200 })
        {
            var camera = Camera(shape.RadiusKm, radii, longitude, 25, dx, dy);
            var picture = Draw(camera, null, shape);
            var corners = body.CornersKm.Select(c => camera.Project(shape.Km + shape.Turn * c * 10)!.Value).ToList();
            var (left, top, right, bottom) = picture.Edges();
            Assert.Equal(Math.Max(0, corners.Min(p => p.X)), left, 0.5);
            Assert.Equal(Math.Min(Drawn.Width, corners.Max(p => p.X)), right, 0.5);
            Assert.Equal(Math.Max(0, corners.Min(p => p.Y)), top, 0.5);
            Assert.Equal(Math.Min(Drawn.Height, corners.Max(p => p.Y)), bottom, 0.5);
        }
    }

    // ------------------------------------------------------------------ light and shadow

    /// <summary>In the open the ground is as bright as that of a globe under the same Sun: compared with the smooth ball of Ceres.</summary>
    [Fact]
    public void InTheOpenItIsAsBrightAsAGlobe()
    {
        var ceres = ShapeOf("20000001");
        double polar = 445.94 / 482.10;
        var camera = Camera(482.10, 4, 30, 20);
        var sun = new Vector3d(-1, 0.4, 0.3) * 1e9;
        var shape = Draw(camera, sun, new Shape(MeshOf(ceres), Vector3d.Zero, 1, Turned, Gray) { ShadesItself = false });
        var shaded = Draw(camera, sun, new Shape(MeshOf(ceres), Vector3d.Zero, 1, Turned, Gray));
        drawn.Globes.Set([new Globe(Vector3d.Zero, 482.10, polar, Turned, Gray)], sun);
        var globe = drawn.Draw(camera, 0, drawn.Globes);
        int seen = 0;
        for (int y = 100; y < 900; y += 7)
            for (int x = 500; x < 1400; x += 7)
            {
                if (globe.Light(x - 6, y) == 0 || globe.Light(x + 6, y) == 0 || globe.Light(x, y - 6) == 0 || globe.Light(x, y + 6) == 0) continue;
                Assert.Equal(globe.Color(x, y, 0), shape.Color(x, y, 0), 2.01);
                // A ball has no shadows on itself, also when they are looked for. Where the Sun stands low the flat pieces do throw some.
                if (globe.Light(x, y) > 0.35) Assert.Equal(globe.Color(x, y, 0), shaded.Color(x, y, 0), 2.01);
                seen++;
            }
        Assert.True(seen > 3000, $"{seen}");
    }

    public static TheoryData<string, double, double, double, double> ShadowViews() => new()
    {
        { "1000036", 4, 60, 10, 0 }, { "1000036", 1.6, 200, -30, 60 }, { "1000012", 4, 10, 20, 70 }, { "1000012", 1.7, 120, 50, 80 }, { "20000433", 4, 250, 60, 65 }, { "20000433", 1.3, 80, -40, 50 }, { "401", 1.2, 330, 0, 20 },
    };

    /// <summary>Is a place dark or lit as Core says, by whether the shape lies between it and the Sun?</summary>
    /// <param name="aside">How far the Sun stands from behind the eye, in degrees.</param>
    [Theory, MemberData(nameof(ShadowViews))]
    public void PlacesAreDarkWhereTheShapeIsBeforeTheSun(string id, double radii, double longitude, double latitude, double aside)
    {
        var body = ShapeOf(id);
        var shape = new Shape(MeshOf(body), Vector3d.Zero, 1, Turned, White);
        var camera = Camera(body.GreatestRadiusKm, radii, longitude, latitude);
        var (sin, cos) = Math.SinCos((aside + 40) * Math.PI / 180);
        var toSun = (camera.EyeKm.Normalized() * cos + camera.UpKm * (0.4 * sin) + Vector3d.Cross(camera.EyeKm.Normalized(), camera.UpKm) * sin).Normalized();
        var picture = Draw(camera, toSun * 1e9, shape);
        var own = Turned.Transpose() * toSun;
        body.Prepare();
        double r = body.GreatestRadiusKm;
        Vector3d a = Vector3d.Cross(own, new(0, 0, 1)).Normalized(), b = Vector3d.Cross(own, a);
        bool Dark(Vector3d p) => body.IsBetween(p, p + own * (3 * r), 0.002 * r);
        var random = new Random(3);
        var tries = Enumerable.Range(0, 4000).Select(_ => (X: random.Next(10, Drawn.Width - 10), Y: random.Next(10, Drawn.Height - 10))).Where(p => picture.Light(p.X, p.Y) > 0).Take(1500).ToList();
        var found = tries.AsParallel().Select(p =>
        {
            if (Hit(body, shape, camera, p.X + 0.5, p.Y + 0.5) is not { } at) return ((bool Right, bool Dark)?)null;
            var up = body.MeanNormal(at, 0.01 * r);
            if (Vector3d.Dot(up, own) < 0.15) return null; // the Sun stands low: the light alone would not tell
            var place = at + up * (0.0045 * r);
            bool isDark = Dark(place);
            if (new[] { a, b, a * -1, b * -1 }.Any(d => Dark(place + d * (0.006 * r)) != isDark)) return null; // at a shadow's edge
            return (isDark == picture.Color(p.X, p.Y, 1) < 255 * 0.2 + 6, isDark);
        }).Where(f => f is not null).ToList();
        int right = found.Count(f => f!.Value.Right), wrong = found.Count - right, dark = found.Count(f => f!.Value.Dark);
        output.WriteLine($"{right} right, {wrong} wrong, {dark} in shadow");
        Assert.True(right + wrong > 100, $"{right + wrong} places");
        Assert.True(wrong <= 0.03 * (right + wrong), $"{wrong} of {right + wrong} are wrong");
    }

    [Fact]
    public void TwoShapesHaveEachItsOwnShadowsAndTheyAreFoundAgainOnlyWhenTheSunHasMoved()
    {
        var (one, two) = (ShapeOf("401"), ShapeOf("1000012"));
        Shape a = new(MeshOf(one), new(-14, 0, 0), 1, Turned, White), b = new(MeshOf(two), new(14, 0, 0), 5, Matrix3d.Identity, White);
        var camera = Camera(13, 6, -90, 20);
        var sun = new Vector3d(1, 0.1, 0.7) * 1e9;
        var both = Draw(camera, sun, a, b);
        int made = drawn.Shapes.SunPicturesMade;
        both = Draw(camera, sun, a, b);
        Assert.Equal(made, drawn.Shapes.SunPicturesMade);
        var (first, second) = (Draw(camera, sun, a), Draw(camera, sun, b));
        for (int y = 0; y < Drawn.Height; y += 9) for (int x = 0; x < Drawn.Width; x += 9) Assert.Equal(Math.Max(first.Color(x, y, 0), second.Color(x, y, 0)), both.Color(x, y, 0), 1.01);
        made = drawn.Shapes.SunPicturesMade;
        Draw(camera, new Vector3d(1, 0.2, 0.7) * 1e9, a, b);
        Assert.Equal(made + 2, drawn.Shapes.SunPicturesMade);
        Assert.True(Draw(camera, null, a, b).Light(Drawn.Width / 2 - 200, Drawn.Height / 2) > 0); // without light all is night, and still there
    }

    // ------------------------------------------------------------------ a map

    [Theory]
    [InlineData("20000004", 4, 30, 10), InlineData("20000004", 4, 215, -20), InlineData("20000004", 3, 100, 88), InlineData("20000004", 1.4, 215, 5), InlineData("20000001", 4, 120, 20)]
    public void AMapLiesByLongitudeAndLatitude(string id, double radii, double longitude, double latitude)
    {
        const double cell = 15;
        bool IsWhite(double lon, double lat) => ((int)Math.Floor((lon + 180) / cell) + (int)Math.Floor((lat + 90) / cell)) % 2 == 0;
        drawn.Globes.SetMap(3, GlobeTests.Map(4096, IsWhite));
        var body = ShapeOf(id);
        // The turn of a real world: its pole is up, and the camera's longitude counts from its own.
        var shape = new Shape(MeshOf(body), Vector3d.Zero, 1, Matrix3d.Identity, Gray) { Map = 3, Night = 1 };
        var camera = Camera(body.GreatestRadiusKm, radii, longitude, latitude);
        var picture = Draw(camera, null, shape);
        var random = new Random(5);
        int seen = 0, wrong = 0;
        var tries = Enumerable.Range(0, 1500).Select(_ => (X: random.Next(Drawn.Width), Y: random.Next(Drawn.Height))).ToList();
        foreach (var (x, y, hit) in tries.AsParallel().Select(p => (p.X, p.Y, Hit(body, shape, camera, p.X + 0.5, p.Y + 0.5))).ToList())
        {
            if (hit is not { } at) continue;
            double lon = Math.Atan2(at.Y, at.X) * 180 / Math.PI, lat = Math.Asin(at.Z / at.Length) * 180 / Math.PI;
            double km = 2.5 / camera.DotsAcross(1, at), facing = Vector3d.Dot(body.MeanNormal(at, 0.01 * at.Length), (camera.EyeKm - at).Normalized()), slant = 1 / facing;
            double nearLat = km * slant / at.Length * 180 / Math.PI, nearLon = nearLat / Math.Max(0.02, Math.Cos(lat * Math.PI / 180));
            if (facing < 0.3) continue;
            double Off(double d) => Math.Abs(d - Math.Round(d / cell) * cell);
            if (Off(lat) < nearLat + 0.1 || Off(lon) < nearLon + 0.1) continue; // by a line of the board
            seen++;
            if (picture.Light(x, y) > 0.5 != IsWhite(lon, lat)) wrong++;
        }
        Assert.True(seen > 200, $"{seen}");
        Assert.True(wrong <= seen / 100, $"{wrong} of {seen}"); // on the rough edge of a hill a dot can be of two places
        // At its first look the map comes in softly over the gray.
        Assert.Equal(150, Draw(camera, null, shape with { MapPart = 0 }).Color(Drawn.Width / 2, Drawn.Height / 2, 0), 1.01);
        Assert.Equal(150, Draw(camera, null, shape with { Map = 99 }).Color(Drawn.Width / 2, Drawn.Height / 2, 0), 1.01);
    }

    // ------------------------------------------------------------------ dust

    private static readonly Dust Bright = new(0.05, White);
    private static double Lit(Picture picture, double x, double y) => MapPicture.Decode(picture.Between(x, y));

    [Fact]
    public void DustIsHalfAsBrightTwiceAsFarOut()
    {
        var halley = ShapeOf("1000036");
        double r = halley.GreatestRadiusKm;
        var camera = Camera(r, 25, 0, 0);
        var toSun = new Vector3d(0, 1, 0); // to the side
        foreach (double scale in new[] { 1.0, 50 })
        {
            var near = Camera(r * scale, 25, 0, 0);
            var picture = Draw(near, toSun * 1e9, new Shape(MeshOf(halley), Vector3d.Zero, scale, Matrix3d.Identity, Gray) { Dust = Bright });
            foreach (double off in new[] { 2.0, 3, 4, 6, 8 })
            {
                var p = near.Project(new Vector3d(0, off * r * scale, 0))!.Value;
                double miss = 25 * Math.Sin(Math.Atan(off / 25)); // how near the way through that dot comes to the middle
                double all = 0.05 / Math.PI * (Math.PI / 2 + Math.Atan(25 * Math.Cos(Math.Atan(off / 25)) / miss)) / miss;
                Assert.Equal(all, Lit(picture, p.X, p.Y), 0.03 * all + 0.0004);
            }
        }
    }

    [Fact]
    public void BehindTheRockTheDustIsInItsShadow()
    {
        var halley = ShapeOf("1000036");
        double r = halley.GreatestRadiusKm;
        var camera = Camera(r, 12, 0, 0);
        var picture = Draw(camera, new Vector3d(0, 1, 0) * 1e9, new Shape(MeshOf(halley), Vector3d.Zero, 1, Matrix3d.Identity, Gray) { Dust = Bright });
        foreach (double off in new[] { 1.5, 2.5, 4 })
        {
            (double X, double Y) sunny = camera.Project(new Vector3d(0, off * r, 0))!.Value, dark = camera.Project(new Vector3d(0, -off * r, 0))!.Value;
            // The dust, step by step, by Core's shape: what is behind it gets no light.
            var way = camera.WayTo(dark.X, dark.Y).Normalized();
            double light = 0, step = 0.02 * r;
            for (double far = 0; far < 40 * r; far += step)
            {
                var p = camera.EyeKm + way * far;
                if (!halley.IsBetween(p, p + new Vector3d(0, 1, 0) * (p.Y < 0 ? -p.Y + 2 * r : 2 * r))) light += 0.05 / Math.PI * r / p.LengthSquared * step;
            }
            Assert.True(light < 0.9 * Lit(picture, sunny.X, sunny.Y), $"{light}");
            double sum = 0; // a dot alone has a grain
            for (int k = 0; k < 49; k++) sum += Lit(picture, dark.X + k % 7 - 3, dark.Y + k / 7 - 3) / 49;
            Assert.Equal(light, sum, 0.04 * light + 0.0005);
        }
        // Dust before the rock lies over it, too.
        var without = Draw(camera, new Vector3d(0, 1, 0) * 1e9, new Shape(MeshOf(halley), Vector3d.Zero, 1, Matrix3d.Identity, Gray));
        Assert.True(picture.Light(Drawn.Width / 2, Drawn.Height / 2) > without.Light(Drawn.Width / 2, Drawn.Height / 2) + 0.02);
    }

    /// <summary>What the owner found in the trial: along the edge of the picture from the Sun the dust had a straight edge.</summary>
    [Fact]
    public void DustHasNoEdgeAndComesToNothingFromAfar()
    {
        var mesh = MeshOf(ShapeOf("1000036"));
        double r = mesh.GreatestRadiusKm;
        Shape Halley() => new(mesh, Vector3d.Zero, 1, Turned, Gray) { Dust = Bright };
        foreach (double radii in new[] { 1.6, 5.0, 30 })
            foreach (var sun in new[] { new Vector3d(1, 0.3, 0.2), new(-1, 0.2, 0.1), new(0.1, 1, 0.4) })
            {
                var camera = Camera(r, radii, 10, 5);
                var with = Draw(camera, sun * 1e9, Halley());
                drawn.Shapes.Set([Halley() with { Dust = null, Night = 1, Color = White }], sun * 1e9);
                var rock = drawn.Draw(camera, 0, drawn.Shapes);
                // Step by step across: beside the rock and its shadow nothing jumps by more than the steepest fall of the light.
                int jumps = 0;
                for (int y = 8; y < Drawn.Height - 8; y += 48)
                    for (int x = 8; x < Drawn.Width - 8; x++)
                    {
                        if (Enumerable.Range(-6, 13).Any(k => rock.Light(x + k, y) > 0 || rock.Light(x + k, y + 6) > 0 || rock.Light(x + k, y - 6) > 0)) continue;
                        double Mean(int at) => Enumerable.Range(0, 25).Average(k => with.Light(at + k % 5, y + k / 5 - 2));
                        if (Math.Abs(Mean(x + 1) - Mean(x - 5)) > 0.03) jumps++;
                    }
                Assert.True(jumps < 14, $"{jumps} jumps from {radii} radii");
                // And down, where an edge can be as well.
                jumps = 0;
                for (int x = 8; x < Drawn.Width - 8; x += 91)
                    for (int y = 8; y < Drawn.Height - 8; y++)
                    {
                        if (Enumerable.Range(-6, 13).Any(k => rock.Light(x, y + k) > 0 || rock.Light(x + 6, y + k) > 0 || rock.Light(x - 6, y + k) > 0)) continue;
                        double Mean(int at) => Enumerable.Range(0, 25).Average(k => with.Light(x + k % 5 - 2, at + k / 5));
                        if (Math.Abs(Mean(y + 1) - Mean(y - 5)) > 0.03) jumps++;
                    }
                Assert.True(jumps < 14, $"{jumps} jumps downward from {radii} radii");
            }
        // From very far the whole of it is smaller than a dot, and then nothing.
        var afar = Draw(Camera(r, 3e6, 10, 5), new Vector3d(0, 1, 0) * 1e9, Halley());
        for (int k = 0; k < Drawn.Width; k++) Assert.Equal(0, afar.Light(k, Drawn.Height / 2));
        double last = double.MaxValue;
        foreach (double radii in new[] { 300.0, 3000, 30_000 }) // it goes softly: no less than nothing, and always less
        {
            var far = Draw(Camera(r, radii, 10, 5), new Vector3d(0, 1, 0) * 1e9, Halley());
            double most = Enumerable.Range(0, 400).Max(k => far.Light(Drawn.Width / 2 - 200 + k, Drawn.Height / 2 + 3));
            Assert.True(most <= last && (radii > 300 || most > 0.02), $"{radii}: {most}");
            last = most;
        }
    }

    [Fact]
    public void DustIsThereWithTheRockOutOfViewAndFromWithin()
    {
        var halley = ShapeOf("1000036");
        double r = halley.GreatestRadiusKm;
        var shape = new Shape(MeshOf(halley), Vector3d.Zero, 1, Turned, Gray) { Dust = Bright };
        var camera = Camera(r, 3, 10, 5);
        camera.Place(new(3 * r, 0, 0), new(1, 0, 0), new(0, 0, 1)); // away from it
        var picture = Draw(camera, new Vector3d(1, 0.2, 0) * 1e9, shape);
        double expected = 0.05 / Math.PI / 3; // the dust from three radii outward: the sum of 1/r2
        Assert.Equal(expected, Lit(picture, Drawn.Width / 2, Drawn.Height / 2), 0.2 * expected);
        Assert.Equal(0, Draw(camera, null, shape).Light(5, 5)); // no light, no dust to see
    }
}
