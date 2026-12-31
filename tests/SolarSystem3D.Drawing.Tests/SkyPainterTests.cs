using AstroCore.Astronomy;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.Drawing.Tests;

public class SkyPainterTests(Drawn drawn) : IClassFixture<Drawn>, IDisposable
{
    private const double AuKm = Drawn.AuKm;
    private static readonly Rgb White = new(255, 255, 255);
    private readonly SkyPainter _sky = new(drawn.Card);

    public void Dispose() => _sky.Dispose();

    private static ViewCamera Camera(double fieldOfView = 45)
    {
        var camera = new ViewCamera { DistanceKm = 3 * AuKm, Longitude = 200, Latitude = 15, FieldOfView = fieldOfView };
        camera.Resize(Drawn.Width, Drawn.Height);
        return camera;
    }

    private Picture Draw(ViewCamera camera, Sky? sky, params IPainter[] more) { _sky.Set(sky); return drawn.Draw(camera, 0, [_sky, .. more]); }

    /// <summary>Where the camera has a place that is as good as infinitely far that way.</summary>
    private static (double X, double Y) Far(ViewCamera camera, Vector3d direction) => camera.Project(camera.EyeKm + direction * 1e18)!.Value;

    /// <summary>Also through a telescope that shows a hundredth of a degree: there a direction in the card's short numbers would be some dots off.</summary>
    [Theory, InlineData(45), InlineData(120), InlineData(1), InlineData(0.02)]
    public void AStarIsWhereItsDirectionPoints(double fieldOfView)
    {
        var camera = Camera(fieldOfView);
        foreach (var (x, y) in new[] { (960.0, 505.0), (311.3, 208.7), (1700.2, 900.9) })
        {
            var direction = camera.WayTo(x, y);
            var (u, v, light) = Draw(camera, new Sky { Stars = [new(direction, 4, 1, White)] }).Middle(x, y);
            Assert.True(light > 5);
            Assert.InRange(Math.Abs(u - x) + Math.Abs(v - y), 0, 0.1);
        }
    }

    [Fact]
    public void AStarStaysWhereItIsWhenTheEyeMovesThroughTheSolarSystem()
    {
        var camera = Camera();
        var direction = camera.WayTo(700, 400);
        camera.Place(camera.EyeKm + new Vector3d(5, -3, 2) * AuKm, camera.LookKm, camera.UpKm);
        var (x, y) = Far(camera, direction);
        var (u, v, _) = Draw(camera, new Sky { Stars = [new(direction, 4, 1, White)] }).Middle(x, y);
        Assert.InRange(Math.Abs(u - x) + Math.Abs(v - y), 0, 0.1);
    }

    [Fact]
    public void NothingIsDrawnOfWhatIsBehindTheEye()
    {
        var camera = Camera();
        var back = camera.WayTo(960, 505) * -1;
        var side = Vector3d.Cross(back, new Vector3d(0, 0, 1)).Normalized();
        var picture = Draw(camera, new Sky { Stars = [new(back, 9, 1, White)], Lines = [new([back, (back + side * 0.4).Normalized()], White, 3, 1)] });
        Assert.All(picture.Dots.Where((_, k) => k % 4 != 3), d => Assert.Equal(0, d));
    }

    [Fact]
    public void SizeStrengthAndColorAreThoseOfTheStar()
    {
        var camera = Camera();
        Sky With(double size, double strength, Rgb color) => new() { Stars = [new(camera.WayTo(500.5, 500.5), size, strength, color)] };
        double Light(Sky sky) => Draw(camera, sky).Middle(500, 500).Light;
        double whole = Light(With(5, 1, White));
        Assert.InRange(whole, Math.PI * 6.25 * 0.85, Math.PI * 6.25 * 1.15);
        Assert.InRange(Light(With(5, 0.5, White)) / whole, 0.48, 0.52);
        Assert.InRange(Light(With(5, 1, White) with { StarStrength = 0.5 }) / whole, 0.48, 0.52);
        Assert.InRange(Light(With(5, 1, White) with { Strength = 0.5 }) / whole, 0.48, 0.52);
        Assert.InRange(Light(With(2.5, 1, White) with { StarSize = 2 }) / whole, 0.98, 1.02);
        var red = Draw(camera, With(5, 1, new(255, 100, 50)));
        Assert.Equal((255, 100, 50), (red.Color(500, 500, 0), red.Color(500, 500, 1), red.Color(500, 500, 2)));
    }

    [Fact]
    public void ABodyHidesTheSkyBehindIt()
    {
        var camera = Camera();
        var middle = camera.WayTo(960, 504.5);
        drawn.Balls.Set([new Ball(Vector3d.Zero, 0.2 * AuKm, new(0, 60, 0), true, 0)], null);
        var sky = new Sky
        {
            Stars = [new(middle, 9, 1, White)], Lines = [new([camera.WayTo(100, 504.5), camera.WayTo(1800, 504.5)], White, 3, 1)], Picture = Flat(255, 255, 255), PictureStrength = 1,
        };
        var picture = Draw(camera, sky, drawn.Balls);
        Assert.Equal((0, 60, 0), (picture.Color(960, 504, 0), picture.Color(960, 504, 1), picture.Color(960, 504, 2)));
        Assert.Equal(255, picture.Color(400, 504, 0));
        // Dots of bodies too, and an infinitely far one is not hidden by the sky.
        drawn.Dots.SetPlaces(1, [camera.EyeKm + middle * 1e5 * AuKm], new(200, 0, 0), 12);
        picture = Draw(camera, sky, drawn.Dots);
        Assert.Equal((200, 0), (picture.Color(960, 504, 0), picture.Color(960, 504, 1)));
        drawn.Dots.Remove(1);
    }

    [Fact]
    public void ALineRunsFromStarToStar()
    {
        var camera = Camera();
        var picture = Draw(camera, new Sky { Lines = [new([camera.WayTo(300, 300), camera.WayTo(900, 700)], White, 2, 0.5)] });
        for (double t = 0.05; t < 1; t += 0.05)
        {
            double x = 300 + 600 * t, y = 300 + 400 * t;
            Assert.InRange(picture.Between(x, y), 0.35, 0.52);
            Assert.Equal(0, picture.Between(x + 6, y - 6), 3);
        }
        // One end behind the eye: it goes on to the edge of the picture.
        Vector3d middle = camera.WayTo(960, 504.5), side = Vector3d.Cross(middle, new Vector3d(0, 0, 1)).Normalized();
        picture = Draw(camera, new Sky { Lines = [new([middle, (side - middle * 0.2).Normalized()], White, 3, 1)] });
        Assert.Equal(1, new[] { 5, Drawn.Width - 6 }.Count(x => Enumerable.Range(0, Drawn.Height).Any(y => picture.Light(x, y) > 0.9)));
    }

    // ------------------------------------------------------------------ the picture of the whole sky

    private static MapPicture Map(int width, int height, Func<int, int, (byte R, byte G, byte B)> color)
    {
        var dots = new byte[4 * width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++) (dots[4 * (y * width + x) + 2], dots[4 * (y * width + x) + 1], dots[4 * (y * width + x)], dots[4 * (y * width + x) + 3]) = (color(x, y).R, color(x, y).G, color(x, y).B, 255);
        return MapPicture.FromBgra(dots, width, height);
    }

    private static MapPicture Flat(byte r, byte g, byte b) => Map(8, 4, (_, _) => (r, g, b));

    /// <summary>The middle of the picture is the x axis, right ascension grows to the left (y is a quarter to the left), and the top is z.</summary>
    [Fact]
    public void ThePictureLiesAsItsAxesSay()
    {
        const int w = 512, h = 256;
        (double Ra, double Dec)[] marks = [(0, 0), (90, 0), (200, 40), (300, -60), (179.6, 10), (45, 80)];
        var map = Map(w, h, (x, y) =>
        {
            double ra = ((180 - (x + 0.5) / w * 360) % 360 + 360) % 360, dec = 90 - (y + 0.5) / h * 180;
            return marks.Any(m => (Way(m) - Way((ra, dec))).Length < 0.03) ? ((byte)255, (byte)255, (byte)255) : ((byte)0, (byte)0, (byte)0);
        });
        var axes = Frames.EclipticFromEquatorial;
        foreach (var mark in marks)
        {
            var way = axes * Way(mark);
            var camera = Drawn.Toward(way * AuKm, AuKm, 0);
            var picture = Draw(camera, new Sky { Picture = map, PictureAxes = axes });
            var (x, y) = Far(camera, way);
            var (u, v, light) = picture.Middle(x, y, 150);
            Assert.True(light > 500, $"{mark}: {light}");
            Assert.InRange(Math.Abs(u - x) + Math.Abs(v - y), 0, 8); // 5 dots of the picture are one of the map
        }
        static Vector3d Way((double Ra, double Dec) m) => new Star2(m.Ra, m.Dec).Way;
    }

    private readonly record struct Star2(double Ra, double Dec)
    {
        public Vector3d Way { get { var (a, d) = (Ra * Math.PI / 180, Dec * Math.PI / 180); return new(Math.Cos(d) * Math.Cos(a), Math.Cos(d) * Math.Sin(a), Math.Sin(d)); } }
    }

    /// <summary>Its strength is of the values on the screen, so that what is faint stays faint. There is no seam where its left and right edges meet.</summary>
    [Fact]
    public void ThePictureIsEvenAndHasItsStrength()
    {
        var camera = Drawn.Toward(new Vector3d(-1, 0, 0) * AuKm, AuKm, 0);
        var picture = Draw(camera, new Sky { Picture = Flat(200, 100, 40), PictureStrength = 0.5 });
        for (int x = 0; x < Drawn.Width; x += 7)
            Assert.True(Math.Abs(picture.Color(x, 300, 0) - 100) <= 1 && Math.Abs(picture.Color(x, 300, 1) - 50) <= 1 && Math.Abs(picture.Color(x, 300, 2) - 20) <= 1, $"at {x}");
        picture = Draw(camera, new Sky { Picture = Flat(200, 100, 40), PictureStrength = 0.5, Strength = 0.5 });
        Assert.InRange(picture.Color(400, 300, 0), 49, 51);
        // A star lies over it.
        var both = Draw(camera, new Sky { Picture = Flat(200, 100, 40), Stars = [new(camera.WayTo(500.5, 500.5), 5, 1, new(10, 20, 30))] });
        Assert.InRange(both.Color(500, 500, 0), 9, 11);
    }

    // ------------------------------------------------------------------ changes

    [Fact]
    public void TheListMayBeAnotherOneInEveryPicture()
    {
        var camera = Camera();
        Sky Of(int count) => new() { Stars = [.. Enumerable.Range(0, count).Select(k => new SkyStar(camera.WayTo(100 + 17 * (k % 100), 100 + 17 * (k / 100)), 4, 1, White))] };
        double one = Draw(camera, Of(1)).Middle(100, 100, 2000).Light;
        foreach (int count in new[] { 3, 2000, 40, 0, 7 })
            Assert.InRange(count == 0 ? 0 : Draw(camera, Of(count)).Middle(960, 505, 2000).Light / one / count, count == 0 ? 0 : 0.95, 1.05);
        Assert.All(Draw(camera, Of(0)).Dots.Where((_, k) => k % 4 != 3), d => Assert.Equal(0, d));
        Assert.All(Draw(camera, null).Dots.Where((_, k) => k % 4 != 3), d => Assert.Equal(0, d));
    }

    [Fact]
    public void ANewCardGetsTheSkyToo()
    {
        var layers = new Layers();
        var camera = new ViewCamera { DistanceKm = AuKm };
        camera.Resize(800, 600);
        layers.SetSky(new Sky { Stars = [new(camera.WayTo(300, 300), 6, 1, White)], Lines = [new([camera.WayTo(100, 100), camera.WayTo(500, 120)], White, 2, 1)], Picture = Flat(60, 60, 60) });
        Picture Draw()
        {
            using var card = GraphicsCard.Open();
            layers.Open(card);
            using var target = new PictureTarget(card, 800, 600);
            using (var frame = new Frame(card, target, camera, 0)) layers.Draw(frame);
            layers.Close();
            return new(target.Read(), 800, 600);
        }
        var first = Draw();
        Assert.True(first.Color(300, 300, 0) == 255 && first.Color(700, 500, 0) == 60 && first.Light(300, 110) > 0.9);
        Assert.Equal(first.Dots, Draw().Dots);
        layers.SetSky(null);
        Assert.All(Draw().Dots.Where((_, k) => k % 4 != 3), d => Assert.Equal(0, d));
    }

    /// <summary>The card works out the Earth's air before anything is painted, also the stars, which come first (SS-090). From outside, and from inside the air.</summary>
    [Theory, InlineData(4.0), InlineData(1.002)]
    public void TheEarthWithItsAirIsTheSameBeforeStars(double radii)
    {
        const double r = 6378.1366;
        var layers = new Layers();
        var camera = new ViewCamera { DistanceKm = radii * r, Longitude = 40, Latitude = 20 };
        camera.Resize(800, 600);
        if (radii < 1.1) camera.Place(camera.EyeKm, Vector3d.Cross(camera.EyeKm, new(0, 0, 1)).Normalized(), camera.EyeKm.Normalized()); // to the horizon
        layers.SetGlobes([new Globe(Vector3d.Zero, r, 0.99664719, Matrix3d.Identity, new(60, 90, 120)) { Air = 1 }]);
        layers.SetLight(new Vector3d(1, 0.2, 0.1) * AuKm);
        Picture Draw()
        {
            using var target = new PictureTarget(drawn.Card, 800, 600);
            using (var frame = new Frame(drawn.Card, target, camera, 0)) layers.Draw(frame);
            return new(target.Read(), 800, 600);
        }
        layers.Open(drawn.Card);
        try
        {
            var without = Draw();
            Assert.True(without.Color(400, 500, 2) > 40);
            layers.SetSky(new Sky { Stars = [new(camera.WayTo(400, 500), 6, 1, White), new(camera.WayTo(40, 40), 6, 1, White)] });
            var with = Draw();
            Assert.Equal(without.Color(400, 500, 2), with.Color(400, 500, 2)); // the ground hides its star
            Assert.True(with.Color(40, 40, 0) > without.Color(40, 40, 0));
            Assert.Equal(without.Color(400, 40, 2), with.Color(400, 40, 2));
        }
        finally { layers.Close(); }
    }
}
