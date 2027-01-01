using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>The automatic speed, by flying each mission with it in small steps of real time.</summary>
public class MissionPaceTests(ITestOutputHelper output)
{
    private const double Step = 0.01;
    private static readonly DateTime End = new(2050, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>The clock and the rate at every step, from the first event to the end or back.</summary>
    private static List<(DateTime Utc, double Rate)> Fly(Mission m, bool backwards = false)
    {
        var flown = new List<(DateTime, double)>();
        DateTime first = m.Events[0].Utc, utc = backwards ? End : first;
        while (utc >= first && utc <= End)
        {
            double rate = MissionPace.At(m, m.Main, utc).Rate;
            Assert.True(rate > 0 && double.IsFinite(rate), $"{rate} at {utc:u}");
            flown.Add((utc, rate));
            Assert.True(flown.Count < 1_000 / Step, "The mission does not end.");
            utc = utc.AddSeconds((backwards ? -Step : Step) * rate);
        }
        return flown;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void EachStretchAndTheWholeMissionTakeTheRightTime(int mission)
    {
        var m = NumberedMissions.Numbered(mission);
        var flown = Fly(m);
        var took = m.Events.Zip(m.Events.Skip(1)).Select(p => (p.First, p.Second,
            Seconds: flown.Count(f => f.Utc >= p.First.Utc && f.Utc < p.Second.Utc) * Step)).ToList();
        foreach (var (from, to, seconds) in took) output.WriteLine($"{m.Name}, {from.Name} to {to.Name}: {seconds:F1} s");
        output.WriteLine($"{m.Name}, last event to 2050: {flown.Count(f => f.Utc >= m.Events[^1].Utc) * Step:F1} s; whole mission: {flown.Count * Step:F0} s");

        Assert.All(took, t => Assert.InRange(t.Seconds, t.First.Utc.Date == t.Second.Utc.Date ? 8 : 12, 90));
        Assert.True(flown.Count * Step < 8 * 60);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(1, true)]
    public void TheSpeedChangesSmoothly(int mission, bool backwards)
    {
        var flown = Fly(NumberedMissions.Numbered(mission), backwards);
        int half = (int)(0.5 / Step);
        var worst = flown.Skip(half).Zip(flown, (b, a) => (a.Utc, Factor: Math.Max(a.Rate / b.Rate, b.Rate / a.Rate))).MaxBy(p => p.Factor);
        output.WriteLine($"Largest change in half a second: {worst.Factor:F2} times, at {worst.Utc:u}");
        Assert.True(worst.Factor <= 3, $"{worst.Factor:F2} times at {worst.Utc:u}");
    }

    [Fact]
    public void ItSaysWhatItIsSlowedFor()
    {
        var m = NumberedMissions.Numbered(0);
        MissionEvent Named(string name) => m.Events.Single(e => e.Name == name);
        Assert.Same(Named("Saturn"), MissionPace.At(m, m.Main, Named("Saturn").Utc.AddDays(1)).SlowedFor);
        Assert.Same(Named("Jupiter"), MissionPace.At(m, m.Main, Named("Jupiter").Utc.AddDays(-1)).SlowedFor);
        Assert.Same(Named("Io"), MissionPace.At(m, m.Main, Named("Io").Utc).SlowedFor);
        Assert.Null(MissionPace.At(m, m.Main, new DateTime(1985, 1, 1, 0, 0, 0, DateTimeKind.Utc)).SlowedFor);
        // Between two events on one day the gap sets the speed, but it is still slow because of them. The nearer one is named.
        Assert.Same(Named("Jupiter"), MissionPace.At(m, m.Main, Named("Jupiter").Utc.AddMinutes(30)).SlowedFor);
        Assert.Same(Named("Io"), MissionPace.At(m, m.Main, Named("Io").Utc.AddMinutes(-30)).SlowedFor);
    }

    /// <summary>
    /// It names an event inside its slow window, and outside all of them until the speed is back to half the cruise speed of that stretch. After
    /// that the user sees the years fly by, and nothing seems slow.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void ItNamesNothingOnceTheSpeedIsBackToHalf(int mission)
    {
        var m = NumberedMissions.Numbered(mission);
        var ends = m.Events.Select(e => e.Utc).Append(End).ToList();
        int named = 0, quiet = 0;
        foreach (var (utc, rate) in Fly(m).Where((_, k) => k % 10 == 0))
        {
            var slowedFor = MissionPace.At(m, m.Main, utc).SlowedFor;
            int k = ends.FindLastIndex(ends.Count - 2, d => d <= utc);
            double part = rate / ((ends[k + 1] - ends[k]).TotalSeconds / MissionPace.CruiseSeconds);
            bool inWindow = m.Events.Any(e => (utc - e.Utc).Duration() <= e.SlowHalfWidth);
            if (inWindow || part < 0.5) named++;
            else quiet++;
            Assert.True(inWindow || part < 0.5 ? slowedFor is not null : slowedFor is null, $"{utc:u}, at {part:P0} of the cruise speed: {slowedFor?.SlowedFor ?? "nothing"}");
        }
        Assert.True(named > 100 && quiet > 100);

        var photo = NumberedMissions.Numbered(0).Events.Single(e => e.SlowedFor == "the photo");
        Assert.Same(photo, MissionPace.At(NumberedMissions.Numbered(0), NumberedMissions.Numbered(0).Main, photo.Utc.AddDays(30)).SlowedFor);
        Assert.Null(MissionPace.At(NumberedMissions.Numbered(0), NumberedMissions.Numbered(0).Main, photo.Utc.AddYears(1)).SlowedFor);
        Assert.Null(MissionPace.At(NumberedMissions.Numbered(0), NumberedMissions.Numbered(0).Main, photo.Utc.AddYears(-1)).SlowedFor);
    }

    /// <summary>The speed of the stretch before an event and of the one after it meet there, with no step.</summary>
    [Fact]
    public void TheSpeedDoesNotStepAtAnEvent()
    {
        foreach (var m in MissionCatalog.All)
            foreach (var e in m.Events.Skip(1))
                Assert.Equal(1, MissionPace.At(m, m.Main, e.Utc).Rate / MissionPace.At(m, m.Main, e.Utc.AddMilliseconds(-1)).Rate, 0.001);
    }

    [Fact]
    public void AnyDateHasASpeed()
    {
        foreach (var m in MissionCatalog.All)
            foreach (var utc in new[] { DateTime.MinValue, m.LaunchUtc, End, DateTime.MaxValue })
            {
                double rate = MissionPace.At(m, m.Main, utc).Rate;
                Assert.True(double.IsFinite(rate) && rate > 0, $"{m.Name}: {rate} at {utc:u}");
            }
    }

    /// <summary>Outside the path the speed is never above the cruise speed of the stretch next to it, however far the clock goes.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void TheSpeedLevelsOffOutsideThePath(int mission)
    {
        var m = NumberedMissions.Numbered(mission);
        DateTime first = m.Events[0].Utc, last = m.Events[^1].Utc;
        double firstCruise = (m.Events[1].Utc - first).TotalSeconds / MissionPace.CruiseSeconds;
        double lastCruise = (End - last).TotalSeconds / MissionPace.CruiseSeconds;

        var start = new DateTime(1000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var dates = Enumerable.Range(0, 2001).Select(y => start.AddYears(y))
            .Concat(Enumerable.Range(0, 1000).SelectMany(d => new[] { first.AddDays(-d), End.AddDays(d) }));
        foreach (var utc in dates.Where(d => d < first || d >= End))
        {
            var (rate, slowedFor) = MissionPace.At(m, m.Main, utc);
            Assert.True(double.IsFinite(rate) && rate > 0, $"{rate} at {utc:u}");
            double cruise = utc < first ? firstCruise : lastCruise;
            Assert.True(rate <= cruise, $"{rate / cruise:F1} times the cruise speed at {utc:u}");
            if (utc < first.AddYears(-1) || utc >= End) Assert.True(slowedFor is null, $"Slowed for {slowedFor?.SlowedFor} at {utc:u}");
        }
        // Just before the launch it is still slowed for it.
        Assert.Same(m.Events[0], MissionPace.At(m, m.Main, first.AddDays(-5)).SlowedFor);
    }

    /// <summary>
    /// The app limits a frame to a quarter of a second after a stall. Even such a step, from anywhere and in either direction, never passes over
    /// a slow window: it ends at most a little way into it.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)] // Cassini–Huygens, following Cassini
    public void TheLongestFrameDoesNotPassOverASlowWindow(int mission)
    {
        const double longest = 0.25;
        var m = NumberedMissions.Numbered(mission);
        foreach (var e in m.Events)
        {
            double half = e.SlowHalfWidth.TotalSeconds;
            for (double outside = 1; outside < 20 * 365.25 * 86400; outside *= 1.1)
                foreach (int side in new[] { -1, 1 })
                {
                    double step = longest * MissionPace.At(m, m.Main, e.Utc.AddSeconds(side * (half + outside))).Rate;
                    Assert.True(step < outside + 0.1 * half, $"{e.Name}: a step of {step / 86400:F2} days from {outside / 86400:F2} days outside");
                }
        }
    }

    // ------------------------------------------------------------------ New Horizons

    /// <summary>On Auto from the launch to Arrokoth takes 2 to 6 minutes, with no jump in the speed, going on or back.</summary>
    [Fact]
    public void LaunchToArrokothTakesTwoToSixMinutes()
    {
        var m = Get("new-horizons");
        int half = (int)(0.5 / Step);
        var arrokoth = m.Events.Single(e => e.Name == "Arrokoth").Utc;
        foreach (bool backwards in new[] { false, true })
        {
            var flown = Fly(m, backwards);
            var worst = flown.Skip(half).Zip(flown, (b, a) => (a.Utc, Factor: Math.Max(a.Rate / b.Rate, b.Rate / a.Rate))).MaxBy(p => p.Factor);
            double seconds = flown.Count(f => f.Utc < arrokoth) * Step;
            output.WriteLine($"{(backwards ? "Backwards" : "Forward")}: {seconds / 60:F1} minutes from launch to Arrokoth, {flown.Count * Step / 60:F1} to 2050; " +
                             $"largest change in half a second {worst.Factor:F2} times, at {worst.Utc:u}");
            foreach (var (a, b) in m.Events.Zip(m.Events.Skip(1)))
                output.WriteLine($"  {a.Name} to {b.Name}: {flown.Count(f => f.Utc >= a.Utc && f.Utc < b.Utc) * Step:F1} s");
            Assert.InRange(seconds, 120, 360);
            Assert.True(worst.Factor <= 3, $"{worst.Factor:F2} times at {worst.Utc:u}");
        }
        Assert.Empty(MissionPace.LongStays(PathData.Default.Track(m.NaifId)));
    }

    // ------------------------------------------------------------------ the Pioneers

    /// <summary>On Auto a few minutes from the launch to the last event, and no jump in the speed, going on or back.</summary>
    [Theory]
    [InlineData("pioneer-10")]
    [InlineData("pioneer-11")]
    public void ThePioneersTakeAFewMinutes(string id)
    {
        var m = Get(id);
        int half = (int)(0.5 / Step);
        foreach (bool backwards in new[] { false, true })
        {
            var flown = Fly(m, backwards);
            var worst = flown.Skip(half).Zip(flown, (b, a) => (a.Utc, Factor: Math.Max(a.Rate / b.Rate, b.Rate / a.Rate))).MaxBy(p => p.Factor);
            double seconds = flown.Count(f => f.Utc < m.Events[^1].Utc) * Step;
            output.WriteLine($"{m.Name}{(backwards ? ", backwards" : "")}: {seconds / 60:F1} minutes from launch to {m.Events[^1].Name}, {flown.Count * Step / 60:F1} to 2050; " +
                             $"largest change in half a second {worst.Factor:F2} times, at {worst.Utc:u}");
            Assert.InRange(seconds, 60, 360);
            Assert.True(worst.Factor <= 3, $"{worst.Factor:F2} times at {worst.Utc:u}");
        }
    }

    // ------------------------------------------------------------------ Mars

    private static readonly string[] MarsIds = ["pathfinder", "spirit", "opportunity", "phoenix", "curiosity", "insight", "tianwen-1", "perseverance"];
    private static IEnumerable<Mission> Mars => MarsIds.Select(id => MissionCatalog.All.Single(m => m.Id == id));
    public static TheoryData<string> MarsMissions
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var id in MarsIds) data.Add(id);
            return data;
        }
    }

    private static Mission Get(string id) => MissionCatalog.All.Single(m => m.Id == id);

    /// <summary>Flies with the automatic speed from one moment to another, in small steps of real time: the clock and the rate at each step.</summary>
    private static List<(DateTime Utc, double Rate)> FlyBetween(Mission m, DateTime from, DateTime to)
    {
        var flown = new List<(DateTime, double)>();
        bool back = to < from;
        for (var utc = from; back ? utc >= to : utc <= to; )
        {
            double rate = MissionPace.At(m, m.Main, utc).Rate;
            Assert.True(rate > 0 && double.IsFinite(rate), $"{rate} at {utc:u}");
            flown.Add((utc, rate));
            Assert.True(flown.Count < 1_000 / Step, "It does not get there.");
            utc = utc.AddSeconds((back ? -Step : Step) * rate);
        }
        return flown;
    }

    private static DateTime Touchdown(Mission m) => m.Landing!.TouchdownUtc;

    /// <summary>From the launch to the touchdown, on Auto, takes a minute or two of real time.</summary>
    [Theory]
    [MemberData(nameof(MarsMissions))]
    public void LaunchToLandingTakesAboutAMinute(string id)
    {
        var m = Get(id);
        var flown = FlyBetween(m, m.Events[0].Utc, Touchdown(m));
        double seconds = flown.Count * Step;
        foreach (var (from, to) in m.Events.Zip(m.Events.Skip(1)).Where(p => p.Second.Utc <= Touchdown(m)))
            output.WriteLine($"{m.Name}, {from.Name} to {to.Name}: {flown.Count(f => f.Utc >= from.Utc && f.Utc < to.Utc) * Step:F1} s");
        output.WriteLine($"{m.Name}, launch to landing: {seconds:F1} s");
        Assert.InRange(seconds, 45, 120);
    }

    [Theory]
    [MemberData(nameof(MarsMissions))]
    public void TheSpeedChangesSmoothlyFromLaunchToTheStopAndBack(string id)
    {
        var m = Get(id);
        var stop = MissionPace.StopAfter(m, m.Main, Touchdown(m))!.Value;
        int half = (int)(0.5 / Step);
        foreach (bool backwards in new[] { false, true })
        {
            var flown = backwards ? FlyBetween(m, stop, m.Events[0].Utc) : FlyBetween(m, m.Events[0].Utc, stop);
            var worst = flown.Skip(half).Zip(flown, (b, a) => (a.Utc, Factor: Math.Max(a.Rate / b.Rate, b.Rate / a.Rate))).MaxBy(p => p.Factor);
            output.WriteLine($"{m.Name}{(backwards ? ", backwards" : "")}: largest change in half a second {worst.Factor:F2} times, at {worst.Utc:u}");
            Assert.True(worst.Factor <= 3, $"{worst.Factor:F2} times at {worst.Utc:u}");
        }
    }

    /// <summary>On the ground the speed never goes over an hour per real second, from the touchdown to the end, also years after a landing.</summary>
    [Theory]
    [MemberData(nameof(MarsMissions))]
    public void OnTheGroundTheSpeedIsNeverAboveAnHourASecond(string id)
    {
        var m = Get(id);
        var dates = new List<DateTime> { Touchdown(m), Touchdown(m).AddMilliseconds(1), MissionPace.PathEnd.AddMilliseconds(-1) };
        for (double seconds = 1; seconds < (MissionPace.PathEnd - Touchdown(m)).TotalSeconds; seconds *= 1.05) dates.Add(Touchdown(m).AddSeconds(seconds));
        foreach (var e in m.Events.Where(e => e.Utc >= Touchdown(m)))
            dates.AddRange(new[] { -10, -1, 0, 1, 10 }.Select(days => e.Utc.AddDays(days)).Concat(new[] { e.Utc.AddMinutes(-3), e.Utc.AddHours(-3) }));
        double fastest = 0;
        foreach (var utc in dates.Where(d => d >= Touchdown(m)))
        {
            double rate = MissionPace.At(m, m.Main, utc).Rate;
            fastest = Math.Max(fastest, rate);
            Assert.True(rate <= GroundFacts.For("499").GroundRate && rate > 0, $"{rate} at {utc:u}");
        }
        output.WriteLine($"{m.Name}: fastest on the ground {fastest:F0} times");
        Assert.Equal(3600, GroundFacts.For("499").GroundRate);
        // Just before the touchdown it is slow, so the limit does not make a step.
        Assert.True(MissionPace.At(m, m.Main, Touchdown(m).AddSeconds(-1)).Rate < 100);
        Assert.Equal(1, MissionPace.At(m, m.Main, Touchdown(m)).Rate / MissionPace.At(m, m.Main, Touchdown(m).AddMilliseconds(-1)).Rate, 0.001);
    }

    /// <summary>Flying a whole simulated day after the touchdown, which Auto does in about half a minute, the rate never jumps either.</summary>
    [Theory]
    [MemberData(nameof(MarsMissions))]
    public void TheDayAfterTheTouchdownIsFlownCalmly(string id)
    {
        var m = Get(id);
        var stop = MissionPace.StopAfter(m, m.Main, Touchdown(m))!.Value;
        var flown = FlyBetween(m, Touchdown(m), stop);
        double seconds = flown.Count * Step;
        output.WriteLine($"{m.Name}: {seconds:F1} s from touchdown to the stop, fastest {flown.Max(f => f.Rate):F0}");
        Assert.True(flown.Max(f => f.Rate) <= 3600);
        Assert.InRange(seconds, 24.7, 120); // 88,775 s at 3,600 s/s or less
    }

    [Theory]
    [MemberData(nameof(MarsMissions))]
    public void AutoStopsOneMarsDayAfterLanding(string id)
    {
        var m = Get(id);
        var stop = MissionPace.StopAfter(m, m.Main, m.Events[0].Utc)!.Value;
        Assert.Equal(Touchdown(m).AddSeconds(88_775.244), stop, TimeSpan.FromMilliseconds(1));
        Assert.Equal(DateTimeKind.Utc, stop.Kind);
        // Before the stop it is the same from anywhere, going either way: the clock has not passed it yet.
        foreach (var utc in new[] { DateTime.MinValue, m.LaunchUtc, m.Events[1].Utc, Touchdown(m).AddSeconds(-1), Touchdown(m), Touchdown(m).AddHours(5), stop.AddMilliseconds(-1) })
            Assert.Equal(stop, MissionPace.StopAfter(m, m.Main, utc));
        // At the stop and after it, from a later event too, there is nothing to stop at.
        foreach (var utc in new[] { stop, stop.AddSeconds(1), MissionPace.PathEnd, DateTime.MaxValue }.Concat(m.Events.Where(e => e.Utc > stop).Select(e => e.Utc)))
            Assert.Null(MissionPace.StopAfter(m, m.Main, utc));

        // Flown on Auto from the launch, the clock reaches the stop and is held there, at a day and about a minute and a half of real time at most.
        var utcNow = m.Events[0].Utc;
        double real = 0;
        while (utcNow < stop && real < 1_000)
        {
            double rate = MissionPace.At(m, m.Main, utcNow).Rate;
            utcNow = MissionPace.StopAfter(m, m.Main, utcNow) is { } until && utcNow.AddSeconds(Step * rate) >= until ? until : utcNow.AddSeconds(Step * rate);
            real += Step;
        }
        Assert.Equal(stop, utcNow);
        Assert.InRange(real, 45 + 24, 200);
        output.WriteLine($"{m.Name}: launch to the stop {real:F0} s");
    }

    [Fact]
    public void TheVoyagersNeverStop()
    {
        foreach (var m in MissionCatalog.All.Where(m => !m.LandsFarFromHome() && !m.Main.Lands))
            foreach (var utc in new[] { DateTime.MinValue, m.Events[0].Utc, m.Events[^1].Utc, End, DateTime.MaxValue })
                Assert.Null(MissionPace.StopAfter(m, m.Main, utc));
    }

    /// <summary>After the stop, Play or "Next event" goes on from there: the next event is found, and the speed from the stop to it is finite and at most an hour per second.</summary>
    [Theory]
    [MemberData(nameof(MarsMissions))]
    public void NextEventAfterTheStopWorks(string id)
    {
        var m = Get(id);
        var session = new MissionSession();
        session.Start(m, () => new BeforeMission(DateTime.UtcNow, false, false, "", null, null));
        var stop = MissionPace.StopAfter(m, m.Main, Touchdown(m))!.Value;
        var next = session.Next(stop);
        Assert.Equal(m.Events.FirstOrDefault(e => e.Utc > stop), next);
        Assert.Equal(next is null, id == "curiosity");
        Assert.Null(MissionPace.StopAfter(m, m.Main, stop)); // from here Auto runs on, at most an hour a second
        foreach (var utc in new[] { stop, stop.AddSeconds(1), stop.AddDays(1), next?.Utc.AddDays(-1) ?? stop.AddYears(1) })
            Assert.InRange(MissionPace.At(m, m.Main, utc).Rate, 1, 3600);
        // Coming from the later event, going on or back, there is nothing to stop at.
        if (next is not null) Assert.Null(MissionPace.StopAfter(m, m.Main, next.Utc));
    }

    [Fact]
    public void TheSlowWindowsAtEntryAndLandingAreFiveAndTenMinutes()
    {
        foreach (var m in Mars)
        {
            Assert.Equal(TimeSpan.FromMinutes(5), m.Events.Single(e => e.Name == "Entering the atmosphere").SlowHalfWidth);
            Assert.Equal(TimeSpan.FromMinutes(10), m.Events.Single(e => e.Name == "Landing").SlowHalfWidth);
        }
    }

    /// <summary>Even after a stall the longest frame, a quarter of a second, does not step over the slow windows of entry and landing.</summary>
    [Theory]
    [MemberData(nameof(MarsMissions))]
    public void TheLongestFrameDoesNotPassOverASlowWindowAtMars(string id)
    {
        const double longest = 0.25;
        var m = Get(id);
        foreach (var e in m.Events.Where(e => e.SlowHalfWidth > TimeSpan.Zero)) // Tianwen-1's orbit has no slow window
        {
            double half = e.SlowHalfWidth.TotalSeconds;
            for (double outside = 1; outside < 5 * 365.25 * 86400; outside *= 1.1)
                foreach (int side in new[] { -1, 1 })
                {
                    double step = longest * MissionPace.At(m, m.Main, e.Utc.AddSeconds(side * (half + outside))).Rate;
                    Assert.True(step < outside + 0.1 * half, $"{e.Name}: a step of {step / 86400:F2} days from {outside / 86400:F2} days outside");
                }
        }
    }

    // ------------------------------------------------------------------ the ground of another body, and orbit

    /// <summary>
    /// A Titan day, from noon to noon at one place: Titan turns once in 15.945 days (AstroCore's IAU rotation, 22.5769768° a day) and goes around the
    /// Sun with Saturn, so the Sun comes back a little later. On its ground the clock stops one Titan day after the landing, and a day passes in as
    /// many real seconds as a Mars day does.
    /// </summary>
    [Fact]
    public void TitanDayIs15Point969Days()
    {
        var titan = GroundFacts.For("606");
        output.WriteLine($"Titan's solar day: {titan.SolarDaySeconds:N1} s, {titan.SolarDaySeconds / 86400:F5} days; ground rate {titan.GroundRate:N1}");
        Assert.Equal(15.969, titan.SolarDaySeconds / 86400, 0.001);
        Assert.InRange(titan.SolarDaySeconds, 1_379_700, 1_379_799);
        Assert.Equal(("606", "Titan", 1_270.0, 1_500.0), (titan.BodyId, titan.Name, titan.AtmosphereTopKm, titan.NearGroundKm));
        Assert.Equal(88_775.244 / 3_600, titan.SolarDaySeconds / titan.GroundRate, 1e-9);

        var m = TwoCraftMission.Mission;
        var huygens = TwoCraftMission.Huygens;
        var touchdown = LandingSites.Huygens.TouchdownUtc;
        var stop = MissionPace.StopAfter(m, huygens, TwoCraftMission.Named("Separation").Utc)!.Value;
        Assert.Equal(touchdown.AddSeconds(titan.SolarDaySeconds), stop, TimeSpan.FromMilliseconds(1));
        Assert.Null(MissionPace.StopAfter(m, TwoCraftMission.Cassini, touchdown)); // Cassini does not land
        foreach (var utc in new[] { touchdown, touchdown.AddHours(1), touchdown.AddDays(8), stop.AddDays(-1) })
        {
            Assert.True(MissionPace.At(m, huygens, utc).Rate <= titan.GroundRate, $"{utc:u}");
            Assert.True(MissionPace.At(m, TwoCraftMission.Cassini, utc).Rate >= MissionPace.At(m, huygens, utc).Rate, $"{utc:u}");
        }

        var message = MissionMessages.StoppedAfterLanding(titan, laterEvent: true);
        Assert.Equal("Stopped one Titan day (16 Earth days) after landing. Press Next event or Play (space bar) to go on.", message.Text); // the plan's words (Task 5)
        Assert.True(message.Text.Length <= 138);
    }

    [Fact]
    public void MarsGroundRateIsStill3600()
    {
        var mars = GroundFacts.For("499");
        Assert.Equal(3600, mars.GroundRate);
        Assert.Equal(("499", "Mars", 88_775.244, 125.5, 1_000.0), (mars.BodyId, mars.Name, mars.SolarDaySeconds, mars.AtmosphereTopKm, mars.NearGroundKm));
        Assert.Equal("Stopped one Mars day after landing. Press Play (space bar) to go on.", MissionMessages.StoppedAfterLanding(mars, false).Text);
        Assert.Throws<ArgumentException>(() => GroundFacts.For("199"));
    }

    /// <summary>
    /// Around Saturn, where Cassini's path stays centered on one planet for years, the automatic speed is at most 5 days per real second, and it eases
    /// down to that on the way in. The Voyagers' flybys stay centered on a planet for up to 92 days and are not slowed (<c>ElevenMissionsUnchanged</c>).
    /// </summary>
    [Fact]
    public void InOrbitAroundSaturnCassiniGoesAtMostFiveDaysASecond()
    {
        var m = TwoCraftMission.Mission;
        double fastest = 0;
        for (var utc = new DateTime(2004, 6, 2, 0, 0, 0, DateTimeKind.Utc); utc < TwoCraftMission.CassiniEnd; utc = utc.AddDays(5))
        {
            double rate = MissionPace.At(m, TwoCraftMission.Cassini, utc).Rate;
            fastest = Math.Max(fastest, rate);
            Assert.True(rate <= 432_000, $"{rate / 86400:F2} days a second at {utc:u}");
        }
        output.WriteLine($"Fastest around Saturn: {fastest / 86400:F2} days a second");
        Assert.True(fastest > 400_000);
        // In the cruise, years before, it is not held back.
        Assert.True(MissionPace.At(m, TwoCraftMission.Cassini, new DateTime(2002, 6, 1, 0, 0, 0, DateTimeKind.Utc)).Rate > 10 * 432_000);
    }

    /// <summary>
    /// In orbit an event is named as the reason for the speed only while it is what slows the clock. Once the most that a craft goes in orbit does, none is: not a month after the event, and not years
    /// after the last one of Juno's, which was named until September 2027.
    /// </summary>
    [Theory]
    [InlineData("juno", "2026-11-13T14:51Z", "Latest pass in the tracking")]
    [InlineData("juno", "2026-11-15T15:00Z", "Latest pass in the tracking")]
    [InlineData("juno", "2026-11-22T00:00Z", null)]
    [InlineData("juno", "2026-12-18T12:00Z", null)]
    [InlineData("juno", "2027-06-01T00:00Z", null)]
    [InlineData("juno", "2028-09-01T00:00Z", null)]
    [InlineData("cassini-huygens", "2009-08-14T12:00Z", "Equinox")]
    [InlineData("cassini-huygens", "2009-09-10T12:00Z", null)]
    [InlineData("galileo", "2000-01-06T18:00Z", "Europa")]
    [InlineData("galileo", "2000-02-01T00:00Z", null)]
    public void InOrbitAnEventIsNamedOnlyWhileItSlowsTheClock(string id, string date, string? named)
    {
        var m = Get(id);
        var utc = DateTimeOffset.Parse(date, System.Globalization.CultureInfo.InvariantCulture).UtcDateTime;
        var (rate, slowedFor) = MissionPace.At(m, m.Main, utc);
        Assert.Equal(named, slowedFor?.Name);
        Assert.True(named is null ? rate == MissionPace.OrbitRate : rate < MissionPace.OrbitRate, $"{rate / 86400:F2} days a second");
    }

    /// <summary>The same on every day of the three stays, and on the way in: no event is named where the speed is the most that the stay allows on that date, and in the slow window of an event one always is.</summary>
    [Fact]
    public void InOrbitTheReasonIsTheOneThatSetsTheSpeed()
    {
        foreach (var m in new[] { "galileo", "cassini-huygens", "juno" }.Select(Get))
        {
            var (start, end, _) = Assert.Single(MissionPace.LongStays(PathData.Default.Track(m.NaifId)));
            int events = 0, none = 0;
            for (double jd = start - 20; jd < end; jd += 0.37)
            {
                var utc = AstroCore.Astronomy.AstroTime.FromJulianDayUtc(jd);
                var (rate, slowedFor) = MissionPace.At(m, m.Main, utc);
                double most = MissionPace.OrbitRate + Math.Max(0, start - AstroCore.Astronomy.AstroTime.ToJulianDayTT(utc)) * 86_400 / MissionPace.EaseSeconds;
                Assert.True(rate <= most && !(rate == most && slowedFor is not null) && !(slowedFor is null && m.Events.Any(e => (utc - e.Utc).Duration() <= e.SlowHalfWidth)), $"{m.Name} at {utc:u}: {rate / 86400:F2} of {most / 86400:F2} days a second, {slowedFor?.Name ?? "nothing"}");
                if (slowedFor is null) none++;
                else events++;
            }
            output.WriteLine($"{m.Name}: an event named on {events} dates, none on {none}");
            Assert.True(events > 50 && none > 1_000);
        }
    }

    /// <summary>
    /// A craft followed while it is still carried is where its carrier is, so it gets its carrier's pace in orbit: Huygens, followed from Saturn
    /// arrival to its separation, runs at most 5 days a second, as Cassini does. The view can be on Huygens then if the clock runs back over the separation.
    /// </summary>
    [Fact]
    public void ACarriedCraftKeepsItsCarriersOrbitPace()
    {
        var m = TwoCraftMission.Mission;
        for (var utc = new DateTime(2004, 7, 1, 0, 0, 0, DateTimeKind.Utc); utc < new DateTime(2004, 12, 25, 0, 0, 0, DateTimeKind.Utc); utc = utc.AddDays(3))
        {
            var (rate, slowedFor) = MissionPace.At(m, TwoCraftMission.Huygens, utc);
            Assert.True(rate <= 432_000, $"{rate / 86400:F2} days a second at {utc:u}");
            Assert.Equal(MissionPace.At(m, TwoCraftMission.Cassini, utc), (rate, slowedFor));
        }
    }

    /// <summary>A long stay is one around a planet. Two years centered on a moon or an asteroid are none, and a year or less around a planet is a flyby.</summary>
    [Theory]
    [InlineData("599", 730, true)]
    [InlineData("599", 360, false)]
    [InlineData("606", 730, false)]
    [InlineData("20486958", 730, false)]
    [InlineData("10", 730, false)]
    public void LongStaysAreAroundPlanetsOnly(string center, double days, bool isStay)
    {
        const double start = 2455197.5;
        PathTrack.Piece Piece(double from, double to, string id) => new(from, to, PathLabel.Tracked, id, [1e6, 0, 0]);
        var stays = MissionPace.LongStays(new PathTrack([Piece(start - 100, start, "10"), Piece(start, start + days, center), Piece(start + days, start + days + 100, "10")]));
        Assert.Equal(isStay ? [(start, start + days, center)] : [], stays);
    }

    // ------------------------------------------------------------------ Cassini and Huygens

    private static Mission CassiniHuygens => Get("cassini-huygens");
    private static MissionCraft CassiniCraft => CassiniHuygens.CraftFor("cassini");
    private static MissionCraft HuygensCraft => CassiniHuygens.CraftFor("huygens");
    private static MissionEvent CassiniEvent(string name) => CassiniHuygens.Events.Single(e => e.Name == name);

    /// <summary>Flies with the automatic speed, following one craft, from one moment to another in either direction: the clock and the rate at each step.</summary>
    private static List<(DateTime Utc, double Rate)> Following(MissionCraft craft, DateTime from, DateTime to)
    {
        var m = CassiniHuygens;
        var flown = new List<(DateTime, double)>();
        bool back = to < from;
        for (var utc = from; back ? utc >= to : utc <= to; )
        {
            double rate = MissionPace.At(m, craft, utc).Rate;
            Assert.True(rate > 0 && double.IsFinite(rate), $"{rate} at {utc:u}");
            flown.Add((utc, rate));
            Assert.True(flown.Count < 3_600 / Step, "It does not get there in an hour.");
            utc = utc.AddSeconds((back ? -Step : Step) * rate);
        }
        return flown;
    }

    private static (DateTime Utc, double Factor) WorstChangeInHalfASecond(List<(DateTime Utc, double Rate)> flown)
    {
        int half = (int)(0.5 / Step);
        return flown.Skip(half).Zip(flown, (b, a) => (a.Utc, Factor: Math.Max(a.Rate / b.Rate, b.Rate / a.Rate))).MaxBy(p => p.Factor);
    }

    private void Stretches(List<(DateTime Utc, double Rate)> flown, DateTime from, DateTime to)
    {
        var events = CassiniHuygens.Events.Where(e => e.Utc >= from && e.Utc <= to).Select(e => (Name: e.Name, Utc: e.Utc)).Prepend((Name: "start", Utc: from)).Append((Name: "end", Utc: to)).ToList();
        foreach (var (a, b) in events.Zip(events.Skip(1)))
            output.WriteLine($"  {a.Name} to {b.Name}: {flown.Count(f => f.Utc >= a.Utc && f.Utc < b.Utc) * Step:F1} s");
    }

    /// <summary>On Auto, from the launch to the arrival at Saturn takes 3 to 8 real minutes: past Venus twice, Earth, Jupiter and Phoebe.</summary>
    [Fact]
    public void LaunchToSaturnTakesThreeToEightMinutes()
    {
        var (from, to) = (CassiniHuygens.Events[0].Utc, CassiniEvent("Arrival at Saturn").Utc);
        var flown = Following(CassiniCraft, from, to);
        Stretches(flown, from, to);
        double seconds = flown.Count * Step;
        output.WriteLine($"Launch to Saturn: {seconds:F0} s ({seconds / 60:F1} minutes)");
        Assert.InRange(seconds, 3 * 60, 8 * 60);
    }

    /// <summary>
    /// On Auto, following Cassini, from the arrival to its end takes 12 to 30 real minutes (about 27): 13 years at most 5 days a second (16 minutes),
    /// slowed for each event, Huygens' too. The plan's 17 minutes counted only the cap (controller's ruling on Task 3).
    /// </summary>
    [Fact]
    public void ArrivalToTheEndTakesTwelveToThirtyMinutes()
    {
        var (from, to) = (CassiniEvent("Arrival at Saturn").Utc, CassiniCraft.EndUtc);
        var flown = Following(CassiniCraft, from, to);
        Stretches(flown, from, to);
        double seconds = flown.Count * Step;
        output.WriteLine($"Arrival to the end, following Cassini: {seconds:F0} s ({seconds / 60:F1} minutes)");
        Assert.InRange(seconds, 12 * 60, 30 * 60);
    }

    /// <summary>Following Huygens, from its separation to its touchdown on Titan takes 60 to 200 real seconds: 20 days of coasting and the descent.</summary>
    [Fact]
    public void SeparationToTouchdownFollowingHuygensTakesOneToThreeMinutes()
    {
        var (from, to) = (CassiniEvent("Separation").Utc, LandingSites.Huygens.TouchdownUtc);
        var flown = Following(HuygensCraft, from, to);
        Stretches(flown, from, to);
        double seconds = flown.Count * Step;
        output.WriteLine($"Separation to touchdown, following Huygens: {seconds:F1} s");
        Assert.InRange(seconds, 60, 200);
    }

    /// <summary>
    /// Following Huygens, Auto stops one Titan day after the landing. Next event from the stop is Enceladus, five months later, and it is Cassini's, so
    /// the view follows Cassini again; Cassini does not land, so nothing stops it there.
    /// </summary>
    [Fact]
    public void AutoStopsOneTitanDayAfterLandingAndNextEventFollowsCassini()
    {
        var m = CassiniHuygens;
        var session = new MissionSession();
        session.Start(m, () => new BeforeMission(DateTime.UtcNow, false, false, "", null, null));
        var separation = CassiniEvent("Separation");
        session.FollowFor(separation);
        Assert.Same(HuygensCraft, session.Following);

        var stop = MissionPace.StopAfter(m, HuygensCraft, separation.Utc)!.Value;
        Assert.Equal(LandingSites.Huygens.TouchdownUtc.AddSeconds(GroundFacts.For("606").SolarDaySeconds), stop, TimeSpan.FromMilliseconds(1));
        Assert.Null(MissionPace.StopAfter(m, CassiniCraft, separation.Utc));

        // Flown on Auto from the separation, the clock reaches the stop and is held there.
        var utc = separation.Utc;
        double real = 0;
        while (utc < stop && real < 1_000)
        {
            double rate = MissionPace.At(m, session.Following!, utc).Rate;
            utc = MissionPace.StopAfter(m, session.Following!, utc) is { } until && utc.AddSeconds(Step * rate) >= until ? until : utc.AddSeconds(Step * rate);
            real += Step;
        }
        Assert.Equal(stop, utc);
        output.WriteLine($"Separation to the stop, following Huygens: {real:F0} s");
        Assert.InRange(real, 60 + 24, 300);

        var next = session.Next(stop)!;
        Assert.Equal("Enceladus", next.Name);
        session.FollowFor(next);
        Assert.Same(CassiniCraft, session.Following);
        Assert.Null(MissionPace.StopAfter(m, CassiniCraft, stop));
        Assert.InRange(MissionPace.At(m, CassiniCraft, stop).Rate, 1, 432_000);
    }

    /// <summary>
    /// Every hour from August 2004 to September 2017, following Cassini, the automatic speed is at most 5 days per real second, and flown on Auto it
    /// never changes more than 3 times in half a real second. (Moved here from Task 2, which had no events yet.)
    /// </summary>
    [Fact]
    public void OrbitRateIsAtMostFiveDaysASecond()
    {
        var m = CassiniHuygens;
        DateTime from = new(2004, 8, 1, 0, 0, 0, DateTimeKind.Utc), to = new(2017, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        double fastest = 0;
        for (var utc = from; utc <= to; utc = utc.AddHours(1))
        {
            double rate = MissionPace.At(m, CassiniCraft, utc).Rate;
            fastest = Math.Max(fastest, rate);
            Assert.True(rate <= MissionPace.OrbitRate, $"{rate / 86400:F2} days a second at {utc:u}");
        }
        Assert.True(fastest > 0.95 * MissionPace.OrbitRate);
        var worst = WorstChangeInHalfASecond(Following(CassiniCraft, from, to));
        output.WriteLine($"Fastest {fastest / 86400:F2} days a second; largest change in half a second {worst.Factor:F2} times, at {worst.Utc:u}");
        Assert.True(worst.Factor <= 3, $"{worst.Factor:F2} times at {worst.Utc:u}");
    }

    /// <summary>
    /// A few seconds either side of the separation, following Huygens or Cassini, running forward or back, the speed does not step: Huygens is paced by
    /// Cassini's orbit while it is carried, and by its own path after it.
    /// </summary>
    [Fact]
    public void TheRateIsContinuousAtTheSeparation()
    {
        var m = CassiniHuygens;
        var separation = CassiniEvent("Separation").Utc;
        foreach (var craft in new[] { HuygensCraft, CassiniCraft })
        {
            Assert.Equal(1, MissionPace.At(m, craft, separation.AddMilliseconds(-1)).Rate / MissionPace.At(m, craft, separation).Rate, 0.001);
            foreach (bool back in new[] { false, true })
            {
                // Five real seconds either side, in the separation's slow window of an hour.
                var flown = back ? Following(craft, separation.AddMinutes(20), separation.AddMinutes(-20)) : Following(craft, separation.AddMinutes(-20), separation.AddMinutes(20));
                Assert.InRange(flown.Count * Step, 9, 11);
                var worst = WorstChangeInHalfASecond(flown);
                output.WriteLine($"{craft.Name}{(back ? ", backwards" : "")}: largest change in half a second {worst.Factor:F3} times, at {worst.Utc:u}");
                Assert.True(worst.Factor <= 3, $"{craft.Name}: {worst.Factor:F2} times at {worst.Utc:u}");
            }
        }
    }

    /// <summary>From the launch to the end following Cassini, and from the separation to the stop following Huygens, either way, the speed changes smoothly.</summary>
    [Fact]
    public void TheSpeedChangesSmoothlyFollowingEitherCraft()
    {
        var m = CassiniHuygens;
        var stop = MissionPace.StopAfter(m, HuygensCraft, CassiniEvent("Separation").Utc)!.Value;
        foreach (var (craft, from, to) in new[] { (CassiniCraft, m.Events[0].Utc, CassiniCraft.EndUtc), (HuygensCraft, CassiniEvent("Separation").Utc, stop) })
            foreach (bool back in new[] { false, true })
            {
                var worst = WorstChangeInHalfASecond(back ? Following(craft, to, from) : Following(craft, from, to));
                output.WriteLine($"{craft.Name}{(back ? ", backwards" : "")}: largest change in half a second {worst.Factor:F2} times, at {worst.Utc:u}");
                Assert.True(worst.Factor <= 3, $"{craft.Name}: {worst.Factor:F2} times at {worst.Utc:u}");
            }
    }
}
