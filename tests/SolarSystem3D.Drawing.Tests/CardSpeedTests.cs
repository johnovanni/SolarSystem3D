using System.Diagnostics;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Rings;
using SolarSystem3D.Core.SmallWorlds;
using Xunit.Abstractions;

namespace SolarSystem3D.Drawing.Tests;

/// <summary>How long the card needs for one picture of a kind. Runs alone (tools/Run-Tests.ps1).</summary>
public class CardSpeedTests(Drawn drawn, ITestOutputHelper output) : IClassFixture<Drawn>
{
    /// <summary>For 60 pictures a second there are 16 ms for each, with all else that is in it. The dust needs the most, as it fills the picture: 10 to 12 ms on the computer that it was made on.</summary>
    private const double RingsMs = 12, DustMs = 20;

    [Theory, InlineData("699", 60268, 0.902, 5.0, true), InlineData("699", 60268, 0.902, 5.0, false), InlineData("699", 60268, 0.902, 2.2, true), InlineData("699", 60268, 0.902, 2.2, false), InlineData("799", 25559, 0.977, 4.0, false), InlineData("899", 24764, 0.983, 4.0, false), InlineData("599", 71492, 0.935, 3.0, false)]
    public void RingsTakeAFewMilliseconds(string id, double km, double polar, double radii, bool sunMoves)
    {
        var camera = Drawn.Toward(new(0.2, 1, -0.5), km * radii, km);
        Time(k =>
        {
            drawn.Rings.Set([new(RingCatalog.For(id)!, Vector3d.Zero, 1, Matrix3d.Identity, km, polar, 2461390)], new Vector3d(1, 0.3, sunMoves ? 0.4 + 0.0004 * k : 0.4) * 1e9); // as at a month a second
            return drawn.Rings;
        }, camera, RingsMs, $"{id} from {radii} radii{(sunMoves ? ", the Sun moves" : "")}");
    }

    [Theory, InlineData("1000036", 4, true), InlineData("1000036", 1.2, true), InlineData("20000433", 1.5, false)]
    public void ShapesAndDustTakeAFewMilliseconds(string id, double radii, bool dust)
    {
        SmallWorldCatalog.TryGet(id, out var world);
        var body = world!.Shape!;
        var mesh = new ShapeMesh(body.CornersKm, body.CornerNormals(), body.Triangles);
        var camera = Drawn.Toward(new(0.2, 1, -0.5), body.GreatestRadiusKm * radii, body.GreatestRadiusKm);
        Time(k =>
        {
            drawn.Shapes.Set([new(mesh, Vector3d.Zero, 1, Matrix3d.Identity, new(176, 168, 158)) { Dust = dust ? new(0.04, new(255, 255, 255)) : null }], new Vector3d(1, 0.3, 0.4 + 0.001 * k) * 1e9);
            return drawn.Shapes;
        }, camera, dust ? DustMs : RingsMs, $"{id} from {radii} radii");
    }

    /// <summary>A globe that fills the picture, with eight bodies before the Sun, more than there ever are at once, and with the rings of Saturn.</summary>
    [Theory, InlineData(2.2, 0, false), InlineData(2.2, 8, false), InlineData(2.2, 8, true), InlineData(1.05, 8, true)]
    public void ShadowsOnAGlobeTakeAFewMilliseconds(double radii, int bodies, bool rings)
    {
        const double km = 60268;
        var sun = new Vector3d(1, 0.3, 0.4).Normalized() * 1.4e9;
        var camera = Drawn.Toward(-sun, km * radii, km);
        Time(k =>
        {
            var shades = Enumerable.Range(0, bodies).Select(b => new Shade(sun.Normalized() * (km * (3 + b)) + new Vector3d(0, 0, km * 0.2 * (b - 4) + k * 10), 2000, new(0, 0, 1), 1));
            var globe = new Globe(Vector3d.Zero, km, 0.902, Matrix3d.Identity, new(255, 255, 255));
            drawn.Globes.Set([globe with { Shading = new(km, sun, 695_700, [.. shades]) { Rings = rings ? new(RingCatalog.For("699")!, Vector3d.Zero, 1, Matrix3d.Identity, km, 0.902, 2461390) : null } }], sun);
            return drawn.Globes;
        }, camera, RingsMs, $"a globe from {radii} radii, {bodies} bodies before the Sun{(rings ? ", rings" : "")}");
    }

    private void Time(Func<int, IPainter> painter, ViewCamera camera, double most, string what)
    {
        double Run(int count, bool empty)
        {
            var watch = Stopwatch.StartNew();
            for (int k = 0; k < count; k++)
            {
                var p = painter(k);
                using var frame = new Frame(drawn.Card, drawn.Target, camera, 0);
                if (!empty) { p.Prepare(frame); p.Draw(frame); }
            }
            drawn.Card.Finish();
            return watch.Elapsed.TotalMilliseconds / count;
        }
        Run(10, false);
        double nothing = Run(30, true), all = Run(60, false);
        output.WriteLine($"{what}: {all - nothing:0.0} ms, and {nothing:0.0} ms for an empty picture");
        Assert.True(all - nothing < most, $"{what}: {all - nothing:0.0} ms, and {nothing:0.0} ms for an empty picture");
    }
}
