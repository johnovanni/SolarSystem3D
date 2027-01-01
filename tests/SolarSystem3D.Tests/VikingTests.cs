using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// Viking 1 and Viking 2: two orbiters and two landers at Mars, 1975 to 1982. The orbits are JPL's (NAIF, 1995); the way there and the way down are worked out from "Viking Navigation", JPL Publication
/// 78-38 (tools/missions/build_early_paths.py).
/// </summary>
public class VikingTests(ITestOutputHelper output)
{
    private static Mission M(int n) => MissionCatalog.All.Single(m => m.Id == $"viking-{n}");
    private static Spacecraft Orbiter(int n) => Spacecraft.For(M(n).Main, Sky);
    private static Spacecraft Lander(int n) => Spacecraft.For(M(n).CraftFor("lander"), Sky);
    private static MissionEvent Event(int n, string name) => M(n).Events.Single(e => e.Name == name);
    private static LandingSite Site(int n) => n == 1 ? LandingSites.VikingOne : LandingSites.VikingTwo;
    private static double MarsKm(Spacecraft craft, double jd) => (craft.PositionAt(jd) - Sky.Body("499").PositionAt(jd)).Length * AuKm;

    private static MissionState State(int n, string craft, DateTime utc) => Session(n).StateAt(M(n).CraftFor(craft), utc);

    private static MissionSession Session(int n)
    {
        var session = new MissionSession();
        session.Start(M(n), () => new BeforeMission(default, false, false, "", null, null));
        return session;
    }

    /// <summary>200 dates of each part, straight from JPL's file or the worked-out path, within a kilometer and a half.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TheOrbitersMatchTheirSource(int n) => PathsMatch($"viking{n}", output);

    /// <summary>The orbit's length, lowest height and tilt on dates for which NASA (NSSDC) has them. They were not used to make the path.</summary>
    [Theory]
    [InlineData(1, "1976-06-23", 24.66, 1_513.0, 37.9)]
    [InlineData(1, "1977-03-13", null, 300.0, null)]
    [InlineData(2, "1976-08-11", 27.3, 1_499.0, 55.2)]
    [InlineData(2, "1976-10-03", null, null, 75.0)]
    [InlineData(2, "1976-12-23", null, 778.0, 80.0)]
    [InlineData(2, "1977-10-25", 24.0, 300.0, null)]
    public void TheOrbitsAreAsNasaPublished(int n, string date, double? hours, double? lowKm, double? tilt)
    {
        const double gm = 42_828.375, half = 5 / 86_400.0;
        double jd = Jd(date);
        var track = Orbiter(n).Track;
        var r = track.RelativeAt(jd) * AuKm;
        var v = (track.RelativeAt(jd + half) - track.RelativeAt(jd - half)) * (AuKm / (2 * half * 86_400));
        var h = Vector3d.Cross(r, v);
        double a = 1 / (2 / r.Length - v.Length * v.Length / gm), e = (Vector3d.Cross(v, h) * (1 / gm) - r.Normalized()).Length;
        var axes = Site(n).AxesAt(jd);
        double period = 2 * Math.PI * Math.Sqrt(a * a * a / gm) / 3600, low = a * (1 - e) - 3_396.19, lean = Math.Acos((axes.Transpose() * h).Z / h.Length) * 180 / Math.PI;
        output.WriteLine($"{date}: {period:F2} h, lowest {low:F0} km, tilt {lean:F1}");
        if (hours is { } p) Assert.InRange(period - p, -0.1, 0.1);
        if (lowKm is { } l) Assert.InRange(low - l, -25, 25);
        if (tilt is { } t) Assert.InRange(lean - t, -1, 1);
    }

    /// <summary>For a Mars year each lander stands on its place as Mars turns, and its path ends there at the published second.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TheLandersStandOnTheirSites(int n)
    {
        var (craft, site) = (Lander(n), Site(n));
        Assert.Equal(site, M(n).CraftFor("lander").Landing);
        Assert.Null(M(n).Main.Landing);
        Assert.DoesNotContain(site, LandingSites.All); // the eight of the missions named for their landers
        double end = site.LandedFromJd(craft.Track), km = (craft.Track.RelativeAt(end) - site.FromCenterAt(end)).Length * AuKm;
        output.WriteLine($"{km:F3} km from the site at the touchdown");
        Assert.InRange(km, 0, 0.15);
        for (double jd = end; jd < end + 687; jd += 0.61)
        {
            Assert.True(craft.IsLandedAt(jd));
            var there = craft.PositionAt(jd) - Sky.Body("499").PositionAt(jd);
            Assert.InRange((there - site.FromCenterAt(jd)).Length * AuKm, 0, 0.01);
        }
    }

    /// <summary>
    /// The app's places against those in NAIF's own file for each lander, counted on today's grid of Mars (viking1-reference.json, "landing"): within 0.0025 degrees, 150 m. Viking 1's longitude agrees
    /// by the way today's grid is laid; its latitude and Viking 2's place are the check.
    /// </summary>
    [Theory]
    [InlineData(1, "1976-07-20 11:53:05", "Chryse Planitia")]
    [InlineData(2, "1976-09-03 22:37:49", "Utopia Planitia")]
    public void TheyLandWhereAndWhenJplHasIt(int n, string utc, string place)
    {
        var landing = Load($"viking{n}").GetProperty("landing");
        Assert.Equal(landing.GetProperty("latitudeDeg").GetDouble(), Site(n).LatitudeDeg, 0.0025);
        Assert.Equal(landing.GetProperty("eastLongitudeDeg").GetDouble(), Site(n).EastLongitudeDeg, 0.0025);
        Assert.InRange((Site(n).TouchdownUtc - Utc(utc)).TotalSeconds, 0, 1);
        Assert.Equal(Site(n).TouchdownUtc, Event(n, "Landing").Utc);
        Assert.Equal(place, Site(n).Place);
    }

    /// <summary>
    /// On Auto the event of an orbiter's end is over in a moment, and the end note takes its place: so the note itself says why the orbiter was shut down, and until when its lander worked.
    /// </summary>
    [Theory]
    [InlineData(1, "August 7, 1980", "November 11, 1982")]
    [InlineData(2, "July 25, 1978", "April 11, 1980")]
    public void TheEndNoteOfTheOrbiterSaysWhyItEnded(int n, string end, string landerEnd)
    {
        string note = M(n).Main.EndNote!;
        Assert.Contains("gas", note);
        Assert.Contains(end, note);
        Assert.Contains($"The lander worked on until {landerEnd}", note);
        Assert.InRange(note.Length, 20, 138);
    }

    /// <summary>The panel says how far off the way to Mars may be (measured: VIKING1-CREDITS.md), and does not count more points on the way down than there are.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TheAccuracyIsSaidAsItWasMeasured(int n)
    {
        Assert.EndsWith("On the way to Mars it may be off by some ten thousand km.", M(n).Main.AccuracyOf![PathLabel.Calculated]);
        Assert.Contains("a smooth curve through five points, from 78 km up to the ground", M(n).CraftFor("lander")!.AccuracyOf![PathLabel.Calculated]);
    }

    /// <summary>Until its separation the lander has no path of its own and rides on the orbiter; it starts within a few hundred meters of it.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TheLanderRidesUntilItIsLetGo(int n)
    {
        var parts = Event(n, "The lander separates").Utc;
        Assert.Equal("lander", Event(n, "The lander separates").CraftId);
        Assert.Equal(MissionState.Carried, State(n, "lander", parts.AddDays(-20)));
        Assert.Equal(MissionState.Carried, State(n, "lander", parts.AddMinutes(-1)));
        Assert.Equal(MissionState.Flying, State(n, "lander", parts.AddMinutes(1)));
        double jd = Lander(n).Track.StartJd + 1 / 86_400.0, apart = (Lander(n).PositionAt(jd) - Orbiter(n).PositionAt(jd)).Length * AuKm;
        output.WriteLine($"{apart:F3} km apart as it starts");
        Assert.InRange(apart, 0, 0.3);
        Assert.InRange(Lander(n).Track.StartJd - AstroTime.ToJulianDayTT(parts), -1 / 86_400.0, 1 / 86_400.0);
        Assert.InRange((Lander(n).PositionAt(jd + 0.1) - Orbiter(n).PositionAt(jd + 0.1)).Length * AuKm, 100, 5_000);
    }

    /// <summary>They were at Mars together for two years: each mission has only its own craft and paths.</summary>
    [Fact]
    public void TheTwoVikingsDoNotMix()
    {
        Assert.Equal([-27, -327], M(1).Craft.Select(c => c.NaifId));
        Assert.Equal([-30, -330], M(2).Craft.Select(c => c.NaifId));
        for (double jd = Jd("1976-08-08"); jd < Jd("1978-07-24"); jd += 10.3)
        {
            Assert.InRange(MarsKm(Orbiter(1), jd), 3_600, 45_000);
            Assert.InRange(MarsKm(Orbiter(2), jd), 3_600, 45_000);
            Assert.True((Orbiter(1).PositionAt(jd) - Orbiter(2).PositionAt(jd)).Length * AuKm > 100);
        }
        Assert.All(new[] { 1, 2 }, n => Assert.All(M(n).Events, e => Assert.DoesNotContain(n == 1 ? "Utopia" : "Chryse", e.Message)));
    }

    /// <summary>JPL's file ends on December 25, 1978, and orbiter 1 worked until August 7, 1980: in between it is in orbit, not drawn, and says so, whichever way the clock runs.</summary>
    [Fact]
    public void AfterDecember1978TheOrbitIsNotDrawn()
    {
        var (from, to) = (Utc("1978-12-20"), Utc("1980-08-20"));
        var days = Enumerable.Range(0, (int)(to - from).TotalDays).Select(d => from.AddDays(d)).ToList();
        foreach (var way in new[] { days, days.AsEnumerable().Reverse().ToList() })
            foreach (var utc in way)
                Assert.Equal(utc < Utc("1978-12-25 23:59") ? MissionState.Flying : utc < Utc("1980-08-07 23:58") ? MissionState.InOrbit : MissionState.AfterEnd, State(1, "viking-1", utc));
        var said = MissionMessages.Hidden(M(1), M(1).Main, MissionState.InOrbit, Utc("1979-06-01"));
        Assert.Equal("In orbit around Mars", said.Title);
        Assert.Contains("December 25, 1978", said.Text);
        Assert.Contains("August 7, 1980", said.Text);
        Assert.InRange(said.Text.Length, 20, 160);
        Assert.Equal("499", Orbiter(1).Track.GapCenterIdAt(Jd("1979-06-01")));
        Assert.Equal(MissionState.Landed, State(1, "lander", Utc("1979-06-01")));
        Assert.Equal(MissionState.AfterEnd, State(2, "viking-2", Utc("1978-08-01")));
    }

    /// <summary>
    /// From the burn into orbit to the end of the files, the path has no jump: from minute to minute the speed changes by no more than gravity, or a trim of the orbit, can change it. It is drawn all
    /// the time, so it cannot flicker.
    /// </summary>
    [Theory]
    [InlineData(1, "1976-06-17", "1976-11-30")]
    [InlineData(1, "1976-12-01", "1977-08-01")]
    [InlineData(1, "1977-08-02", "1978-12-25")]
    [InlineData(2, "1976-08-04", "1977-05-01")]
    [InlineData(2, "1977-05-02", "1978-07-25")]
    public void TheOrbitsHaveNoJumps(int n, string from, string to)
    {
        var track = Orbiter(n).Track;
        const double step = 60 / 86_400.0;
        double worst = 0, at = 0;
        Vector3d a = track.RelativeAt(Jd(from)), b = track.RelativeAt(Jd(from) + step);
        for (double jd = Jd(from) + 2 * step; jd < Jd(to); jd += step)
        {
            Assert.False(track.IsInGap(jd));
            var c = track.RelativeAt(jd);
            double fall = 42_828.375 / Math.Pow(b.Length * AuKm, 2) * 3600, bend = (c - b - (b - a)).Length * AuKm - fall; // km in a minute each minute
            if (bend > worst) (worst, at) = (bend, jd);
            (a, b) = (b, c);
        }
        output.WriteLine($"worst {worst:F2} km in a minute at {AstroTime.FromJulianDayUtc(at):yyyy-MM-dd HH:mm}");
        Assert.InRange(worst, 0, 20); // km in a minute: the largest is the turn of Viking 2's orbit on September 30, 1976, by 20 degrees
    }

    [Theory]
    [InlineData(1, "1976-06-19 22:58:32")]
    [InlineData(2, "1976-08-07 12:09:27")]
    public void TheyGoIntoOrbitWhenJplHasIt(int n, string utc)
    {
        Assert.Equal(Utc(utc), Event(n, "Into orbit").Utc);
        double jd = Jd(utc);
        double before = MarsKm(Orbiter(n), jd - 2), after = Enumerable.Range(0, 200).Max(k => MarsKm(Orbiter(n), jd + 0.01 * k));
        output.WriteLine($"{before:N0} km two days before; at most {after:N0} km in the two days after");
        Assert.InRange(before, 400_000, 700_000);
        Assert.InRange(after, 30_000, 60_000);
    }

    /// <summary>125 km above Mars's smooth shape, going down, within a kilometer, as for the other landers.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void EntryIsAt125Km(int n)
    {
        var e = Event(n, "Entering the atmosphere");
        double Height(DateTime utc) => SurfaceHeight.Km(Sky.Body("499"), Lander(n).PositionAt(AstroTime.ToJulianDayTT(utc)), utc);
        for (int s = -40; s <= 40; s += 10) output.WriteLine($"{e.Utc.AddSeconds(s):HH:mm:ss.f}: {Height(e.Utc.AddSeconds(s)):F2} km");
        Assert.InRange(Height(e.Utc), 124, 126);
        Assert.True(Height(e.Utc.AddSeconds(-1)) > Height(e.Utc));
        Assert.Contains("125 km", e.Message);
        double last = 1e9;
        for (var t = e.Utc; t < Site(n).TouchdownUtc; t = t.AddSeconds(1)) // down all the way, and never into the ground
        {
            double km = Height(t);
            Assert.InRange(km, -0.05, last + 0.02);
            last = km;
        }
        Assert.InRange(last, -0.05, 0.3);
    }

    /// <summary>What was never tracked is dashed: the way to Mars, the burn, and the landers' way down. The orbits are solid.</summary>
    [Fact]
    public void OnlyTheTrackedOrbitsAreSolid()
    {
        foreach (int n in new[] { 1, 2 })
        {
            Assert.Equal(PathLabel.Calculated, Orbiter(n).Track.LabelAt(Jd("1976-01-01")));
            Assert.Equal(PathLabel.Tracked, Orbiter(n).Track.LabelAt(Jd("1977-01-01")));
            Assert.Equal(PathLabel.Calculated, Lander(n).Track.LabelAt(AstroTime.ToJulianDayTT(Site(n).TouchdownUtc.AddMinutes(-2))));
            Assert.All(M(n).Craft, c => Assert.True(c.AccuracyOf!.ContainsKey(PathLabel.Calculated)));
        }
    }

    [Fact]
    public void TheirEventsAreInOrder()
    {
        string[] names = ["Launch", "Into orbit", "The lander separates", "Entering the atmosphere", "Landing", "First soil"];
        Assert.Equal([.. names, "The orbiter is shut down", "Last contact"], M(1).Events.Select(e => e.Name));
        Assert.Equal([.. names, "The orbiter is shut down", "Last contact"], M(2).Events.Select(e => e.Name));
        Assert.Equal(Utc("1975-08-20 21:22"), M(1).LaunchUtc);
        Assert.Equal(Utc("1975-09-09 18:39"), M(2).LaunchUtc);
        Assert.Equal(new DateTime(1980, 8, 7), Event(1, "The orbiter is shut down").Utc.Date);
        Assert.Equal(new DateTime(1978, 7, 25), Event(2, "The orbiter is shut down").Utc.Date);
        Assert.Equal(new DateTime(1982, 11, 11), Event(1, "Last contact").Utc.Date);
        Assert.Equal(new DateTime(1980, 4, 11), Event(2, "Last contact").Utc.Date);
        foreach (int n in new[] { 1, 2 })
        {
            Assert.All(M(n).Events, e => Assert.InRange(e.Message.Length, 20, 138));
            Assert.All(M(n).Events, e => Assert.InRange(e.Message.Split(". ").Length, 1, 2));
            Assert.All(new[] { "The lander separates", "Entering the atmosphere", "Landing", "First soil", "Last contact" }, name => Assert.Equal("lander", Event(n, name).CraftId));
        }
    }

    [Theory]
    [InlineData("viking", 1, 2)]
    [InlineData("lander", 1, 2)]
    [InlineData("1976", 1, 2)]
    [InlineData("orbiter", 1, 2)]
    [InlineData("chryse", 1, 1)]
    [InlineData("utopia", 2, 2)]
    public void SearchFindsThem(string text, int first, int last)
    {
        Assert.Equal(["mariner-4", "viking-1", "viking-2"], MissionCatalog.All.Where(m => m.Group == "Mars").Take(3).Select(m => m.Id));
        var found = MissionCatalog.Search(text);
        Assert.Equal(first == 1, found.Contains(M(1)));
        Assert.Equal(last == 2, found.Contains(M(2)));
    }

    /// <summary>From the arrival on, each orbiter's time at Mars is one long stay, so that its hundreds of orbits do not flicker by.</summary>
    [Theory]
    [InlineData(1, 2442945.5, 2443868.5)]
    [InlineData(2, 2442993.5, 2443714.9)]
    public void TheYearsAtMarsAreOneLongStay(int n, double from, double to)
    {
        var stay = Assert.Single(MissionPace.LongStays(PathData.Default.Track(M(n).Main.NaifId)));
        Assert.Equal(("499", from, to), (stay.CenterId, Math.Round(stay.Start, 1), Math.Round(stay.End, 1)));
    }

    /// <summary>From the first minute after it is let go, the way down of the lander is drawn, seen from beside it as the app shows it.</summary>
    [Theory]
    [InlineData(1, 0.1)]
    [InlineData(1, 0.75)]
    [InlineData(1, 5)]
    [InlineData(1, 90)]
    [InlineData(2, 0.75)]
    public void TheWayDownIsDrawnFromTheSeparation(int n, double minutesAfter)
    {
        var lander = Lander(n);
        double jd = AstroTime.ToJulianDayTT(Event(n, "The lander separates").Utc) + minutesAfter / 1440;
        var line = new MissionLine(lander, new LandingView(M(n), lander));
        var at = lander.PositionAt(jd);
        line.Update(jd, PathFrame.Flyby, at, new PathView(new Vector3d(0, 0, 5424 / AuKm), 1000));
        output.WriteLine($"{minutesAfter} min: seen from {line.FrameBodyId}, {line.Past.Count / 2} pieces behind, {line.Future.Count / 2} ahead, span {(line.Span.From - jd) * 1440:F1} to {(line.Span.To - jd) * 1440:F1} min");
        Assert.True(line.Future.Count > 10, "nothing is drawn ahead");
    }
}
