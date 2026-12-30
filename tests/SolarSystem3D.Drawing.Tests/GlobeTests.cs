using AstroCore.Astronomy;
using AstroCore.Bodies;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Sun;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.Drawing.Tests;

public class GlobeTests(Drawn drawn) : IClassFixture<Drawn>
{
    private static readonly Rgb White = new(255, 255, 255), Gray = new(150, 150, 150), Black = new(0, 0, 0);
    private static readonly DateTime Date = new(2026, 12, 26, 14, 20, 0, DateTimeKind.Utc);
    private static Matrix3d TurnOf(string id) => Spec(id).Rotation.BodyFixedToEcliptic(Date);
    private static GlobeSpec Spec(string id) => GlobeCatalog.TryGet(id, out var spec) ? spec : throw new ArgumentException(id);

    private Picture Draw(ViewCamera camera, Vector3d? light, params Globe[] globes)
    {
        drawn.Globes.Set(globes, light);
        var picture = drawn.Draw(camera, 0, drawn.Globes);
        while (drawn.Globes.IsLoading) picture = drawn.Draw(camera, 0, drawn.Globes); // a map goes to the card in parts
        drawn.Card.ThrowIfRefused();
        return picture;
    }

    private static ViewCamera Camera(double radiusKm, double radii, double longitude, double latitude, double slideX = 0, double slideY = 0)
    {
        var camera = new ViewCamera { RadiusKm = radiusKm, DistanceKm = radiusKm * radii, Longitude = longitude, Latitude = latitude };
        camera.Resize(Drawn.Width, Drawn.Height);
        for (int k = 0; k < 50; k++) camera.Slide(slideX / 50, slideY / 50);
        return camera;
    }

    /// <summary>A map that is black but where a rule says white.</summary>
    internal static MapPicture Map(int width, Func<double, double, bool> white)
    {
        var pixels = new byte[width * width * 2];
        for (int y = 0; y < width / 2; y++)
            for (int x = 0; x < width; x++)
            {
                byte v = white((x + 0.5) * 360 / width - 180, 90 - (y + 0.5) * 360 / width) ? (byte)255 : (byte)0;
                (pixels[4 * (y * width + x)], pixels[4 * (y * width + x) + 1], pixels[4 * (y * width + x) + 2], pixels[4 * (y * width + x) + 3]) = (v, v, v, 255);
            }
        return MapPicture.FromBgra(pixels, width, width / 2);
    }

    // ------------------------------------------------------------------ where things are

    [Theory]
    [InlineData(6, 0, 0, 1.0), InlineData(6, 500, 100, 0.9), InlineData(40, 850, -400, 0.9), InlineData(4.8, 0, 0, 0.9), InlineData(4.8, 0, 0, 0.6)]
    public void TheEdgeIsThatOfTheEllipsoid(double radii, double dx, double dy, double polar)
    {
        foreach (double latitude in new[] { 3.0, 41, 88 })
        {
            var turn = TurnOf("699");
            var camera = Camera(60268, radii, 211, latitude, dx, dy);
            var picture = Draw(camera, null, new Globe(Vector3d.Zero, 60268, polar, turn, White) { Night = 1 });
            // The horizon: made round, the globe is a ball, and the horizon a circle about the way to the eye.
            var eye = turn.Transpose() * camera.EyeKm * (1 / 60268.0);
            eye = new(eye.X, eye.Y, eye.Z / polar);
            double far = eye.Length, sin = Math.Sqrt(1 - 1 / far / far);
            var n = eye.Normalized();
            var a = Vector3d.Cross(n, new(0.3, 0.5, 0.1)).Normalized();
            var b = Vector3d.Cross(n, a);
            var edge = Enumerable.Range(0, 3600).Select(k => k * Math.PI / 1800).Select(t => n * (1 / far) + (a * Math.Cos(t) + b * Math.Sin(t)) * sin)
                .Select(p => camera.Project(turn * new Vector3d(p.X, p.Y, p.Z * polar) * 60268)!.Value).ToList();
            var (left, top, right, bottom) = picture.Edges();
            Assert.Equal(edge.Min(p => p.X), left, 0.5);
            Assert.Equal(edge.Max(p => p.X), right, 0.5);
            Assert.Equal(edge.Min(p => p.Y), top, 0.5);
            Assert.Equal(edge.Max(p => p.Y), bottom, 0.5);
        }
    }

    /// <summary>The gate of this stage: a place on the map is where Core's geometry puts it. The map is a chessboard, whose lines are at known longitudes and latitudes.</summary>
    [Theory]
    [InlineData("399", 4), InlineData("399", 1.6), InlineData("399", 1.05), InlineData("499", 3), InlineData("699", 4), InlineData("301", 1.05)]
    public void PlacesAreWhereCorePutsThem(string id, double radii)
    {
        var spec = Spec(id);
        var turn = TurnOf(id);
        double cell = radii < 1.1 ? 0.703125 : 11.25; // degrees, a whole number of dots of the map
        // Cards read a map to a 256th of its dots. Near the ground that would be a quarter of a dot of the picture with a map of 4096, so there is a finer one for that.
        drawn.Globes.SetMap(1, Map(radii < 1.1 ? 8192 : 4096, (lon, lat) => ((int)Math.Floor((lon + 180) / cell) + (int)Math.Floor((lat + 90) / cell)) % 2 == 0));
        int checkedPlaces = 0;
        double worst = 0;
        foreach (var (longitude, latitude) in new[] { (20.0, 12.0), (141, -48), (290, 77) })
        {
            var camera = Camera(spec.EquatorialKm, radii, longitude, latitude);
            var picture = Draw(camera, null, new Globe(Vector3d.Zero, spec.EquatorialKm, spec.PolarRatio, turn, White) { Map = 1, Night = 1 });
            var under = turn.Transpose() * camera.EyeKm.Normalized();
            double lat0 = Math.Asin(under.Z) * 180 / Math.PI, lon0 = Math.Atan2(under.Y, under.X) * 180 / Math.PI, reach = Math.Acos(1 / radii) * 180 / Math.PI * 0.6;
            for (double line = Math.Ceiling((lat0 - reach) / cell) * cell; line < lat0 + reach; line += cell)
                for (double other = lon0 - reach; other < lon0 + reach; other += cell / 3) Check(line, other, 0, 0.001);
            for (double line = Math.Ceiling((lon0 - reach) / cell) * cell; line < lon0 + reach; line += cell)
                for (double other = lat0 - reach; other < lat0 + reach; other += cell / 3) Check(other, line, 0.001, 0);

            void Check(double lat, double lon, double latStep, double lonStep)
            {
                if (Math.Abs(lat) > 80 || Math.Abs(Off(lat)) < 0.12 * cell && latStep > 0 || Math.Abs(Off(lon)) < 0.12 * cell && lonStep > 0) return; // not where two lines cross
                (double X, double Y)? On(double la, double lo) => camera.Project(turn * GlobeGeometry.SurfacePoint(spec, la, lo) * spec.EquatorialKm);
                if (On(lat, lon) is not { } p || On(lat + latStep, lon + lonStep) is not { } q || !camera.IsInPicture(p, -60)) return;
                var normal = turn * GlobeGeometry.SurfacePoint(spec, lat, lon);
                if (Vector3d.Dot(normal, (camera.EyeKm - normal * spec.EquatorialKm).Normalized()) < 0.35) return;
                double tx = q.X - p.X, ty = q.Y - p.Y, long_ = Math.Sqrt(tx * tx + ty * ty);
                bool across = Math.Abs(ty) > Math.Abs(tx); // the line goes down: look along the row
                if (Crossing(picture, p, across) is not { } off) { Assert.Fail($"no line near {lat:0.00}, {lon:0.00}"); return; }
                double distance = Math.Abs(off * (across ? ty : tx) / long_);
                worst = Math.Max(worst, distance);
                Assert.True(distance < 0.5, $"{id} at {radii} radii: {lat:0.00}, {lon:0.00} is {distance:0.00} dots off");
                checkedPlaces++;
            }
            double Off(double degrees) => degrees - Math.Round(degrees / cell) * cell;
        }
        Assert.True(checkedPlaces > 40, $"{checkedPlaces} places");
    }

    /// <summary>How far from a place the light is half, along the row or the column, in dots.</summary>
    private static double? Crossing(Picture picture, (double X, double Y) at, bool alongRow)
    {
        double from = alongRow ? at.X : at.Y;
        int row = (int)Math.Floor(alongRow ? at.Y : at.X);
        // The place is not in the middle of its row, but the line goes on nearly straight: so take the two rows about it.
        double inRow = (alongRow ? at.Y : at.X) - 0.5 - Math.Floor((alongRow ? at.Y : at.X) - 0.5);
        int first = (int)Math.Floor((alongRow ? at.Y : at.X) - 0.5);
        double Light(int k)
        {
            double One(int r) => MapPicture.Decode((alongRow ? picture.Light(k, r) : picture.Light(r, k)));
            return One(first) * (1 - inRow) + One(first + 1) * inRow;
        }
        int middle = (int)Math.Floor(from);
        var ramp = Enumerable.Range(middle - 7, 15).Select(k => (Off: k + 0.5 - from, Light: Light(k))).Where(s => s.Light is > 0.35 and < 0.65).ToList();
        if (ramp.Count >= 8) // near the ground one dot of the map is many dots wide: the best straight line through them
        {
            double mx = ramp.Average(s => s.Off), ml = ramp.Average(s => s.Light), slope = ramp.Sum(s => (s.Off - mx) * (s.Light - ml)) / ramp.Sum(s => (s.Off - mx) * (s.Off - mx));
            return mx + (0.5 - ml) / slope;
        }
        double? best = null;
        for (int k = middle - 4; k < middle + 4; k++)
        {
            double a = Light(k) - 0.5, b = Light(k + 1) - 0.5;
            if (a * b > 0) continue;
            double off = k + 0.5 + a / (a - b) - from;
            if (best is null || Math.Abs(off) < Math.Abs(best.Value)) best = off;
        }
        return best;
    }

    [Theory]
    [InlineData(0), InlineData(50)]
    public void TheEdgesOfTheMapMeetWithoutASeam(double latitude)
    {
        // White on the side that is seen, black on the other. At a seam the card would take the smallest copy of the map, which is gray. Not quite in the middle, where it would lie between two pairs of dots.
        drawn.Globes.SetMap(1, Map(1024, (lon, _) => Math.Abs(lon) > 90));
        var picture = Draw(Camera(1000, 5, 177.3, latitude), null, new Globe(Vector3d.Zero, 1000, 1, Matrix3d.Identity, Black) { Map = 1, Night = 1 });
        for (int y = 304; y < 704; y++) for (int x = 760; x < 1160; x++) Assert.True(picture.Light(x, y) > 0.99, $"{x}, {y}: {picture.Light(x, y)}");
    }

    // ------------------------------------------------------------------ light

    /// <summary>The place on a ball that is seen at a dot of the picture, from its middle in radii, or null beside it.</summary>
    private static Vector3d? Seen(ViewCamera camera, double x, double y, double radius)
    {
        var way = camera.WayTo(x, y);
        var eye = camera.EyeKm * (1 / radius);
        double along = -Vector3d.Dot(eye, way), inside = 1 - (eye + way * along).LengthSquared;
        return inside < 0 ? null : eye + way * (along - Math.Sqrt(inside));
    }

    [Theory]
    [InlineData(0.2, 1), InlineData(0.32, 1), InlineData(0.2, 0.7)]
    public void TheLightIsThatOfTheHeightOfTheSun(double night, double polar)
    {
        var camera = Camera(1000, 5, 30, 10);
        var toSun = new Vector3d(0.2, 0.9, 0.3).Normalized();
        var turn = TurnOf("499");
        var picture = Draw(camera, toSun * Drawn.AuKm, new Globe(Vector3d.Zero, 1000, polar, turn, Gray) { Night = night });
        // Made round, the globe is a ball; the ground's own upright is then x, y and z divided by the ratio once more.
        Vector3d Made(Vector3d v) { v = turn.Transpose() * v; return v with { Z = v.Z / polar }; }
        Vector3d eye = Made(camera.EyeKm * 1e-3), sun = turn.Transpose() * toSun;
        double dark = MapPicture.Decode(night), worst = 0;
        int places = 0;
        for (int x = 500; x < 1420; x += 23)
            for (int y = 40; y < 1000; y += 23)
            {
                var way = Made(camera.WayTo(x + 0.5, y + 0.5)).Normalized();
                double along = -Vector3d.Dot(eye, way), inside = 1 - (eye + way * along).LengthSquared;
                if (inside < 0.01) continue;
                var n = eye + way * (along - Math.Sqrt(inside));
                var upright = (n with { Z = n.Z / polar }).Normalized();
                double light = dark + (1 - dark) * Math.Max(0, Vector3d.Dot(upright, sun));
                worst = Math.Max(worst, Math.Abs(255 * Srgb.Encode(light * MapPicture.Decode(150 / 255.0)) - picture.Color(x, y, 1)));
                places++;
            }
        Assert.True(places > 500);
        Assert.InRange(worst, 0, 2);
    }

    /// <summary>The balls that stand for globes too far away to see a map have the same light, so that nothing changes as one comes nearer.</summary>
    [Fact]
    public void ABallAndAGlobeOfTheSameColorLookTheSame()
    {
        var camera = Camera(1000, 5, 30, 10);
        var sun = new Vector3d(0.2, 0.9, 0.3) * Drawn.AuKm;
        var globe = Draw(camera, sun, new Globe(Vector3d.Zero, 1000, 1, TurnOf("499"), new(200, 120, 60)));
        drawn.Balls.Set([new Ball(Vector3d.Zero, 1000, new(200, 120, 60), false, 0)], sun);
        var ball = drawn.Draw(camera, 0, drawn.Balls);
        int far = globe.Dots.Zip(ball.Dots, (a, b) => Math.Abs(a - b)).Count(d => d > 2);
        Assert.InRange(far, 0, 4 * 2 * Math.PI * 473 * 0.5); // only on the edge
    }

    [Fact]
    public void TheDayNightLineIsWhereCorePutsIt()
    {
        var spec = Spec("699");
        var turn = TurnOf("699");
        var toSun = new Vector3d(0.9, 0.3, -0.2).Normalized();
        var globe = new Globe(Vector3d.Zero, spec.EquatorialKm, spec.PolarRatio, turn, new(0, 0, 120)) { LineColor = new(250, 0, 0), LineWidth = 1.2 };
        int places = 0;
        double width = 0;
        foreach (double longitude in new[] { 60.0, 120, 250 })
        {
            var camera = Camera(spec.EquatorialKm, 4, longitude, 25);
            var picture = Draw(camera, toSun * Drawn.AuKm, globe);
            var line = GlobeGeometry.Terminator(turn.Transpose() * toSun, spec.PolarRatio, 180, 1);
            for (int k = 0; k < line.Count; k++)
            {
                Vector3d On(int i) => turn * line[(i + line.Count) % line.Count] * spec.EquatorialKm;
                var round = line[k] with { Z = line[k].Z / spec.PolarRatio };
                var eye = turn.Transpose() * (camera.EyeKm - On(k));
                if (Vector3d.Dot(round, new Vector3d(eye.X, eye.Y, eye.Z / spec.PolarRatio).Normalized()) < 0.3) continue;
                var (p, before, after) = (camera.Project(On(k))!.Value, camera.Project(On(k - 1))!.Value, camera.Project(On(k + 1))!.Value);
                if (!camera.IsInPicture(p, -20)) continue;
                double tx = after.X - before.X, ty = after.Y - before.Y, long_ = Math.Sqrt(tx * tx + ty * ty);
                bool across = Math.Abs(ty) > Math.Abs(tx);
                double sum = 0, off = 0;
                for (int d = -6; d <= 6; d++)
                {
                    int x = (int)Math.Floor(p.X) + (across ? d : 0), y = (int)Math.Floor(p.Y) + (across ? 0 : d);
                    double red = picture.Color(x, y, 0) / 250.0;
                    // along the line's own direction from the dot to the place
                    double dx = x + 0.5 - p.X, dy = y + 0.5 - p.Y;
                    (sum, off) = (sum + red, off + red * (dx * ty - dy * tx) / long_);
                }
                Assert.True(sum > 0.5, $"no line at {p}");
                Assert.InRange(Math.Abs(off / sum), 0, 0.5);
                (places, width) = (places + 1, width + sum * Math.Abs(across ? ty : tx) / long_);
            }
        }
        Assert.True(places > 100, $"{places}");
        Assert.Equal(1.2, width / places, 0.1);
    }

    [Fact]
    public void TheSunIsDarkerTowardItsEdge()
    {
        var camera = Camera(695700, 5, 30, 10);
        var picture = Draw(camera, null, new Globe(Vector3d.Zero, 695700, 1, TurnOf("10"), new(255, 216, 77)) { Glows = true, LineColor = White, LineWidth = 1.2 });
        double worst = 0;
        for (double x = 960.5; Seen(camera, x, 504.5, 695700) is { } n; x += 3)
        {
            double mu = Vector3d.Dot(n, (camera.EyeKm * (1 / 695700.0) - n).Normalized());
            if (mu < 0.08) break;
            worst = Math.Max(worst, Math.Abs(255 * Srgb.Encode(LimbDarkening.Relative(mu) * MapPicture.Decode(216 / 255.0)) - picture.Color((int)x, 504, 1)));
        }
        Assert.InRange(worst, 0, 2);
        Assert.Equal(255, picture.Color(960, 504, 0));
        Assert.InRange(picture.Color(1430, 504, 0), 140, 190); // near the edge
    }

    [Fact]
    public void AMapComesInSoftly()
    {
        drawn.Globes.SetMap(1, Map(1024, (_, _) => true));
        var camera = Camera(1000, 5, 30, 10);
        Picture With(double part) => Draw(camera, null, new Globe(Vector3d.Zero, 1000, 1, Matrix3d.Identity, Black) { Map = 1, MapPart = part, Night = 1 });
        Assert.InRange(With(0).Color(960, 504, 0), 0, 1);
        Assert.InRange(With(0.5).Color(960, 504, 0), 187, 189); // half of the light
        Assert.InRange(With(1).Color(960, 504, 0), 254, 255);
        drawn.Globes.RemoveMap(1); // plain again
        Assert.InRange(With(1).Color(960, 504, 0), 0, 1);
    }

    // ------------------------------------------------------------------ before and behind

    [Fact]
    public void AGlobeHidesWhatIsBehindIt()
    {
        var camera = Camera(60268, 6, 20, 5);
        var toEye = camera.EyeKm.Normalized();
        var globe = new Globe(Vector3d.Zero, 60268, 0.9, TurnOf("699"), new(255, 0, 0)) { Night = 1 };
        foreach (int side in new[] { 1, -1 })
        {
            drawn.Globes.Set([globe, new Globe(toEye * (side * 64000), 2000, 1, Matrix3d.Identity, new(0, 255, 0)) { Night = 1 }], null);
            drawn.Balls.Set([new Ball(toEye * (side * 64000) + camera.Right * 9000, 2000, new(0, 0, 255), true, 0)]);
            drawn.Lines.Set(5, [toEye * (side * 64000) + camera.Right * -9000 + camera.UpKm * 5000, toEye * (side * 64000) + camera.Right * -9000 + camera.UpKm * -5000], White, 3, 1);
            var picture = drawn.Draw(camera, 0, drawn.Globes, drawn.Balls, drawn.Lines);
            (int, int, int) At(Vector3d km) { var (x, y) = camera.Project(km)!.Value; return (picture.Color((int)x, (int)y, 0), picture.Color((int)x, (int)y, 1), picture.Color((int)x, (int)y, 2)); }
            Assert.Equal(side > 0 ? (0, 255, 0) : (255, 0, 0), At(toEye * (side * 64000)));
            Assert.Equal(side > 0 ? (0, 0, 255) : (255, 0, 0), At(toEye * (side * 64000) + camera.Right * 9000));
            Assert.Equal(side > 0 ? (255, 255, 255) : (255, 0, 0), At(toEye * (side * 64000) + camera.Right * -9000));
        }
        drawn.Lines.Remove(5);
    }

    /// <summary>Near the ground, and looking along it to the horizon: no holes, and nothing in the sky.</summary>
    [Fact]
    public void NearTheGroundItFillsTheLowerHalf()
    {
        var camera = Camera(6378, 1.05, 20, 5);
        for (int k = 0; k < 72; k++) camera.LookRound(0, 1);
        var picture = Draw(camera, null, new Globe(Vector3d.Zero, 6378, 1, TurnOf("399"), White) { Night = 1 });
        for (int x = 0; x < Drawn.Width; x += 7)
        {
            int horizon = Enumerable.Range(0, Drawn.Height).First(y => picture.Light(x, y) > 0.5);
            Assert.InRange(horizon, 440, 760);
            Assert.All(Enumerable.Range(horizon + 1, Drawn.Height - horizon - 1), y => Assert.Equal(1, picture.Light(x, y), 2));
        }
        camera.LookRound(180, 0);
        camera.LookRound(0, 100); // at the sky, away from the ground
        Assert.Equal(0, Draw(camera, null, new Globe(Vector3d.Zero, 6378, 1, TurnOf("399"), White) { Night = 1 }).Dots.Where((_, k) => k % 4 != 3).Max(b => (int)b));
    }
}
