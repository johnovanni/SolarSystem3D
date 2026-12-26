using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Data;

namespace SolarSystem3D.Drawing.Tests;

/// <summary>A card with a picture of the owner's window size, and ways to measure what is drawn.</summary>
public sealed class Drawn : IDisposable
{
    public const int Width = 1920, Height = 1009;
    public const double AuKm = 149_597_870.7, J2000 = 2451545.0;

    public GraphicsCard Card { get; } = GraphicsCard.Open();
    public PictureTarget Target { get; }
    public DotPainter Dots { get; }
    public LinePainter Lines { get; }
    public BallPainter Balls { get; }
    public GlobePainter Globes { get; }
    public RingPainter Rings { get; }
    public ShapePainter Shapes { get; }

    public Drawn()
    {
        Target = new(Card, Width, Height);
        (Dots, Lines, Balls, Globes, Rings) = (new(Card), new(Card), new(Card), new(Card), new(Card));
        Shapes = new(Card, Globes);
    }

    public Picture Draw(ViewCamera camera, double jd, params IPainter[] painters)
    {
        using (var frame = new Frame(Card, Target, camera, jd))
        {
            foreach (var p in painters) p.Prepare(frame);
            foreach (var p in painters) p.Draw(frame);
        }
        return new(Target.Read(), Width, Height);
    }

    public void Dispose()
    {
        Dots.Dispose();
        Lines.Dispose();
        Balls.Dispose();
        Shapes.Dispose();
        Globes.Dispose();
        Rings.Dispose();
        Target.Dispose();
        Card.Dispose();
    }

    private static readonly Lazy<SolarSystem> Catalog = new(() => new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _));
    /// <summary>The built-in catalog. Do not move its bodies: ask them for their place on a date.</summary>
    public static SolarSystem System => Catalog.Value;

    /// <summary>A camera over a body or a place, on the side that is opposite to a target, so that the target is behind the middle and in view.</summary>
    public static ViewCamera Toward(Vector3d targetKm, double distanceKm, double radiusKm)
    {
        var way = -targetKm.Normalized();
        var camera = new ViewCamera { RadiusKm = radiusKm, DistanceKm = distanceKm, Longitude = Math.Atan2(way.Y, way.X) * 180 / Math.PI, Latitude = Math.Asin(way.Z) * 180 / Math.PI };
        camera.Resize(Width, Height);
        return camera;
    }
}

public sealed record Picture(byte[] Dots, int Width, int Height)
{
    public double Light(int x, int y) => (uint)x < Width && (uint)y < Height ? (Dots[(y * Width + x) * 4] + Dots[(y * Width + x) * 4 + 1] + Dots[(y * Width + x) * 4 + 2]) / 765.0 : 0;

    /// <summary>The light at a place between the middles of four dots.</summary>
    public double Between(double x, double y)
    {
        (x, y) = (x - 0.5, y - 0.5);
        int u = (int)Math.Floor(x), v = (int)Math.Floor(y);
        double a = x - u, b = y - v;
        return (Light(u, v) * (1 - a) + Light(u + 1, v) * a) * (1 - b) + (Light(u, v + 1) * (1 - a) + Light(u + 1, v + 1) * a) * b;
    }

    /// <summary>The edges of what is drawn, in dots, to a part of one: how much of the last dot is covered counts.</summary>
    public (double Left, double Top, double Right, double Bottom) Edges()
    {
        var columns = Enumerable.Range(0, Width).Select(x => Enumerable.Range(0, Height).Max(y => Light(x, y))).ToArray();
        var rows = Enumerable.Range(0, Height).Select(y => Enumerable.Range(0, Width).Max(x => Light(x, y))).ToArray();
        int l = Array.FindIndex(columns, v => v > 0.1), r = Array.FindLastIndex(columns, v => v > 0.1), t = Array.FindIndex(rows, v => v > 0.1), b = Array.FindLastIndex(rows, v => v > 0.1);
        return (l + 1 - columns[l], t + 1 - rows[t], r + columns[r], b + rows[b]);
    }

    /// <summary>One color of a dot, from 0 to 255: 0 for red, 1 for green and 2 for blue.</summary>
    public int Color(int x, int y, int which) => (uint)x < Width && (uint)y < Height ? Dots[(y * Width + x) * 4 + which] : 0;

    /// <summary>The middle of all light in a part of the picture, and how much light there is.</summary>
    public (double X, double Y, double Light) Middle(double x, double y, int half = 60)
    {
        double sx = 0, sy = 0, sum = 0;
        for (int v = Math.Max(0, (int)y - half); v < Math.Min(Height, (int)y + half); v++)
            for (int u = Math.Max(0, (int)x - half); u < Math.Min(Width, (int)x + half); u++)
            {
                double l = Light(u, v);
                (sx, sy, sum) = (sx + l * (u + 0.5), sy + l * (v + 0.5), sum + l);
            }
        return (sx / sum, sy / sum, sum);
    }
}
