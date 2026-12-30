using System.Diagnostics;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Rings;
using SolarSystem3D.Core.SmallWorlds;
using SolarSystem3D.Core.Sun;
using Xunit.Abstractions;

namespace SolarSystem3D.Drawing.Tests;

/// <summary>
/// The same picture drawn again and again is the same. On some cards a shader gives a few dots wrong now and then, which flash on the screen though every single picture that is looked at seems right: in 2.0.0 one picture of
/// the Earth in fifteen had some at the rim of its air.
/// </summary>
public class SteadyTests(Drawn drawn, ITestOutputHelper output) : IClassFixture<Drawn>
{
    private const double R = 6378.1366;
    private static readonly double Seconds = double.TryParse(Environment.GetEnvironmentVariable("STEADY_SECONDS"), out double s) ? s : 3;

    /// <summary>From outside in both ways that the fault was found, and from inside the air: over the ground, to the horizon and up.</summary>
    [Theory, InlineData(3.2, 70, 0), InlineData(3.2, 43, 0), InlineData(1.05, 60, 60), InlineData(1.004, 60, 80), InlineData(1.0002, 88, 95)]
    public void TheAirOfTheEarth(double radii, double sunAt, int lookUp)
    {
        var camera = new ViewCamera { RadiusKm = R, DistanceKm = R * radii, Longitude = 40, Latitude = 0 };
        camera.Resize(Drawn.Width, Drawn.Height);
        var sun = (camera.EyeKm.Normalized() * Math.Cos(sunAt * Math.PI / 180) + camera.Right.Normalized() * Math.Sin(sunAt * Math.PI / 180)) * Drawn.AuKm;
        for (int k = 0; k < lookUp; k++) camera.LookRound(0, 1);
        Same(() =>
        {
            drawn.Globes.Set([new Globe(Vector3d.Zero, R, 0.99664719, Matrix3d.Identity, new(60, 90, 120)) { Air = 1 }], sun);
            return [drawn.Globes, drawn.Globes.Air];
        }, camera);
    }

    /// <summary>
    /// The view that showed the fault: the Earth as it stood at a time, from so many degrees beside the Sun. With an Earth that stands upright, as above, it never came.
    /// </summary>
    [Theory, InlineData("2025-06-10 03:00", 3.2, 70), InlineData("2024-04-08 18:17", 3.2, 10), InlineData("2026-12-15 18:30", 6, 120), InlineData("2025-06-10 03:00", 1.004, 70)]
    public void TheEarthAsItStands(string utc, double radii, double aside)
    {
        var date = DateTime.SpecifyKind(DateTime.Parse(utc, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc);
        var sun = Drawn.System.Find("Earth")!.PositionAt(AstroTime.ToJulianDayTT(date)) * -Drawn.AuKm;
        GlobeCatalog.TryGet("399", out var spec);
        var turn = spec!.Rotation.BodyFixedToEcliptic(date);
        var camera = new ViewCamera { RadiusKm = R, DistanceKm = R * radii, Longitude = Math.Atan2(sun.Y, sun.X) * 180 / Math.PI + aside, Latitude = Math.Asin(sun.Normalized().Z) * 180 / Math.PI };
        camera.Resize(Drawn.Width, Drawn.Height);
        if (radii < 1.02) for (int k = 0; k < 80; k++) camera.LookRound(0, 1);
        Same(() =>
        {
            drawn.Globes.Set([new Globe(Vector3d.Zero, spec.EquatorialKm, spec.PolarRatio, turn, new(255, 255, 255)) { Air = 1 }], sun);
            return [drawn.Globes, drawn.Globes.Air];
        }, camera);
    }

    /// <summary>A globe under eight bodies and the rings of Saturn.</summary>
    [Fact]
    public void ShadowsAndRings()
    {
        const double km = 60268;
        var sun = new Vector3d(1, 0.3, 0.4).Normalized() * 1.4e9;
        var rings = new Rings(RingCatalog.For("699")!, Vector3d.Zero, 1, Matrix3d.Identity, km, 0.902, 2461390);
        var shades = Enumerable.Range(0, 8).Select(b => new Shade(sun.Normalized() * (km * (3 + b)) + new Vector3d(0, 0, km * 0.2 * (b - 4)), 2000, new(0, 0, 1), 1)).ToList();
        Same(() =>
        {
            drawn.Globes.Set([new Globe(Vector3d.Zero, km, 0.902, Matrix3d.Identity, new(200, 180, 150)) { Shading = new(km, sun, 695_700, shades) { Rings = rings } }], sun);
            drawn.Rings.Set([rings], sun);
            return [drawn.Globes, drawn.Rings];
        }, Drawn.Toward(-sun + new Vector3d(0, 3e8, 0), km * 3, km));
    }

    /// <summary>Halley with its dust.</summary>
    [Fact]
    public void AShapeWithDust()
    {
        SmallWorldCatalog.TryGet("1000036", out var world);
        var body = world!.Shape!;
        var mesh = new ShapeMesh(body.CornersKm, body.CornerNormals(), body.Triangles);
        Same(() =>
        {
            drawn.Shapes.Set([new(mesh, Vector3d.Zero, 1, Matrix3d.Identity, new(176, 168, 158)) { Dust = new(0.04, new(255, 255, 255)) }], new Vector3d(1, 0.3, 0.4) * 1e9);
            return [drawn.Shapes];
        }, Drawn.Toward(new(0.2, 1, -0.5), body.GreatestRadiusKm * 3, body.GreatestRadiusKm));
    }

    private void Same(Func<IPainter[]> what, ViewCamera camera)
    {
        byte[]? first = null;
        int all = 0, one = 0, worse = 0, most = 0;
        for (var watch = Stopwatch.StartNew(); watch.Elapsed.TotalSeconds < Seconds; all++)
        {
            var dots = drawn.Draw(camera, 0, what()).Dots;
            first ??= dots;
            if (dots.AsSpan().SequenceEqual(first)) continue;
            int off = 0;
            for (int k = 0; k < dots.Length; k++) off = Math.Max(off, Math.Abs(dots[k] - first[k]));
            most = Math.Max(most, off);
            if (off == 1) one++; else worse++;
        }
        drawn.Card.ThrowIfRefused();
        string found = $"{all} pictures: {one} with a dot one step of 255 off, {worse} with more, at most {most}";
        output.WriteLine(found);
        Assert.True(worse == 0, found);
    }
}
