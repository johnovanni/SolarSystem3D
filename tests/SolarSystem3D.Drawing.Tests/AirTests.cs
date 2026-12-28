using AstroCore.Astronomy;
using SolarSystem3D.Core.Sun;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.Drawing.Tests;

public class AirTests(Drawn drawn) : IClassFixture<Drawn>
{
    private const double R = 6378.1366, Km = 1 / 6371.0; // the air is reckoned for a round Earth of 6371 km
    private static readonly Rgb Ground = new(60, 90, 120);
    private static readonly Globe Earth = new(Vector3d.Zero, R, 0.99664719, Matrix3d.Identity, Ground) { Air = 1 };

    private static ViewCamera Camera(double radii, double longitude, double latitude)
    {
        var camera = new ViewCamera { RadiusKm = R, DistanceKm = R * radii, Longitude = longitude, Latitude = latitude };
        camera.Resize(Drawn.Width, Drawn.Height);
        return camera;
    }

    /// <summary>The Sun so many degrees to the right of the way from Earth to the eye.</summary>
    private static Vector3d Sun(ViewCamera camera, double degrees) =>
        (camera.EyeKm.Normalized() * Math.Cos(degrees * Math.PI / 180) + camera.Right.Normalized() * Math.Sin(degrees * Math.PI / 180)) * Drawn.AuKm;

    private Picture Draw(ViewCamera camera, Vector3d? sun, Globe globe, params Ball[] balls)
    {
        drawn.Globes.Set([globe], sun);
        drawn.Balls.Set(balls, sun);
        var picture = drawn.Draw(camera, 0, drawn.Globes, drawn.Balls, drawn.Globes.Air);
        drawn.Card.ThrowIfRefused();
        return picture;
    }

    /// <summary>How far the way through a dot passes from the middle of a round Earth, in radii, and how large a dot is there.</summary>
    private static (double Off, double Dot) Off(ViewCamera camera, double x, double y)
    {
        Vector3d Round(Vector3d v) => v with { Z = v.Z / Earth.PolarRatio };
        Vector3d eye = Round(camera.EyeKm) * (1 / R), way = Round(camera.WayTo(x, y)).Normalized();
        double along = -Vector3d.Dot(eye, way);
        return along < 0 ? (double.PositiveInfinity, 0) : ((eye + way * along).Length, along / camera.ForTheCard().View.W);
    }

    /// <summary>The gate of this stage: the table that is made for each picture gives what reckoning for each dot gives.</summary>
    [Theory]
    [InlineData(6, 10, 0), InlineData(6, 95, 0), InlineData(6, 165, 0), InlineData(2, 80, 0), InlineData(1.05, 20, 72), InlineData(1.05, 88, 72), InlineData(1.05, 60, 0), InlineData(3, 130, 0), InlineData(8, 150, 0), InlineData(60, 60, 0), InlineData(1.05, 100, 72)]
    // from inside the air: 99, 64, 25, 6 and 1 km high, to the ground, to the horizon and up into the sky, by day, at sunset and by night
    [InlineData(1.0155, 60, 80), InlineData(1.0155, 95, 80), InlineData(1.01, 20, 0), InlineData(1.01, 60, 85), InlineData(1.01, 88, 80), InlineData(1.004, 45, 90), InlineData(1.004, 92, 90)]
    [InlineData(1.001, 0, 0), InlineData(1.001, 60, 88), InlineData(1.001, 60, 150), InlineData(1.001, 89, 100), InlineData(1.00016, 30, 90), InlineData(1.00016, 85, 170), InlineData(1.00016, 93, 100)]
    public void TheQuickAirIsTheExactAir(double radii, double sunAt, int lookUp)
    {
        var camera = Camera(radii, 40, radii < 1.02 ? 0 : 20); // Earth is flattened: at 20 degrees north the ground is 2 km lower
        var sun = Sun(camera, sunAt);
        for (int k = 0; k < lookUp; k++) camera.LookRound(0, 1);
        var quick = Draw(camera, sun, Earth);
        drawn.Globes.Air.ExactSteps = 300;
        Picture exact;
        try { exact = Draw(camera, sun, Earth); }
        finally { drawn.Globes.Air.ExactSteps = 0; }
        int worst = 0, seen = 0;
        string where = "";
        for (int y = 0; y < Drawn.Height; y++)
            for (int x = 0; x < Drawn.Width; x++)
            {
                int d = Enumerable.Range(0, 3).Max(c => Math.Abs(quick.Color(x, y, c) - exact.Color(x, y, c)));
                if (exact.Color(x, y, 2) > 3) seen++;
                if (d <= worst) continue;
                var (off, dot) = Off(camera, x + 0.5, y + 0.5);
                if (Math.Abs(off - 1) > 1.5 * dot) (worst, where) = (d, $"{x}, {y}: {(off - 1) / Km:0.0} km high, a dot is {dot / Km:0.0} km, {quick.Color(x, y, 0)} {quick.Color(x, y, 1)} {quick.Color(x, y, 2)} for {exact.Color(x, y, 0)} {exact.Color(x, y, 1)} {exact.Color(x, y, 2)}");
            }
        Assert.True(seen > 3000, $"{seen}");
        Assert.True(worst <= 2, where);
    }

    /// <summary>The same air reckoned here, step by step, by the book: sunlight that is scattered once on its way through the air.</summary>
    [Theory]
    [InlineData(4, 30), InlineData(4, 100)]
    public void TheAirIsThatOfTheBook(double radii, double sunAt)
    {
        var camera = Camera(radii, 40, 0);
        var sun = Sun(camera, sunAt).Normalized();
        var picture = Draw(camera, sun * Drawn.AuKm, Earth with { PolarRatio = 1 });
        double[] air = [5.802e-3, 13.558e-3, 33.1e-3], ozone = [0.650e-3, 1.881e-3, 0.085e-3];
        double[] Depth(Vector3d from, Vector3d way, double to, int steps)
        {
            double a = 0, d = 0, o = 0;
            for (int k = 0; k < steps; k++)
            {
                double z = Math.Max(0, (from + way * ((k + 0.5) / steps * to)).Length - 6371);
                (a, d, o) = (a + Math.Exp(-z / 8), d + Math.Exp(-z / 1.2), o + Math.Max(0, 1 - Math.Abs(z - 25) / 15));
            }
            return [.. Enumerable.Range(0, 3).Select(c => (air[c] * a + 4.440e-3 * d + ozone[c] * o) * to / steps)];
        }
        double Out(Vector3d p, Vector3d way) { double b = Vector3d.Dot(p, way); return -b + Math.Sqrt(b * b + 6471.0 * 6471 - p.LengthSquared); }
        double[] Sunlight(Vector3d p)
        {
            double b = Vector3d.Dot(p, sun), off = Math.Sqrt(p.LengthSquared - b * b);
            return b < 0 && off < 6371 ? [0, 0, 0] : [.. Depth(p, sun, Out(p, sun), 200).Select(t => Math.Exp(-t))];
        }
        double worst = 0;
        int places = 0;
        for (int x = 400; x < 1540; x += 41)
        {
            var (off, dot) = Off(camera, x + 0.5, 500.5);
            if (off > 1 + 90 * Km || Math.Abs(off - 1) < 2 * dot) continue;
            var way = camera.WayTo(x + 0.5, 500.5).Normalized();
            var eye = camera.EyeKm * (6371 / R);
            double along = -Vector3d.Dot(eye, way), o2 = (eye + way * along).LengthSquared;
            double from = along - Math.Sqrt(6471.0 * 6471 - o2), to = off < 1 ? along - Math.Sqrt(6371.0 * 6371 - o2) : along + Math.Sqrt(6471.0 * 6471 - o2);
            const int steps = 400;
            double step = (to - from) / steps, cos = Vector3d.Dot(way, sun);
            double rayleigh = 3 / (16 * Math.PI) * (1 + cos * cos), mie = 3 / (8 * Math.PI) * 0.36 * (1 + cos * cos) / (2.64 * Math.Pow(1.64 - 1.6 * cos, 1.5));
            double[] light = new double[3], depth = new double[3];
            for (int k = 0; k < steps; k++)
            {
                var p = eye + way * (from + (k + 0.5) * step);
                double z = Math.Max(0, p.Length - 6371), thin = Math.Exp(-z / 8), low = Math.Exp(-z / 1.2), oz = Math.Max(0, 1 - Math.Abs(z - 25) / 15);
                var s = Sunlight(p);
                for (int c = 0; c < 3; c++)
                {
                    double loss = (air[c] * thin + 4.440e-3 * low + ozone[c] * oz) * step;
                    light[c] += Math.Exp(-depth[c] - loss / 2) * s[c] * (air[c] * thin * rayleigh + 3.996e-3 * low * mie) * step * Math.PI;
                    depth[c] += loss;
                }
            }
            for (int c = 0; c < 3; c++)
            {
                double all = light[c];
                double ground = off < 1 ? MapPicture.Decode(new[] { Ground.R, Ground.G, Ground.B }[c] / 255.0) : 0;
                if (off < 1)
                {
                    var on = eye + way * to;
                    all += ground * Math.Max(0, Vector3d.Dot(on.Normalized(), sun)) * Sunlight(on)[c] * Math.Exp(-depth[c]);
                }
                double value = 255 * Srgb.Encode(Math.Min(1, 1.8 * all + MapPicture.Decode(0.2) * ground));
                worst = Math.Max(worst, Math.Abs(value - picture.Color(x, 500, c)));
            }
            places++;
        }
        Assert.True(places > 15, $"{places}");
        Assert.InRange(worst, 0, 2.5);
    }

    [Fact]
    public void ThereIsABlueRimBesideTheDaySideOnly()
    {
        var camera = Camera(3, 40, 0);
        var picture = Draw(camera, Sun(camera, 80), Earth);
        (double Near, double Far, bool Blue) Beside(int to)
        {
            double near = 0, far = 0;
            bool blue = false;
            for (double x = 960; x is > 0 and < Drawn.Width; x += to)
            {
                var (off, dot) = Off(camera, x + 0.5, 504.5);
                double high = (off - 1) / Km, light = picture.Light((int)x, 504);
                if (high > 1.5 * dot / Km && high < 25) (near, blue) = (Math.Max(near, light), picture.Color((int)x, 504, 2) > picture.Color((int)x, 504, 0));
                if (high > 110) far = Math.Max(far, light);
            }
            return (near, far, blue);
        }
        var day = Beside(1);
        Assert.True(day.Near > 0.25 && day.Blue, $"{day}");
        Assert.Equal(0, day.Far);
        var night = Beside(-1);
        Assert.InRange(night.Near, 0, 0.01);
        Assert.Equal(0, night.Far);
    }

    /// <summary>What is behind the air shines through it, and what is before it is as it was.</summary>
    [Fact]
    public void AMoonBehindTheAirIsSeenThroughIt()
    {
        var camera = Camera(3, 40, 0);
        var sun = Sun(camera, 80);
        var right = camera.Right.Normalized();
        var toEye = camera.EyeKm.Normalized();
        var white = new Rgb(255, 255, 255);
        // on the way that passes 12 km above the ground, 10 000 km before the nearest place and behind it
        double off = R * (1 + 12 * Km), far = camera.EyeKm.Length;
        var edge = right * (off * Math.Sqrt(1 - off * off / far / far)) + toEye * (off * off / far);
        var way = (edge - camera.EyeKm).Normalized();
        (int Red, int Blue) At(double along)
        {
            Ball[] balls = double.IsNaN(along) ? [] : [new Ball(edge + way * along, 300, white, true, 0)];
            var p = camera.Project(edge)!.Value;
            var picture = Draw(camera, sun, Earth, balls);
            return (picture.Color((int)p.X, (int)p.Y, 0), picture.Color((int)p.X, (int)p.Y, 2));
        }
        Assert.Equal((255, 255), At(-9000));
        var none = At(double.NaN);
        var behind = At(9000);
        Assert.InRange(behind.Red, none.Red + 30, 255);
        Assert.InRange(At(9000).Red, 0, 254); // the air took some
    }

    // ------------------------------------------------------------------ inside the air

    /// <summary>At 100 km the air is drawn in another way than from outside. The picture must not jump there.</summary>
    [Theory]
    [InlineData(40, 0), InlineData(40, 80), InlineData(88, 80), InlineData(97, 80), InlineData(40, 95), InlineData(40, 110), InlineData(88, 110)]
    public void ComingIntoTheAirThePictureDoesNotJump(double sunAt, int lookUp)
    {
        Picture At(double km)
        {
            var camera = Camera(1 + km * Km, 40, 0);
            for (int k = 0; k < lookUp; k++) camera.LookRound(0, 1);
            return Draw(camera, Sun(camera, sunAt), Earth);
        }
        var (outside, inside) = (At(100.02), At(99.98));
        int far = outside.Dots.Zip(inside.Dots, (a, b) => Math.Abs(a - b)).Count(d => d > 3);
        Assert.True(outside.Dots.Count(d => d > 20) > 100_000);
        Assert.InRange(far, 0, 2000); // of eight million: at the horizon, which is 0.04 km nearer
    }

    /// <summary>The sky over the ground by the book: sunlight scattered once on the way to the eye, reckoned here for ways up and to the side.</summary>
    [Theory]
    [InlineData(1, 40, 150), InlineData(1, 80, 110), InlineData(12, 60, 95), InlineData(50, 30, 85), InlineData(80, 85, 85)]
    public void TheSkyFromInsideIsThatOfTheBook(double high, double sunAt, int lookUp)
    {
        var camera = Camera(1 + high * Km, 40, 0);
        var sun = Sun(camera, sunAt).Normalized();
        for (int k = 0; k < lookUp; k++) camera.LookRound(0, 1);
        var picture = Draw(camera, sun * Drawn.AuKm, Earth with { PolarRatio = 1 });
        double[] air = [5.802e-3, 13.558e-3, 33.1e-3], ozone = [0.650e-3, 1.881e-3, 0.085e-3];
        double Out(Vector3d p, Vector3d way) { double b = Vector3d.Dot(p, way); return -b + Math.Sqrt(b * b + 6471.0 * 6471 - p.LengthSquared); }
        // Where the steps are, and how long: short ones near the start, where the air may be thick.
        IEnumerable<(double At, double Long)> Steps(double to, int count)
        {
            for (int k = 0; k < count; k++) { double a = (double)k / count, b = (k + 1.0) / count; yield return ((a * a + b * b) / 2 * to, (b * b - a * a) * to); }
        }
        double[] Loss(double z) => [.. Enumerable.Range(0, 3).Select(c => air[c] * Math.Exp(-z / 8) + 4.440e-3 * Math.Exp(-z / 1.2) + ozone[c] * Math.Max(0, 1 - Math.Abs(z - 25) / 15))];
        double[] Sunlight(Vector3d p)
        {
            double b = Vector3d.Dot(p, sun), off = Math.Sqrt(p.LengthSquared - b * b);
            if (b < 0 && off < 6371) return [0, 0, 0];
            double[] depth = new double[3];
            foreach (var (at, step) in Steps(Out(p, sun), 150)) { var l = Loss(Math.Max(0, (p + sun * at).Length - 6371)); for (int c = 0; c < 3; c++) depth[c] += l[c] * step; }
            return [.. depth.Select(t => Math.Exp(-t))];
        }
        var eye = camera.EyeKm * (6371 / R);
        double worst = 0;
        string where = "";
        int places = 0;
        for (int x = 60; x < Drawn.Width; x += 257)
            for (int y = 40; y < Drawn.Height; y += 173)
            {
                var way = camera.WayTo(x + 0.5, y + 0.5).Normalized();
                double b = Vector3d.Dot(eye, way), nearest = Math.Sqrt(eye.LengthSquared - b * b);
                if (b < 0 && nearest < 6371.5) continue; // the ground
                double cos = Vector3d.Dot(way, sun), rayleigh = 3 / (16 * Math.PI) * (1 + cos * cos), mie = 3 / (8 * Math.PI) * 0.36 * (1 + cos * cos) / (2.64 * Math.Pow(1.64 - 1.6 * cos, 1.5));
                double[] light = new double[3], depth = new double[3];
                foreach (var (at, step) in Steps(Out(eye, way), 600))
                {
                    var p = eye + way * at;
                    double z = Math.Max(0, p.Length - 6371);
                    var (s, loss) = (Sunlight(p), Loss(z));
                    for (int c = 0; c < 3; c++)
                    {
                        light[c] += Math.Exp(-depth[c] - loss[c] * step / 2) * s[c] * (air[c] * Math.Exp(-z / 8) * rayleigh + 3.996e-3 * Math.Exp(-z / 1.2) * mie) * step * Math.PI;
                        depth[c] += loss[c] * step;
                    }
                }
                places++;
                for (int c = 0; c < 3; c++)
                {
                    double value = 255 * Srgb.Encode(Math.Min(1, 1.8 * light[c])), off = Math.Abs(value - picture.Color(x, y, c));
                    if (off > worst) (worst, where) = (off, $"{x}, {y}, color {c}: {picture.Color(x, y, c)} for {value:0.0}");
                }
            }
        Assert.True(places > 20, $"{places}");
        Assert.True(worst <= 2.5, where);
    }

    /// <summary>From the ground by day the Moon stands in a blue sky, paler than in space. By night it is as in space.</summary>
    [Fact]
    public void FromInsideTheMoonIsSeenThroughTheAir()
    {
        var gray = new Rgb(150, 150, 150);
        (int Red, int Green, int Blue) Moon(double sunAt, bool there)
        {
            var camera = Camera(1 + Km, 40, 0);
            var sun = Sun(camera, sunAt);
            for (int k = 0; k < 140; k++) camera.LookRound(0, 1);
            Ball[] balls = there ? [new Ball(camera.EyeKm + camera.LookKm * 380_000, 1737.4, gray, true, 0)] : [];
            var picture = Draw(camera, sun, Earth, balls);
            return (picture.Color(960, 504, 0), picture.Color(960, 504, 1), picture.Color(960, 504, 2));
        }
        var (sky, day) = (Moon(50, false), Moon(50, true));
        Assert.True(sky.Blue > sky.Green && sky.Green > sky.Red && sky.Blue > 60, $"{sky}");
        Assert.True(day.Red > sky.Red + 20 && day.Blue > sky.Blue + 5, $"{day} before {sky}");
        var (night, dark) = (Moon(130, true), Moon(130, false));
        Assert.InRange(dark.Red + dark.Green + dark.Blue, 0, 3);
        Assert.InRange(night.Green, 100, 150);
    }

    /// <summary>The ground is in front of its air: beneath the eye it has its own color, and the horizon is where it is without air.</summary>
    [Fact]
    public void FromInsideTheHorizonIsWhereItWas()
    {
        var camera = Camera(1 + 20 * Km, 40, 0);
        var sun = Sun(camera, 60);
        for (int k = 0; k < 85; k++) camera.LookRound(0, 1);
        var (none, all) = (Draw(camera, sun, Earth with { Air = 0 }), Draw(camera, sun, Earth));
        int Edge(Picture p, Func<int, bool> isGround) => Enumerable.Range(0, Drawn.Height).First(isGround);
        int without = Edge(none, y => none.Light(960, y) > 0);
        Assert.InRange(without, 100, Drawn.Height - 100);
        Assert.True(Off(camera, 960.5, without - 1.5).Off > 1 && Off(camera, 960.5, without + 2.5).Off < 1);
        // Above the edge there is sky; below it the ground can be seen through its air, more and more of it toward the eye.
        Assert.True(all.Color(960, without - 3, 2) > 60);
        Assert.NotEqual(all.Color(960, Drawn.Height - 5, 2), all.Color(960, without + 3, 2));
        Assert.Equal(0, none.Light(960, without - 3));
    }

    [Fact]
    public void WithoutAirTheGroundIsAsAnyOther()
    {
        var camera = Camera(3, 40, 0);
        var sun = Sun(camera, 60);
        var none = Draw(camera, sun, Earth with { Air = 0 });
        var some = Draw(camera, sun, Earth with { Air = 0.5 });
        var all = Draw(camera, sun, Earth);
        // Without air the middle has the light that every globe has.
        double cos = Math.Cos(60 * Math.PI / 180), dark = MapPicture.Decode(0.2), light = dark + (1 - dark) * cos;
        Assert.Equal(255 * Srgb.Encode(light * MapPicture.Decode(120 / 255.0)), none.Color(960, 504, 2), 2.0);
        var edge = Enumerable.Range(960, 900).First(x => Off(camera, x + 0.5, 504.5) is var (off, dot) && off > 1 + 1.5 * dot);
        Assert.Equal(0, none.Light(edge, 504));
        Assert.True(all.Color(edge, 504, 2) > some.Color(edge, 504, 2) && some.Color(edge, 504, 2) > 20);
        Assert.InRange(some.Color(960, 504, 2), Math.Min(none.Color(960, 504, 2), all.Color(960, 504, 2)), Math.Max(none.Color(960, 504, 2), all.Color(960, 504, 2)));
    }

    /// <summary>With "Body size" Earth is drawn larger, and its air with it.</summary>
    [Fact]
    public void ALargeEarthHasTheSameAirInRadii()
    {
        var camera = Camera(3, 40, 10);
        var sun = Sun(camera, 60);
        var usual = Draw(camera, sun, Earth);
        var large = new ViewCamera { RadiusKm = R * 100, DistanceKm = R * 300, Longitude = 40, Latitude = 10 };
        large.Resize(Drawn.Width, Drawn.Height);
        var picture = Draw(large, sun, Earth with { RadiusKm = R * 100 });
        int off = usual.Dots.Zip(picture.Dots, (a, b) => Math.Abs(a - b)).Count(d => d > 2);
        Assert.InRange(off, 0, 400); // the Sun is a little nearer to its ground, and dots on the edge
    }
}
