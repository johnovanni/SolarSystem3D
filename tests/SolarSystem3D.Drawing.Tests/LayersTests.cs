using AstroCore.Astronomy;
using SolarSystem3D.Core.Orbits;
using SolarSystem3D.Core.Rings;
using SolarSystem3D.Core.SmallWorlds;

namespace SolarSystem3D.Drawing.Tests;

public class LayersTests
{
    private const double AuKm = Drawn.AuKm;

    /// <summary>After a lost card the picture is the same without anything being set again.</summary>
    [Fact]
    public void ANewCardGetsAllThatWasSet()
    {
        var layers = new Layers();
        var orbit = Drawn.System.Asteroids.Select(a => a.Orbit).OfType<KeplerOrbit>().First(DotPainter.CanMove);
        var camera = new ViewCamera { DistanceKm = 6 * AuKm, Latitude = 40 };
        void Set()
        {
            layers.SetBalls([new Ball(Vector3d.Zero, 0.1 * AuKm, new(255, 220, 90), true, 9)]);
            layers.SetLine(1, [new(-AuKm, 0, 0), new(AuKm, 0, 0), new(AuKm, AuKm, 0)], new(0, 200, 0), 3);
            layers.SetLine(2, [new(0, 0, AuKm), new(0, AuKm, 0)], new(200, 0, 0), 2);
            layers.SetOrbits(3, [new OrbitDot(orbit)], new(0, 100, 250), 8);
            layers.SetPlaces(4, [new(0, 0, 0), new(0, 0.3 * AuKm, 0)], new(250, 100, 250), 6);
        }
        Picture Draw(GraphicsCard card)
        {
            using var target = new PictureTarget(card, 800, 600);
            using (var frame = new Frame(card, target, camera, Drawn.J2000)) layers.Draw(frame);
            return new(target.Read(), 800, 600);
        }
        Set(); // before there is a card
        Picture first, second;
        using (var card = GraphicsCard.Open())
        {
            layers.Open(card);
            layers.StyleLine(1, new(0, 90, 240), 5, 0.8, new(new(0.2 * AuKm, 0, 0), 0.3 * AuKm, 0.9 * AuKm));
            layers.PlaceLine(1, new(0, -0.5 * AuKm, 0));
            layers.RemoveLine(2);
            layers.StyleDots(4, new(250, 250, 250), 12);
            layers.PlaceDots(4, new(0.7 * AuKm, 0, 0));
            first = Draw(card);
            layers.Close();
        }
        using (var card = GraphicsCard.Open()) { layers.Open(card); second = Draw(card); layers.Close(); }
        Assert.True(first.Dots.Where((_, k) => k % 4 != 3).Count(d => d > 0) > 2000);
        Assert.Equal(first.Dots, second.Dots);
        Assert.Equal((2, 1), (layers.Dots.Count, layers.Lines.Count));
    }

    /// <summary>Saturn with its rings, and a comet with its shadows and its dust before them: the same picture after a lost card. What is nearer hides what is farther, whatever kind it is.</summary>
    [Fact]
    public void ANewCardGetsTheRingsAndTheShapesToo()
    {
        SmallWorldCatalog.TryGet("1000036", out var halley);
        var body = halley!.Shape!;
        var layers = new Layers();
        var camera = new ViewCamera { DistanceKm = 400_000, RadiusKm = 60_268, Longitude = 20, Latitude = 25 };
        camera.Resize(800, 600);
        var before = camera.EyeKm * 0.5;
        layers.SetLight(new Vector3d(1, 0.5, 0.2) * 1.4e9);
        layers.SetGlobes([new Globe(Vector3d.Zero, 60_268, 0.9, Matrix3d.Identity, new(200, 180, 120))]);
        layers.SetRings([new Rings(RingCatalog.For("699")!, Vector3d.Zero, 1, Matrix3d.Identity, 60_268, 0.9, Drawn.J2000)]);
        layers.SetShapes([new Shape(new(body.CornersKm, body.CornerNormals(), body.Triangles), before, 2000, Matrix3d.Identity, new(180, 180, 180)) { Dust = new(0.04, new(255, 255, 255)) }]);
        Picture Draw()
        {
            using var card = GraphicsCard.Open();
            layers.Open(card);
            using var target = new PictureTarget(card, 800, 600);
            using (var frame = new Frame(card, target, camera, Drawn.J2000)) layers.Draw(frame);
            layers.Close();
            return new(target.Read(), 800, 600);
        }
        var first = Draw();
        Assert.Equal(first.Dots, Draw().Dots);
        var shapes = layers.Shapes;
        layers.SetShapes([]);
        var ringsOnly = Draw();
        layers.SetRings([]);
        var globeOnly = Draw();
        int Differ(Picture a, Picture b) => Enumerable.Range(0, 800 * 600).Count(k => a.Dots[4 * k] != b.Dots[4 * k]);
        Assert.True(Differ(first, ringsOnly) > 10_000 && Differ(ringsOnly, globeOnly) > 10_000);
        // The rock is in the middle, before Saturn. Farther away than Saturn, nothing of it is seen there.
        layers.SetShapes([shapes[0] with { Km = before * -1, Dust = null }]);
        Assert.Equal(globeOnly.Color(400, 300, 0), Draw().Color(400, 300, 0));
        Assert.NotEqual(globeOnly.Color(400, 300, 0), first.Color(400, 300, 0));
    }

    /// <summary>With 200,000 asteroids every orbit would be under dots otherwise, also one that passes in front of them.</summary>
    [Theory]
    [InlineData(1, true), InlineData(-1, false)]
    public void ALineInFrontOfADotIsSeenAndOneBehindIsNot(int side, bool seen)
    {
        var layers = new Layers();
        var camera = new ViewCamera { DistanceKm = 6 * AuKm }; // on the side of +X
        layers.SetPlaces(1, [Vector3d.Zero], new(250, 0, 0), 20);
        layers.SetLine(2, [new(side * 0.1 * AuKm, -AuKm, 0), new(side * 0.1 * AuKm, AuKm, 0)], new(0, 0, 250), 3);
        using var card = GraphicsCard.Open();
        layers.Open(card);
        using var target = new PictureTarget(card, 401, 301);
        using (var frame = new Frame(card, target, camera, Drawn.J2000)) layers.Draw(frame);
        byte[] dots = target.Read();
        layers.Close();
        (byte Red, byte Blue) At(int x) => (dots[(150 * 401 + x) * 4], dots[(150 * 401 + x) * 4 + 2]);
        Assert.Equal(seen ? ((byte)0, (byte)250) : ((byte)250, (byte)0), At(200));
        Assert.Equal((0, 250), At(170)); // beside the dot
    }

    /// <summary>The globes come back by themselves, and it is said that their maps do not.</summary>
    [Fact]
    public void ANewCardGetsTheGlobesAndAsksForTheirMaps()
    {
        var layers = new Layers();
        var camera = new ViewCamera { DistanceKm = 5000, RadiusKm = 1000 };
        layers.SetLight(new(AuKm, 0, 0));
        layers.SetGlobes([new Globe(Vector3d.Zero, 1000, 1, Matrix3d.Identity, new(0, 0, 200)) { Map = 7, Night = 1 }]);
        layers.SetBalls([new Ball(new(0, 1500, 0), 200, new(200, 0, 0), false, 0)]); // lit by the same light
        var white = GlobeTests.Map(2048, (_, _) => true); // 11 MB: it needs three pictures
        (int Red, int Blue) Middle(Picture p) => (p.Color(400, 300, 0), p.Color(400, 300, 2));
        Assert.False(layers.SetMap(7, white));
        for (int round = 0; round < 2; round++)
        {
            using var card = GraphicsCard.Open();
            layers.Open(card);
            using var target = new PictureTarget(card, 800, 600);
            Picture Draw()
            {
                using (var frame = new Frame(card, target, camera, Drawn.J2000)) layers.Draw(frame);
                return new(target.Read(), 800, 600);
            }
            var before = Draw();
            Assert.Equal((0, 200), Middle(before));
            var ball = camera.Project(new(200, 1500, 0))!.Value;
            Assert.True(before.Color((int)ball.X, (int)ball.Y, 0) > 180);
            Assert.Equal(0, layers.MapWidth(7));
            Assert.True(layers.SetMap(7, white));
            Assert.Equal((0, 200), Middle(Draw())); // not all of it is there
            Assert.True(layers.MapsAreComing);
            for (int k = 0; k < 3; k++) Draw();
            Assert.Equal((false, 2048), (layers.MapsAreComing, layers.MapWidth(7)));
            Assert.Equal((255, 255), Middle(Draw()));
            layers.RemoveMap(7);
            Assert.Equal((0, 200), Middle(Draw()));
            card.ThrowIfRefused();
            layers.Close();
        }
    }
}
