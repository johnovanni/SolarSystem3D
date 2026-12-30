using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Desktop.Scene;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Tests;

public class GlobeMapsTests
{
    private static GlobeSpec Spec(string id) => GlobeCatalog.All.Single(g => g.BodyId == id);

    public static IEnumerable<object[]> Files() => GlobeCatalog.All.Where(g => g.MapFile is not null).Select(g => new object[] { g.MapFile! });

    [Theory, MemberData(nameof(Files))]
    public void EveryMapCanBeReadInBothSizes(string file) => Screen.Run(() =>
    {
        var large = GlobeMaps.Read(file, GlobeMaps.FullWidth);
        var small = GlobeMaps.Read(file, GlobeThresholds.PreviewWidth);
        Assert.Equal((4096, 2048, 1024, 512), (large.Width, large.Height, small.Width, small.Height));
        // Both show the same: about the same color on average. The large map is averaged as light, the small one as numbers: on the speckled ice of Enceladus that makes 3.2.
        double Mean(byte[] p, int c) { double sum = 0; for (int k = c; k < p.Length; k += 4) sum += p[k]; return sum / (p.Length / 4); }
        for (int c = 0; c < 3; c++) Assert.Equal(Mean(large.Levels[2], c), Mean(small.Levels[0], c), 4.0);
    });

    [Fact]
    public void RedIsRedAndNorthIsUp() => Screen.Run(() =>
    {
        var mars = GlobeMaps.Read("mars.jpg", 1024).Levels[0];
        long blue = 0, red = 0;
        for (int k = 0; k < mars.Length; k += 4) (blue, red) = (blue + mars[k], red + mars[k + 2]);
        Assert.True(red > 1.2 * blue);
        var earth = GlobeMaps.Read("earth.jpg", 1024).Levels[0];
        int At(double lat, double lon, int c) => earth[4 * ((int)((90 - lat) / 180 * 512) * 1024 + (int)((lon + 180) / 360 * 1024)) + c];
        Assert.True(At(23, 10, 2) > 150 && At(23, 10, 2) > At(23, 10, 0) + 40, "the Sahara"); // yellow and light
        Assert.True(At(-23, 10, 2) < 40, "the sea west of Namibia");
        Assert.True(At(20, -140, 2) < 40, "the Pacific");
    });

    // ------------------------------------------------------------------ which map when

    /// <summary>Maps of one color that are there at once, and what was asked for.</summary>
    private sealed class Shelf : IDisposable
    {
        public readonly List<string> Asked = [];
        public readonly Layers Layers = new();
        public readonly GlobeMaps Maps;
        public GraphicsCard Card = GraphicsCard.Open();
        private readonly PictureTarget _target;

        public Shelf(Func<string, bool>? isBroken = null)
        {
            Maps = new(Layers, (file, width) =>
            {
                lock (Asked) Asked.Add($"{file} {width}");
                if (isBroken?.Invoke(file) == true) throw new IOException("broken");
                return MapPicture.FromBgra([.. Enumerable.Repeat((byte)200, 4 * width)], width, 1);
            });
            Layers.Open(Card);
            _target = new(Card, 64, 64);
        }

        /// <summary>Some pictures in which these are wanted.</summary>
        public void Show(params (string Id, double Dots)[] wanted)
        {
            var end = DateTime.UtcNow.AddSeconds(10);
            do
            {
                Maps.Begin();
                foreach (var (id, dots) in wanted) Maps.Want(Spec(id), dots);
                using (var frame = new Frame(Card, _target, new ViewCamera(), 0)) Layers.Draw(frame);
                Assert.True(DateTime.UtcNow < end, "waited too long");
                Thread.Sleep(1);
            } while (!Maps.IsIdle);
        }

        public int Width(string id) => Layers.MapWidth(GlobeMaps.NumberOf(Spec(id)));
        public void Dispose() { Layers.Close(); _target.Dispose(); Card.Dispose(); }
    }

    [Fact]
    public void ASmallMapComesFirstAndTheLargeOneWhenTheGlobeIsLarge()
    {
        using var shelf = new Shelf();
        shelf.Show(("499", 23));
        Assert.Empty(shelf.Asked);
        shelf.Show(("499", 24));
        Assert.Equal(1024, shelf.Width("499"));
        shelf.Show(("499", 399));
        Assert.Equal(["mars.jpg 1024"], shelf.Asked);
        shelf.Show(("499", 400));
        Assert.Equal(4096, shelf.Width("499"));
        shelf.Show(("499", 30));
        Assert.Equal(4096, shelf.Width("499")); // it stays
        Assert.Equal(["mars.jpg 1024", "mars.jpg 4096"], shelf.Asked);
        shelf.Show(("10", 1000)); // the Sun has no file
        Assert.Equal(2, shelf.Asked.Count);
    }

    [Fact]
    public void AMapThatCannotBeReadIsAskedForOnce()
    {
        using var shelf = new Shelf(isBroken: f => f == "mars.jpg");
        for (int k = 0; k < 3; k++) shelf.Show(("499", 500), ("301", 100));
        Assert.Equal((0, 1024), (shelf.Width("499"), shelf.Width("301")));
        Assert.Equal(["mars.jpg 4096", "moon.jpg 1024"], shelf.Asked.Order());
    }

    [Fact]
    public void TheNinthLargeMapTakesThePlaceOfTheOneNotSeenForTheLongestTime()
    {
        using var shelf = new Shelf();
        string[] ids = ["399", "301", "499", "199", "599", "699", "799", "899", "999"];
        foreach (string id in ids[..8]) shelf.Show((id, 500));
        shelf.Show(("399", 100)); // seen again
        shelf.Show((ids[8], 500));
        Assert.Equal(4096, shelf.Width("999"));
        Assert.Equal(1024, shelf.Width("301")); // a small one stays, so that it is not plain when one comes back
        Assert.All(ids.Where(i => i is not "301"), i => Assert.Equal(4096, shelf.Width(i)));
        shelf.Show(("301", 500));
        Assert.Equal((4096, 1024), (shelf.Width("301"), shelf.Width("499")));
    }

    /// <summary>With "Body size" 1000 many globes are large at once: they do not push one another out for ever.</summary>
    [Fact]
    public void ManyLargeGlobesAtOnceComeToRest()
    {
        using var shelf = new Shelf();
        var all = GlobeCatalog.All.Where(g => g.MapFile is not null).Select(g => (g.BodyId, 2000.0)).ToArray();
        shelf.Show(all);
        int asked = shelf.Asked.Count;
        for (int k = 0; k < 5; k++) shelf.Show(all);
        Assert.Equal(asked, shelf.Asked.Count);
        Assert.Equal(GlobeMaps.MostLarge, all.Count(g => shelf.Width(g.BodyId) == 4096));
        Assert.All(all, g => Assert.True(shelf.Width(g.BodyId) >= 1024));
    }

    [Fact]
    public void ANewCardGetsTheMapsAgain()
    {
        using var shelf = new Shelf();
        shelf.Show(("499", 500), ("301", 100));
        shelf.Layers.Close();
        shelf.Layers.Open(shelf.Card);
        Assert.Equal(0, shelf.Width("499"));
        shelf.Show(("499", 500));
        Assert.Equal((4096, 1024), (shelf.Width("499"), shelf.Width("301")));
    }

    [Fact]
    public void ACardThatGoesWhileAMapIsOnItsWay()
    {
        using var shelf = new Shelf();
        shelf.Maps.Begin();
        shelf.Maps.Want(Spec("499"), 500);
        shelf.Layers.Close();
        shelf.Layers.Open(shelf.Card);
        shelf.Show(("499", 500));
        Assert.Equal(4096, shelf.Width("499"));
        Assert.True(shelf.Maps.IsIdle);
    }

    // ------------------------------------------------------------------ in the scene

    private static Globe? GlobeOf(SceneContent scene, string name) => scene.Globes.Where(g => g.Body.Name == name).Select(g => g.Globe).SingleOrDefault();

    [Fact]
    public void ABodyBecomesAGlobeWhenItOutgrowsItsDot()
    {
        var (system, scene, _) = SceneContentTests.Load();
        var mars = system.Find("Mars")!;
        double AuFor(double dots) { SceneContentTests.LookAt(scene, mars, 0.01); return 0.01 * scene.Camera.DotsAcross(2 * Spec("499").EquatorialKm, Vector3d.Zero) / dots; }
        SceneContentTests.LookAt(scene, mars, AuFor(11));
        scene.Update(SceneContentTests.Date);
        Assert.Null(GlobeOf(scene, "Mars"));
        Assert.Contains(scene.Layers.Balls, b => b.Km == Vector3d.Zero);
        SceneContentTests.LookAt(scene, mars, AuFor(18)); // twice its dot of 6 is 12: half way to 24
        scene.Update(SceneContentTests.Date);
        Assert.Equal(0.5, GlobeOf(scene, "Mars")!.MapPart, 0.01);
        Assert.DoesNotContain(scene.Layers.Balls, b => b.Km == Vector3d.Zero);
        Assert.Contains(scene.Balls, b => b.Body == mars); // for clicks, and what it hides
        Assert.Single(scene.Layers.Globes);
        SceneContentTests.LookAt(scene, mars, AuFor(300));
        scene.Update(SceneContentTests.Date);
        var globe = GlobeOf(scene, "Mars")!;
        Assert.Equal((1, 3396.19, 0.2, false), (globe.MapPart, globe.RadiusKm, globe.Night, globe.Glows));
        Assert.Equal(Spec("499").PolarRatio, globe.PolarRatio);
        Assert.Equal(0, globe.Air);
    }

    [Fact]
    public void AGlobeIsTurnedAsOnItsDate()
    {
        var (system, scene, _) = SceneContentTests.Load();
        var utc = new DateTime(2026, 12, 26, 14, 20, 30, DateTimeKind.Utc);
        SceneContentTests.LookAt(scene, system.Find("Earth")!, 2e-4);
        foreach (var date in new[] { utc, utc.AddHours(5), new DateTime(1969, 7, 20, 20, 17, 40, DateTimeKind.Utc), new DateTime(1816, 6, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2090, 1, 1, 0, 0, 0, DateTimeKind.Utc) })
        {
            scene.Update(AstroTime.ToJulianDayTT(date));
            Assert.Equal(date, scene.Utc, TimeSpan.FromMilliseconds(1));
            Matrix3d want = Spec("399").Rotation.BodyFixedToEcliptic(date), is_ = GlobeOf(scene, "Earth")!.Turn;
            foreach (var axis in new Vector3d[] { new(1, 0, 0), new(0, 0, 1) }) Assert.InRange((want * axis - is_ * axis).Length, 0, 1e-6);
            Assert.Equal(1, GlobeOf(scene, "Earth")!.Air);
        }
    }

    [Theory]
    [InlineData("Venus", 0.32), InlineData("Titan", 0.2)]
    public void WorldsUnderCloudShowTheirGroundOnlyWithNames(string name, double night)
    {
        var (system, scene, options) = SceneContentTests.Load();
        SceneContentTests.LookAt(scene, system.Find(name)!, 2e-4);
        scene.Update(SceneContentTests.Date);
        Assert.Equal((null, 0.2), (GlobeOf(scene, name)!.Map, GlobeOf(scene, name)!.Night));
        options.LabelFeatures = true;
        scene.Update(SceneContentTests.Date);
        Assert.Equal((GlobeMaps.NumberOf(GlobeCatalog.All.Single(g => g.Name == name)), night), (GlobeOf(scene, name)!.Map, Math.Round(GlobeOf(scene, name)!.Night, 9)));
    }

    [Fact]
    public void TheDayNightLineIsThereFromSixtyPixelsOnButNotOnTheSun()
    {
        var (system, scene, _) = SceneContentTests.Load();
        scene.DotsPerPixel = 1.5;
        var moon = system.Find("Moon")!;
        SceneContentTests.LookAt(scene, moon, 1e-3);
        double au = 1e-3 * scene.PixelsAcross(2 * moon.RadiusKm, Vector3d.Zero);
        SceneContentTests.LookAt(scene, moon, au / 59);
        scene.Update(SceneContentTests.Date);
        Assert.Equal(0, GlobeOf(scene, "Moon")!.LineWidth);
        SceneContentTests.LookAt(scene, moon, au / 61);
        scene.Update(SceneContentTests.Date);
        Assert.Equal(1.8, GlobeOf(scene, "Moon")!.LineWidth, 9);
        SceneContentTests.LookAt(scene, system.Sun, 0.05);
        scene.Update(SceneContentTests.Date);
        Assert.Equal((0, true), (GlobeOf(scene, "Sun")!.LineWidth, GlobeOf(scene, "Sun")!.Glows));
    }

    [Fact]
    public void AnAsteroidWithTheNumberOfAWorldIsNoGlobe()
    {
        var (system, scene, _) = SceneContentTests.Load();
        foreach (var body in system.Asteroids.Where(a => GlobeCatalog.TryGet(a.Id, out _)).Take(3)) // (10) Hygiea is not the Sun
        {
            SceneContentTests.LookAt(scene, body, 1e-7);
            scene.Update(SceneContentTests.Date);
            Assert.DoesNotContain(scene.Globes, g => g.Body == body);
        }
    }

    [Fact]
    public void WhereAMapHasNoPictureIsSaid() => Screen.Run(async () =>
    {
        var (system, scene, _) = SceneContentTests.Load();
        using var card = GraphicsCard.Open();
        using var target = new PictureTarget(card, 926, 712);
        scene.Open(card);
        async Task Look(string name, double latitude)
        {
            scene.SetOrigin(system.Find(name)!);
            scene.Camera.Pose = ViewPose.At(40, latitude, 8000);
            scene.Update(SceneContentTests.Date);
            var end = DateTime.UtcNow.AddSeconds(20);
            do
            {
                scene.Update(SceneContentTests.Date);
                using (var frame = new Frame(card, target, scene.Camera, scene.JdTT)) scene.Draw(frame);
                await Task.Delay(2);
            } while (!scene.Maps.IsIdle && DateTime.UtcNow < end);
            scene.Update(SceneContentTests.Date);
        }
        // Pluto's south was dark in 2015. Its north pole points south of the ecliptic, so one of the two sides shows it and the other does not.
        await Look("Pluto", 80);
        var above = scene.BlackAreasInView;
        await Look("Pluto", -80);
        var below = scene.BlackAreasInView;
        Assert.Equal("Pluto", (above ?? below)!.Name);
        Assert.True(above is null || below is null);
        await Look("Moon", 0);
        Assert.Null(scene.BlackAreasInView);
        scene.Close();
    });
}
