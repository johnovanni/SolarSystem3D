using AstroCore.Astronomy;
using SolarSystem3D.Core.Rings;
using SolarSystem3D.Core.Viewing;
using Xunit.Abstractions;

namespace SolarSystem3D.Drawing.Tests;

/// <summary>The rings, against the catalog and the formulas of Core.</summary>
public class RingTests(Drawn drawn, ITestOutputHelper output) : IClassFixture<Drawn>
{
    private const double Jd = 2461401.1;
    private static readonly Rgb White = new(255, 255, 255);
    private static readonly Matrix3d Tilted = Frames.EclipticFromPlaneWithPole(40.58, 83.54);
    private static readonly Dictionary<string, (double Km, double Polar)> Planets = new() { ["599"] = (71_492, 0.9351), ["699"] = (60_268, 0.9020), ["799"] = (25_559, 0.9771), ["899"] = (24_764, 0.9829) };

    private static Rings Of(string id, double scale = 1, double jd = Jd, Matrix3d? turn = null) => new(RingCatalog.For(id)!, Vector3d.Zero, scale, turn ?? Tilted, Planets[id].Km, Planets[id].Polar, jd);

    /// <summary>A place far off in a direction that is given in the axes of the rings, in degrees.</summary>
    private static Vector3d Way(Rings r, double around, double up) => r.Turn * new Vector3d(Math.Cos(around * Frames.Deg) * Math.Cos(up * Frames.Deg), Math.Sin(around * Frames.Deg) * Math.Cos(up * Frames.Deg), Math.Sin(up * Frames.Deg));
    private static Vector3d Sun(Rings r, double around, double up) => Way(r, around, up) * 1.4e9;

    /// <summary>The eye at a place, looking at another one, both in the axes of the rings and in true km.</summary>
    private static ViewCamera Look(Rings r, Vector3d from, Vector3d at)
    {
        var camera = new ViewCamera { RadiusKm = r.EquatorialKm * r.Scale };
        camera.Resize(Drawn.Width, Drawn.Height);
        var look = (r.Turn * (at - from)).Normalized();
        var side = Vector3d.Cross(look, r.Turn * new Vector3d(0.01, 0.02, 1)).Normalized();
        camera.Place(r.Turn * from * r.Scale, look, Vector3d.Cross(side, look));
        return camera;
    }
    private static Vector3d Round(double km, double around, double up) => new(km * Math.Cos(around * Frames.Deg) * Math.Cos(up * Frames.Deg), km * Math.Sin(around * Frames.Deg) * Math.Cos(up * Frames.Deg), km * Math.Sin(up * Frames.Deg));

    private Picture Draw(ViewCamera camera, Vector3d? sun, params Rings[] rings)
    {
        drawn.Rings.Set(rings, sun);
        var picture = drawn.Draw(camera, Jd, drawn.Rings);
        drawn.Card.ThrowIfRefused();
        return picture;
    }

    /// <summary>Where the way through a dot meets the plane of the rings, in their axes, and how many km outward the dot covers there.</summary>
    private static (Vector3d Place, double Covers, Vector3d Way)? Under(ViewCamera camera, Rings r, double x, double y)
    {
        var eye = r.Turn.Transpose() * camera.EyeKm * (1 / r.Scale);
        Vector3d? On(double u, double v)
        {
            var way = r.Turn.Transpose() * camera.WayTo(u, v);
            double far = -eye.Z / way.Z;
            return far > 0 ? eye + way * far : null;
        }
        if (On(x, y) is not { } p || On(x + 0.5, y) is not { } right || On(x - 0.5, y) is not { } left || On(x, y + 0.5) is not { } down || On(x, y - 0.5) is not { } up) return null;
        var outward = p.Normalized();
        double dx = Vector3d.Dot(right - left, outward), dy = Vector3d.Dot(down - up, outward);
        return (p, Math.Sqrt(dx * dx + dy * dy), r.Turn.Transpose() * camera.WayTo(x, y));
    }

    // ------------------------------------------------------------------ the gates

    public static TheoryData<string, double, double, double, double> Views() => new()
    {
        // whose, how far the eye is in km, how high over the rings in degrees, how high the Sun is, how far round from the Sun the eye is
        { "699", 1_200_000, 25, 20, 40 }, { "699", 1_200_000, -25, 20, 100 }, { "699", 3_000_000, 14, 3, 160 }, { "699", 400_000, 60, 26, 10 }, { "699", 170_000, 5, 12, 70 }, { "699", 9_000_000, 27, 20, 30 },
        { "599", 900_000, 20, 3, 60 }, { "599", 600_000, -35, 2, 172 }, { "899", 300_000, 40, 25, 50 }, { "899", 150_000, -12, 28, 150 },
    };

    /// <summary>The gate for the brightness: each dot has the mean light of all that it covers.</summary>
    [Theory, MemberData(nameof(Views))]
    public void EveryDotIsAsBrightAsTheFormulasSay(string id, double km, double up, double sunUp, double around)
    {
        var rings = Of(id);
        var camera = Look(rings, Round(km, around, up), Vector3d.Zero);
        CheckColors(rings, camera, sunUp, 300);
    }

    [Theory]
    [InlineData(105_000, 20_000, 20), InlineData(118_000, 3_000, 20), InlineData(118_000, 300, 20), InlineData(133_500, 300, -20), InlineData(80_000, 1_000, 2)]
    public void AlsoCloseOverThem(double out_, double height, double sunUp)
    {
        var rings = Of("699");
        var under = Round(out_, 30, 0);
        CheckColors(rings, Look(rings, under + new Vector3d(0, 0, height), under + Round(height * 2, 80, 0)), sunUp, 300);
    }

    /// <summary>The value on the screen that Core has for a place, over all that a dot covers; null in the shadow and near its edge, and by a narrow ring.</summary>
    private static double? Expected(Rings rings, Vector3d eye, Vector3d toSun, Vector3d place, double covers)
    {
        var system = rings.System;
        double km = place.Length;
        if (system.Narrow.Any(n => Math.Abs(km - n.SemiMajorKm) < covers + n.MaxWidthKm)) return null; // they have a test of their own
        var axis = new Vector3d(toSun.X, toSun.Y, toSun.Z / rings.PolarRatio).Normalized();
        double along = Vector3d.Dot(place, axis);
        if (along < 0 && (place - axis * along).Length < rings.EquatorialKm + 2 * covers + 1000) return null;
        var way = (place - eye).Normalized();
        double light = 0, value = 0, sinSun = Math.Abs(toSun.Z), sinView = Math.Abs(way.Z), phase = Math.Acos(Math.Clamp(-Vector3d.Dot(way, toSun), -1, 1)) / Frames.Deg;
        int parts = Math.Clamp((int)covers, 40, 20_000);
        for (int k = 0; k < parts; k++)
        {
            double r = km + covers * ((k + 0.5) / parts - 0.5), tau = system.TauAt(r);
            if (system.Look == RingLook.AsTheyAre) light += system.ReflectivityAt(r) * RingLight.Bright(tau, sinSun, sinView, eye.Z >= 0 == toSun.Z >= 0) / parts;
            else value += RingTone.Level(tau, system.GreatestTau) / parts;
        }
        if (system.Look == RingLook.AsTheyAre) value = RingTone.OnScreen(RingTone.Exposure * light);
        return Math.Min(1, value * RingTone.Sunward(system.Look, phase));
    }

    private void CheckColors(Rings rings, ViewCamera camera, double sunUp, int places)
    {
        var sun = Sun(rings, 0, sunUp);
        var picture = Draw(camera, sun, rings);
        var system = rings.System;
        var toSun = rings.Turn.Transpose() * sun.Normalized();
        var eye = rings.Turn.Transpose() * camera.EyeKm;
        var random = new Random(7);
        int seen = 0;
        double worst = 0, half = Math.Clamp(camera.DotsAcross(system.OuterKm, Vector3d.Zero) * 1.2, 100, 960);
        for (int tries = 0; tries < 60_000 && seen < places; tries++)
        {
            int x = (int)(Drawn.Width / 2 + (random.NextDouble() * 2 - 1) * half), y = (int)(Drawn.Height / 2 + (random.NextDouble() * 2 - 1) * Math.Min(half, 500));
            if (Under(camera, rings, x + 0.5, y + 0.5) is not { } at) continue;
            double km = at.Place.Length, covers = at.Covers;
            if (km + covers < system.Bands[0].InnerKm || km - covers > system.OuterKm || covers > 0.2 * km) continue;
            if (Expected(rings, eye, toSun, at.Place, covers) is not { } value) continue;
            seen++;
            foreach (var (which, color) in new[] { (0, system.Color.Red), (1, system.Color.Green), (2, system.Color.Blue) })
            {
                double off = Math.Abs(picture.Color(x, y, which) - 255 * value * color);
                worst = Math.Max(worst, off);
                Assert.True(off <= 2.01, $"{km:0} km out, a dot covers {covers:0.00} km, at {x}, {y}: {picture.Color(x, y, which)} and not {255 * value * color:0.0}");
            }
        }
        output.WriteLine($"{seen} places, at most {worst:0.0} off");
        Assert.True(seen > places / 3, $"{seen} places");
    }

    /// <summary>The gate for the edges.</summary>
    [Theory]
    [InlineData("699", 1_000_000, 25, 0.0), InlineData("699", 3_000_000, 60, 0.0), InlineData("699", 300_000, 30, 0.3), InlineData("599", 900_000, 40, 0.0), InlineData("899", 260_000, 35, 0.2)]
    public void TheEdgesAreWhereTheCatalogHasThem(string id, double km, double up, double aside)
    {
        var rings = Of(id);
        var system = rings.System;
        var camera = Look(rings, Round(km, 200, up), Round(system.OuterKm * aside, 290, 0));
        var sun = Sun(rings, 180, 24);
        var picture = Draw(camera, sun, rings);
        var toSun = rings.Turn.Transpose() * sun.Normalized();
        var eye = rings.Turn.Transpose() * camera.EyeKm;
        double white = (system.Color.Red + system.Color.Green + system.Color.Blue) / 3, worst = 0;
        int count = 0;
        foreach (double edge in id switch { "699" => new[] { 92_000.0, 117_507, 122_340, 136_770 }, "599" => [122_400.0, 129_100, 181_350], _ => [41_000.0, 43_000, 53_200, 57_200] })
            for (int around = 0; around < 360; around += 4)
            {
                (double X, double Y)? On(double r) => camera.Project(rings.Turn * Round(r, around, 0));
                if (On(edge) is not { } at || On(edge + 1) is not { } next || !camera.IsInPicture(at, -40)) continue;
                double tx = next.X - at.X, ty = next.Y - at.Y, dots = Math.Sqrt(tx * tx + ty * ty); // for one km
                if (dots * 2000 < 1) continue; // seen too much from the side
                (tx, ty) = (tx / dots, ty / dots);
                // Along the way out over the edge: by how much must what Core has be moved, to look like the picture?
                var there = new List<double>();
                for (double s = -4; s <= 4; s += 0.25) there.Add(picture.Between(at.X + tx * s, at.Y + ty * s));
                double best = double.MaxValue, found = 0, least = double.MaxValue, most = 0;
                bool all = true;
                // The rows of dots lie askew to the way out: what is between four dots is smeared over so much.
                var core = new Dictionary<int, double>();
                double Core(int k) // in twentieths of a dot
                {
                    if (core.TryGetValue(k, out double v)) return v;
                    if (Under(camera, rings, at.X + tx * k / 20, at.Y + ty * k / 20) is { } p && Expected(rings, eye, toSun, p.Place, p.Covers) is { } e) return core[k] = e * white;
                    all = false;
                    return core[k] = 0;
                }
                for (int moved = -30; moved <= 30 && all; moved++)
                {
                    double off = 0;
                    for (int k = 0; k < there.Count; k++)
                    {
                        int m = -80 + 5 * k + moved;
                        double e = (Core(m - 9) + Core(m - 3) + Core(m + 3) + Core(m + 9)) / 4;
                        if (moved == 0) (least, most) = (Math.Min(least, e), Math.Max(most, e));
                        off += (e - there[k]) * (e - there[k]);
                    }
                    if (off < best) (best, found) = (off, moved / 20.0);
                }
                if (!all || most - least < 0.05) continue;
                count++;
                worst = Math.Max(worst, Math.Abs(found));
                Assert.True(Math.Abs(found) < 0.5, $"{edge} km at {around} degrees: {found:0.00} dots off");
            }
        output.WriteLine($"{count} places, at most {worst:0.00} dots off");
        Assert.True(count > 30, $"{count} places");
    }

    // ------------------------------------------------------------------ narrow rings

    [Theory]
    [InlineData(0, 1.0), InlineData(200, 1.0), InlineData(200, 1.5)]
    public void UranusHasTenLinesWhereTheyAreAndNoThinnerThanADot(double around, double lineDots)
    {
        var rings = Of("799") with { LineDots = lineDots };
        var camera = Look(rings, Round(260_000, around, 40), Vector3d.Zero);
        var picture = Draw(camera, Sun(rings, around + 20, 30), rings);
        foreach (var ring in rings.System.Narrow)
            for (int at = 0; at < 360; at += 15)
            {
                double middle = ring.At(at, Jd).RadiusKm;
                var p = camera.Project(rings.Turn * Round(middle, at, 0))!.Value;
                var q = camera.Project(rings.Turn * Round(middle + 100, at, 0))!.Value;
                double tx = q.X - p.X, ty = q.Y - p.Y, dots = Math.Sqrt(tx * tx + ty * ty) / 100;
                if (dots * 300 < 4 || rings.System.Narrow.Any(n => n != ring && Math.Abs(n.At(at, Jd).RadiusKm - middle) * dots < 5)) continue;
                (tx, ty) = (tx / dots / 100, ty / dots / 100);
                double sum = 0, off = 0;
                for (double s = -2.5; s <= 2.5; s += 0.05) { double l = picture.Between(p.X + tx * s, p.Y + ty * s); (sum, off) = (sum + l * 0.05, off + l * s * 0.05); }
                double value = RingTone.Narrow(rings.System, ring, Math.Sin(30 * Frames.Deg), 0.6, true, 20);
                Assert.Equal(0, off / sum, 0.5);
                Assert.Equal(lineDots, sum / value, 0.2 * lineDots); // so many dots wide
            }
    }

    [Fact]
    public void EpsilonHasItsTrueWidthWhenItIsNear()
    {
        var rings = Of("799");
        var ring = rings.System.Narrow[^1];
        double far = ring.PeriapsisDegAt(Jd) + 180; // where it is widest
        var (radius, width) = ring.At(far, Jd);
        Assert.Equal(96, width, 0.1);
        var camera = Look(rings, Round(radius, far, 0) + new Vector3d(0, 0, 900), Round(radius, far, 0));
        var picture = Draw(camera, Sun(rings, far + 20, 30), rings);
        var middle = camera.Project(rings.Turn * Round(radius, far, 0))!.Value;
        var next = camera.Project(rings.Turn * Round(radius + 10, far, 0))!.Value;
        double tx = next.X - middle.X, ty = next.Y - middle.Y, dots = Math.Sqrt(tx * tx + ty * ty), sum = 0;
        for (double s = -450; s < 450; s += 0.25) sum += picture.Between(middle.X + tx / dots * s, middle.Y + ty / dots * s) * 0.25;
        Assert.Equal(96 * dots / 10, sum / picture.Light((int)middle.X, (int)middle.Y), 2.0);
    }

    [Theory]
    [InlineData(1995, 5), InlineData(2026, 3)]
    public void NeptunesArcsAreWhereTheyAre(int year, int count)
    {
        double jd = AstroTime.ToJulianDayTT(new DateTime(year, 6, 1, 0, 0, 0, DateTimeKind.Utc));
        var rings = Of("899", jd: jd);
        double middle = rings.System.Arcs[0].MiddleDeg(jd) + 15;
        var camera = Look(rings, Round(62_933, middle, 0) + new Vector3d(0, 0, 90_000), Round(62_933, middle, 0));
        var picture = Draw(camera, Sun(rings, middle, 30), rings);
        double Light(double around)
        {
            var p = camera.Project(rings.Turn * Round(62_933, around, 0))!.Value;
            return picture.Between(p.X, p.Y);
        }
        int there = 0;
        foreach (var arc in rings.System.Arcs)
        {
            bool shows = Light(arc.MiddleDeg(jd)) > 0.5;
            if (shows) there++;
            Assert.Equal(arc.IsThere(jd), shows);
            if (shows) Assert.True(Light(arc.MiddleDeg(jd) + arc.LengthDeg / 2 + 0.2) < 0.45 && Light(arc.MiddleDeg(jd) + arc.LengthDeg / 2 - 0.2) > 0.5, arc.Name);
        }
        Assert.Equal(count, there);
    }

    // ------------------------------------------------------------------ the shadow, and what is behind

    [Fact]
    public void TheShadowEndsWhereAWayToTheSunTouchesThePlanet()
    {
        var rings = Of("699");
        var camera = Look(rings, Round(700_000, 150, 50), Round(110_000, 180, 0));
        var sun = Sun(rings, 0, 14);
        var picture = Draw(camera, sun, rings);
        var toSun = rings.Turn.Transpose() * sun.Normalized();
        var s = new Vector3d(toSun.X, toSun.Y, toSun.Z / rings.PolarRatio).Normalized();
        double Missed(Vector3d p) => (p - s * Vector3d.Dot(p, s)).Length - rings.EquatorialKm;
        int count = 0;
        for (double r = 93_000; r < 116_000; r += 1000) // the B ring
            foreach (int side in (int[])[-1, 1])
            {
                double low = 90, high = 180; // degrees from the Sun: lit, dark
                for (int k = 0; k < 50; k++) { double m = (low + high) / 2; if (Missed(Round(r, side * m, 0)) > 0) low = m; else high = m; }
                if (camera.Project(rings.Turn * Round(r, side * low, 0)) is not { } p || camera.Project(rings.Turn * Round(r, side * (low + 0.1), 0)) is not { } q || !camera.IsInPicture(p, -20)) continue;
                double tx = q.X - p.X, ty = q.Y - p.Y, dots = Math.Sqrt(tx * tx + ty * ty);
                (tx, ty) = (tx / dots, ty / dots);
                double light = picture.Between(p.X - 5 * tx, p.Y - 5 * ty), dark = picture.Between(p.X + 5 * tx, p.Y + 5 * ty);
                Assert.True(light > 0.15 && dark < 0.01, $"{r}: {light:0.00} {dark:0.00}");
                double found = double.NaN;
                for (double t = -5; t < 5; t += 0.02) if (picture.Between(p.X + t * tx, p.Y + t * ty) > light / 2 && picture.Between(p.X + (t + 0.02) * tx, p.Y + (t + 0.02) * ty) <= light / 2) found = t;
                Assert.Equal(0, found, 0.5);
                count++;
            }
        Assert.True(count > 20, $"{count}");
    }

    [Fact]
    public void WhatIsBehindShinesThroughAsMuchAsTheRingLetsIt()
    {
        var rings = Of("699");
        var camera = Look(rings, Round(900_000, 30, 30), Vector3d.Zero);
        // A great white ball far behind, and no Sun: the rings only hide.
        var behind = new Ball(camera.LookKm * 5e7, 3e7, White, false, 0);
        drawn.Balls.Set([behind]);
        drawn.Rings.Set([rings], null);
        var picture = drawn.Draw(camera, Jd, drawn.Balls, drawn.Rings);
        drawn.Card.ThrowIfRefused();
        int seen = 0;
        foreach (double km in new[] { 78_000.0, 85_000, 100_000, 110_000, 119_000, 125_000, 130_000 })
            for (int around = 0; around < 360; around += 20)
            {
                var p = camera.Project(rings.Turn * Round(km, around, 0))!.Value;
                int x = (int)p.X, y = (int)p.Y;
                var at = Under(camera, rings, x + 0.5, y + 0.5)!.Value;
                double r = at.Place.Length, through = Enumerable.Range(0, 400).Average(k => 1 - RingLight.Opacity(rings.System.TauAt(r + at.Covers * ((k + 0.5) / 400 - 0.5)), Math.Abs(at.Way.Z)));
                Assert.Equal(255 * through, picture.Color(x, y, 1), 2.01);
                seen++;
            }
        Assert.True(seen > 100);
        // A ball before the rings hides them.
        drawn.Balls.Set([new Ball(camera.EyeKm * 0.5, 5000, White, false, 0)]);
        drawn.Rings.Set([rings], Sun(rings, 40, 20));
        picture = drawn.Draw(camera, Jd, drawn.Balls, drawn.Rings);
        var ball = camera.Project(camera.EyeKm * 0.5)!.Value;
        Assert.Equal(255, picture.Color((int)ball.X, (int)ball.Y, 2));
    }

    [Fact]
    public void LinesAreHiddenBehindTheThickPartsAndLieOnThem()
    {
        var rings = Of("699");
        var camera = Look(rings, Round(900_000, 0, 30), Vector3d.Zero);
        Rgb red = new(255, 0, 0);
        // A part of a circle about the planet, moved: how much of it is seen?
        double Shows(double km, Vector3d moved)
        {
            var points = Enumerable.Range(60, 61).Select(k => rings.Turn * (Round(km, k, 0) + moved)).ToList();
            drawn.Lines.Set(1, points, red, 2, 1);
            drawn.Rings.Set([rings], Sun(rings, 20, 20));
            var picture = drawn.Draw(camera, Jd, drawn.Rings, drawn.Lines);
            drawn.Lines.Remove(1);
            return points.Count(p => camera.Project(p) is { } at && picture.Color((int)at.X, (int)at.Y, 0) > 200 && picture.Color((int)at.X, (int)at.Y, 1) < 80) / 61.0;
        }
        Vector3d under = new(-34_641, 0, -20_000), over = new(34_641, 0, 20_000); // on the way from the eye, about
        Assert.Equal(0, Shows(105_000, under)); // the B ring is before it
        Assert.InRange(Shows(105_000, over), 0.95, 1);
        Assert.InRange(Shows(105_000, Vector3d.Zero), 0.95, 1); // as the orbit of a small moon in the rings
        Assert.InRange(Shows(82_000, under), 0.95, 1); // the C ring is thin
    }

    // ------------------------------------------------------------------ odd places

    [Fact]
    public void OddPlacesBreakNothing()
    {
        foreach (string id in Planets.Keys)
        {
            var rings = Of(id);
            double middle = rings.System.OuterKm * 0.8;
            Assert.Equal(0, Draw(Look(rings, Round(middle * 4, 20, 0), Vector3d.Zero), Sun(rings, 0, 10), rings).Light(400, 200)); // in the plane
            Draw(Look(rings, Round(middle, 20, 0), Round(middle, 60, 0)), Sun(rings, 0, 10), rings); // inside a ring
            Draw(Look(rings, Round(middle, 180, 0) + new Vector3d(0, 0, 0.5), Round(middle, 170, 0)), Sun(rings, 0, 10), rings); // half a km over it, in the shadow
            Draw(Look(rings, Round(middle * 3, 180, 1e-4), Vector3d.Zero), Sun(rings, 0, 0), rings); // the Sun in the plane
            Draw(Look(rings, Round(middle * 3, 0, 20), Vector3d.Zero), null, rings); // no light
        }
        // A thousand times as large, with the eye between the rings: the same picture as at its own size, seen from the same place in radii.
        var saturn = Of("699");
        var from = Round(130_000, 20, 12);
        var small = Draw(Look(saturn, from, Vector3d.Zero), Sun(saturn, 0, 20), saturn);
        var large = Draw(Look(saturn with { Scale = 1000 }, from, Vector3d.Zero), Way(saturn, 0, 20) * 1.4e15, saturn with { Scale = 1000 });
        for (int y = 5; y < Drawn.Height; y += 50) for (int x = 5; x < Drawn.Width; x += 50) Assert.Equal(small.Color(x, y, 0), large.Color(x, y, 0), 2.01);
    }

    [Fact]
    public void TheTableIsMadeAgainOnlyWhenTheSunHasMoved()
    {
        var rings = Of("699");
        Draw(Look(rings, Round(900_000, 0, 30), Vector3d.Zero), Sun(rings, 20, 20), rings);
        int before = drawn.Rings.TablesMade;
        Draw(Look(rings, Round(700_000, 90, 10), Vector3d.Zero), Sun(rings, 40, 20), rings);
        Assert.Equal(before, drawn.Rings.TablesMade); // the eye has moved, and the Sun about the pole only
        Draw(Look(rings, Round(700_000, 90, 10), Vector3d.Zero), Sun(rings, 40, 20.1), rings);
        Assert.Equal(before + 1, drawn.Rings.TablesMade);
        Draw(Look(rings, Round(700_000, 90, -10), Vector3d.Zero), Sun(rings, 40, 20.1), rings);
        Assert.Equal(before + 2, drawn.Rings.TablesMade);
    }
}
