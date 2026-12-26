using System.Diagnostics;
using AstroCore.Astronomy;
using SolarSystem3D.Core.SmallWorlds;
using Xunit.Abstractions;

namespace SolarSystem3D.Drawing.Tests;

/// <summary>Takes about a minute and measures the memory of the whole process, so tools/Run-Tests.ps1 runs it as a part of its own.</summary>
public class CardMemoryTests(ITestOutputHelper output)
{
    [Fact]
    public void OpeningAndClosingDoesNotFillTheMemory()
    {
        long after20 = 0;
        for (int k = 1; k <= 200; k++)
        {
            using (var card = GraphicsCard.Open())
            using (var target = new PictureTarget(card, 200, 200))
            {
                new Frame(card, target, new ViewCamera(), 0).Dispose();
                target.Read();
            }
            if (k == 20) after20 = Memory();
        }
        long grown = (Memory() - after20) / (1 << 20);
        Assert.True(grown < 20, $"{grown} MB more");
    }

    /// <summary>All small worlds one after another, thirty times round, with the Sun from another side each time. The card keeps each shape, and nothing else.</summary>
    [Fact]
    public async Task VisitingTheSmallWorldsDoesNotFillTheMemory()
    {
        await SmallWorldCatalog.PrepareShapes();
        var shapes = SmallWorldCatalog.All.Where(w => w.Shape is not null).Select(w => new ShapeMesh(w.Shape!.CornersKm, w.Shape.CornerNormals(), w.Shape.Triangles)).ToArray();
        Assert.True(shapes.Length > 10);
        using var card = GraphicsCard.Open();
        var layers = new Layers();
        layers.Open(card);
        using var target = new PictureTarget(card, 1200, 800);
        var camera = new ViewCamera { DistanceKm = 40, RadiusKm = 10 };
        camera.Resize(1200, 800);
        long before = Memory(), afterFive = 0;
        for (int round = 1; round <= 30; round++)
        {
            for (int k = 0; k < shapes.Length * 5; k++)
            {
                layers.SetLight(new Vector3d(Math.Cos(round * 60 + k), Math.Sin(round * 60 + k), 0.2) * 1e8);
                layers.SetShapes([new Shape(shapes[k / 5], Vector3d.Zero, 10, Matrix3d.Identity, new(150, 150, 150)) { Dust = new(0.04, new(255, 255, 255)) }]);
                using (var frame = new Frame(card, target, camera, Drawn.J2000)) layers.Draw(frame);
                target.Read(); // waits for the card, as the app does; pictures that pile up take memory too
            }
            if (round == 5) afterFive = Memory();
        }
        long grown = (Memory() - afterFive) / (1 << 20);
        output.WriteLine($"{shapes.Length} shapes: {(afterFive - before) / (1 << 20)} MB after five rounds, {grown} MB more after 25 others");
        layers.Close();
        Assert.True(grown < 40, $"{grown} MB more");
    }

    private static long Memory()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        using var me = Process.GetCurrentProcess();
        return me.PrivateMemorySize64;
    }
}
