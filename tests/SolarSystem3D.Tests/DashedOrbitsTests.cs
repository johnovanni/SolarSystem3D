using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>The dashed orbits in the view of the whole path at a planet: those of a long stay that are not tracked.</summary>
public class DashedOrbitsTests(ITestOutputHelper output)
{
    private static readonly SolarSystem Planets = MajorBodyCatalog.CreateSkeleton();
    private const double PixelsPerRadian = 1388; // a view 1,150 pixels wide, as in the app

    private static double Jd(string date) => AstroTime.ToJulianDayTT(DateTime.Parse(date, System.Globalization.CultureInfo.InvariantCulture,
        System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal));

    /// <summary>Twelve years at Jupiter in long, thin orbits of 33 days, with the last 640 days predicted, much as Juno's.</summary>
    private static PathTrack LikeJuno() => MadeUpTracks.JupiterOrbiter(Planets, Jd("2011-01-01"), Jd("2016-07-05"), Jd("2028-09-02"), 640, 33, 0.97);

    private static (Spacecraft Craft, OrbitFrame Frame) Whole(PathTrack track)
    {
        var craft = new Spacecraft("-1", "Made up", track, Planets.PositionAt);
        return (craft, new PathExtent(track, Planets.PositionAt).OrbitsAt(track.EndJd)!);
    }

    /// <summary>A camera that looks at the planet from so many times the distance of the farthest point of the orbits.</summary>
    private static PathView From(OrbitFrame frame, double times) =>
        new(new Vector3d(0.3, -0.5, 0.8).Normalized() * (times * frame.Points.Max(p => p.Length)), PixelsPerRadian);

    /// <summary>All of them for a camera that keeps still: some orbits at each update.</summary>
    private static void Finish(DashedOrbits dashed, PathView view)
    {
        dashed.Update(view, null);
        for (int k = 0; dashed.HasMoreToDraw; k++)
        {
            Assert.True(k < 10);
            Assert.True(dashed.Update(view, null).Points);
        }
    }

    private static double Pixels(Vector3d a, Vector3d b, PathView view)
    {
        Vector3d p = a - view.Eye, q = b - view.Eye;
        return Math.Atan2(Vector3d.Cross(p, q).Length, Vector3d.Dot(p, q)) * view.PixelsPerRadian;
    }

    /// <summary>The dashes: runs of pieces that join.</summary>
    private static List<List<Vector3d>> Dashes(IReadOnlyList<Vector3d> pairs)
    {
        var dashes = new List<List<Vector3d>>();
        for (int k = 0; k < pairs.Count; k += 2)
        {
            if (dashes.Count == 0 || dashes[^1][^1] != pairs[k]) dashes.Add([pairs[k]]);
            dashes[^1].Add(pairs[k + 1]);
        }
        return dashes;
    }

    /// <summary>
    /// Every orbit of the forecast is there, in dashes with open gaps that can be told from a solid line, from afar and from near by. No dash is longer than half of
    /// the 64 pixels that a dash and its gap may take, but for the turn of the path at the planet.
    /// </summary>
    [Theory]
    [InlineData(3)]
    [InlineData(1.5)]
    [InlineData(0.6)]
    public void EveryPredictedOrbitIsDashed(double times)
    {
        var track = LikeJuno();
        var (craft, frame) = Whole(track);
        var view = From(frame, times);
        var dashed = new DashedOrbits(craft, frame);
        Finish(dashed, view);
        var dashes = Dashes(dashed.Points);
        double from = track.Stretches.Single(s => s.Label == PathLabel.Predicted).Start;
        var gaps = dashes.Zip(dashes.Skip(1), (a, b) => Pixels(a[^1], b[0], view)).ToList();
        output.WriteLine($"{dashes.Count} dashes, {dashed.Points.Count / 2} pieces; gaps of {gaps.Min():F1} to {gaps.Max():F1} pixels; the longest dash {dashes.Max(d => Pixels(d[0], d[^1], view)):F1}");
        Assert.True(gaps.Min() >= 4, $"{gaps.Min():F2}");
        Assert.True(dashes.Max(d => Pixels(d[0], d[^1], view)) <= 48);

        // Each whole orbit has its share, out to its farthest point. The last one is cut short by the end of the path.
        var apoapses = track.ApoapsesIn(Stay(track));
        var ends = apoapses.Where(a => a > from).Append(track.EndJd).ToList();
        for (int k = 0; k + 1 < ends.Count; k++)
        {
            Assert.Equal((false, true), dashed.Update(view, (ends[k], ends[k + 1])));
            if (k + 2 == ends.Count) break;
            Assert.True(Dashes(dashed.Bright).Count >= 10, $"orbit {k} has {Dashes(dashed.Bright).Count} dashes");
            Assert.Contains(dashed.Bright, p => p.Length > 0.9 * track.RelativeAt(ends[k]).Length);
        }
        Assert.InRange(ends.Count, 19, 21);
    }

    private static (double, double) Stay(PathTrack track)
    {
        var stay = MissionPace.LongStays(track).Single();
        return (stay.Start, stay.End);
    }

    /// <summary>The dashes of orbits that are the same on the screen lie side by side: a gap of one is not filled by a dash of the next.</summary>
    [Fact]
    public void TheGapsOfCloseOrbitsStayOpen()
    {
        var track = LikeJuno(); // its orbits are all the same ellipse
        var (craft, frame) = Whole(track);
        var view = From(frame, 2);
        var dashed = new DashedOrbits(craft, frame);
        Finish(dashed, view);
        var apoapses = track.ApoapsesIn(Stay(track));
        List<Vector3d> Orbit(int fromEnd)
        {
            dashed.Update(view, (apoapses[^(fromEnd + 1)], apoapses[^fromEnd]));
            return [.. dashed.Bright];
        }
        var (last, before) = (Orbit(1), Orbit(2));
        Assert.Equal(last.Count, before.Count);
        Assert.All(last.Zip(before), p => Assert.True(Pixels(p.First, p.Second, view) < 0.5, $"{Pixels(p.First, p.Second, view):F2} pixels"));
    }

    /// <summary>Nothing is worked out again until the camera has moved by a part of its distance that shows, or the orbit that is bright changes.</summary>
    [Fact]
    public void TheyAreMadeAgainOnlyWhenTheCameraMoves()
    {
        var (craft, frame) = Whole(LikeJuno());
        var dashed = new DashedOrbits(craft, frame);
        var view = From(frame, 2);
        Finish(dashed, view);
        var points = dashed.Points;
        Assert.Equal((false, false), dashed.Update(view, null));
        Assert.Equal((false, false), dashed.Update(view with { Eye = view.Eye * 1.001 }, null));
        Assert.Same(points, dashed.Points);
        Assert.True(dashed.Update(view with { Eye = view.Eye * 1.5 }, null).Points);
        Assert.NotSame(points, dashed.Points);
    }

    /// <summary>From so far off that no dash has room, nothing is drawn, and nothing is left to do. Coming back, they are there again.</summary>
    [Fact]
    public void FromVeryFarOffThereAreNone()
    {
        var (craft, frame) = Whole(LikeJuno());
        var dashed = new DashedOrbits(craft, frame);
        Finish(dashed, From(frame, 2));
        Finish(dashed, From(frame, 5_000));
        Assert.Empty(dashed.Points);
        Assert.Equal((false, false), dashed.Update(From(frame, 5_000), null));
        Finish(dashed, From(frame, 2));
        Assert.NotEmpty(dashed.Points);
    }

    /// <summary>
    /// When the camera moves a long way, as on the flight to the whole path, only some orbits change at a time, so that no frame waits for all of them. The others
    /// keep the dashes they had. A few updates later all are as if they were made at once.
    /// </summary>
    [Fact]
    public void AFewOrbitsChangeAtATime()
    {
        var (craft, frame) = Whole(LikeJuno());
        var (moving, still) = (new DashedOrbits(craft, frame), new DashedOrbits(craft, frame));
        Assert.Equal((true, false), moving.Update(From(frame, 1), null));
        Assert.True(moving.HasMoreToDraw);
        int first = moving.Points.Count;
        moving.Update(From(frame, 1), null);
        Assert.InRange(moving.Points.Count, first + 1, 3 * first);
        foreach (double times in new[] { 1.2, 1.4, 1.6, 2 }) moving.Update(From(frame, times), null);
        Finish(moving, From(frame, 2));
        Finish(still, From(frame, 2));
        Assert.Equal(still.Points, moving.Points);
    }

    /// <summary>While another thread works out the long stays there are no dashes, and nothing waits. Once they are ready they are drawn.</summary>
    [Fact]
    public async Task UntilTheyAreReadyThereAreNone()
    {
        var track = LikeJuno();
        int here = Environment.CurrentManagedThreadId;
        using var mayGoOn = new ManualResetEventSlim();
        var craft = new Spacecraft("-1", "Made up", track, (id, jd) =>
        {
            if (Environment.CurrentManagedThreadId != here) mayGoOn.Wait();
            return Planets.PositionAt(id, jd);
        });
        var frame = new PathExtent(track, Planets.PositionAt).OrbitsAt(track.EndJd)!;
        var found = craft.FindStays();
        var dashed = new DashedOrbits(craft, frame);
        var view = From(frame, 2);
        Assert.Equal((false, false), dashed.Update(view, null));
        Assert.False(dashed.HasMoreToDraw);
        Assert.Empty(dashed.Points);
        mayGoOn.Set();
        await found;
        Assert.True(dashed.HasMoreToDraw);
        Assert.True(dashed.Update(view, null).Points);
        Assert.NotEmpty(dashed.Points);
        Finish(dashed, view);
        Assert.False(dashed.HasMoreToDraw);
    }

    /// <summary>All of Cassini's orbits are tracked: it has no dashes, and its orbits are drawn as before.</summary>
    [Fact]
    public void CassiniHasNone()
    {
        var track = PathData.Default.Track(-82);
        var craft = new Spacecraft("-82", "Cassini", track, Planets.PositionAt);
        var frame = new PathExtent(track, Planets.PositionAt).OrbitsAt(Jd("2012-03-15"))!;
        var dashed = new DashedOrbits(craft, frame);
        dashed.Update(From(frame, 2), PathLines.OrbitAt(track, "699", Jd("2012-03-15")));
        Assert.Empty(dashed.Points);
        Assert.Empty(dashed.Bright);
    }
}
