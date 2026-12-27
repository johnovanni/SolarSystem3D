using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using SolarSystem3D.App.Controllers;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.App.Tests;

/// <summary>A dashed path means "not tracked", so a solid stretch must not have gaps in it, also while the view moves.</summary>
public class PathGapTests(ITestOutputHelper output)
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic;

    private static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, Any)!.GetValue(o)!;

    private static bool UpdateTransforms(ScreenSpaceVisual3D v) => (bool)v.GetType().GetMethod("UpdateTransforms", Any)!.Invoke(v, null)!;
    private static void UpdateGeometry(ScreenSpaceVisual3D v) => v.GetType().GetMethod("UpdateGeometry", Any)!.Invoke(v, null);

    /// <summary>The longest part of a solid stretch of the line where nothing is drawn, in pixels, with only this line in the view, and how many pixels are drawn in all.</summary>
    private static (double Gap, int Drawn) LongestGap(ThinLines line, PerspectiveCamera camera, double width, double height, double scale)
    {
        var view = new Viewport3D { Camera = camera.Clone(), Width = width, Height = height };
        view.Children.Add(new ModelVisual3D { Content = new AmbientLight(Colors.White) });
        view.Children.Add(new ModelVisual3D { Content = line.Content });
        view.Measure(new Size(width, height));
        view.Arrange(new Rect(0, 0, width, height));
        int w = (int)(width * scale), h = (int)(height * scale);
        var bitmap = new RenderTargetBitmap(w, h, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bitmap.Render(view);
        var pixels = new byte[4 * w * h];
        bitmap.CopyPixels(pixels, 4 * w, 0);

        // Only across the line, so that a gap is not bridged from its ends.
        bool IsDrawn(double x, double y, double acrossX, double acrossY)
        {
            for (double o = -1.25; o <= 1.25; o += 0.25)
            {
                int column = (int)Math.Floor(x + o * acrossX), row = (int)Math.Floor(y + o * acrossY);
                if (column >= 0 && row >= 0 && column < w && row < h && pixels[4 * (row * w + column) + 3] > 60) return true;
            }
            return false;
        }

        var look = camera.LookDirection;
        look.Normalize();
        var right = Vector3D.CrossProduct(look, camera.UpDirection);
        right.Normalize();
        var up = Vector3D.CrossProduct(right, look);
        double focal = width / 2 / Math.Tan(camera.FieldOfView * Math.PI / 360) * scale, near = 2 * camera.NearPlaneDistance, gap = 0, longest = 0;
        Point3D? last = null;
        for (int k = 0; k + 1 < line.Points.Count; k += 2)
        {
            if (last != line.Points[k]) gap = 0; // after a dash
            last = line.Points[k + 1];
            Vector3D p = line.Points[k] - camera.Position, q = line.Points[k + 1] - camera.Position;
            double wp = Vector3D.DotProduct(p, look), wq = Vector3D.DotProduct(q, look);
            if (wp < near || wq < near)
            {
                gap = 0;
                continue;
            }
            double x0 = w / 2.0 + focal * Vector3D.DotProduct(p, right) / wp, y0 = h / 2.0 - focal * Vector3D.DotProduct(p, up) / wp;
            double x1 = w / 2.0 + focal * Vector3D.DotProduct(q, right) / wq, y1 = h / 2.0 - focal * Vector3D.DotProduct(q, up) / wq;
            double length = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
            if (length == 0 || length > 50_000) continue;
            double alongX = (x1 - x0) / length, alongY = (y1 - y0) / length, step = length / Math.Ceiling(length / 0.25);
            for (double s = step / 2; s < length; s += step)
            {
                double x = x0 + alongX * s, y = y0 + alongY * s;
                if (x < 3 || y < 3 || x > w - 3 || y > h - 3 || IsDrawn(x, y, -alongY, alongX)) gap = 0;
                else longest = Math.Max(longest, gap += step);
            }
        }
        return (longest, Enumerable.Range(0, w * h).Count(k => pixels[4 * k + 3] > 0));
    }

    /// <summary>
    /// After Triton the camera is 10,000 km from the craft and the start of the path 60 million km away. WPF cannot tell the depth of something that much
    /// farther from the end of the world, and left out bits of the line.
    /// </summary>
    [Fact]
    public void TheSolidPathHasNoGapsWhileTheViewMoves() => TestWindow.Run(() =>
    {
        using var w = new TestWindow().Load();
        var mission = NumberedMissions.Numbered(1);
        var triton = mission.Events.Single(e => e.Name == "Triton");
        w.Vm.Missions.StartCommand.Execute(mission);
        w.Vm.Missions.GoToEventCommand.Execute(triton);
        w.Vm.Clock.IsRunning = false;
        w.Vm.Clock.Utc = triton.Utc.AddMinutes(5);
        w.Seconds(2);
        var renderer = Field<MissionRenderer>(Field<SceneRenderer>(w.Controller, "_renderer"), "_mission");
        ThinLines[] parts = Field<ThinLines[]>(renderer, "_lines")[..2]; // behind the craft and ahead of it
        w.Vm.Clock.IsRunning = true;
        double longest = 0;
        int views = 0;
        // This failed once in 52 runs, on 2026-12-22, with six test processes at once and a gap as long as the whole line. If it does again, this tells a line that is missing from a picture that WPF left empty.
        string where = "";
        for (int k = 0; w.Vm.Clock.Utc < triton.Utc.AddMinutes(60); k++)
        {
            w.Controller.Frame(w.Now(1 / 75.0));
            foreach (var part in parts)
                if (UpdateTransforms(part)) UpdateGeometry(part); // as HelixToolkit does in every frame
            if (k % 6 != 0) continue;
            views++;
            foreach (var part in parts)
                foreach (double scale in new[] { 1, 1.25 })
                {
                    (double Gap, int Drawn) Look() => LongestGap(part, (PerspectiveCamera)w.Viewport.Camera!, w.Viewport.ActualWidth, w.Viewport.ActualHeight, scale);
                    var seen = Look();
                    if (seen.Gap >= 1.2 && where == "")
                        where = $" in frame {k}, line {Array.IndexOf(parts, part)}, scale {scale}, with {seen.Drawn} pixels drawn; a second picture has {Look()}";
                    longest = Math.Max(longest, seen.Gap);
                }
        }
        output.WriteLine($"{views} views, the longest gap is {longest:F1} pixels");
        Assert.True(views > 30);
        Assert.True(longest < 1.2, $"a gap of {longest:F1} pixels{where}");
    });

    /// <summary>
    /// Far parts of a line are drawn nearer, in the same place on the screen. But not nearer than what the line can go behind, and not at all if that is not known.
    /// </summary>
    [Theory]
    [InlineData(double.PositiveInfinity, 5_000)]
    [InlineData(100, 1_000)]
    [InlineData(3_000, 3_000)]
    public void FarPartsAreDrawnNearerInTheSamePlace(double clearFrom, double farthest) => TestApp.OnUiThread(() =>
    {
        var camera = new PerspectiveCamera(new Point3D(1, 2, 3), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), 45) { NearPlaneDistance = 1e-3, FarPlaneDistance = double.PositiveInfinity };
        var points = new Point3DCollection { new(1, 2.1, 2), new(60, 2, -497), new(60, 2, -497), new(-1500, 900, -4997) };
        ThinLines Make(double from)
        {
            var lines = new ThinLines { Points = points, Thickness = 2, ClearFrom = from };
            var view = new Viewport3D { Camera = camera, Width = 900, Height = 600 };
            view.Children.Add(lines);
            view.Measure(new Size(900, 600));
            view.Arrange(new Rect(0, 0, 900, 600));
            UpdateTransforms(lines);
            UpdateGeometry(lines);
            return lines;
        }
        static Point3DCollection Corners(ThinLines lines) => ((MeshGeometry3D)((GeometryModel3D)lines.Content).Geometry).Positions;
        var (plain, made) = (Corners(Make(double.PositiveInfinity)), Corners(Make(clearFrom)));
        double most = 0;
        for (int k = 0; k < 8; k++)
        {
            Vector3D a = plain[k] - camera.Position, b = made[k] - camera.Position;
            most = Math.Max(most, -b.Z);
            Assert.Equal(a.X / a.Z, b.X / b.Z, 1e-9);
            Assert.Equal(a.Y / a.Z, b.Y / b.Z, 1e-9);
            if (-a.Z < farthest) Assert.Equal(a.Z, b.Z, 1e-9);
        }
        Assert.Equal(farthest, most, 1);
    });
}
