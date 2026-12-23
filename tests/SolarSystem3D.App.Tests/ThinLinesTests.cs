using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using SolarSystem3D.App.Rendering;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>The lines and points of the 3D view: as HelixToolkit draws them, but quicker, and a line is never a wide band where it passes the camera.</summary>
public class ThinLinesTests(ITestOutputHelper output)
{
    private const int Width = 926, Height = 583;

    private static MeshGeometry3D? MeshOf(LinesVisual3D lines) => ((GeometryModel3D)lines.Content).Geometry as MeshGeometry3D;

    /// <summary>A 3D view with these lines in it and nothing else, as it is after WPF has drawn a frame.</summary>
    private static Viewport3D View(ScreenSpaceVisual3D lines, PerspectiveCamera camera)
    {
        var view = new Viewport3D { Camera = camera, Width = Width, Height = Height };
        view.Children.Add(new ModelVisual3D { Content = new AmbientLight(Colors.White) });
        view.Children.Add(lines);
        view.Measure(new Size(Width, Height));
        view.Arrange(new Rect(0, 0, Width, Height));
        foreach (string step in new[] { "UpdateTransforms", "UpdateGeometry" })
            lines.GetType().GetMethod(step, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(lines, null);
        return view;
    }

    private static PerspectiveCamera Camera(Point3D at, Vector3D look) =>
        new(at, look, new Vector3D(0, 0, 1), 45) { NearPlaneDistance = 1e-3 * look.Length, FarPlaneDistance = double.PositiveInfinity };

    /// <summary>The grid of the scene, with rings and straight lines out from the Sun.</summary>
    private static Point3DCollection Grid()
    {
        var points = new Point3DCollection();
        foreach (double r in new[] { 1.0, 2, 3, 5, 10, 20, 30, 40, 50, 100 })
            for (int k = 0; k < 120; k++)
                foreach (int end in new[] { k, k + 1 }) points.Add(new Point3D(r * Math.Cos(end * Math.PI / 60), r * Math.Sin(end * Math.PI / 60), 0));
        for (int k = 0; k < 12; k++)
            foreach (double r in new[] { 1.0, 100 }) points.Add(new Point3D(r * Math.Cos(k * Math.PI / 6), r * Math.Sin(k * Math.PI / 6), 0));
        return points;
    }

    /// <summary>
    /// The widest triangle that shows, in pixels: its part in front of the camera and inside the view. Twice the area by the length is the width of a thin
    /// triangle, but up to twice the width where the edge of the view has cut the triangle to a strip, so the limit for a line is twice its width.
    /// </summary>
    private static double Widest(LinesVisual3D lines, PerspectiveCamera camera)
    {
        if (MeshOf(lines) is not { Positions.Count: > 0 } mesh) return 0;
        var forward = camera.LookDirection;
        forward.Normalize();
        var right = Vector3D.CrossProduct(forward, camera.UpDirection);
        right.Normalize();
        var up = Vector3D.CrossProduct(right, forward);
        double focal = Width / 2 / Math.Tan(22.5 * Math.PI / 180), widest = 0;
        var move = lines.Transform.Value;
        for (int t = 0; t < mesh.TriangleIndices.Count; t += 3)
        {
            var corners = Enumerable.Range(0, 3).Select(k => move.Transform(mesh.Positions[mesh.TriangleIndices[t + k]]) - camera.Position)
                .Select(v => new Vector3D(Vector3D.DotProduct(v, right), Vector3D.DotProduct(v, up), Vector3D.DotProduct(v, forward))).ToList();
            double wide = Width / 2.0 / focal, high = Height / 2.0 / focal;
            foreach (var inside in new Func<Vector3D, double>[]
            {
                v => v.Z - camera.NearPlaneDistance, v => v.Z * wide - v.X, v => v.Z * wide + v.X, v => v.Z * high - v.Y, v => v.Z * high + v.Y,
            })
            {
                var kept = new List<Vector3D>();
                for (int k = 0; k < corners.Count; k++)
                {
                    var (a, b) = (corners[k], corners[(k + 1) % corners.Count]);
                    var (da, db) = (inside(a), inside(b));
                    if (da >= 0) kept.Add(a);
                    if (da >= 0 != db >= 0) kept.Add(a + (b - a) * (da / (da - db)));
                }
                corners = kept;
            }
            if (corners.Count < 3) continue;
            var flat = corners.Select(v => new Vector(v.X / v.Z * focal, v.Y / v.Z * focal)).ToList();
            double area = 0, longest = 0;
            for (int k = 0; k < flat.Count; k++)
            {
                area += Vector.CrossProduct(flat[k], flat[(k + 1) % flat.Count]) / 2;
                foreach (var other in flat) longest = Math.Max(longest, (other - flat[k]).Length);
            }
            if (longest > 5) widest = Math.Max(widest, 2 * Math.Abs(area) / longest); // of a thin triangle, its base
        }
        return widest;
    }

    private static IEnumerable<PerspectiveCamera> Cameras(int count)
    {
        var random = new Random(7);
        double Any(double size) => (random.NextDouble() * 2 - 1) * size;
        for (int k = 0; k < count; k++)
        {
            double far = Math.Pow(10, random.NextDouble() * 3 - 1.5); // close to the plane of the grid, as while riding along
            yield return Camera(new Point3D(Any(far), Any(far), Any(0.2 * far)), new Vector3D(Any(far), Any(far), Any(0.3 * far)));
        }
    }

    /// <summary>
    /// A straight piece of line with one end behind the camera makes HelixToolkit's two triangles for it cross over, and that shows as a band. This
    /// is the test that the reason is right, and that it is gone here.
    /// </summary>
    [Fact]
    public void ALineThatPassesTheCameraStaysThin() => TestApp.OnUiThread(() =>
    {
        double theirs = 0, ours = 0;
        foreach (var camera in Cameras(300))
        {
            var theirLines = new LinesVisual3D { Points = Grid(), Thickness = 0.8, Transform = new TranslateTransform3D(0.3, -0.2, 0.01) };
            View(theirLines, camera);
            theirs = Math.Max(theirs, Widest(theirLines, camera));
            var ourLines = new ThinLines { Points = Grid(), Thickness = 0.8, Transform = theirLines.Transform };
            View(ourLines, camera);
            double wide = Widest(ourLines, camera);
            ours = Math.Max(ours, wide);
            Assert.True(wide < 1.7, $"{wide:F2} pixels wide from {camera.Position} looking {camera.LookDirection}");
        }
        output.WriteLine($"widest: {theirs:F0} pixels before, {ours:F2} now");
        Assert.True(theirs > 10);
    });

    /// <summary>
    /// The lines are there when the camera has come near to them and only then its near limit follows, while the last digits of its place still tremble. (Found on Viking 1's lander: made at the
    /// limit for a view from far off, its path was cut away as too near, and stayed so for as long as the clock stood still.)
    /// </summary>
    [Fact]
    public void LinesCutAwayByTheNearLimitComeBackWhenItDrops() => TestApp.OnUiThread(() =>
    {
        var camera = Camera(new Point3D(0, -1e-5, 0), new Vector3D(0, 1e-5, 0));
        camera.NearPlaneDistance = 1e-3; // as for a view from 1 AU
        var lines = new ThinLines { Points = [new Point3D(-1e-6, 0, 0), new Point3D(1e-6, 0, 1e-6)], Thickness = 2 };
        View(lines, camera);
        Assert.True(MeshOf(lines) is not { Positions.Count: > 0 }, "nothing is to show nearer than the limit");

        camera.NearPlaneDistance = 1e-8;
        for (int frame = 1; frame <= 5; frame++)
        {
            camera.Position = new Point3D(0, -1e-5 - frame * 1e-13, 0);
            if ((bool)lines.GetType().GetMethod("UpdateTransforms", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(lines, null)!)
                lines.GetType().GetMethod("UpdateGeometry", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(lines, null);
        }
        Assert.True(MeshOf(lines) is { Positions.Count: > 0 }, "the line is still cut away");
    });

    private static byte[] Picture(ScreenSpaceVisual3D shapes, PerspectiveCamera camera)
    {
        (shapes.Color, shapes.Transform) = (Colors.Orange, new TranslateTransform3D(0.3, -0.2, 0.01));
        var view = View(shapes, camera);
        var bitmap = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(view);
        var pixels = new byte[Width * Height * 4];
        bitmap.CopyPixels(pixels, Width * 4, 0);
        return pixels;
    }

    /// <summary>The points of asteroids and comets are the same, pixel for pixel, from anywhere, also among them.</summary>
    [Fact]
    public void ThePointsLookTheSame() => TestApp.OnUiThread(() =>
    {
        var random = new Random(3);
        double Any() => (random.NextDouble() * 2 - 1) * 6;
        var points = new Point3DCollection(Enumerable.Range(0, 5000).Select(_ => new Point3D(Any(), Any(), Any() / 8)));
        int lit = 0;
        foreach (var camera in Cameras(12).Append(Camera(new Point3D(0, -11, 7.5), new Vector3D(0, 11, -7.5))))
            foreach (double size in new[] { 2, 3.5, 9 })
            {
                var theirs = Picture(new PointsVisual3D { Points = points, Size = size }, camera);
                var ours = Picture(new QuickPoints { Points = points, Size = size }, camera);
                lit += theirs.Count(b => b > 100);
                int different = theirs.Zip(ours).Count(p => Math.Abs(p.First - p.Second) > 2);
                Assert.True(different <= theirs.Count(b => b > 100) / 500, $"{different} values differ from {camera.Position}, size {size}");
            }
        Assert.True(lit > 100_000);
    });

    /// <summary>
    /// Everywhere else the lines are the same, pixel for pixel. Where the grid passes the camera, HelixToolkit's are a pixel or more wider; nothing
    /// is drawn here that HelixToolkit does not draw.
    /// </summary>
    [Fact]
    public void OtherwiseTheLinesLookTheSame() => TestApp.OnUiThread(() =>
    {
        var curve = new Point3DCollection();
        for (int k = 0; k < 400; k++)
            foreach (int end in new[] { k, k + 1 })
                curve.Add(new Point3D(9 * Math.Cos(end / 60.0), 4 * Math.Sin(end / 41.0), Math.Sin(end / 13.0)));
        int lit = 0;
        foreach (var (points, camera, passes) in new[]
        {
            (Grid(), Camera(new Point3D(0, -300, 200), new Vector3D(0, 300, -200)), false), (Grid(), Camera(new Point3D(0, 0, 400), new Vector3D(0, 0.1, -400)), false),
            (curve, Camera(new Point3D(0, -11, 7.5), new Vector3D(0, 11, -7.5)), false), (curve, Camera(new Point3D(0, -30, 20), new Vector3D(0, 30, -20)), false),
            (Grid(), Camera(new Point3D(0, -11, 7.5), new Vector3D(0, 11, -7.5)), true), (Grid(), Camera(new Point3D(3, -2, 6), new Vector3D(-1, 1, -6)), true),
        })
            foreach (double thickness in new[] { 0.8, 1.6, 3 })
            {
                var theirs = Picture(new LinesVisual3D { Points = points, Thickness = thickness }, camera);
                var ours = Picture(new ThinLines { Points = points, Thickness = thickness }, camera);
                int bright = theirs.Count(b => b > 100), more = theirs.Zip(ours).Count(p => p.Second > p.First + 2), less = theirs.Zip(ours).Count(p => p.Second < p.First - 2);
                output.WriteLine($"from {camera.Position}, {thickness} wide: of {bright} values {less} less and {more} more");
                lit += bright;
                Assert.InRange(more, 0, passes ? bright / 5000 : 0);
                Assert.InRange(less, 0, passes ? bright / 40 : 0);
            }
        Assert.True(lit > 100_000);
    });

    /// <summary>
    /// The shapes are in the right place from anywhere, so they are kept while the camera hardly moves: that is what makes a slow move of the camera cheap.
    /// They are made again when it has moved or turned enough to matter for the nearest of them, and once it stands still.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheyAreKeptWhileTheCameraHardlyMoves(bool points) => TestApp.OnUiThread(() =>
    {
        ScreenSpaceVisual3D shapes = points ? new QuickPoints { Points = Grid(), Size = 3 } : new ThinLines { Points = Grid(), Thickness = 1 };
        var camera = Camera(new Point3D(0, -300, 200), new Vector3D(0, 300, -200));
        View(shapes, camera);
        var update = shapes.GetType().GetMethod("UpdateTransforms", BindingFlags.Instance | BindingFlags.NonPublic)!;
        bool MadeAgain() => (bool)update.Invoke(shapes, null)!;
        Assert.False(MadeAgain());
        for (int k = 0; k < 15; k++) // the nearest shape is 280 or so away
        {
            camera.Position += new Vector3D(0, -0.5, 0.3);
            Assert.False(MadeAgain());
        }
        Assert.False(MadeAgain()); // not yet still for long enough
        Thread.Sleep(120);
        Assert.True(MadeAgain());
        Assert.False(MadeAgain());
        camera.Position += new Vector3D(0, -16, 12);
        Assert.True(MadeAgain());
        camera.LookDirection = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), 1.5)).Transform(camera.LookDirection);
        Assert.True(MadeAgain());

        // Close to one of them, a much smaller move is enough.
        camera.Position = new Point3D(1, 0.02, 0.01);
        camera.LookDirection = new Vector3D(-1, 0, 0);
        Assert.True(MadeAgain());
        shapes.GetType().GetMethod("UpdateGeometry", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(shapes, null);
        camera.Position += new Vector3D(0.002, 0, 0);
        Assert.True(MadeAgain());
    });

    /// <summary>What is kept for a small move looks the same as if it had been made again, but for single pixels along the edges.</summary>
    [Fact]
    public void KeptShapesLookRight() => TestApp.OnUiThread(() =>
    {
        foreach (var start in new[] { Camera(new Point3D(0, -300, 200), new Vector3D(0, 300, -200)), Camera(new Point3D(0, -11, 7.5), new Vector3D(0, 11, -7.5)) })
        {
            var lines = new ThinLines { Points = Grid(), Thickness = 1.6, Color = Colors.Orange };
            var view = View(lines, start);
            start.Position += new Vector3D(0.015, -0.03, 0.015) * start.LookDirection.Length;
            byte[] Render()
            {
                var bitmap = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(view);
                var pixels = new byte[Width * Height * 4];
                bitmap.CopyPixels(pixels, Width * 4, 0);
                return pixels;
            }
            var kept = Render();
            lines.GetType().GetMethod("UpdateGeometry", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(lines, null);
            var made = Render();
            int bright = made.Count(b => b > 100), different = kept.Zip(made).Count(p => Math.Abs(p.First - p.Second) > 2);
            output.WriteLine($"{different} of {bright} values differ");
            Assert.True(different < bright / 20); // at the edges, where a line is a little wider or narrower
        }
    });

    /// <summary>Shapes out of view are left out, but not those that come into view before all are made again: none is missing at the edges.</summary>
    [Theory]
    [InlineData(1, 0)]
    [InlineData(-1, 0)]
    [InlineData(0, 1)]
    [InlineData(0, -1)]
    public void NoneIsMissingAtTheEdges(int right, int up) => TestApp.OnUiThread(() =>
    {
        var random = new Random(5);
        var points = new Point3DCollection(Enumerable.Range(0, 20_000).Select(_ =>
            new Point3D((random.NextDouble() - 0.5) * 14, 10 + random.NextDouble(), (random.NextDouble() - 0.5) * 10)));
        var camera = Camera(new Point3D(0, 0, 0), new Vector3D(0, 10, 0));
        foreach (var shapes in new ScreenSpaceVisual3D[] { new QuickPoints { Points = points, Size = 3 }, new ThinLines { Points = points, Thickness = 0.5 } })
        {
            if (shapes is ThinLines)
                shapes.Points = new Point3DCollection(points.SelectMany(p => new[] { p, p + new Vector3D(0.05, 0, 0.05) }));
            camera = Camera(new Point3D(0, 0, 0), new Vector3D(0, 10, 0));
            var view = View(shapes, camera);
            camera.Position += new Vector3D(right, 0, up) * 0.49;
            camera.LookDirection += new Vector3D(right, 0, up) * 0.165; // nearly a degree
            Assert.False((bool)shapes.GetType().GetMethod("UpdateTransforms", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(shapes, null)!);
            int Bright()
            {
                var bitmap = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(view);
                var pixels = new byte[Width * Height * 4];
                bitmap.CopyPixels(pixels, Width * 4, 0);
                return Enumerable.Range(0, Width * Height).Count(k => pixels[4 * k + 3] > 100 &&
                    (right > 0 ? k % Width > Width - 60 : right < 0 ? k % Width < 60 : up > 0 ? k / Width < 60 : k / Width > Height - 60));
            }
            int kept = Bright();
            shapes.GetType().GetMethod("UpdateGeometry", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(shapes, null);
            int made = Bright();
            output.WriteLine($"{shapes.GetType().Name}: {kept} pixels at that edge, {made} when made again");
            Assert.True(made > 500);
            Assert.InRange(kept, 0.95 * made, 1.1 * made);
        }
    });

    /// <summary>
    /// How many shapes are in view changes with every turn and zoom, over 100,000 with the largest catalog of asteroids. The lists of corners, which are
    /// kept to be used again, must stay few, and the shapes of no size that fill a mesh up must not be many.
    /// </summary>
    [Fact]
    public void ManyCountsLeaveFewListsOfCorners() => TestApp.OnUiThread(() =>
    {
        const int most = 60_000;
        var quads = new ScreenQuads();
        var mesh = new MeshGeometry3D();
        var p = new Point3D();
        for (int count = 1; count <= most; count += 199)
        {
            quads.Begin();
            for (int k = 0; k < count; k++) quads.Add(p, p, p, p);
            quads.Put(mesh);
            int made = mesh.Positions.Count / 4;
            Assert.Equal(6 * made, mesh.TriangleIndices.Count);
            Assert.InRange(made, count, Math.Max(count + 256, 1.25 * count + 1));
        }
        var (lists, shapes) = ScreenQuads.Kept;
        output.WriteLine($"{lists} lists kept, for {shapes} shapes, {shapes * 24 / 1e6:F1} MB");
        Assert.InRange(lists, 1, 45);
        Assert.InRange(shapes, 1, 8 * most);
    });

    /// <summary>The lines follow a change of the points and go away without any.</summary>
    [Fact]
    public void ThePointsCanChange() => TestApp.OnUiThread(() =>
    {
        var camera = Camera(new Point3D(0, -11, 7.5), new Vector3D(0, 11, -7.5));
        var lines = new ThinLines { Points = Grid(), Thickness = 1 };
        View(lines, camera);
        int many = MeshOf(lines)!.TriangleIndices.Count;
        lines.Points = [new Point3D(0, 0, 0), new Point3D(1, 0, 0)];
        Assert.InRange(MeshOf(lines)!.TriangleIndices.Count, 6, many - 1);
        Assert.InRange(Widest(lines, camera), 0.9, 1.1);
        lines.Points = [];
        Assert.Equal(0, MeshOf(lines)!.Positions?.Count ?? 0);
        lines.Points = Grid();
        Assert.Equal(many, MeshOf(lines)!.TriangleIndices.Count);
    });
}
