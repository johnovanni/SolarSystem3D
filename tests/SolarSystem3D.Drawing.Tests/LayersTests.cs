using AstroCore.Astronomy;
using SolarSystem3D.Core.Orbits;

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
            layers.StyleLine(1, new(0, 90, 240), 5);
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
}
