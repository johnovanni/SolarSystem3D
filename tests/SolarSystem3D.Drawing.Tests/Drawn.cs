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

    public Drawn()
    {
        Target = new(Card, Width, Height);
        (Dots, Lines, Balls) = (new(Card), new(Card), new(Card));
    }

    public Picture Draw(ViewCamera camera, double jd, params IPainter[] painters)
    {
        using (var frame = new Frame(Card, Target, camera, jd)) foreach (var p in painters) p.Draw(frame);
        return new(Target.Read(), Width, Height);
    }

    public void Dispose()
    {
        Dots.Dispose();
        Lines.Dispose();
        Balls.Dispose();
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
