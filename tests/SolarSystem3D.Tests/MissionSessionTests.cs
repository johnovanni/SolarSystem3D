using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.Tests;

public class MissionSessionTests
{
    private static readonly Mission Voyager1 = MissionCatalog.All[0], Voyager2 = MissionCatalog.All[1];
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
        var m = MissionCatalog.All[mission];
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
        var events = MissionCatalog.All[mission].Events;
        var session = On(MissionCatalog.All[mission]);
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
        var m = MissionCatalog.All[mission];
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
        var m = MissionCatalog.All[mission];
        var session = On(m);
        var visited = new List<MissionEvent>();
        var utc = new DateTime(2040, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        for (int press = 0; press < m.Events.Count; press++)
        {
            var e = session.Previous(utc);
            Assert.NotNull(e);
            visited.Add(e);
            utc = e.Utc;
            for (double s = 0; s < secondsBetween; s += 0.01) utc = utc.AddSeconds(0.01 * MissionPace.At(m, utc).Rate);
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
}
