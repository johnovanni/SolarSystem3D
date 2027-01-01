using System.Diagnostics;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// MESSENGER went round Mercury some 4,000 times, Magellan round Venus some 10,000. The whole path draws at most 300 of a stay's orbits, the farthest points of short orbits are found,
/// and from the Sun such a stay is drawn as finely as the planet's own path, not as each little orbit. Cassini's 294 orbits are drawn as before.
/// </summary>
public class ThousandsOfOrbitsTests(ITestOutputHelper output)
{
    private static readonly double Start = AstroTime.ToJulianDayTT(new DateTime(2011, 3, 18, 0, 0, 0, DateTimeKind.Utc)), Days = 2000;
    private static Vector3d BodyAt(string id, double jd) => Sky.Body(id).PositionAt(jd);

    /// <summary>4,000 orbits of 12 hours around Mercury, from 3,000 to 15,000 km, slowly turning.</summary>
    private static readonly Lazy<PathTrack> Messengerlike = new(() => TimeLapseTests.Track("199", Start, Days, d =>
    {
        double mean = Math.Tau * d * 2, e = 0.6, a = 9_000, ecc = mean + e * Math.Sin(mean), turn = d * 0.002;
        for (int k = 0; k < 4; k++) ecc = mean + e * Math.Sin(ecc);
        double x = a * (Math.Cos(ecc) - e), y = a * Math.Sqrt(1 - e * e) * Math.Sin(ecc);
        return new Vector3d(x * Math.Cos(turn) - y * Math.Sin(turn), (x * Math.Sin(turn) + y * Math.Cos(turn)) * 0.3, (x * Math.Sin(turn) + y * Math.Cos(turn)) * 0.95);
    }));

    [Fact]
    public void TheFarthestPointsOfShortOrbitsAreFound()
    {
        var track = Messengerlike.Value;
        var stay = MissionPace.LongStays(track).Single();
        int found = track.ApoapsesIn((stay.Start, stay.End)).Count;
        output.WriteLine($"{found} farthest points");
        Assert.InRange(found, 3_995, 4_001);
    }

    /// <summary>Magellan's orbits took 3¼ hours: a sample every 6 hours would miss most of their farthest points.</summary>
    [Fact]
    public void TheFarthestPointsOfThreeHourOrbitsAreFound()
    {
        var track = TimeLapseTests.Track("299", Start, 400, d =>
        {
            double turn = Math.Tau * d * 24 / 3.25;
            return new Vector3d(Math.Cos(turn) * 8_000 - 1_500, Math.Sin(turn) * 7_000, Math.Sin(turn) * 1_000);
        });
        var stay = MissionPace.LongStays(track).Single();
        int found = track.ApoapsesIn((stay.Start, stay.End)).Count;
        output.WriteLine($"{found} farthest points of {400 * 24 / 3.25:F0} orbits");
        Assert.InRange(found, 2_950, 2_955);
    }

    [Fact]
    public void AtMostThreeHundredOrbitsAreDrawn()
    {
        var track = Messengerlike.Value;
        var watch = Stopwatch.StartNew();
        PathExtent.FindOrbits(track);
        var extent = new PathExtent(track, BodyAt);
        var frame = extent.OrbitsAt(Start + Days - 1)!;
        var lines = extent.OrbitLines(frame);
        double seconds = watch.Elapsed.TotalSeconds;
        output.WriteLine($"{frame.Note}; {lines.Count:N0} points; {seconds:F2} s");
        Assert.Equal(20, frame.DrawnEvery);
        Assert.InRange(frame.Drawn.Count, 150, 300);
        Assert.Equal($"Every 20th of {frame.OrbitCount:N0} orbits is drawn", frame.Note);
        Assert.InRange(seconds, 0, Debugger.IsAttached ? 60 : 2); // within half a second in a Release build (the play-through), on another thread when the mission starts
    }

    /// <summary>The dashed orbits are thinned as the solid ones: an orbit is drawn if it starts at one of the farthest points chosen.</summary>
    [Fact]
    public void TheFrameSaysWhichOrbitsAreDrawn()
    {
        var track = Messengerlike.Value;
        var extent = new PathExtent(track, BodyAt);
        var frame = extent.OrbitsAt(Start + Days - 1)!;
        var stay = MissionPace.LongStays(track).Single();
        var ends = track.ApoapsesIn((stay.Start, stay.End));
        Assert.True(frame.Draws(frame.Drawn[1]));
        Assert.False(frame.Draws(ends[ends.ToList().IndexOf(frame.Drawn[1]) + 1]));
    }

    /// <summary>
    /// Seen from the Sun, an orbit of 15,000 km around Mercury is under a pixel wide until the camera is within a few million km: the stay is cut as Mercury's own path is. It still bends with each
    /// orbit, so it has some pieces more than that: no more than Cassini's 13 years at Saturn (some 66,000 pieces, 132,000 points), which the app works out once on another thread.
    /// </summary>
    [Fact]
    public void FromTheSunATightStayIsCutLikeItsPlanet()
    {
        var track = Messengerlike.Value;
        var watch = Stopwatch.StartNew();
        var (past, future, _) = PathLines.BuildDated(track, PathLines.SunId, Start + 3, track.StartJd, track.EndJd, BodyAt, new PathView(BodyAt("199", Start + 3) * 1.3, 900));
        output.WriteLine($"{past.Count + future.Count:N0} points from the Sun in {watch.ElapsedMilliseconds} ms");
        Assert.InRange(past.Count + future.Count, 100, 10_000); // its turns are not followed: 75,636 points when they were
        Assert.InRange(watch.ElapsedMilliseconds, 0, 3_000);
    }

    /// <summary>The craft of the 23 missions before have no tight stay, so their lines from the Sun are made as before; MESSENGER's four years at Mercury are one, and so are MPO's stay there, Akatsuki's at Venus and each of Magellan's.</summary>
    [Fact]
    public void OnlyTheStaysOfTheInnerMissionsAreTight()
    {
        foreach (int id in new[] { -82, -61, -77, -226, -203, -37, -64 })
            Assert.Empty(MissionPace.TightStays(PathData.Default.Track(id)));
        var stay = Assert.Single(MissionPace.TightStays(PathData.Default.Track(-236)));
        Assert.Equal("199", stay.CenterId);
        // MPO's stay begins with the loops of its capture and the 75-hour orbits, out to 200,000 km, before the orbits come in: nine in ten of its far points are near.
        stay = Assert.Single(MissionPace.TightStays(PathData.Default.Track(-121)));
        Assert.Equal("199", stay.CenterId);
        // Akatsuki's ten years of orbits reach some 370,000 km from Venus: from the Sun, while the craft is far from Venus, a few pixels.
        stay = Assert.Single(MissionPace.TightStays(PathData.Default.Track(-5)));
        Assert.Equal("299", stay.CenterId);
        Assert.All(MissionPace.LongStays(PathData.Default.Track(-18)), s => Assert.Contains(s, MissionPace.TightStays(PathData.Default.Track(-18))));
    }

    /// <summary>Seen from the Sun, the runs of a tight stay each reach at most 0.05 AU, so that only those near the craft are cut again as it flies by them.</summary>
    [Fact]
    public void TheRunsOfATightStayAreShort()
    {
        var track = Messengerlike.Value;
        var stay = MissionPace.LongStays(track).Single();
        double Widest(double spread)
        {
            var line = new StayLine(track, stay.Start, stay.End, BodyAt, PathLines.ShortestAu, spread);
            var runs = ((System.Collections.IEnumerable)typeof(StayLine).GetField("_runs", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(line)!).Cast<KeptPieces>().ToList();
            output.WriteLine($"{runs.Count} runs, the widest {runs.Max(r => r.Radius):F4} AU from the middle of its box");
            return runs.Max(r => r.Radius);
        }
        Assert.InRange(Widest(double.PositiveInfinity), 0.2, 1); // half of Mercury's orbit
        Assert.InRange(Widest(StayLine.TightRunAu), 0, 2 * StayLine.TightRunAu); // within 0.05 AU of its first point
    }

    /// <summary>"Every 2nd", not "Every 2th"; and the figures as everywhere in the app, whatever the computer's language.</summary>
    [Theory]
    [InlineData(412, 2, "Every 2nd of 412 orbits is drawn")]
    [InlineData(1_400, 5, "Every 5th of 1,400 orbits is drawn")]
    [InlineData(4_012, 20, "Every 20th of 4,012 orbits is drawn")]
    [InlineData(15_000, 50, "Every 50th of 15,000 orbits is drawn")]
    public void TheNoteReadsWell(int orbits, int every, string note)
    {
        Assert.Equal(every, PathExtent.DrawnEveryOf(orbits));
        Assert.Equal(note, new OrbitFrame("199", 0, 1, []) { OrbitCount = orbits, DrawnEvery = every }.Note);
    }

    /// <summary>When the orbits are thinned, the dashed one that the craft is on is still drawn bright, and so is the partial orbit at the start of a dashed stretch.</summary>
    [Fact]
    public void TheOneTheCraftIsOnIsAlwaysThere()
    {
        double predictedFrom = Days - 300;
        var track = TimeLapseTests.Track("199", Start, Days, d =>
        {
            double turn = Math.Tau * d * 2 + 0.3;
            return new Vector3d(Math.Cos(turn) * 9_000 - 3_000, Math.Sin(turn) * 7_000, Math.Sin(turn) * 3_000);
        }, d => d >= predictedFrom ? PathLabel.Predicted : PathLabel.Tracked);
        var craft = new Spacecraft("-997", "Testcraft", track, BodyAt);
        craft.FindStays().Wait();
        var extent = new PathExtent(track, BodyAt);
        double jd = Start + predictedFrom + 100.3;
        var frame = extent.OrbitsAt(jd)!;
        var bright = PathLines.OrbitAt(track, "199", jd)!.Value;
        Assert.False(frame.Draws(bright.From)); // not one of every 20th
        Assert.True(frame.Draws(Start + predictedFrom)); // the partial orbit where the dashes begin
        var dashes = new DashedOrbits(craft, frame);
        var view = new PathView(new Vector3d(0.001, 0, 0.0005), 900);
        dashes.Update(view, bright);
        for (int k = 0; k < 200 && dashes.HasMoreToDraw; k++) dashes.Update(view, bright);
        output.WriteLine($"{dashes.Points.Count} dashed points, {dashes.Bright.Count} bright");
        Assert.NotEmpty(dashes.Bright);
    }

    /// <summary>
    /// A run round a planet with no break counts as a long stay when it lasts over a year, or when the craft goes all the way round at least three times: Magellan's tapes have
    /// holes, and the parts between them are weeks or months of orbits of 3¼ hours. A flyby never goes even half way round.
    /// </summary>
    [Fact]
    public void AShortStayThatGoesRoundIsLong()
    {
        var track = TimeLapseTests.Track("299", Start, 14, d =>
        {
            double turn = Math.Tau * d * 24 / 3.26;
            return new Vector3d(Math.Cos(turn) * 7_000 - 2_000, Math.Sin(turn) * 6_000, Math.Sin(turn) * 2_000);
        });
        var stay = Assert.Single(MissionPace.LongStays(track));
        Assert.Equal(("299", Start, Start + 14), (stay.CenterId, stay.Start, stay.End));
    }

    [Fact]
    public void APassOfThreeMonthsIsNotALongStay()
    {
        var track = TimeLapseTests.Track("699", Start, 94, d => new Vector3d((d - 47) * 1_000_000, 300_000, 0));
        Assert.Empty(MissionPace.LongStays(track));
    }

    /// <summary>The missions before Magellan keep their long stays exactly: Galileo, Cassini, Juno and MESSENGER one each, the others none. The ones built after it have their own tests.</summary>
    [Fact]
    public void TheLongStaysOfTheMissionsBeforeAreAsTheyWere()
    {
        var stays = MissionCatalog.All.Where(m => m.Id is not ("magellan" or "akatsuki" or "bepicolombo" or "viking-1" or "viking-2" or "venera-9" or "venera-10") && m.Group != "The Moon").SelectMany(m => m.Craft).Where(c => PathData.Default.Contains(c.NaifId))
            .Select(c => (c.NaifId, Stays: string.Join("; ", MissionPace.LongStays(PathData.Default.Track(c.NaifId)).Select(s => $"{s.CenterId} {s.Start:F1}-{s.End:F1}"))))
            .Where(c => c.Stays != "").ToList();
        Assert.Equal([(-77, "599 2450042.5-2452904.3"), (-82, "699 2453157.5-2458011.9"), (-61, "599 2457543.5-2462016.6"), (-159, "599 2462592.5-2464208.7"), (-236, "199 2455630.5-2457143.3")], stays);
    }

    /// <summary>Cassini's whole path has every one of its 294 orbits, as before.</summary>
    [Fact]
    public void CassinisLinesAreAsBefore()
    {
        var track = PathData.Default.Track(-82);
        var frame = new PathExtent(track, BodyAt).OrbitsAt(AstroTime.ToJulianDayTT(new DateTime(2017, 5, 1, 0, 0, 0, DateTimeKind.Utc)))!;
        Assert.Equal(PathLines.Orbits(track, "699", frame.ArrivalJd, Math.Min(frame.EndJd, track.EndJd), BodyAt), new PathExtent(track, BodyAt).OrbitLines(frame));
    }

    [Fact]
    public void CassiniIsDrawnAsBefore()
    {
        var track = PathData.Default.Track(-82);
        var frame = new PathExtent(track, BodyAt).OrbitsAt(AstroTime.ToJulianDayTT(new DateTime(2017, 5, 1, 0, 0, 0, DateTimeKind.Utc)))!;
        Assert.Equal(1, frame.DrawnEvery);
        Assert.Equal("", frame.Note);
        Assert.True(frame.Draws(track.ApoapsesIn(MissionPace.LongStays(track).Select(s => (s.Start, s.End)).Single())[100]));
    }
}
