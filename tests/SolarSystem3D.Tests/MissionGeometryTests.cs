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

    private static double Jd(string date) =>
        AstroTime.ToJulianDayUtc(DateTime.Parse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal));

    private static PathTrack Track(int craft) => PathData.Default.Track(craft);

    private static Vector3d HelioAt(PathTrack track, double jd) => track.HeliocentricAt(jd, id => Planets.PositionAt(id, jd));

    /// <summary>The whole path seen from the Sun, or one flyby window seen from its planet.</summary>
    private static (IReadOnlyList<PathLines.Point> Past, IReadOnlyList<PathLines.Point> Future) Line(int craft, string frame, double now)
    {
        var track = Track(craft);
        var (from, to) = PathLines.Span(track, frame, now);
        return PathLines.BuildDated(track, frame, now, from, to, Planets.PositionAt);
    }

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
        var (past, future) = PathLines.Build(track, frame, now, from, to, Planets.PositionAt);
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

    /// <summary>Tracked stretches are drawn without a break. In the others each gap is as long as the dashes beside it, on average.</summary>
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
            Assert.True(dashes.Count >= 5, $"only {dashes.Count} dashes in the stretch from {s.Start}");
            foreach (var (a, b) in dashes.Zip(dashes.Skip(1)))
            {
                if (HasCraft(a) || HasCraft(b)) continue;
                double gap = b.Start - a.End, mean = (a.End - a.Start + b.End - b.Start) / 2;
                Assert.InRange(gap / mean, 0.999, 1.001);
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
    /// However far the view is zoomed, in on the craft or on the frame's center, a dash is short beside what the view shows, so the line never
    /// passes for a solid one: each dash is at most a third as long as it is far from the craft, and from the center.
    /// </summary>
    [Theory, MemberData(nameof(Views))]
    public void DashesAreShortBesideTheirDistance(int craft, string frame, string date)
    {
        double now = Jd(date);
        var track = Track(craft);
        var (past, future) = Line(craft, frame, now);
        var here = past[^1].At;
        foreach (var side in new[] { past, future })
            for (int k = 0; k < side.Count; k += 2)
            {
                int first = k;
                while (k + 2 < side.Count && side[k + 2].Jd == side[k + 1].Jd) k += 2;
                var (a, b) = (side[first], side[k + 1]);
                if (track.LabelAt(a.Jd).IsSolid()) continue;
                double length = (b.At - a.At).Length;
                if (a.Jd == now || b.Jd == now) { Assert.True(length * AuKm <= 10.001, $"{length * AuKm} km at the craft"); continue; }
                double near = Math.Min(Math.Min((a.At - here).Length, (b.At - here).Length), Math.Min(a.At.Length, b.At.Length));
                Assert.True(length <= near / 3 || length * AuKm <= 10, $"a dash of {length} AU, {near} AU away, at {a.Jd}");
            }
    }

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
        var before = PathLines.Build(track, Sun, track.StartJd - 100, track.StartJd, track.EndJd, Planets.PositionAt);
        Assert.Empty(before.Past);
        Assert.NotEmpty(before.Future);
        var after = PathLines.Build(track, Sun, track.EndJd + 100, track.StartJd - 5, track.EndJd + 5, Planets.PositionAt);
        Assert.NotEmpty(after.Past);
        Assert.Empty(after.Future);
        var never = PathLines.Build(track, "799", track.StartJd, track.StartJd, track.EndJd, Planets.PositionAt); // Voyager 1 did not pass Uranus
        Assert.Empty(never.Past);
        Assert.Empty(never.Future);
    }

    [Fact]
    public void AtItsFirstAndLastMomentTheLineStillEndsAtTheCraft()
    {
        var track = Track(-32);
        var first = PathLines.Build(track, Sun, track.StartJd, track.StartJd, track.EndJd, Planets.PositionAt);
        Assert.Empty(first.Past);
        Assert.Equal(HelioAt(track, track.StartJd), first.Future[0]);
        var last = PathLines.Build(track, Sun, track.EndJd, track.StartJd, track.EndJd, Planets.PositionAt);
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

    // ------------------------------------------------------------------ keeping the line up to date

    [Fact]
    public void TheLineIsRebuiltOnlyWhenTheCraftMovedEnoughToShow()
    {
        var track = Track(-31);
        var line = new MissionLine(track, Planets.PositionAt);
        double now = Jd("2026-12-15"), hour = 1 / 24.0; // 61,000 km an hour
        Assert.True(line.Update(now, PathFrame.Sun, 200));
        Assert.Equal(1, line.Builds);
        Assert.False(line.Update(now, PathFrame.Sun, 200)); // nothing changed
        int points = line.Past.Count + line.Future.Count;

        // Too little to see from 200 AU, but the line still ends exactly at the craft, forward and backward.
        foreach (double later in new[] { hour, -hour })
        {
            Assert.True(line.Update(now + later, PathFrame.Sun, 200));
            Assert.Equal(1, line.Builds);
            Assert.Equal(HelioAt(track, now + later), line.Past[^1]);
            Assert.Equal(HelioAt(track, now + later), line.Future[0]);
            Assert.Equal(points, line.Past.Count + line.Future.Count);
        }

        // The camera comes close with the clock stopped: now the same move would show.
        Assert.True(line.Update(now - hour, PathFrame.Sun, 2_000 / AuKm));
        Assert.Equal(2, line.Builds);
        Assert.Equal(HelioAt(track, now - hour), line.Past[^1]);
        // And a long move shows from anywhere.
        Assert.True(line.Update(now + 100, PathFrame.Sun, 200));
        Assert.Equal(3, line.Builds);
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
        var line = new MissionLine(track, Planets.PositionAt);
        double now = Jd(date);
        line.Update(now, seenFrom, 2_000 / AuKm);
        const int steps = 400;
        var watch = Stopwatch.StartNew();
        for (int k = 0; k < steps; k++) line.Update(now += 0.003, seenFrom, 2_000 / AuKm);
        output.WriteLine($"{craft} {date}: {watch.Elapsed.TotalMilliseconds / steps:F2} ms a step, {line.Past.Count + line.Future.Count} points");
        Assert.Equal(steps + 1, line.Builds);

        string frame = seenFrom == PathFrame.Flyby ? track.CenterIdAt(now) : Sun;
        var (from, to) = PathLines.Span(track, frame, now);
        var (past, future) = PathLines.Build(track, frame, now, from, to, Planets.PositionAt);
        Assert.Equal(past, line.Past);
        Assert.Equal(future, line.Future);
    }

    [Fact]
    public void TheFrameFollowsTheFlybyWindow()
    {
        var track = Track(-31);
        var line = new MissionLine(track, Planets.PositionAt);
        double flyby = Jd("1979-03-05 12:04");
        line.Update(flyby, PathFrame.Flyby, 0.001);
        Assert.Equal("599", line.FrameBodyId);
        Assert.Equal(track.RelativeAt(flyby), line.Past[^1]);

        line.Update(flyby, PathFrame.Sun, 0.001); // the whole path, with the clock stopped
        Assert.Equal(Sun, line.FrameBodyId);
        Assert.Equal(HelioAt(track, flyby), line.Past[^1]);

        line.Update(Jd("1980-01-01"), PathFrame.Flyby, 0.001); // no planet near: seen from the Sun
        Assert.Equal(Sun, line.FrameBodyId);

        line.Update(Jd("1970-01-01"), PathFrame.Flyby, 0.001); // not launched: no line
        Assert.Empty(line.Past);
        Assert.Empty(line.Future);
        Assert.False(line.Update(Jd("1971-01-01"), PathFrame.Flyby, 0.001));
        line.Update(double.NaN, PathFrame.Flyby, 0.001);
        line.Update(Jd("2060-01-01"), PathFrame.Flyby, 0.001);
        Assert.Empty(line.Past);

        line.Update(flyby, PathFrame.Flyby, 0.001); // and back
        Assert.Equal("599", line.FrameBodyId);
        Assert.Equal(track.RelativeAt(flyby), line.Future[0]);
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

    // ------------------------------------------------------------------ the spacecraft as a body

    private static (SolarSystem System, Spacecraft Craft) Ship(string missionId = "voyager-1")
    {
        var system = MajorBodyCatalog.CreateSkeleton();
        return (system, Spacecraft.For(MissionCatalog.All.Single(m => m.Id == missionId), system));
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
}
