using SolarSystem3D.App.Simulation;

namespace SolarSystem3D.App.Tests;

public class MissionClockTests
{
    private static readonly DateTime Start = new(1980, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly TimeRate Hour = TimeRate.All.Single(r => r.SecondsPerSecond == 3600), Day = TimeRate.All.Single(r => r.SecondsPerSecond == 86400);

    private static SimulationClock Running() => new() { Utc = Start, Rate = Hour, IsRunning = true };

    [Fact]
    public void WithoutAutoTheChosenSpeedCounts()
    {
        var clock = Running();
        Assert.Null(clock.AutoSecondsPerSecond);
        clock.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal(Start.AddHours(2), clock.Utc);
        clock.IsReversed = true;
        clock.Advance(TimeSpan.FromSeconds(3));
        Assert.Equal(Start.AddHours(-1), clock.Utc);
    }

    [Fact]
    public void AutoCountsInsteadForwardsAndBackwards()
    {
        var clock = Running();
        clock.AutoSecondsPerSecond = 60;
        clock.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal(Start.AddMinutes(2), clock.Utc);
        clock.IsReversed = true;
        clock.Advance(TimeSpan.FromSeconds(3));
        Assert.Equal(Start.AddMinutes(-1), clock.Utc);
        Assert.Equal(Hour, clock.Rate); // remembered
    }

    [Fact]
    public void AutoDoesNotMoveAPausedClock()
    {
        var clock = Running();
        (clock.IsRunning, clock.AutoSecondsPerSecond) = (false, 60);
        clock.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal(Start, clock.Utc);
    }

    [Fact]
    public void ChoosingASpeedClearsAuto()
    {
        var clock = Running();
        clock.AutoSecondsPerSecond = 60;
        clock.Rate = Day;
        Assert.Null(clock.AutoSecondsPerSecond);
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(Start.AddDays(1), clock.Utc);
    }

    [Fact]
    public void ItPausesExactlyAtPauseAtRunningForwards()
    {
        var clock = Running();
        clock.PauseAt = Start.AddHours(1.5);
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.True(clock.IsRunning);
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal((Start.AddHours(1.5), false), (clock.Utc, clock.IsRunning));

        // It can be started again from there, and it does not stop on the way back.
        clock.IsRunning = true;
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal((Start.AddHours(2.5), true), (clock.Utc, clock.IsRunning));
        clock.IsReversed = true;
        clock.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal((Start.AddHours(0.5), true), (clock.Utc, clock.IsRunning));
    }

    [Fact]
    public void SettingTheDateByHandIgnoresPauseAt()
    {
        var clock = Running();
        clock.PauseAt = Start.AddHours(1);
        clock.Utc = Start.AddYears(5);
        Assert.Equal((Start.AddYears(5), true), (clock.Utc, clock.IsRunning));
    }
}
