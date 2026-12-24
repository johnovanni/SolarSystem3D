using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.Tests;

public class MissionSessionTests
{
    private static readonly Mission Voyager1 = NumberedMissions.Numbered(0), Voyager2 = NumberedMissions.Numbered(1);
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    private static BeforeMission Looked(string rate) => new(new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc), true, false, rate, "399", new object());

    private static MissionSession On(Mission m)
    {
        var session = new MissionSession();
        session.Start(m, () => Looked("1 day/s"));
        return session;
    }

    [Fact]
    public void StartTwiceKeepsTheFirstBefore()
    {
        var first = Looked("first");
        var session = new MissionSession();
        session.Start(Voyager1, () => first);
        Assert.Same(Voyager1, session.Current);
        Assert.Same(first, session.Before);

        session.Start(Voyager2, () => throw new InvalidOperationException("captured again"));
        session.Start(Voyager2, () => throw new InvalidOperationException("captured again"));
        Assert.Same(Voyager2, session.Current);
        Assert.Same(first, session.Before);
        Assert.Same(first, session.Leave());
    }

    [Fact]
    public void LeaveReturnsItOnce()
    {
        var session = new MissionSession();
        Assert.Null(session.Leave());
        var before = Looked("first");
        session.Start(Voyager1, () => before);
        Assert.Same(before, session.Leave());
        Assert.Null(session.Current);
        Assert.Null(session.Before);
        Assert.Null(session.Leave());

        var later = Looked("second");
        session.Start(Voyager2, () => later);
        Assert.Same(later, session.Leave());
    }

    [Fact]
    public void AFailedCaptureStartsNothing()
    {
        var session = new MissionSession();
        Assert.Throws<InvalidOperationException>(() => session.Start(Voyager1, () => throw new InvalidOperationException()));
        Assert.Null(session.Current);
        Assert.Null(session.Before);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void StateFollowsThePath(int mission)
    {
        var m = NumberedMissions.Numbered(mission);
        var session = On(m);
        var track = PathData.Default.Track(m.NaifId);
        var pathStart = AstroTime.FromJulianDayUtc(track.StartJd).AddSeconds(-AstroTime.TtMinusUtcSeconds(m.LaunchUtc));

        foreach (var utc in new[] { DateTime.MinValue, new DateTime(1600, 1, 1, 0, 0, 0, DateTimeKind.Utc), m.LaunchUtc - Second, m.LaunchUtc, pathStart - Second })
            Assert.Equal(MissionState.BeforeLaunch, session.StateAt(utc));
        foreach (var utc in new[] { pathStart + Second, m.Events[0].Utc, new DateTime(1985, 1, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2049, 12, 31, 23, 58, 0, DateTimeKind.Utc) })
        {
            Assert.Equal(MissionState.Flying, session.StateAt(utc));
            Assert.True(track.Covers(AstroTime.ToJulianDayTT(utc)));
        }
        foreach (var utc in new[] { new DateTime(2050, 1, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(3000, 1, 1, 0, 0, 0, DateTimeKind.Utc), DateTime.MaxValue })
            Assert.Equal(MissionState.AfterEnd, session.StateAt(utc));

        session.Leave();
        Assert.Equal(MissionState.None, session.StateAt(m.Events[1].Utc));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void NextAndCurrentAroundEveryEvent(int mission)
    {
        var events = NumberedMissions.Numbered(mission).Events;
        var session = On(NumberedMissions.Numbered(mission));
        for (int k = 0; k < events.Count; k++)
        {
            MissionEvent e = events[k];
            MissionEvent? after = k + 1 < events.Count ? events[k + 1] : null;
            Assert.Equal((k - 1, e), (session.EventIndexAt(e.Utc - Second), session.Next(e.Utc - Second)));
            Assert.Equal((k, after), (session.EventIndexAt(e.Utc), session.Next(e.Utc)));
            Assert.Equal((k, after), (session.EventIndexAt(e.Utc + Second), session.Next(e.Utc + Second)));
        }
    }

    /// <summary>In an event's slow window, Previous goes to the one before it. After the window it goes to the event itself.</summary>
    [Theory]
    [InlineData(0, "Jupiter", "Launch", "Jupiter")]
    [InlineData(0, "Io", "Jupiter", "Io")]
    [InlineData(0, "Titan", "Io", "Titan")]
    [InlineData(0, "Saturn", "Titan", "Saturn")]
    [InlineData(0, "Pale Blue Dot photo", "Saturn", "Pale Blue Dot photo")]
    [InlineData(0, "One light-day from Earth", "Interstellar space", "One light-day from Earth")]
    [InlineData(1, "Ganymede", "Launch", "Ganymede")]
    [InlineData(1, "Jupiter", "Ganymede", "Jupiter")]
    [InlineData(1, "Neptune", "Uranus", "Neptune")]
    [InlineData(1, "Triton", "Neptune", "Triton")]
    [InlineData(1, "Interstellar space", "Triton", "Interstellar space")]
    public void PreviousStepsBackFromInsideTheSlowWindow(int mission, string name, string inside, string after)
    {
        var m = NumberedMissions.Numbered(mission);
        var session = On(m);
        int k = m.Events.ToList().FindIndex(e => e.Name == name);
        var utc = m.Events[k].Utc;
        // Where the next event comes before the window ends (Jupiter and Neptune), the window only counts until then.
        bool cut = k + 1 < m.Events.Count && m.Events[k + 1].Utc <= utc + m.Events[k].SlowHalfWidth;
        var edge = cut ? m.Events[k + 1].Utc - Second : utc + m.Events[k].SlowHalfWidth;

        Assert.Equal(inside, session.Previous(utc)?.Name);
        Assert.Equal(inside, session.Previous(utc + Second)?.Name);
        Assert.Equal(inside, session.Previous(edge)?.Name);
        if (!cut) Assert.Equal(after, session.Previous(edge + Second)?.Name);
    }

    [Fact]
    public void PreviousAroundTheLaunch()
    {
        var session = On(Voyager1);
        var launch = Voyager1.Events[0];
        Assert.Null(session.Previous(launch.Utc - Second));
        Assert.Null(session.Previous(launch.Utc));
        // Nothing comes before the launch, so from inside its window it goes back to the launch itself.
        Assert.Same(launch, session.Previous(launch.Utc + Second));
        Assert.Same(launch, session.Previous(launch.Utc + launch.SlowHalfWidth));
        Assert.Same(launch, session.Previous(launch.Utc + launch.SlowHalfWidth + Second));
    }

    /// <summary>Pressing Previous every few seconds with the clock running at the automatic speed passes every event, back to the launch.</summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 2)]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 2)]
    [InlineData(1, 10)]
    public void RepeatedPressesReachTheLaunch(int mission, double secondsBetween)
    {
        var m = NumberedMissions.Numbered(mission);
        var session = On(m);
        var visited = new List<MissionEvent>();
        var utc = new DateTime(2040, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        for (int press = 0; press < m.Events.Count; press++)
        {
            var e = session.Previous(utc);
            Assert.NotNull(e);
            visited.Add(e);
            utc = e.Utc;
            for (double s = 0; s < secondsBetween; s += 0.01) utc = utc.AddSeconds(0.01 * MissionPace.At(m, m.Main, utc).Rate);
        }
        Assert.Equal(m.Events.Reverse(), visited);
    }

    [Fact]
    public void WithoutAMissionThereAreNoEvents()
    {
        var session = new MissionSession();
        var utc = Voyager1.Events[2].Utc;
        Assert.Equal((-1, null, null), (session.EventIndexAt(utc), session.Next(utc), session.Previous(utc)));
        Assert.Equal(MissionState.None, session.StateAt(utc));
    }

    // ------------------------------------------------------------------ two craft

    private static MissionSession OnCassiniHuygens() => On(TwoCraftMission.Mission);

    /// <summary>
    /// Huygens rides on Cassini until its own path starts at the separation, then flies, then is on Titan. The state depends on the date only, so it is
    /// the same with the clock running backwards. Before the launch it is not carried yet.
    /// </summary>
    [Fact]
    public void HuygensIsCarriedUntilSeparation()
    {
        var session = OnCassiniHuygens();
        var huygens = TwoCraftMission.Huygens;
        var dates = new (DateTime Utc, MissionState State)[]
        {
            (new DateTime(1997, 10, 1, 0, 0, 0, DateTimeKind.Utc), MissionState.BeforeLaunch),
            (new DateTime(1999, 8, 18, 0, 0, 0, DateTimeKind.Utc), MissionState.Carried),
            (new DateTime(2004, 12, 24, 0, 0, 0, DateTimeKind.Utc), MissionState.Carried),
            (new DateTime(2004, 12, 25, 1, 59, 0, DateTimeKind.Utc), MissionState.Carried),
            (new DateTime(2004, 12, 25, 3, 0, 0, DateTimeKind.Utc), MissionState.Flying),
            (new DateTime(2005, 1, 14, 11, 0, 0, DateTimeKind.Utc), MissionState.Flying),
            (new DateTime(2005, 1, 14, 12, 0, 0, DateTimeKind.Utc), MissionState.Landed),
            (new DateTime(2015, 1, 14, 12, 0, 0, DateTimeKind.Utc), MissionState.Landed),
        };
        foreach (var order in new[] { dates, dates.Reverse().ToArray() })
            foreach (var (utc, state) in order)
            {
                Assert.True(state == session.StateAt(huygens, utc), $"{utc:u}: {session.StateAt(huygens, utc)}");
                // The view follows Cassini, the main craft, which flies all the time.
                Assert.Equal(utc.Year < 1998 ? MissionState.BeforeLaunch : MissionState.Flying, session.StateAt(utc));
            }
        Assert.Equal(TwoCraftMission.Cassini, session.Following);
        var carried = MissionMessages.Hidden(TwoCraftMission.Mission, huygens, MissionState.Carried);
        Assert.Equal("Huygens rides on Cassini until December 25, 2004.", carried.Text);
        Assert.Equal("Carried by Cassini", carried.Title);
    }

    /// <summary>Cassini's path ends at its last signal, at Saturn. From then it is not shown, and the message gives the mission's own reason.</summary>
    [Fact]
    public void CassiniEndsAtSaturn()
    {
        var session = OnCassiniHuygens();
        var end = TwoCraftMission.CassiniEnd;
        var track = PathData.Default.Track(-82);
        Assert.Equal("699", track.CenterIdAt(track.EndJd));
        Assert.Equal(MissionState.Flying, session.StateAt(end.AddSeconds(-1)));
        foreach (var utc in new[] { end.AddSeconds(1), end.AddDays(1), new DateTime(2049, 12, 31, 0, 0, 0, DateTimeKind.Utc) })
            Assert.Equal(MissionState.AfterEnd, session.StateAt(utc));
        var message = MissionMessages.Hidden(TwoCraftMission.Mission, TwoCraftMission.Cassini, MissionState.AfterEnd);
        Assert.Equal(TwoCraftMission.EndNote, message.Text); // only the craft's own words (controller's ruling on Task 3)
        Assert.True(message.Text.Length <= 138);
    }

    /// <summary>
    /// Choosing an event, or the clock reaching it, follows the craft it belongs to: "Separation" Huygens, "Enceladus" Cassini. An event of a craft that
    /// is still carried does not move the view onto it.
    /// </summary>
    [Fact]
    public void FollowingAnEventsCraft()
    {
        var session = OnCassiniHuygens();
        Assert.Equal(TwoCraftMission.Cassini, session.Following);
        session.FollowFor(TwoCraftMission.Named("Separation"));
        Assert.Equal(TwoCraftMission.Huygens, session.Following);
        Assert.Equal(MissionState.Flying, session.StateAt(TwoCraftMission.Named("Separation").Utc));
        session.FollowFor(TwoCraftMission.Named("Landing"));
        Assert.Equal(TwoCraftMission.Huygens, session.Following);
        Assert.Equal(MissionState.Landed, session.StateAt(TwoCraftMission.Named("Landing").Utc));
        session.FollowFor(TwoCraftMission.Named("Enceladus"));
        Assert.Equal(TwoCraftMission.Cassini, session.Following);

        // Huygens' own event before the separation: it is carried then, so the view stays with Cassini.
        var early = new MissionEvent("Huygens checkout", "", new DateTime(2004, 9, 1, 0, 0, 0, DateTimeKind.Utc), "", TimeSpan.Zero, null, null) { CraftId = "huygens" };
        session.FollowFor(early);
        Assert.Equal(TwoCraftMission.Cassini, session.Following);

        session.Follow("huygens");
        session.FollowFor(TwoCraftMission.Named("Titan")); // CraftId null: the main craft
        Assert.Equal(TwoCraftMission.Cassini, session.Following);
        Assert.Throws<ArgumentException>(() => session.Follow("galileo"));

        // Another mission starts on its own craft, and leaving follows nothing.
        session.Follow("huygens");
        session.Start(Voyager1, () => throw new InvalidOperationException("captured again"));
        Assert.Equal(Voyager1.Main, session.Following);
        session.Leave();
        Assert.Null(session.Following);
        Assert.Equal(MissionState.None, session.StateAt(Voyager1.Events[1].Utc));
    }

    /// <summary>
    /// The slow window of an event of the other craft, entered by the clock either way: the view goes to that craft there. Not the followed craft's own
    /// events, not a window the clock was already in, not a craft that is carried then, and none for a mission with one craft.
    /// </summary>
    [Fact]
    public void TheWindowOfAnEventOfTheOtherCraftIsEnteredEitherWay()
    {
        var session = OnCassiniHuygens();
        var (enceladus, landing, separation) = (TwoCraftMission.Named("Enceladus"), TwoCraftMission.Named("Landing"), TwoCraftMission.Named("Separation"));
        DateTime Edge(MissionEvent e, int side) => e.Utc + side * e.SlowHalfWidth;
        session.Follow("huygens");
        Assert.Same(enceladus, session.WindowEntered(Edge(enceladus, -1) - Second, Edge(enceladus, -1)));
        Assert.Same(enceladus, session.WindowEntered(Edge(enceladus, 1) + Second, Edge(enceladus, 1))); // backwards
        Assert.Null(session.WindowEntered(Edge(enceladus, -1), Edge(enceladus, -1) + Second)); // already in it
        Assert.Null(session.WindowEntered(Edge(enceladus, -1) - 2 * Second, Edge(enceladus, -1) - Second)); // not yet
        Assert.Null(session.WindowEntered(Edge(landing, -1) - Second, Edge(landing, -1))); // its own

        session.Follow("cassini");
        Assert.Null(session.WindowEntered(Edge(enceladus, -1) - Second, Edge(enceladus, -1)));
        Assert.Same(landing, session.WindowEntered(Edge(landing, -1) - Second, Edge(landing, -1)));
        Assert.Null(session.WindowEntered(Edge(separation, -1) - Second, Edge(separation, -1))); // Huygens is still carried

        var voyager = On(Voyager1);
        Assert.Null(voyager.WindowEntered(Edge(Voyager1.Events[1], -1) - Second, Edge(Voyager1.Events[1], -1)));
    }

    /// <summary>
    /// An asteroid that the mission passes is shown within a day of its event, whichever it is: two made-up events of one mission. And also as long as the path is
    /// stored from it, as it is from Arrokoth for two weeks, so that the path is never "seen from" something that is not shown. Not a planet, not at another time, and
    /// none with no mission.
    /// </summary>
    [Fact]
    public void APassedAsteroidIsShownAroundItsEventAndWhileThePathIsSeenFromIt()
    {
        var newHorizons = MissionCatalog.All.Single(m => m.Id == "new-horizons");
        var arrokoth = newHorizons.Events.Single(e => e.Name == "Arrokoth").Utc;
        var day = TimeSpan.FromDays(1);
        var session = On(newHorizons);
        DateTime from = new(2018, 12, 25, 0, 0, 0, DateTimeKind.Utc), to = new(2019, 1, 7, 23, 58, 0, DateTimeKind.Utc); // the path is stored from Arrokoth, in TDB to the 8th
        foreach (var utc in new[] { from, arrokoth - day, arrokoth, arrokoth + day, to }) Assert.Equal(["20486958"], session.AsteroidsToShow(utc));
        foreach (var utc in new[] { from.AddMinutes(-2), to.AddMinutes(2), newHorizons.Events.Single(e => e.Name == "Pluto").Utc }) Assert.Empty(session.AsteroidsToShow(utc));

        MissionEvent Passing(string id, DateTime utc) => new("Passing", "", utc, "", TimeSpan.FromHours(3), null, id);
        DateTime gaspra = new(1991, 10, 29, 22, 37, 0, DateTimeKind.Utc), ida = new(1993, 8, 28, 16, 52, 0, DateTimeKind.Utc);
        session.Start(newHorizons with { Events = [Passing("20000951", gaspra), Passing("20000243", ida), Passing("399", ida)] }, () => throw new InvalidOperationException("captured again"));
        Assert.Equal(["20000951"], session.AsteroidsToShow(gaspra.AddHours(-20)));
        Assert.Equal(["20000243"], session.AsteroidsToShow(ida.AddHours(20)));
        Assert.Empty(session.AsteroidsToShow(gaspra - day - Second));
        Assert.Empty(session.AsteroidsToShow(gaspra + day + Second));
        Assert.Equal(["20486958"], session.AsteroidsToShow(arrokoth)); // without an event of its own
        session.Leave();
        Assert.Empty(session.AsteroidsToShow(ida));
    }

    public static IEnumerable<object[]> SeveralCraft => MissionCatalog.All.Where(m => m.Craft.Count > 1).Select(m => new object[] { m.Id });

    /// <summary>
    /// Played on Auto from start to end, as the app does it, the view stays at least two seconds with each craft. Vega 1's slow stretch for Venus opened three seconds before the balloon's event:
    /// the view set out toward Vega 1, turned to the balloon after four frames, and came back only when Venus was already passed.
    /// </summary>
    [Theory]
    [MemberData(nameof(SeveralCraft))]
    public void TheViewDoesNotHurryFromCraftToCraft(string id)
    {
        var m = MissionCatalog.All.Single(x => x.Id == id);
        var session = new MissionSession();
        session.Start(m, () => Looked("1 day/s"));
        var utc = m.Events[0].Utc;
        double played = 0, since = 0, quiet = 0;
        var last = session.Following;
        var hurried = new List<string>();
        while (utc < m.Events[^1].Utc && played < 3600)
        {
            var (from, rate) = (utc, MissionPace.At(m, session.Following!, utc).Rate);
            utc = utc.AddSeconds(rate / 30);
            played += 1 / 30.0;
            if ((MissionMessages.Reached(m, from, utc) ?? session.WindowEntered(from, utc)) is { } e) session.FollowFor(e);
            quiet = session.EventIndexAt(from) == session.EventIndexAt(utc) ? quiet + 1 / 30.0 : 0;
            if (quiet > 300 && session.Next(utc) is { } next)
            {
                // Years on the ground: "Next event", which goes to that event's craft at once.
                utc = next.Utc;
                session.FollowFor(next);
                (last, since, quiet) = (session.Following, played, 0);
                continue;
            }
            if (session.Following == last) continue;
            if (played - since < 2) hurried.Add($"{played - since:F2} s with {last!.Name}, then {session.Following!.Name} at {utc:u}");
            (last, since) = (session.Following, played);
        }
        Assert.True(utc >= m.Events[^1].Utc, $"only at {utc:u} after an hour");
        Assert.True(hurried.Count == 0, string.Join("; ", hurried));
    }
}
