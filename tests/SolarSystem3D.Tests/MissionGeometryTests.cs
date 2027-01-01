using System.Diagnostics;
using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>The spacecraft as a body, and the line drawn along its path.</summary>
public class MissionGeometryTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7;
    private const string Sun = "10";

    private static readonly SolarSystem Planets = MajorBodyCatalog.CreateSkeleton();
    private static SolarSystem WithMoons => SmallWorldReference.Sky; // for a running line, which near a moon goes along with it

    private static double Jd(string date) =>
        AstroTime.ToJulianDayUtc(DateTime.Parse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal));

    private static PathTrack Track(int craft) => PathData.Default.Track(craft);

    private static Vector3d HelioAt(PathTrack track, double jd) => track.HeliocentricAt(jd, id => Planets.PositionAt(id, jd));

    /// <summary>The whole path seen from the Sun, or one flyby window seen from its planet.</summary>
    private static (IReadOnlyList<PathLines.Point> Past, IReadOnlyList<PathLines.Point> Future) Line(int craft, string frame, double now, PathView? view = null)
    {
        var track = Track(craft);
        var (from, to) = PathLines.Span(track, frame, now);
        var (past, future, _) = PathLines.BuildDated(track, frame, now, from, to, Planets.PositionAt, view ?? Near(craft, frame, now));
        return (past, future);
    }

    /// <summary>A camera 5,000 km from the craft, in a window 1,150 pixels wide.</summary>
    private static PathView Near(int craft, string frame, double now)
    {
        var track = Track(craft);
        double jd = Math.Clamp(now, track.StartJd, track.EndJd);
        var at = frame == Sun ? HelioAt(track, jd) : track.CenterIdAt(jd) == frame ? track.RelativeAt(jd) : Vector3d.Zero;
        return new PathView(at + new Vector3d(3_000, -3_500, 2_000) / AuKm, PixelsPerRadian(1150));
    }

    /// <summary>The app's view is 45 degrees wide.</summary>
    private static double PixelsPerRadian(double width) => width / 2 / Math.Tan(22.5 * Math.PI / 180);

    /// <summary>Craft, frame and clock: launch, flybys, cruise in every label, the ends of windows, today and the last day.</summary>
    public static TheoryData<int, string, string> Views => new()
    {
        { -31, Sun, "1977-09-05 14:10" }, { -31, "399", "1977-09-05 14:10" }, { -31, "399", "1977-09-08 12:00" },
        { -31, Sun, "1978-06-01" },
        { -31, Sun, "1979-03-05 12:04" }, { -31, "599", "1979-03-05 12:04" }, { -31, "599", "1979-02-01 01:00" },
        { -31, Sun, "1980-11-12 05:40" }, { -31, "699", "1980-11-12 05:40" }, { -31, "699", "1980-11-12 23:46" },
        { -31, Sun, "1990-02-14 04:48" }, { -31, Sun, "2026-12-15" }, { -31, Sun, "2049-12-31" },
        { -32, Sun, "1977-08-20 15:40" }, { -32, "399", "1977-08-21" },
        { -32, "599", "1979-07-09 22:29" }, { -32, Sun, "1981-08-26 03:24" }, { -32, "699", "1981-08-26 03:24" },
        { -32, Sun, "1984-01-01" }, { -32, "799", "1986-01-24 17:59" }, { -32, Sun, "1989-08-25 03:56" },
        { -32, "899", "1989-08-25 03:56" }, { -32, "899", "1989-08-25 09:10" }, { -32, Sun, "2026-12-15" },
    };

    // ------------------------------------------------------------------ the line

    [Theory, MemberData(nameof(Views))]
    public void TheLineEndsExactlyAtTheCraft(int craft, string frame, string date)
    {
        double now = Jd(date);
        var track = Track(craft);
        var (from, to) = PathLines.Span(track, frame, now);
        var (past, future) = PathLines.Build(track, frame, now, from, to, Planets.PositionAt, Near(craft, frame, now));
        var expected = frame == Sun ? HelioAt(track, now) : track.RelativeAt(now);
        Assert.Equal(expected, past[^1]);
        Assert.Equal(expected, future[0]);
        Assert.Equal(0, past.Count % 2);
        Assert.Equal(0, future.Count % 2);
    }

    /// <summary>Every point is on the path at its date; the past holds only earlier dates and the future only later ones.</summary>
    [Theory, MemberData(nameof(Views))]
    public void EveryPointIsOnThePath(int craft, string frame, string date)
    {
        double now = Jd(date);
        var track = Track(craft);
        var (past, future) = Line(craft, frame, now);
        Assert.All(past, p => Assert.True(p.Jd <= now));
        Assert.All(future, p => Assert.True(p.Jd >= now));
        double windowEnd = track.Stretches.Single(s => s.Start <= now && now < s.End).End;
        foreach (var p in past.Concat(future))
        {
            if (frame == Sun) Assert.Equal(HelioAt(track, p.Jd), p.At);
            else if (p.Jd < windowEnd) Assert.Equal(track.RelativeAt(p.Jd), p.At); // the planet-centered line is the track itself
            else Assert.True((p.At - (HelioAt(track, p.Jd) - Planets.PositionAt(frame, p.Jd))).Length * AuKm < 1);
        }
        var all = past.Concat(future).ToList();
        Assert.True(all.Zip(all.Skip(1)).All(p => p.First.Jd <= p.Second.Jd), "the points are in order of date");
    }

    [Fact]
    public void APlanetsLineIsItsFlybyWindowOnly()
    {
        var track = Track(-31);
        var window = track.Stretches.Single(s => s.CenterId == "699");
        var (past, future) = Line(-31, "699", Jd("1980-11-12 23:46"));
        Assert.Equal(window.Start, past[0].Jd);
        Assert.Equal(window.End, future[^1].Jd);
        Assert.Equal((window.Start, window.End), PathLines.Span(track, "699", Jd("1980-11-12 23:46")));
        Assert.Equal((track.StartJd, track.EndJd), PathLines.Span(track, Sun, Jd("1980-11-12 23:46")));
    }

    /// <summary>Tracked stretches are drawn without a break. In the others each gap is at least as long as the dashes beside it, on average.</summary>
    [Theory, MemberData(nameof(Views))]
    public void OnlyTrackedStretchesAreSolid(int craft, string frame, string date)
    {
        double now = Jd(date);
        var (past, future) = Line(craft, frame, now);
        var pieces = Pieces(past.Concat(future).ToList());
        foreach (var s in Track(craft).Stretches.Where(s => frame == Sun || s.CenterId == frame))
        {
            var inside = pieces.Where(p => p.Start < s.End && p.End > s.Start).ToList();
            if (s.Label.IsSolid())
            {
                double at = s.Start;
                foreach (var (start, end) in inside) { Assert.True(start <= at); at = end; }
                Assert.True(at >= s.End);
                continue;
            }
            // Strictly inside: a dash never reaches a change of label, so a gap shows there too.
            var dashes = Joined(inside);
            bool HasCraft((double Start, double End) d) => d.Start <= now && now <= d.End;
            Assert.All(dashes, d => Assert.True(HasCraft(d) || d.Start > s.Start && d.End < s.End, $"a dash reaches the end of its stretch at {d}"));
            foreach (var (a, b) in dashes.Zip(dashes.Skip(1)))
            {
                if (HasCraft(a) || HasCraft(b)) continue;
                double gap = b.Start - a.End, mean = (a.End - a.Start + b.End - b.Start) / 2;
                Assert.True(gap > 0.999 * mean, $"a gap of {gap} days beside dashes of {mean}"); // wider where a piece is too small to show
            }
        }
    }

    [Theory, MemberData(nameof(Views))]
    public void NoDrawnPieceCrossesAChangeOfLabel(int craft, string frame, string date)
    {
        var (past, future) = Line(craft, frame, Jd(date));
        var changes = Track(craft).Stretches.Select(s => s.Start).Skip(1).ToList();
        foreach (var (start, end) in Pieces(past.Concat(future).ToList()))
            Assert.DoesNotContain(changes, c => start < c && c < end);
    }

    /// <summary>
    /// However far the view is zoomed, in on the craft, on a planet or on any other place along the path, a dash is short beside what the view
    /// shows: at most 64 pixels, and no longer than a third of its distance from the craft, unless it is under 32 pixels.
    /// </summary>
    [Theory, MemberData(nameof(Views))]
    public void DashesAreShortOnScreen(int craft, string frame, string date)
    {
        double now = Jd(date);
        var track = Track(craft);
        var near = Near(craft, frame, now);
        var (from, to) = PathLines.Span(track, frame, now);
        var eyes = new List<Vector3d> { near.Eye, near.Eye * 1.5, near.Eye * 4 };
        for (int k = 1; k < 8; k++) // 20,000 km from other places on the path
            eyes.Add(PathLines.PositionIn(track, frame, from + (to - from) * k / 8, Planets.PositionAt) + new Vector3d(12_000, 14_000, -8_000) / AuKm);
        foreach (var eye in eyes)
        {
            var (past, future) = Line(craft, frame, now, near with { Eye = eye });
            Assert.True(past.Count + future.Count <= 6_000);
            var all = past.Concat(future).ToList();
            foreach (var (start, end) in Joined(Pieces(all)))
            {
                if (track.LabelAt(start).IsSolid()) continue;
                Vector3d At(double t) => PathLines.PositionIn(track, frame, t, Planets.PositionAt);
                double pixels = 0;
                for (int k = 0; k < 16; k++)
                {
                    Vector3d a = At(start + (end - start) * k / 16) - eye, b = At(start + (end - start) * (k + 1) / 16) - eye;
                    pixels += Math.Atan2(Vector3d.Cross(a, b).Length, Vector3d.Dot(a, b)) * near.PixelsPerRadian;
                }
                Assert.True(pixels < 64, $"a dash of {pixels:F0} pixels at {start}");
            }
        }
    }

    // ------------------------------------------------------------------ dashes on screen

    /// <summary>A camera that looks at a point, as the app's does, and the size of its view.</summary>
    private sealed record Camera(Vector3d Eye, Vector3d Target, double Width, double Height)
    {
        public PathView View => new(Eye, PixelsPerRadian(Width));

        /// <summary>Where a point shows, in pixels from the middle, or null outside the view.</summary>
        public (double X, double Y)? Project(Vector3d p)
        {
            var forward = (Target - Eye).Normalized();
            var right = Vector3d.Cross(forward, new Vector3d(0, 0, 1)).Normalized();
            var d = p - Eye;
            double depth = Vector3d.Dot(d, forward), f = PixelsPerRadian(Width);
            if (depth <= 0) return null;
            double x = Vector3d.Dot(d, right) / depth * f, y = Vector3d.Dot(d, Vector3d.Cross(right, forward)) / depth * f;
            return Math.Abs(x) <= Width / 2 && Math.Abs(y) <= Height / 2 ? (x, y) : null;
        }
    }

    /// <summary>Whole path: the Sun in the middle and the path so far, or at least Jupiter's orbit, in the view.</summary>
    private static Camera WholePath(int craft, double now, Vector3d from, double width, double height)
    {
        double radius = Math.Max(5.5, HelioAt(Track(craft), now).Length);
        return new Camera(from.Normalized() * (radius * PixelsPerRadian(width) / (Math.Min(width, height) / 2)), Vector3d.Zero, width, height);
    }

    /// <summary>Ride along, from beyond the craft and a little to the side, so that the Sun is in the view.</summary>
    private static Camera RideAlong(int craft, double now, double km, double width, double height)
    {
        var at = HelioAt(Track(craft), now);
        var side = Vector3d.Cross(at, new Vector3d(0, 0, 1)).Normalized();
        return new Camera(at + (at.Normalized() + side * 0.2).Normalized() * (km / AuKm), at, width, height);
    }

    public static TheoryData<int, string, double, double> Windows
    {
        get
        {
            var data = new TheoryData<int, string, double, double>();
            foreach (int craft in new[] { -31, -32 })
                foreach (string date in new[] { "1979-01-15", "1981-03-01", "1981-06-01", "1984-01-01", "1989-08-25", "1990-02-14", "2000-01-01", "2026-12-15", "2049-12-01" })
                {
                    data.Add(craft, date, 1150, 760);
                    data.Add(craft, date, 390, 500); // the 3D view of a 1000 by 640 window
                }
            return data;
        }
    }

    /// <summary>
    /// Only a tracked path may look solid. The past line is 3 pixels thick, so each gap must be at least 4 pixels wide on screen, in every
    /// stretch that is not tracked and is long enough there to hold one. The craft's marker, 16 pixels wide, hides the line under it.
    /// </summary>
    [Theory, MemberData(nameof(Windows))]
    public void GapsCanBeSeenOnScreen(int craft, string date, double width, double height)
    {
        double now = Jd(date);
        var cameras = new (string Name, Camera Camera)[]
        {
            ("whole, start view", WholePath(craft, now, new Vector3d(0, -11, 7.5), width, height)),
            ("whole, from above", WholePath(craft, now, new Vector3d(0, -0.01, 1), width, height)),
            ("whole, from the side", WholePath(craft, now, new Vector3d(1, 0.3, 0.2), width, height)),
            ("whole, twice as close", WholePath(craft, now, new Vector3d(0, -22, 15), width * 2, height * 2) with { Width = width, Height = height }),
            ("ride along, 4,000 km", RideAlong(craft, now, 4_000, width, height)),
            ("ride along, 1 AU", RideAlong(craft, now, AuKm, width, height)),
        };
        var problems = new List<string>();
        foreach (var (name, camera) in cameras)
        {
            var (past, future) = Line(craft, Sun, now, camera.View);
            var runs = Joined(Pieces(past.Concat(future).ToList()));
            var text = new List<string>();
            foreach (var s in Track(craft).Stretches.Where(s => !s.Label.IsSolid()))
            {
                // What shows of the stretch on screen.
                double length = 0;
                (double X, double Y)? last = null;
                foreach (double jd in Enumerable.Range(0, 4_001).Select(k => s.Start + (s.End - s.Start) * k / 4_000)
                             .Concat(runs.SelectMany(r => new[] { r.Start, r.End }).Where(t => s.Start < t && t < s.End)).Order())
                {
                    var p = camera.Project(HelioAt(Track(craft), jd));
                    if (p is { } b && last is { } a) length += Distance(a, b);
                    last = p;
                }
                var gaps = new List<double>();
                for (int k = 0; k <= runs.Count; k++)
                {
                    double start = k == 0 ? s.Start : Math.Max(s.Start, runs[k - 1].End), end = k == runs.Count ? s.End : Math.Min(s.End, runs[k].Start);
                    if (!(start < end)) continue;
                    if (camera.Project(HelioAt(Track(craft), start)) is not { } from || camera.Project(HelioAt(Track(craft), end)) is null) continue;
                    if (camera.Project(HelioAt(Track(craft), now)) is { } marker && Distance(marker, from) < 8) continue; // under the craft's marker
                    // How far it opens. Where the path turns back on itself, as seen from here, its ends are nearer each other than that.
                    gaps.Add(Enumerable.Range(1, 16).Max(i => camera.Project(HelioAt(Track(craft), start + (end - start) * i / 16)) is { } p ? Distance(from, p) : 0));
                }
                if (length < 11) continue;
                double smallest = gaps.Count == 0 ? 0 : gaps.Min();
                text.Add($"{s.Label} from {s.Start:F0}: {length:F0} px, {gaps.Count} gaps, smallest {smallest:F1}, {gaps.Sum() / length:P0} open");
                if (smallest < 3.99 || gaps.Sum() < 0.25 * length) problems.Add($"{name}: {text[^1]}");
            }
            output.WriteLine($"{craft} {date} {width}x{height} {name}: {string.Join("; ", text)}");
        }
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static double Distance((double X, double Y) a, (double X, double Y) b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    /// <summary>Counts the points, finds the sharpest corner, and times the line in every view.</summary>
    [Theory, MemberData(nameof(Views))]
    public void TheLineIsSmoothAndLight(int craft, string frame, string date)
    {
        double now = Jd(date);
        var (past, future) = Line(craft, frame, now);
        int points = past.Count + future.Count;
        double sharpest = 0, at = 0;
        var all = past.Concat(future).ToList();
        for (int k = 0; k + 3 < all.Count; k += 2)
        {
            if (all[k + 1].Jd != all[k + 2].Jd) continue; // a gap
            Vector3d a = all[k + 1].At - all[k].At, b = all[k + 3].At - all[k + 2].At;
            if (a.Length * AuKm < 1 || b.Length * AuKm < 1) continue; // beside the craft, under its marker; too short to have a direction
            double corner = Math.Atan2(Vector3d.Cross(a, b).Length, Vector3d.Dot(a, b)) * 180 / Math.PI;
            if (corner > sharpest) (sharpest, at) = (corner, all[k + 1].Jd);
        }
        var watch = Stopwatch.StartNew();
        const int rounds = 20;
        for (int k = 0; k < rounds; k++) Line(craft, frame, now);
        output.WriteLine($"{craft} {frame} {date}: {past.Count} + {future.Count} points, sharpest {sharpest:F2} deg at {at:F2}, " +
                         $"{watch.Elapsed.TotalMilliseconds / rounds:F2} ms");
        Assert.True(points <= 6_000, $"{points} points");
        Assert.True(sharpest < 3, $"a corner of {sharpest:F2} degrees at {at}");
    }

    /// <summary>No date may stop the drawing: before launch everything is future, after the end everything is past.</summary>
    [Fact]
    public void OutsideThePathNothingThrows()
    {
        var track = Track(-31);
        var before = PathLines.Build(track, Sun, track.StartJd - 100, track.StartJd, track.EndJd, Planets.PositionAt, Near(-31, Sun, track.StartJd));
        Assert.Empty(before.Past);
        Assert.NotEmpty(before.Future);
        var after = PathLines.Build(track, Sun, track.EndJd + 100, track.StartJd - 5, track.EndJd + 5, Planets.PositionAt, Near(-31, Sun, track.EndJd));
        Assert.NotEmpty(after.Past);
        Assert.Empty(after.Future);
        var never = PathLines.Build(track, "799", track.StartJd, track.StartJd, track.EndJd, Planets.PositionAt, Near(-31, Sun, track.StartJd)); // Voyager 1 did not pass Uranus
        Assert.Empty(never.Past);
        Assert.Empty(never.Future);
    }

    [Fact]
    public void AtItsFirstAndLastMomentTheLineStillEndsAtTheCraft()
    {
        var track = Track(-32);
        var first = PathLines.Build(track, Sun, track.StartJd, track.StartJd, track.EndJd, Planets.PositionAt, Near(-31, Sun, track.StartJd));
        Assert.Empty(first.Past);
        Assert.Equal(HelioAt(track, track.StartJd), first.Future[0]);
        var last = PathLines.Build(track, Sun, track.EndJd, track.StartJd, track.EndJd, Planets.PositionAt, Near(-31, Sun, track.StartJd));
        Assert.Empty(last.Future);
        Assert.Equal(HelioAt(track, track.EndJd), last.Past[^1]);
    }

    /// <summary>The drawn pieces as dates.</summary>
    private static List<(double Start, double End)> Pieces(IReadOnlyList<PathLines.Point> points) =>
        Enumerable.Range(0, points.Count / 2).Select(k => (points[2 * k].Jd, points[2 * k + 1].Jd)).ToList();

    /// <summary>Pieces that touch, joined into dashes.</summary>
    private static List<(double Start, double End)> Joined(List<(double Start, double End)> pieces)
    {
        var dashes = new List<(double Start, double End)>();
        foreach (var p in pieces)
            if (dashes.Count > 0 && dashes[^1].End == p.Start) dashes[^1] = (dashes[^1].Start, p.End);
            else dashes.Add(p);
        return dashes;
    }

    // ------------------------------------------------------------------ down to the ground

    private static readonly IReadOnlyList<Mission> Landings = MissionCatalog.All.Where(m => m.LandsFarFromHome() && m.Landing is { BodyFixedKm: null }).ToArray();

    private static double Tt(DateTime utc) => AstroTime.ToJulianDayTT(utc);

    /// <summary>
    /// Pathfinder's last days have four labels one after another. The line around Mars is all of them at any date, each still solid or dashed as its own label
    /// says. (It was only the one that held the date, so it shrank to 49 seconds on the way down.)
    /// </summary>
    [Theory]
    [InlineData("1997-07-04 16:45:00")]
    [InlineData("1997-07-04 16:51:40")]
    [InlineData("1997-07-04 16:53:00")]
    [InlineData("1997-07-04 16:56:30")]
    public void PathfindersLineAroundMarsDoesNotShrinkOnTheWayDown(string date)
    {
        double now = Tt(DateTime.Parse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal));
        var m = Landings.Single(x => x.Id == "pathfinder");
        var track = Track(m.NaifId);
        var around = track.Stretches.Where(s => s.CenterId == "499").ToList();
        Assert.Equal(4, around.Count);
        Assert.Equal((around[0].Start, track.EndJd), PathLines.Span(track, "499", now));

        var view = new PathView(track.RelativeAt(now) + new Vector3d(900, -1_000, 600) / AuKm, PixelsPerRadian(1150));
        var (past, future, _) = PathLines.BuildDated(track, "499", now, around[0].Start, track.EndJd, Planets.PositionAt, view, null, PathLines.ShortestToTheGroundAu);
        Assert.Equal(around[0].Start, past[0].Jd);
        Assert.Equal(track.RelativeAt(now), past[^1].At);
        Assert.Equal(track.RelativeAt(now), future[0].At);
        var runs = Joined(Pieces(past.Concat(future).ToList()));
        foreach (var s in around)
        {
            double drawn = runs.Sum(r => Math.Max(0, Math.Min(r.End, s.End) - Math.Max(r.Start, s.Start))) / (s.End - s.Start);
            output.WriteLine($"{s.Label}, {(s.End - s.Start) * 86400:N0} s: {drawn:P0} drawn");
            if (s.Label.IsSolid()) Assert.Equal(1, drawn, 1e-9);
            else if (s.End == track.EndJd && (track.EndJd - now) * 1440 > 6) Assert.Equal(0, drawn); // the last 9 km, four pixels from so far off: no room for a dash
            else Assert.InRange(drawn, 0.2, 0.75);
        }
    }

    /// <summary>
    /// The path bends from almost level to straight down within a few km. No corner of the line that is drawn is sharper than 3 degrees, also where the part
    /// over the turning ground begins, and after the landing. A corner that moves the line by less than a pixel does not count.
    /// </summary>
    [Fact]
    public void ThePathToTheGroundHasNoCorners()
    {
        foreach (var m in Landings)
        {
            var craft = Spacecraft.For(m.Main, Planets);
            var line = new MissionLine(craft, new LandingView(m, craft));
            double landed = Tt(m.Landing!.TouchdownUtc), entry = Tt(m.Events.Last(e => e.Utc < m.Landing.TouchdownUtc).Utc);
            foreach (var (now, name) in new[] { (entry - 35 / 1440.0, "35 min before the entry"), (entry - 15 / 1440.0, "15 min before"), (entry - 9 / 1440.0, "9 min before"), (entry, "entry"),
                         (entry + 2 / 1440.0, "2 min after"), (landed - 3 / 1440.0, "3 min before the touchdown"), (landed - 1 / 1440.0, "1 min before"), (landed + 0.2, "on the ground") })
                foreach (double km in new[] { 400.0, 1_500, 15_000 })
                {
                    var origin = craft.RelativePositionAt(now);
                    var view = new PathView(new Vector3d(0.6, -0.64, 0.48) * (km / AuKm), PixelsPerRadian(1150));
                    line.Update(now, PathFrame.Flyby, origin, view);
                    Assert.Equal(m.Landing.BodyId, line.FrameBodyId);
                    var points = line.InScene(line.Past).Concat(line.InScene(line.Future)).ToList();
                    double Pixels(Vector3d a, Vector3d b) => Math.Atan2(Vector3d.Cross(a - view.Eye, b - view.Eye).Length, Vector3d.Dot(a - view.Eye, b - view.Eye)) * view.PixelsPerRadian;
                    double sharpest = 0, at = 0;
                    for (int k = 0; k + 3 < points.Count; k += 2)
                    {
                        if ((points[k + 1] - points[k + 2]).Length * AuKm > 1e-3) continue; // a gap
                        Vector3d a = points[k + 1] - points[k], b = points[k + 3] - points[k + 2];
                        double corner = Math.Atan2(Vector3d.Cross(a, b).Length, Vector3d.Dot(a, b));
                        if (Math.Min(Pixels(points[k], points[k + 1]), Pixels(points[k + 2], points[k + 3])) * Math.Sin(Math.Min(corner, Math.PI / 2)) < 1) continue;
                        if (corner * 180 / Math.PI > sharpest) (sharpest, at) = (corner * 180 / Math.PI, points[k + 1].Length * AuKm);
                    }
                    output.WriteLine($"{m.Name}, {name}, from {km:N0} km: {points.Count} points, sharpest {sharpest:F2} degrees, {at:N0} km from the craft");
                    Assert.True(points.Count <= 6_000);
                    Assert.True(sharpest < 3, $"{m.Name}, {name}, from {km:N0} km: a corner of {sharpest:F2} degrees, {at:N0} km from the craft");
                }
        }
    }

    /// <summary>Seen from the planet the path ends at the landing place until the craft stands there, and then goes (PathEndTests). Seen from the Sun it stays, as it was flown.</summary>
    [Fact]
    public void TheFlownPathStaysAfterTheLanding()
    {
        foreach (var m in Landings)
        {
            var craft = Spacecraft.For(m.Main, Planets);
            var line = new MissionLine(craft, new LandingView(m, craft));
            double landed = Tt(m.Landing!.TouchdownUtc);
            var planet = Planets.PositionAt(m.Landing.BodyId, landed);
            bool Update(double jd, PathFrame frame) => line.Update(jd, frame, Vector3d.Zero,
                new PathView(frame == PathFrame.Sun ? planet + new Vector3d(1, 1, 1) : Planets.PositionAt(m.Landing.BodyId, jd) + new Vector3d(1e-4, 0, 0), 1400));

            foreach (double minutes in new[] { 9.0, 4, 1 }) // before the touchdown the line ahead leads to the landing place too, where that is now
            {
                double now = landed - minutes / 1440;
                Update(now, PathFrame.Flyby);
                Assert.True((line.InScene(line.Past).Last() - craft.RelativePositionAt(now)).Length * AuKm < 0.1);
                var ahead = line.InScene(line.Future).Last() - Planets.PositionAt(m.Landing.BodyId, now) - m.Landing.FromCenterAt(now);
                Assert.True(ahead.Length * AuKm < (m.Id is "pathfinder" or "tianwen-1" ? 600 : craft.Track.LabelAt(now) == PathLabel.Calculated ? 10 : 0.1), $"{m.Name}: {ahead.Length * AuKm:F1} km"); // a dashed line ends with half a gap, 40 pixels here
            }
            Assert.True(Update(landed, PathFrame.Flyby));
            Assert.Equal(m.Landing.BodyId, line.FrameBodyId);
            Assert.Empty(line.Future);
            var end = line.InScene(line.Past).Last();
            var site = Planets.PositionAt(m.Landing.BodyId, landed) + m.Landing.FromCenterAt(landed);
            Assert.True((end - site).Length * AuKm < 0.1, $"{m.Name}: {(end - site).Length * AuKm:F2} km from the landing place");
            Assert.True(Update(landed + 400, PathFrame.Sun));
            Assert.Equal("10", line.FrameBodyId);
            Assert.Empty(line.Future);
            Assert.True((line.InScene(line.Past).Last() - planet - m.Landing.FromCenterAt(landed)).Length * AuKm < 0.1); // where the planet was then
            int builds = line.Builds;
            Update(landed + 401, PathFrame.Sun);
            Assert.Equal(builds, line.Builds);
            Assert.False(Update(Tt(m.EndUtc) + 1, PathFrame.Sun)); // it looks back
            Assert.NotEmpty(line.Past);
            Assert.True(Update(Tt(m.EndUtc) + 1, PathFrame.Flyby)); // nothing is shown any more
            Assert.Null(line.FrameBodyId);
        }
    }

    /// <summary>During Tianwen-1's three months in orbit the path to Mars stays drawn, and nothing is drawn across the gap.</summary>
    [Fact]
    public void InOrbitThePathFlownStays()
    {
        var m = Landings.Single(x => x.Id == "tianwen-1");
        var craft = Spacecraft.For(m.Main, Planets);
        var track = craft.Track;
        var (before, after) = track.Stretches.Zip(track.Stretches.Skip(1)).Single(p => p.First.End != p.Second.Start);
        var line = new MissionLine(craft, new LandingView(m, craft));
        foreach (double now in new[] { before.End + 1e-3, (before.End + after.Start) / 2, after.Start - 1e-3 })
        {
            var view = new PathView(new Vector3d(1e-4, 0, 0), 1400);
            line.Update(now, PathFrame.Flyby, Planets.PositionAt("499", now), view); // so Mars is at (0,0,0)
            var flown = line.InScene(line.Past).ToList();
            Assert.Equal("499", line.FrameBodyId);
            Assert.Empty(line.Future); // the descent is three months off, and Mars will have turned
            Assert.InRange(flown[0].Length, 0.001, track.RelativeAt(before.Start).Length); // it comes from far off
            Assert.InRange((flown[^1] - track.RelativeAt(before.End)).Length * AuKm, 0, 3_000);

            line.Update(now, PathFrame.Sun, Vector3d.Zero, view);
            Assert.Equal("10", line.FrameBodyId);
            Assert.InRange((line.Past[^1] - HelioAt(track, before.End)).Length * AuKm, 0, 5e6); // the last dash
            Assert.All(line.Future, p => Assert.InRange((p - HelioAt(track, track.EndJd)).Length * AuKm, 0, 1e5 + 25 * 3600));
        }
    }

    // ------------------------------------------------------------------ keeping the line up to date

    /// <summary>A camera this far from the craft, with the scene's origin at the Sun.</summary>
    private static PathView From(int craft, double jd, double au) =>
        new(HelioAt(Track(craft), jd) + new Vector3d(0.6, -0.64, 0.48) * au, PixelsPerRadian(1150));

    [Fact]
    public void TheLineIsRebuiltOnlyWhenTheCraftMovedEnoughToShow()
    {
        var track = Track(-31);
        var line = new MissionLine(track, WithMoons.PositionAt);
        double now = Jd("2026-12-15"), hour = 1 / 24.0; // 61,000 km an hour
        PathView far = From(-31, now, 200), close = From(-31, now - hour, 2_000 / AuKm);
        bool Update(double jd, PathView view) => line.Update(jd, PathFrame.Sun, Vector3d.Zero, view);
        Assert.True(Update(now, far));
        Assert.Equal(1, line.Builds);
        Assert.False(Update(now, far)); // nothing changed
        int points = line.Past.Count + line.Future.Count;

        // Too little to see from 200 AU, but the line still ends exactly at the craft, forward and backward.
        foreach (double later in new[] { hour, -hour })
        {
            Assert.True(Update(now + later, far));
            Assert.Equal(1, line.Builds);
            Assert.Equal(HelioAt(track, now + later), line.Past[^1]);
            Assert.Equal(HelioAt(track, now + later), line.Future[0]);
            Assert.Equal(points, line.Past.Count + line.Future.Count);
        }

        // The camera comes close with the clock stopped: now the same move would show.
        Assert.True(Update(now - hour, close));
        Assert.Equal(2, line.Builds);
        Assert.Equal(HelioAt(track, now - hour), line.Past[^1]);
        // And a long move shows from anywhere.
        Assert.True(Update(now + 100, far));
        Assert.Equal(3, line.Builds);
    }

    /// <summary>With the clock stopped, a zoom or a wider window changes the dashes. A camera that hardly moves changes nothing.</summary>
    [Fact]
    public void TheDashesFollowTheCamera()
    {
        double now = Jd("1990-02-14");
        var line = new MissionLine(Track(-31), WithMoons.PositionAt);
        bool Update(double au, double pixels = 1150) =>
            line.Update(now, PathFrame.Sun, Vector3d.Zero, From(-31, now, au) with { PixelsPerRadian = PixelsPerRadian(pixels) });
        Assert.True(Update(100));
        Assert.False(Update(100.1));
        Assert.True(Update(80));
        Assert.True(Update(80, 600));
        Assert.Equal(3, line.Builds);
    }

    /// <summary>
    /// During a smooth zoom or turn no dash creeps along the path: the ends of dashes are always at the same dates, apart from the one that
    /// reaches the craft, and from one picture to the next most dashes stay as they are.
    /// </summary>
    [Fact]
    public void DashesDoNotCrawlDuringAZoom()
    {
        double now = Jd("2000-01-01");
        var start = WholePath(-31, now, new Vector3d(0, -11, 7.5), 1150, 760);
        var before = new List<(double Start, double End)>();
        int kept = 0, all = 0;
        for (int step = 0; step < 120; step++)
        {
            var (past, future) = Line(-31, Sun, now, start.View with { Eye = start.Eye * Math.Pow(0.97, step) });
            var dashes = Joined(Pieces(past.Concat(future).ToList())).Where(d => !Track(-31).LabelAt(d.Start).IsSolid() && !(d.Start <= now && now <= d.End)).ToList();
            foreach (var d in dashes)
            {
                // A dash is the middle half, or for a whole stretch the middle quarter, of a piece cut by halving its stretch.
                var s = Track(-31).Stretches.Single(s => s.Start <= d.Start && d.Start < s.End);
                double pieces = Math.Log2((s.End - s.Start) / (2 * (d.End - d.Start)));
                Assert.Equal(Math.Round(pieces), pieces, 4);
                double place = (d.Start - s.Start) / (d.End - d.Start);
                Assert.Equal(Math.Round(2 * place), 2 * place, 3);
            }
            if (step > 0) { all += dashes.Count; kept += dashes.Count(before.Contains); }
            before = dashes;
        }
        output.WriteLine($"{kept} of {all} dashes stayed from one step of 3% to the next");
        Assert.True(kept > 0.85 * all); // each doubling in size cuts every dash in two, so about one in ten must change in a step
    }

    /// <summary>With the clock running, the kept line is the same as one built from nothing, and quicker to build.</summary>
    [Theory]
    [InlineData(-31, "1980-01-01", PathFrame.Sun)]
    [InlineData(-32, "1984-01-01", PathFrame.Sun)]
    [InlineData(-32, "1989-08-24", PathFrame.Flyby)]
    [InlineData(-31, "2026-12-15", PathFrame.Sun)]
    public void ARunningLineIsTheSameAsAFreshOne(int craft, string date, PathFrame seenFrom)
    {
        var track = Track(craft);
        var line = new MissionLine(track, WithMoons.PositionAt);
        double now = Jd(date);
        var view = new PathView(new Vector3d(1_200, -1_280, 960) / AuKm, PixelsPerRadian(1150)); // riding along
        line.Update(now, seenFrom, HelioAt(track, now), view);
        const int steps = 400;
        var watch = Stopwatch.StartNew();
        for (int k = 0; k < steps; k++) line.Update(now += 0.003, seenFrom, HelioAt(track, now), view);
        output.WriteLine($"{craft} {date}: {watch.Elapsed.TotalMilliseconds / steps:F2} ms a step, {line.Past.Count + line.Future.Count} points");
        Assert.Equal(steps + 1, line.Builds);

        string frame = seenFrom == PathFrame.Flyby ? track.CenterIdAt(now) : Sun;
        var (from, to) = PathLines.Span(track, frame, now);
        var (past, future) = PathLines.Build(track, frame, now, from, to, Planets.PositionAt, view with { Eye = view.Eye - line.CenterInScene });
        Assert.Equal(past, line.Past);
        Assert.Equal(future, line.Future);
    }

    [Fact]
    public void TheFrameFollowsTheFlybyWindow()
    {
        var track = Track(-31);
        var line = new MissionLine(track, WithMoons.PositionAt);
        double flyby = Jd("1979-03-05 12:04");
        bool Update(double jd, PathFrame seenFrom) => line.Update(jd, seenFrom, Vector3d.Zero, From(-31, flyby, 0.001));
        Update(flyby, PathFrame.Flyby);
        Assert.Equal("599", line.FrameBodyId);
        Assert.Equal(track.RelativeAt(flyby), line.Past[^1]);

        Update(flyby, PathFrame.Sun); // the whole path, with the clock stopped
        Assert.Equal(Sun, line.FrameBodyId);
        Assert.Equal(HelioAt(track, flyby), line.Past[^1]);

        Update(Jd("1980-01-01"), PathFrame.Flyby); // no planet near: seen from the Sun
        Assert.Equal(Sun, line.FrameBodyId);

        Update(Jd("1970-01-01"), PathFrame.Flyby); // not launched: no line
        Assert.Null(line.FrameBodyId);
        Assert.Empty(line.Past);
        Assert.Empty(line.Future);
        Assert.False(Update(Jd("1971-01-01"), PathFrame.Flyby));
        Update(double.NaN, PathFrame.Flyby);
        Update(Jd("2060-01-01"), PathFrame.Flyby);
        Assert.Empty(line.Past);

        Update(flyby, PathFrame.Flyby); // and back
        Assert.Equal("599", line.FrameBodyId);
        Assert.Equal(track.RelativeAt(flyby), line.Future[0]);
    }

    /// <summary>Whatever the scene is centered on, and wherever the path is seen from, the drawn line ends at the craft's marker.</summary>
    [Theory]
    [InlineData(-31, "1979-03-05 12:04", "599")]
    [InlineData(-32, "1989-08-25 03:56", "899")]
    [InlineData(-31, "1977-09-06", "399")]
    [InlineData(-31, "2026-12-15", "399")]
    public void TheLineMeetsTheCraftInTheScene(int craft, string date, string planet)
    {
        var track = Track(craft);
        double now = Jd(date), later = now + 0.01;
        foreach (string center in new[] { Sun, planet, "craft" })
            foreach (var seenFrom in new[] { PathFrame.Sun, PathFrame.Flyby })
            {
                var line = new MissionLine(track, WithMoons.PositionAt);
                foreach (double jd in new[] { now, later })
                {
                    var origin = center == "craft" ? HelioAt(track, jd) : Planets.PositionAt(center, jd);
                    var marker = HelioAt(track, jd) - origin;
                    Assert.True(line.Update(jd, seenFrom, origin, new PathView(marker + new Vector3d(0, -5_000, 0) / AuKm, 1_000)));
                    // Within a meter: 170 AU from the Sun, double precision is good to a few centimeters.
                    Assert.InRange((line.InScene(line.Past).Last() - marker).Length * AuKm, 0, 0.001);
                    Assert.InRange((line.InScene(line.Future).First() - marker).Length * AuKm, 0, 0.001);
                }
                // Moving only the origin moves the line, but does not build it again.
                int builds = line.Builds;
                var sun = new PathView(HelioAt(track, later) + new Vector3d(0, -5_000, 0) / AuKm, 1_000);
                line.Update(later, seenFrom, Vector3d.Zero, sun);
                Assert.InRange((line.InScene(line.Past).Last() - HelioAt(track, later)).Length * AuKm, 0, 0.001);
                Assert.Equal(builds, line.Builds);
            }
    }

    /// <summary>The planet's present position plus the planet-centered line is the Sun-centered craft, so switching frames moves nothing.</summary>
    [Fact]
    public void SwitchingFramesDoesNotMoveTheCraft()
    {
        foreach (var (craft, frame, date) in Views.Select(v => ((int)v[0], (string)v[1], (string)v[2])).Where(v => v.Item2 != Sun))
        {
            double now = Jd(date);
            var seenFromPlanet = Planets.PositionAt(frame, now) + Line(craft, frame, now).Past[^1].At;
            Assert.True((seenFromPlanet - Line(craft, Sun, now).Past[^1].At).Length * AuKm < 0.001);
        }
    }

    // ------------------------------------------------------------------ years in orbit

    private const int Cassini = -82, Huygens = -150;

    /// <summary>Cassini's 13 years centered on Saturn, from the first stretch around it to the last.</summary>
    private static (double Start, double End) AtSaturn()
    {
        var saturn = Track(Cassini).Stretches.Where(s => s.CenterId == "699").ToList();
        return (saturn.Min(s => s.Start), saturn.Max(s => s.End));
    }

    private static double FromSaturnKm(double jd) => Track(Cassini).RelativeAt(jd).Length * AuKm;

    /// <summary>
    /// The farthest point of each of Cassini's orbits around Saturn, in order: each is farther than the hours around it, and between two of them it comes
    /// in by at least a tenth. 293 of them make NASA's 294 orbits, from the arrival to the end. A flyby window shorter than a long stay in orbit has none, and
    /// they are found once.
    /// </summary>
    [Fact]
    public void ApoapsesAreTheFarthestPointOfEachOrbit()
    {
        var track = Track(Cassini);
        var watch = Stopwatch.StartNew();
        var apoapses = track.ApoapsesIn(AtSaturn());
        output.WriteLine($"{apoapses.Count} apoapses in {watch.Elapsed.TotalMilliseconds:F0} ms; the first {apoapses[0] - 2451545:F2}, the farthest {apoapses.Max(FromSaturnKm):N0} km");
        Assert.Equal(293, apoapses.Count);
        foreach (double a in apoapses)
            foreach (double off in new[] { 1 / 24.0, 0.25, 1 })
                Assert.True(FromSaturnKm(a) >= FromSaturnKm(a - off) && FromSaturnKm(a) >= FromSaturnKm(a + off), $"{a}: not the farthest within {off} days");
        foreach (var (a, b) in apoapses.Zip(apoapses.Skip(1)))
        {
            Assert.True(b - a > 5, $"{a} and {b} are {b - a:F1} days apart");
            double nearest = Enumerable.Range(1, 99).Min(k => FromSaturnKm(a + (b - a) * k / 100));
            Assert.True(nearest < 0.9 * Math.Min(FromSaturnKm(a), FromSaturnKm(b)), $"no periapsis between {a} and {b}");
        }
        watch.Restart();
        Assert.Same(apoapses, track.ApoapsesIn(AtSaturn()));
        Assert.True(watch.Elapsed.TotalMilliseconds < 5);

        Assert.Empty(Track(-31).ApoapsesIn((Track(-31).Stretches.Single(s => s.CenterId == "699").Start, Track(-31).Stretches.Single(s => s.CenterId == "699").End)));
        Assert.Empty(Track(Huygens).ApoapsesIn((Track(Huygens).StartJd, Track(Huygens).EndJd)));
        var (start, end) = AtSaturn();
        Assert.Empty(track.ApoapsesIn((start + 200, end))); // not a run of the path
    }

    /// <summary>Riding along in a long stay, the line is the orbit that the craft is on and the one before: from the second apoapsis behind to the next one ahead.</summary>
    [Theory]
    [InlineData("2004-07-20")]
    [InlineData("2004-12-25 02:00")]
    [InlineData("2012-03-15")]
    [InlineData("2017-09-14")]
    public void LongOrbitLineShowsTwoOrbits(string date)
    {
        var track = Track(Cassini);
        double now = Jd(date);
        var run = AtSaturn();
        var apoapses = track.ApoapsesIn(run);
        int k = apoapses.Count(a => a <= now);
        var (from, to) = PathLines.Span(track, "699", now);
        Assert.Equal(k >= 2 ? apoapses[k - 2] : run.Start, from);
        Assert.Equal(k < apoapses.Count ? apoapses[k] : run.End, to);
        Assert.Equal(PathLines.Span(track, "699", now), PathLines.Span(track, "699", now));

        var watch = Stopwatch.StartNew();
        var (past, future, _) = PathLines.BuildDated(track, "699", now, from, to, Planets.PositionAt, Near(Cassini, "699", now));
        double ms = watch.Elapsed.TotalMilliseconds;
        output.WriteLine($"{date}: {to - from:F1} days, {past.Count + future.Count} points in {ms:F1} ms");
        Assert.Equal(from, past[0].Jd);
        Assert.Equal(to, future[^1].Jd);
        Assert.Equal(track.RelativeAt(now), past[^1].At);
        Assert.Equal(track.RelativeAt(now), future[0].At);
        Assert.True(ms < 50, $"{ms:F0} ms");

        // The orbit that it is on, for the whole path.
        var orbit = PathLines.OrbitAt(track, "699", now)!.Value;
        Assert.Equal((k >= 1 ? apoapses[k - 1] : run.Start, to), orbit);
    }

    /// <summary>
    /// Riding along in a long stay, the line of two orbits is not built again at every step, as it was (718 pieces, +30% of the app's own work in 2012): it is
    /// split again at the craft, and built again only when the craft passes the next apoapsis, when the view changes, or when the craft has moved by a tenth
    /// of the camera's distance, so that the pieces near it stay fine. At every step it ends at the craft, covers the same dates, and is nowhere farther from
    /// the path than one built from nothing by half a pixel.
    /// </summary>
    [Theory]
    [InlineData("2012-03-15", 585_000, 20)] // the app's ride-along camera then: 201 builds before
    [InlineData("2012-03-15", 5_000, 50)]
    [InlineData("2005-07-14 16:00", 5_000, 100)] // on the way in to Enceladus: near the camera the craft soon moves by a tenth of its distance
    public void ARunningLineInALongStayIsSplitAgainNotBuilt(string date, double cameraKm, int mostBuilds)
    {
        var track = Track(Cassini);
        var line = new MissionLine(track, WithMoons.PositionAt);
        double now = Jd(date);
        var offset = new Vector3d(0.6, -0.64, 0.48) * (cameraKm / AuKm); // riding along: the camera keeps its place beside the craft
        var view = new PathView(offset, PixelsPerRadian(1150));
        line.Update(now, PathFrame.Flyby, HelioAt(track, now), view);
        const int steps = 200;
        double stepDays = cameraKm > 100_000 ? 0.01 : 0.0002; // the bench's steps; near the craft, a clock slowed for an event (720 s a second, 24 s a frame)
        double more = 0, worst = 0, worstFresh = 0;
        var watch = Stopwatch.StartNew();
        for (int k = 1; k <= steps; k++)
        {
            line.Update(now += stepDays, PathFrame.Flyby, HelioAt(track, now), view);
            Assert.Equal(track.RelativeAt(now), line.Past[^1]);
            Assert.Equal(track.RelativeAt(now), line.Future[0]);
            Assert.Equal(PathLines.Span(track, "699", now), line.Span);
            if (k % 20 != 0) continue;
            var off = PixelsOffThePath(track, line, now, view);
            (more, worst, worstFresh) = (Math.Max(more, off.More), Math.Max(worst, off.Kept), Math.Max(worstFresh, off.Fresh));
        }
        double ms = watch.Elapsed.TotalMilliseconds / steps;
        output.WriteLine($"{date}, camera {cameraKm:N0} km: {line.Builds} builds in {steps} steps, {ms:F2} ms a step, " +
                         $"{line.Past.Count + line.Future.Count} points; the path is at most {more:F3} pixels farther off the line than off one built from nothing " +
                         $"(at most {worst:F3} and {worstFresh:F3})");
        Assert.True(line.Builds <= mostBuilds, $"{line.Builds} builds");
        Assert.True(more < 0.5, $"{more:F3} pixels");

        // Past the next apoapsis: the line is of the next two orbits, built again.
        var (builds, until) = (line.Builds, line.Span.To);
        while (now < until + 0.01) line.Update(now += 0.05, PathFrame.Flyby, HelioAt(track, now), view);
        Assert.True(line.Builds > builds);
        Assert.Equal(PathLines.Span(track, "699", now), line.Span);
        Assert.True(PixelsOffThePath(track, line, now, view).More < 0.5);

        // A change of the view (another size of the window) builds it again at once.
        builds = line.Builds;
        line.Update(now += stepDays, PathFrame.Flyby, HelioAt(track, now), view with { PixelsPerRadian = view.PixelsPerRadian * 1.5 });
        Assert.Equal(builds + 1, line.Builds);
    }

    /// <summary>
    /// How far the path is from the line drawn, in pixels, at most more than from a line built from nothing for the same date and camera; and how far at most
    /// from either. The places on the path are a second apart at the craft and farther apart away from it, as the pieces are, each from the nearest piece.
    /// (A line built from nothing is itself up to a pixel off the path far from the craft, where its pieces are long.)
    /// </summary>
    private static (double More, double Kept, double Fresh) PixelsOffThePath(PathTrack track, MissionLine line, double now, PathView view)
    {
        var eye = view.Eye - line.CenterInScene;
        var (from, to) = PathLines.Span(track, "699", now);
        var (past, future, _) = PathLines.BuildDated(track, "699", now, from, to, Planets.PositionAt, view with { Eye = eye });
        var fresh = past.Concat(future).Select(p => p.At).ToList();
        var kept = line.Past.Concat(line.Future).ToList();
        var places = new List<Vector3d>();
        for (double seconds = 1; seconds < (to - from) * 86_400; seconds *= 1.03)
            foreach (double jd in new[] { now - seconds / 86_400, now + seconds / 86_400 })
                if (jd > from && jd < to) places.Add(track.RelativeAt(jd));
        double Off(List<Vector3d> pairs, Vector3d p)
        {
            double nearest = double.PositiveInfinity;
            for (int k = 0; k + 1 < pairs.Count; k += 2)
            {
                var (a, b) = (pairs[k], pairs[k + 1]);
                double t = Math.Clamp(Vector3d.Dot(p - a, b - a) / Math.Max(1e-40, (b - a).LengthSquared), 0, 1);
                nearest = Math.Min(nearest, (a + (b - a) * t - p).Length);
            }
            return nearest / (p - eye).Length * view.PixelsPerRadian;
        }
        var off = places.Select(p => (Kept: Off(kept, p), Fresh: Off(fresh, p))).ToList();
        return (off.Max(o => o.Kept - o.Fresh), off.Max(o => o.Kept), off.Max(o => o.Fresh));
    }

    /// <summary>
    /// Riding along with Cassini in its cruise, the line is seen from the Sun and runs on to the end of the path, through the 13 years of orbits at Saturn
    /// (some 66,000 pieces). They were worked out again at every step, as the craft moved: 300 to 450 ms a frame, against 10 to 20 for Voyager 2. Now a step
    /// asks where Saturn is a few hundred times at most (it asked some 150,000 times), and the line holds about as many points as a Voyager's, while it is
    /// built again as often as before. The clock runs at the mission's own Auto pace, 30 frames a second, and the camera rides beside the craft.
    /// </summary>
    [Theory]
    [InlineData("1998-01-01")]
    [InlineData("2002-06-01")]
    [InlineData("2004-05-01")]
    public void RidingAlongInCruiseTheOrbitsAtSaturnAreNotWorkedOutAgain(string date)
    {
        var mission = MissionCatalog.All.Single(m => m.Id == "cassini-huygens");
        var track = Track(Cassini);
        int asked = 0;
        Vector3d Counted(string id, double jd)
        {
            asked++;
            return Planets.PositionAt(id, jd);
        }
        var line = new MissionLine(track, Counted);
        double now = Jd(date);
        var view = new PathView(new Vector3d(0.6, -0.64, 0.48) * (5_000 / AuKm), PixelsPerRadian(1150)); // the camera keeps its place beside the craft
        line.Update(now, PathFrame.Flyby, HelioAt(track, now), view);
        Assert.Equal(Sun, line.FrameBodyId);
        (int builds, asked) = (line.Builds, 0);
        const int steps = 30;
        var watch = Stopwatch.StartNew();
        for (int k = 0; k < steps; k++)
        {
            double rate = MissionPace.At(mission, mission.Main, AstroTime.FromJulianDayUtc(now)).Rate;
            line.Update(now += rate / 30 / 86_400, PathFrame.Flyby, HelioAt(track, now), view);
            Assert.Equal(HelioAt(track, now), line.Past[^1]);
            Assert.Equal(HelioAt(track, now), line.Future[0]);
        }
        double ms = watch.Elapsed.TotalMilliseconds / steps;
        int points = line.Past.Count + line.Future.Count;
        output.WriteLine($"{date}: {line.Builds - builds} builds in {steps} steps, {ms:F1} ms a step, Saturn asked for {asked / (double)steps:F0} times a step, {points:N0} points");
        Assert.True(line.Builds - builds >= steps / 2, $"{line.Builds - builds} builds"); // the work of a build is what is measured
        Assert.True(asked <= 300 * steps, $"{asked / steps} a step");
        Assert.True(points <= 20_000, $"{points:N0} points");
    }

    /// <summary>
    /// Seen from the Sun, the pieces of the orbits at Saturn are worked out once and kept, and cut again near the craft as a build would cut them: without
    /// fewer pieces far off, a running line is exactly the same as one built from nothing, in the cruise, in the last days before the stay (where the pieces
    /// near the craft are cut again), and with the craft in the stay.
    /// </summary>
    [Theory]
    [InlineData("1998-01-01", PathFrame.Flyby, false)]
    [InlineData("2004-05-01", PathFrame.Flyby, false)]
    [InlineData("2004-05-29", PathFrame.Flyby, true)]
    [InlineData("2004-05-31 12:00", PathFrame.Flyby, true)]
    [InlineData("2010-01-01", PathFrame.Sun, true)]
    [InlineData("2017-09-14", PathFrame.Sun, true)]
    public void TheKeptOrbitsAtSaturnAreThoseOfALineBuiltFromNothing(string date, PathFrame seenFrom, bool cutAgain)
    {
        var track = Track(Cassini);
        var line = new MissionLine(track, WithMoons.PositionAt) { FewerPiecesFarOff = false };
        double now = Jd(date);
        var view = new PathView(new Vector3d(0.6, -0.64, 0.48) * (5_000 / AuKm), PixelsPerRadian(1150));
        line.Update(now, seenFrom, HelioAt(track, now), view);
        for (int k = 0; k < 5; k++) line.Update(now += 0.02, seenFrom, HelioAt(track, now), view);
        Assert.Equal(Sun, line.FrameBodyId);
        var (from, to) = PathLines.Span(track, Sun, now);
        var (past, future, _) = PathLines.BuildDated(track, Sun, now, from, to, Planets.PositionAt, view with { Eye = view.Eye - line.CenterInScene });
        Assert.Equal(past.ConvertAll(p => p.At), line.Past);
        Assert.Equal(future.ConvertAll(p => p.At), line.Future);

        // Near the craft, the pieces of the stay are cut again, as a build with the craft cuts them.
        var stay = AtSaturn();
        var (_, alone, _) = PathLines.BuildDated(track, Sun, double.NegativeInfinity, stay.Start, stay.End, Planets.PositionAt, view);
        var all = past.Concat(future).ToList();
        int inStay = Enumerable.Range(0, all.Count / 2).Count(k => all[2 * k].Jd >= stay.Start) * 2;
        output.WriteLine($"{date}: {inStay - alone.Count} more points in the stay than in one built with no craft");
        Assert.Equal(cutAgain, inStay != alone.Count);
    }

    /// <summary>
    /// In a cruise, seen from the Sun, the solid stretches of the path are worked out once and kept too, as Galileo's passes of five worlds on its way: only the pieces near the craft are cut again. The
    /// line is exactly the same as one built from nothing, far from the worlds and hours from one.
    /// </summary>
    [Theory]
    [InlineData("galileo", "1990-06-01")]
    [InlineData("galileo", "1990-12-05")]
    [InlineData("galileo", "1991-10-28")]
    [InlineData("galileo", "1994-02-01")]
    [InlineData("voyager-2", "1983-06-01")]
    [InlineData("voyager-2", "1979-09-01")]
    [InlineData("new-horizons", "2012-01-01")]
    [InlineData("cassini-huygens", "1999-09-01")]
    [InlineData("juno", "2013-09-20")]
    public void TheKeptStretchesOfACruiseAreThoseOfALineBuiltFromNothing(string id, string date)
    {
        var craft = Spacecraft.For(MissionCatalog.All.Single(m => m.Id == id).Main, SmallWorldReference.Sky);
        var track = craft.Track;
        var line = new MissionLine(track, craft.BodyPositionAt) { FewerPiecesFarOff = false };
        double now = Jd(date);
        var view = new PathView(new Vector3d(0.6, -0.64, 0.48) * (5_000 / AuKm), PixelsPerRadian(1150));
        for (int k = 0; k < 8; k++)
        {
            line.Update(now += 0.7, PathFrame.Flyby, PathLines.PositionIn(track, Sun, now, craft.BodyPositionAt), view);
            if (line.FrameBodyId != Sun) continue; // it came to a world: seen from there, nothing is kept
            var (from, to) = PathLines.Span(track, Sun, now);
            var (past, future, _) = PathLines.BuildDated(track, Sun, now, from, to, craft.BodyPositionAt, view with { Eye = view.Eye - line.CenterInScene });
            Assert.Equal(past.ConvertAll(p => p.At), line.Past);
            Assert.Equal(future.ConvertAll(p => p.At), line.Future);
            Assert.True(line.StretchesKept >= 3, $"{line.StretchesKept} stretches kept");
        }
        Assert.True(line.StretchesKept > 0, "the line was never seen from the Sun");
    }

    /// <summary>
    /// Seen from the cruise, the orbits at Saturn are drawn with fewer pieces where that does not show, and look as before: the line drawn is nowhere more
    /// than half a pixel from the one built from nothing, either way, while the clock runs at Auto pace with the camera riding beside the craft, and after
    /// the camera is moved far out and back with the clock stopped. Elsewhere the two are the same.
    /// </summary>
    [Theory]
    [InlineData("1998-01-01", 5_000)]
    [InlineData("2002-06-01", 5_000)]
    [InlineData("2004-05-01", 5_000)]
    [InlineData("2004-05-29", 5_000)]
    [InlineData("2002-06-01", 585_000)]
    [InlineData("2002-06-01", 150_000_000)]
    [InlineData("1998-01-01", 3_000_000_000)] // 20 AU: the whole path
    public void TheOrbitsAtSaturnSeenFromTheCruiseLookAsBefore(string date, double cameraKm)
    {
        var mission = MissionCatalog.All.Single(m => m.Id == "cassini-huygens");
        var track = Track(Cassini);
        var line = new MissionLine(track, WithMoons.PositionAt);
        double now = Jd(date);
        var offset = new Vector3d(0.6, -0.64, 0.48) * (cameraKm / AuKm);
        var view = new PathView(offset, PixelsPerRadian(1150));
        double worst = 0;
        void Compare(string when)
        {
            Assert.Equal(Sun, line.FrameBodyId);
            var (from, to) = PathLines.Span(track, Sun, now);
            var eye = view.Eye - line.CenterInScene;
            var (past, future) = PathLines.Build(track, Sun, now, from, to, Planets.PositionAt, view with { Eye = eye });
            var (fewer, more) = PixelsApart([.. past, .. future], [.. line.Past, .. line.Future], eye, view.PixelsPerRadian);
            output.WriteLine($"{date}, camera {cameraKm:N0} km, {when}: {line.Past.Count + line.Future.Count:N0} points drawn for {past.Count + future.Count:N0}; " +
                             $"apart by at most {fewer:F3} pixels (a point left out from the line drawn) and {more:F3} (the line drawn from the one built)");
            worst = Math.Max(worst, Math.Max(fewer, more));
        }

        line.Update(now, PathFrame.Flyby, HelioAt(track, now), view);
        Compare("at first");
        int frames = 0;
        for (; frames < 60; frames++)
        {
            double step = MissionPace.At(mission, mission.Main, AstroTime.FromJulianDayUtc(now)).Rate / 30 / 86_400;
            if (now + step > AtSaturn().Start - 0.1) break; // still in the cruise, seen from the Sun
            line.Update(now += step, PathFrame.Flyby, HelioAt(track, now), view);
        }
        Compare($"after {frames} frames at Auto pace");
        foreach (double au in new[] { 0.3, 2, 30 })
        {
            view = new PathView(offset + new Vector3d(-0.2, 0.9, 0.4) * au, PixelsPerRadian(1150)); // the clock stopped, the camera moved
            line.Update(now, PathFrame.Flyby, HelioAt(track, now), view);
            Compare($"the camera moved {au} AU");
        }
        view = new PathView(offset, PixelsPerRadian(1150));
        line.Update(now, PathFrame.Flyby, HelioAt(track, now), view);
        Compare("and back");
        Assert.True(worst < 0.5, $"{worst:F3} pixels");
        Assert.True(line.StaysThinned > 0);
    }

    /// <summary>
    /// Made-up craft whose years at Jupiter end dashed, as Galileo's and Juno's do: the days predicted at the end, the days of an orbit and how long and thin it
    /// is. They cruise from 2005 to 2010 and orbit to the end of 2021.
    /// </summary>
    private static PathTrack DashedStay(double predictedDays, double periodDays, double eccentricity) =>
        MadeUpTracks.JupiterOrbiter(Planets, Jd("2005-01-01"), Jd("2010-01-01"), Jd("2022-01-01"), predictedDays, periodDays, eccentricity);

    /// <summary>
    /// A stay in orbit that ends dashed is kept as one that is solid all through: riding along in the cruise, years before it, neither its tracked years nor
    /// its dashes are worked out again at every step, and the line holds about as many points as a Voyager's. The limits are those of Cassini's line above.
    /// </summary>
    [Theory]
    [InlineData("2006-01-01", 600, 16, 0.7)]
    [InlineData("2008-06-01", 600, 16, 0.7)]
    [InlineData("2009-08-01", 600, 16, 0.7)]
    [InlineData("2008-06-01", 650, 53, 0.98)] // as Juno
    [InlineData("2008-06-01", 8, 60, 0.9)] // as Galileo
    public void AStayThatEndsDashedIsNotWorkedOutAgain(string date, double predictedDays, double periodDays, double eccentricity)
    {
        var track = DashedStay(predictedDays, periodDays, eccentricity);
        int asked = 0;
        Vector3d Counted(string id, double jd)
        {
            asked++;
            return Planets.PositionAt(id, jd);
        }
        var line = new MissionLine(track, Counted);
        double now = Jd(date);
        var view = new PathView(new Vector3d(0.6, -0.64, 0.48) * (5_000 / AuKm), PixelsPerRadian(1150));
        line.Update(now, PathFrame.Flyby, HelioAt(track, now), view);
        Assert.Equal(Sun, line.FrameBodyId);
        (int builds, int first, asked) = (line.Builds, asked, 0);
        const int steps = 30;
        var watch = Stopwatch.StartNew();
        for (int k = 0; k < steps; k++)
        {
            line.Update(now += 3, PathFrame.Flyby, HelioAt(track, now), view);
            Assert.Equal(HelioAt(track, now), line.Past[^1]);
            Assert.Equal(HelioAt(track, now), line.Future[0]);
        }
        double ms = watch.Elapsed.TotalMilliseconds / steps;
        int points = line.Past.Count + line.Future.Count;
        output.WriteLine($"{date}, the last {predictedDays} days dashed: {line.Builds - builds} builds in {steps} steps, {ms:F1} ms a step, Jupiter asked for {first:N0} times at first " +
                         $"and {asked / (double)steps:F0} times a step, {points:N0} points");
        Assert.True(line.Builds - builds >= steps / 2, $"{line.Builds - builds} builds");
        Assert.True(asked <= 300 * steps, $"{asked / steps} a step");
        Assert.True(points <= 20_000, $"{points:N0} points");
    }

    /// <summary>
    /// The dashes of a stay that ends dashed, kept and with fewer points far off, look as those of a line built from nothing: nowhere a pixel apart, while the
    /// clock runs and after the camera is moved far out, near Jupiter and back. Every gap still opens at least 4 pixels on screen.
    /// </summary>
    [Theory]
    [InlineData("2006-01-01", 600, 16, 0.7)]
    [InlineData("2009-08-01", 600, 16, 0.7)]
    [InlineData("2008-06-01", 650, 53, 0.98)]
    [InlineData("2008-06-01", 8, 60, 0.9)]
    [InlineData("2021-06-01", 600, 16, 0.7)] // the craft among the dashes
    public void TheDashedEndLooksAsBefore(string date, double predictedDays, double periodDays, double eccentricity)
    {
        var track = DashedStay(predictedDays, periodDays, eccentricity);
        var line = new MissionLine(track, WithMoons.PositionAt);
        double now = Jd(date);
        var offset = new Vector3d(0.6, -0.64, 0.48) * (5_000 / AuKm);
        var view = new PathView(offset, PixelsPerRadian(1150));
        double worst = 0, smallest = double.PositiveInfinity;
        void Compare(string when)
        {
            Assert.Equal(Sun, line.FrameBodyId);
            var eye = view.Eye - line.CenterInScene;
            double Pixels(Vector3d p, Vector3d q) => Math.Atan2(Vector3d.Cross(p - eye, q - eye).Length, Vector3d.Dot(p - eye, q - eye)) * view.PixelsPerRadian;
            var (past, future, _) = PathLines.BuildDated(track, Sun, now, track.StartJd, track.EndJd, Planets.PositionAt, view with { Eye = eye });
            var fresh = past.Concat(future).ToList();
            List<Vector3d> drawn = [.. line.Past, .. line.Future];
            var (fewer, more) = PixelsApart(fresh.ConvertAll(p => p.At), drawn, eye, view.PixelsPerRadian);
            worst = Math.Max(worst, Math.Max(fewer, more));

            var dated = new Dictionary<Vector3d, double>();
            foreach (var p in fresh) dated.TryAdd(p.At, p.Jd);
            var gaps = new List<double>();
            for (int k = 1; k + 1 < drawn.Count; k += 2)
            {
                if (drawn[k] == drawn[k + 1]) continue;
                double start = dated[drawn[k]], end = dated[drawn[k + 1]];
                if (start <= now && now <= end || Pixels(drawn[k], HelioAt(track, now)) < 8) continue; // under the craft's marker
                gaps.Add(Enumerable.Range(1, 16).Max(i => Pixels(drawn[k], HelioAt(track, start + (end - start) * i / 16))));
            }
            if (gaps.Count > 0) smallest = Math.Min(smallest, gaps.Min());
            output.WriteLine($"{date}, {when}: {drawn.Count:N0} points drawn for {fresh.Count:N0}; apart by {fewer:F3} and {more:F3} pixels; {gaps.Count} gaps, " +
                             $"the smallest {(gaps.Count == 0 ? 0 : gaps.Min()):F2}");

            // So far off that an orbit is a few pixels, a day of the dashed part takes no more points than one of the solid part. (The dash the craft is on is not kept.)
            var (_, solidEnd, _, _) = track.Stretches[^2];
            bool few = new[] { solidEnd, track.EndJd - predictedDays / 2, track.EndJd }.Select(jd => Planets.PositionAt("599", jd)).All(at => 0.02 / (at - eye).Length * view.PixelsPerRadian < 10);
            if (predictedDays < periodDays || now > solidEnd || !few) return;
            double stayStart = track.Stretches[^2].Start, solid = drawn.Count(p => dated[p] >= stayStart && dated[p] < solidEnd) / (solidEnd - stayStart);
            double dashed = drawn.Count(p => dated[p] > solidEnd) / predictedDays;
            output.WriteLine($"    points a day: {solid:F2} solid, {dashed:F2} dashed");
            Assert.True(dashed <= solid, $"{dashed:F2} points a day in the dashed part, {solid:F2} in the solid one");
        }

        line.Update(now, PathFrame.Sun, HelioAt(track, now), view);
        Compare("at first");
        for (int k = 0; k < 40; k++) line.Update(now += 1.5, PathFrame.Sun, HelioAt(track, now), view);
        Compare("after 40 frames");
        var jupiter = Planets.PositionAt("599", track.EndJd - predictedDays / 2);
        foreach (var eye in new[] { offset + new Vector3d(-0.2, 0.9, 0.4) * 0.3, new Vector3d(0, -11, 7.5), new Vector3d(0, -44, 30), jupiter + new Vector3d(0.2, -0.3, 0.2) - HelioAt(track, now) })
        {
            view = view with { Eye = eye }; // the clock stopped, the camera moved
            line.Update(now, PathFrame.Sun, HelioAt(track, now), view);
            Compare($"the camera at {eye.X:F2}, {eye.Y:F2}, {eye.Z:F2} AU from the craft");
        }
        view = view with { Eye = offset };
        line.Update(now, PathFrame.Sun, HelioAt(track, now), view);
        Compare("and back");
        Assert.True(worst < 1, $"{worst:F3} pixels");
        Assert.True(smallest >= 3.99, $"a gap of {smallest:F2} pixels");
    }

    /// <summary>The long stays worked out on another thread: Cassini's, which is solid all through, and one that ends dashed.</summary>
    public static TheoryData<bool> SolidAndDashed => new() { false, true };

    private static PathTrack LongStay(bool dashed) => dashed ? DashedStay(600, 16, 0.7) : Track(Cassini);

    /// <summary>A camera beside the craft, as the app has it riding along.</summary>
    private static readonly PathView Beside = new(new Vector3d(0.6, -0.64, 0.48) * (5_000 / AuKm), PixelsPerRadian(1150));

    /// <summary>Waits without ever doing the work on this thread, as Task.Wait may.</summary>
    private static void UntilDone(Func<bool> done) => Assert.True(SpinWait.SpinUntil(done, TimeSpan.FromSeconds(60)), "the background work did not finish");

    /// <summary>
    /// The first line seen from the Sun, days after launch, finds the years in orbit ready: another thread has worked them out since the mission started, and this
    /// one asks for few positions, as it does for a line made later for the same craft, after the view has followed another one. The line is the same as without.
    /// </summary>
    [Theory, MemberData(nameof(SolidAndDashed))]
    public void TheYearsInOrbitAreWorkedOutOnAnotherThread(bool dashed)
    {
        var track = LongStay(dashed);
        int here = Environment.CurrentManagedThreadId, asked = 0, elsewhere = 0;
        var craft = new Spacecraft("-1", "Made up", track, (id, jd) =>
        {
            if (Environment.CurrentManagedThreadId == here) asked++;
            else Interlocked.Increment(ref elsewhere);
            return Planets.PositionAt(id, jd);
        });
        var found = craft.FindStays();
        Assert.Same(found, craft.FindStays()); // once
        UntilDone(() => found.IsCompleted);
        Assert.Equal(0, asked);

        double now = track.StartJd + 5;
        var alone = new MissionLine(track, WithMoons.PositionAt);
        alone.Update(now, PathFrame.Flyby, HelioAt(track, now), Beside);
        foreach (string which in new[] { "first", "second" })
        {
            (asked, var watch) = (0, Stopwatch.StartNew());
            var line = new MissionLine(craft, null);
            Assert.True(line.Update(now, PathFrame.Flyby, HelioAt(track, now), Beside));
            output.WriteLine($"the {which} line: {watch.Elapsed.TotalMilliseconds:F0} ms, {asked} positions asked for here and {elsewhere:N0} on another thread");
            Assert.Equal(Sun, line.FrameBodyId);
            Assert.True(asked <= 3_000, $"{asked} positions"); // for the flybys on the way
            Assert.False(line.HasMoreToDraw);
            Assert.Equal(alone.Past, line.Past);
            Assert.Equal(alone.Future, line.Future);
        }
        Assert.True(elsewhere > 10_000);
    }

    /// <summary>
    /// A date typed at once, before the years in orbit are ready: the line is drawn without them and nothing waits. It still ends at the craft while that moves in
    /// the cruise, and in the missing years it ends where they begin, and is not drawn on to the craft. Once they are ready the same line has them, though
    /// neither the clock nor the camera has moved.
    /// </summary>
    [Theory, MemberData(nameof(SolidAndDashed))]
    public void UntilTheYearsInOrbitAreReadyTheLineLeavesThemOut(bool dashed)
    {
        var track = LongStay(dashed);
        var stay = MissionPace.LongStays(track).Single();
        int here = Environment.CurrentManagedThreadId, asked = 0;
        using var mayGoOn = new ManualResetEventSlim();
        var craft = new Spacecraft("-1", "Made up", track, (id, jd) =>
        {
            if (Environment.CurrentManagedThreadId == here) asked++;
            else mayGoOn.Wait();
            return Planets.PositionAt(id, jd);
        });
        var found = craft.FindStays();
        var line = new MissionLine(craft, null);
        double now = track.StartJd + 400;
        bool Update() => line.Update(now, PathFrame.Sun, HelioAt(track, now), Beside);

        // In the cruise: every piece of the whole line but those of the stay.
        for (int step = 0; step < 3; step++, now += step * 1e-9) // a build, and moves too small for one
        {
            Assert.True(Update());
            Assert.Equal(HelioAt(track, now), line.Past[^1]);
            Assert.Equal(HelioAt(track, now), line.Future[0]);
        }
        now = track.StartJd + 500;
        Update();
        var (past, future, _) = PathLines.BuildDated(track, Sun, now, track.StartJd, track.EndJd, Planets.PositionAt, Beside with { Eye = Beside.Eye - line.CenterInScene });
        List<Vector3d> Outside(List<PathLines.Point> all) => Enumerable.Range(0, all.Count / 2)
            .Where(k => all[2 * k + 1].Jd <= stay.Start || all[2 * k].Jd >= stay.End).SelectMany(k => new[] { all[2 * k].At, all[2 * k + 1].At }).ToList();
        Assert.Equal(Outside(past), line.Past);
        Assert.Equal(Outside(future), line.Future);

        // In the stay, also after a move that is too small for a new build.
        now = (stay.Start + stay.End) / 2;
        Assert.True(Update());
        Assert.Equal(HelioAt(track, stay.Start), line.Past[^1]);
        now += 1e-9;
        Update();
        Assert.Equal(HelioAt(track, stay.Start), line.Past[^1]);
        Assert.Empty(line.Future);
        Assert.True(asked <= 5_000, $"{asked} positions"); // three builds, with the flybys on the way
        Assert.False(found.IsCompleted);
        Assert.False(line.HasMoreToDraw);

        mayGoOn.Set();
        UntilDone(() => found.IsCompleted);
        Assert.True(line.HasMoreToDraw);
        Assert.True(Update());
        Assert.False(line.HasMoreToDraw);
        var alone = new MissionLine(track, WithMoons.PositionAt);
        alone.Update(now, PathFrame.Sun, HelioAt(track, now), Beside);
        Assert.Equal(alone.Past, line.Past);
        Assert.Equal(alone.Future, line.Future);
        Assert.Equal(HelioAt(track, now), line.Past[^1]);
        Assert.False(Update());
    }

    /// <summary>
    /// How far apart two lines are on screen at most, as pairs of points, where one is the other with points left out: from each point left out to the piece
    /// drawn in its place, and from points along that piece to the pieces it stands for. An angle as seen from the camera, in pixels in the middle of the view.
    /// </summary>
    private static (double Fewer, double More) PixelsApart(List<Vector3d> all, List<Vector3d> drawn, Vector3d eye, double pixelsPerRadian)
    {
        double Pixels(Vector3d p, Vector3d a, Vector3d b)
        {
            var along = b - a;
            double t = along.LengthSquared > 0 ? Math.Clamp(Vector3d.Dot(p - a, along) / along.LengthSquared, 0, 1) : 0;
            Vector3d first = p - eye, second = a + along * t - eye;
            return Math.Atan2(Vector3d.Cross(first, second).Length, Vector3d.Dot(first, second)) * pixelsPerRadian;
        }
        double fewer = 0, more = 0;
        int i = 0;
        for (int j = 0; j + 1 < drawn.Count; j += 2)
        {
            var (p, q) = (drawn[j], drawn[j + 1]);
            Assert.True(i + 1 < all.Count, "the line drawn is longer");
            if (all[i] == p && all[i + 1] == q)
            {
                i += 2;
                continue;
            }
            Assert.Equal(all[i], p); // pieces left out start where the piece drawn does
            var points = new List<Vector3d> { p };
            do
            {
                Assert.True(i + 1 < all.Count, "the piece drawn ends nowhere on the line");
                points.Add(all[i + 1]);
                i += 2;
            } while (points[^1] != q);
            foreach (var point in points) fewer = Math.Max(fewer, Pixels(point, p, q));
            for (int k = 1; k < 32; k++)
            {
                var on = p + (q - p) * (k / 32.0);
                double nearest = double.PositiveInfinity;
                for (int m = 0; m + 1 < points.Count; m++) nearest = Math.Min(nearest, Pixels(on, points[m], points[m + 1]));
                more = Math.Max(more, nearest);
            }
        }
        Assert.Equal(all.Count, i);
        return (fewer, more);
    }

    /// <summary>
    /// The whole path at Saturn: every orbit, from the arrival to the end, without a break, each point on the path. They are built once, so they are made of
    /// few pieces that still look round from any distance.
    /// </summary>
    [Fact]
    public void TheLinesOfEveryOrbitAreFewAndRound()
    {
        var track = Track(Cassini);
        var frame = new PathExtent(track, Planets.PositionAt).OrbitsAt(Jd("2012-03-15"))!;
        var watch = Stopwatch.StartNew();
        var points = PathLines.OrbitsDated(track, "699", frame.ArrivalJd, frame.EndJd, Planets.PositionAt);
        double ms = watch.Elapsed.TotalMilliseconds;
        output.WriteLine($"{points.Count / 2:N0} pieces in {ms:F0} ms");
        Assert.Equal(frame.ArrivalJd, points[0].Jd);
        Assert.Equal(frame.EndJd, points[^1].Jd);
        for (int k = 0; k + 1 < points.Count; k += 2)
        {
            Assert.True(k == 0 || points[k].Jd == points[k - 1].Jd, $"a break at {points[k].Jd}");
            var (a, b) = (points[k], points[k + 1]);
            Assert.Equal(track.RelativeAt(a.Jd), a.At);
            var middle = track.RelativeAt((a.Jd + b.Jd) / 2);
            var chord = b.At - a.At;
            double off = Vector3d.Cross(middle - a.At, chord).Length / Math.Max(chord.Length, 1e-30);
            Assert.True(off <= 0.0025 * middle.Length, $"{off / middle.Length:E1} of the distance off at {a.Jd}");
        }
        Assert.InRange(points.Count / 2, 10_000, 60_000);
        Assert.Equal(293, track.ApoapsesIn(AtSaturn()).Count(a => a > frame.ArrivalJd && a < frame.EndJd));
    }

    /// <summary>
    /// The orbits that frame the whole path in a long stay, and the lines of all of them, are made once for a track: in the background when a mission starts
    /// (with no solar system to ask, as a stay centered on its body never asks), or when they are first shown if that has not finished. Either way they are the
    /// same, and every view of the whole path of that track then has them at once.
    /// </summary>
    [Fact]
    public void TheLinesOfEveryOrbitAreMadeOnceForATrack()
    {
        double jd = Jd("2012-03-15");
        var (shown, background) = (new PathTrack([.. Track(Cassini).Pieces]), new PathTrack([.. Track(Cassini).Pieces])); // copies that nothing else has made
        Assert.False(PathExtent.HasOrbitsReady(shown));

        // When it is shown, before any background work.
        var extent = new PathExtent(shown, Planets.PositionAt);
        var frame = extent.OrbitsAt(jd)!;
        var lines = extent.OrbitLines(frame);
        Assert.Equal(PathLines.Orbits(shown, "699", frame.ArrivalJd, Math.Min(frame.EndJd, shown.EndJd), Planets.PositionAt), lines);
        Assert.Same(lines, extent.OrbitLines(frame));
        Assert.Same(lines, new PathExtent(shown, Planets.PositionAt).OrbitLines(frame));
        Assert.True(PathExtent.HasOrbitsReady(shown));

        // In the background.
        var watch = Stopwatch.StartNew();
        Task.Run(() => PathExtent.FindOrbits(background)).Wait();
        output.WriteLine($"made in the background in {watch.Elapsed.TotalMilliseconds:F0} ms");
        Assert.True(PathExtent.HasOrbitsReady(background));
        var later = new PathExtent(background, Planets.PositionAt);
        var laterFrame = later.OrbitsAt(jd)!;
        Assert.Equal((frame.BodyId, frame.ArrivalJd, frame.EndJd), (laterFrame.BodyId, laterFrame.ArrivalJd, laterFrame.EndJd));
        Assert.Equal(frame.Points, laterFrame.Points);
        Assert.Equal(lines, later.OrbitLines(laterFrame));
        Assert.Same(later.OrbitLines(laterFrame), new PathExtent(background, Planets.PositionAt).OrbitLines(laterFrame));

        // A path with no long stay has nothing to make.
        PathExtent.FindOrbits(Track(-31));
        Assert.True(PathExtent.HasOrbitsReady(Track(-31)));
        Assert.Null(new PathExtent(Track(-31), Planets.PositionAt).OrbitsAt(Jd("1980-11-12")));
    }

    // ------------------------------------------------------------------ the spacecraft as a body

    private static (SolarSystem System, Spacecraft Craft) Ship(string missionId = "voyager-1")
    {
        var system = MajorBodyCatalog.CreateSkeleton();
        return (system, Spacecraft.For(MissionCatalog.All.Single(m => m.Id == missionId).Main, system));
    }

    [Fact]
    public void TheCraftMovesWithTheClock()
    {
        var (system, craft) = Ship();
        system.Craft = craft;
        double flyby = Jd("1979-03-05 12:04");
        system.Update(flyby);
        Assert.True(craft.HasPosition);
        Assert.Equal(HelioAt(craft.Track, flyby), craft.Position);
        var jupiter = system.Find("Jupiter")!;
        Assert.InRange((craft.Position - jupiter.Position).Length * AuKm, 348_700, 349_100);
        Assert.Equal(BodyKind.Spacecraft, craft.Kind);
        Assert.Equal("Voyager 1", craft.Name);
        Assert.Equal("-31", craft.Id);
        Assert.Equal("Spacecraft", craft.TypeDescription);
        Assert.Null(craft.Orbit); // so no orbit line or orbit figures
        Assert.InRange(craft.RadiusKm, 1e-4, 0.01);
    }

    /// <summary>A craft given to a system whose clock is set is placed at once.</summary>
    [Fact]
    public void ANewCraftIsPlacedAtOnce()
    {
        var (system, craft) = Ship();
        system.Craft = craft; // no date yet
        Assert.False(craft.HasPosition);
        system.Craft = null;
        system.Update(Jd("1990-01-01"));
        Assert.False(craft.HasPosition); // not the system's craft then
        system.Craft = craft;
        Assert.True(craft.HasPosition);
        Assert.Equal(HelioAt(craft.Track, system.JulianDateTT), craft.Position);
    }

    /// <summary>Outside its dates a craft has no position. <c>Position</c> then stays at the nearer end of the path, so a view centered on it keeps still.</summary>
    [Fact]
    public void OutsideItsDatesTheCraftHasNoPosition()
    {
        var (system, craft) = Ship("voyager-2");
        system.Craft = craft;
        foreach (var (date, end) in new[] { ("1977-08-20 14:45", craft.Track.StartJd), ("1900-01-01", craft.Track.StartJd), ("2050-01-02", craft.Track.EndJd), ("2900-01-01", craft.Track.EndJd) })
        {
            system.Update(Jd(date));
            Assert.False(craft.HasPosition);
            Assert.Equal(HelioAt(craft.Track, end), craft.Position);
            Assert.Equal(craft.Position, craft.RelativePositionAt(Jd(date)));
        }
        system.Update(Jd("1990-01-01"));
        Assert.True(craft.HasPosition);
    }

    [Fact]
    public void TheCraftIsNotInTheListsOrTheSearch()
    {
        var (system, craft) = Ship();
        int changes = 0;
        system.BodiesChanged += (_, _) => changes++;
        system.Craft = craft;
        system.Update(Jd("1990-01-01"));
        Assert.DoesNotContain(craft, system.MajorBodies);
        Assert.DoesNotContain(craft, system.AllBodies);
        Assert.Empty(system.Search("voyager"));
        Assert.Null(system.Find("Voyager 1"));
        Assert.Equal(0, changes);
        system.ReplaceSmallBodies([]); // a new catalog keeps the mission
        Assert.Same(craft, system.Craft);
    }

    [Fact]
    public void BodiesAreFoundByTheirIdAtAnyDate()
    {
        var system = MajorBodyCatalog.CreateSkeleton();
        double jd = Jd("1989-08-25");
        system.Update(jd);
        foreach (var body in system.MajorBodies) Assert.Equal(body.Position, system.PositionAt(body.Id, jd)); // the Moon too
        Assert.Equal(Vector3d.Zero, system.PositionAt("10", jd));
        Assert.Throws<ArgumentException>(() => system.PositionAt("12345", jd));
    }

    /// <summary>The orbits that frame a stay are all measured from the body orbited. At its very end the path goes on from Earth's center, and that place was once taken for the Moon's.</summary>
    [Theory]
    [InlineData("apollo17", "1972-12-12", 70_000)]
    [InlineData("change5", "2020-12-10", 13_000)]
    [InlineData("change6", "2024-05-20", 13_000)]
    public void AStayAtTheMoonIsFramedByWhatIsNearTheMoon(string id, string date, double mostKm)
    {
        var craft = Spacecraft.For(MissionCatalog.All.Single(m => m.Id == id).Main, SmallWorldReference.Sky);
        var frame = new PathExtent(craft.Track, craft.BodyPositionAt).OrbitsAt(AstroTime.ToJulianDayTT(DateTime.SpecifyKind(DateTime.Parse(date, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc)))!;
        Assert.Equal("301", frame.BodyId);
        Assert.InRange(frame.Points.Max(p => p.Length) * 149_597_870.7, 2_000, mostKm);
    }
}
