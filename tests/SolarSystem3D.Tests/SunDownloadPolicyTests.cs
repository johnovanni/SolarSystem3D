using SolarSystem3D.Core.Sun;

namespace SolarSystem3D.Tests;

public class SunDownloadPolicyTests
{
    private static readonly DateTime T0 = new(2024, 5, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Key = T0;

    [Fact]
    public void Policy_TooSmall_Null()
    {
        var p = new SunDownloadPolicy();
        p.NextRequest(23, T0, T0);
        Assert.Null(p.NextRequest(23, T0, T0.AddSeconds(5)));
        Assert.Equal(Key, p.NextRequest(24, T0, T0.AddSeconds(5)));
    }

    [Fact]
    public void Policy_WaitsOneSecondOnNewKey()
    {
        var p = new SunDownloadPolicy();
        Assert.Null(p.NextRequest(100, T0, T0));
        Assert.Null(p.NextRequest(100, T0, T0.AddSeconds(0.9)));
        Assert.Equal(Key, p.NextRequest(100, T0, T0.AddSeconds(1.0)));
    }

    [Fact]
    public void Policy_InFlight_Null()
    {
        var p = new SunDownloadPolicy();
        p.NextRequest(100, T0, T0);
        Assert.Equal(Key, p.NextRequest(100, T0, T0.AddSeconds(1)));
        p.Started(Key);
        Assert.Null(p.NextRequest(100, T0, T0.AddSeconds(2)));
    }

    [Fact]
    public void Policy_StaleRequestFinishingOffline_PausesTheNewKey()
    {
        // Ruling R15: a request the clock has left runs to completion, and its real outcome is reported. An Offline result then
        // pauses every key for a minute, so stepping through dates while offline cannot start a new request each second.
        var p = new SunDownloadPolicy();
        var keyB = Key.AddDays(1);
        p.NextRequest(100, T0, Later);
        Assert.Equal(Key, p.NextRequest(100, T0, Later.AddSeconds(1)));
        p.Started(Key);
        Assert.Null(p.NextRequest(100, keyB, Later.AddSeconds(1.5)));   // the clock moved on: one at a time, so B waits
        Assert.Null(p.NextRequest(100, keyB, Later.AddSeconds(2.9)));
        p.Finished(Key, SunPictureStatus.Offline, Later.AddSeconds(3));  // the stale request's real outcome
        Assert.False(p.IsCurrent(Key));
        Assert.Null(p.NextRequest(100, keyB, Later.AddSeconds(4)));
        Assert.Null(p.NextRequest(100, keyB, Later.AddSeconds(62.9)));
        Assert.Equal(keyB, p.NextRequest(100, keyB, Later.AddSeconds(63)));
    }

    [Fact]
    public void Policy_AfterPicture_SameKeyNull()
    {
        var p = new SunDownloadPolicy();
        p.NextRequest(100, T0, T0);
        p.Started(Key);
        p.Finished(Key, SunPictureStatus.Picture, T0.AddSeconds(3));
        Assert.Null(p.NextRequest(100, T0, T0.AddSeconds(4)));
        Assert.Null(p.NextRequest(100, T0, T0.AddMinutes(10)));
    }

    /// <summary>
    /// Review finding (Task 8): picture A shown, the clock goes to a date with no picture source (A is dropped as unusable), then back
    /// to A with the view still. After <see cref="SunDownloadPolicy.Hidden"/> A is asked for again; without it, never.
    /// </summary>
    [Fact]
    public void Policy_HiddenPicture_IsAskedForAgainWhenTheClockReturns()
    {
        var before1996 = new DateTime(1990, 3, 1, 0, 0, 0, DateTimeKind.Utc);
        foreach (bool hide in new[] { true, false })
        {
            var p = new SunDownloadPolicy();
            p.NextRequest(100, T0, Later);
            Assert.Equal(Key, p.NextRequest(100, T0, Later.AddSeconds(1)));
            p.Started(Key);
            p.Finished(Key, SunPictureStatus.Picture, Later.AddSeconds(2));
            Assert.Null(p.NextRequest(100, before1996, Later.AddSeconds(3))); // no source before 1996
            if (hide) p.Hidden(Key);
            Assert.Null(p.NextRequest(100, T0, Later.AddSeconds(5)));        // back to A: settling
            var again = p.NextRequest(100, T0, Later.AddSeconds(6.5));
            if (hide) Assert.Equal(Key, again); else Assert.Null(again);
        }
    }

    [Fact]
    public void Policy_Hidden_OtherKeyChangesNothing()
    {
        var p = new SunDownloadPolicy();
        p.NextRequest(100, T0, Later);
        p.NextRequest(100, T0, Later.AddSeconds(1));
        p.Started(Key);
        p.Finished(Key, SunPictureStatus.Picture, Later.AddSeconds(2));
        p.Hidden(Key.AddHours(5));
        Assert.Null(p.NextRequest(100, T0, Later.AddSeconds(10)));
    }

    [Fact]
    public void Policy_AfterNoPicture_SameKeyNull()
    {
        var p = new SunDownloadPolicy();
        p.NextRequest(100, T0, Later);
        p.Started(Key);
        p.Finished(Key, SunPictureStatus.NoPictureForDate, Later.AddSeconds(3));
        Assert.Null(p.NextRequest(100, T0, Later.AddMinutes(10)));
    }

    [Theory]
    [InlineData(SunPictureStatus.Failed)]
    [InlineData(SunPictureStatus.Offline)]
    public void Policy_AfterFailure_RetriesAfter60s(SunPictureStatus status)
    {
        var p = new SunDownloadPolicy();
        p.NextRequest(100, T0, T0);
        p.Started(Key);
        var fin = T0.AddSeconds(5);
        p.Finished(Key, status, fin);
        Assert.Null(p.NextRequest(100, T0, fin.AddSeconds(59)));
        Assert.Equal(Key, p.NextRequest(100, T0, fin.AddSeconds(60)));
    }

    [Fact]
    public void Policy_TimeLapse_NeverRequestsUntilClockStops()
    {
        var p = new SunDownloadPolicy();
        var now = Later;
        for (int i = 0; i < 100; i++)
        {
            Assert.Null(p.NextRequest(100, T0.AddHours(i), now));
            now = now.AddMilliseconds(100);
        }
        var stopped = T0.AddHours(99);
        Assert.Null(p.NextRequest(100, stopped, now.AddSeconds(0.5)));
        Assert.Equal(stopped, p.NextRequest(100, stopped, now.AddSeconds(1.0)));
    }

    [Fact]
    public void Policy_RealTimeClock_RequestsEachHourNeverTheFuture()
    {
        var p = new SunDownloadPolicy();
        var start = Later;
        var keys = new List<DateTime>();
        DateTime? pendingKey = null; DateTime finishAt = default;
        for (int s = 0; s <= 7200; s++)
        {
            var now = start.AddSeconds(s);
            if (pendingKey is { } pk && now >= finishAt) { p.Finished(pk, SunPictureStatus.Picture, now); pendingKey = null; }
            if (p.NextRequest(100, now, now) is { } k)
            {
                Assert.True(k <= now, $"future key {k:HH:mm} at {now:HH:mm:ss}");
                keys.Add(k); p.Started(k); pendingKey = k; finishAt = now.AddSeconds(2);
            }
        }
        Assert.Contains(Later, keys);
        Assert.Contains(Later.AddHours(1), keys);
        Assert.Equal(keys.Count, keys.Distinct().Count());
    }

    [Fact]
    public void Policy_RecentNoPicture_RetriesAfter60s_OldIsFinal()
    {
        var p = new SunDownloadPolicy();
        var now = Later; var recent = Later.AddHours(-1);
        p.NextRequest(100, recent, now);
        Assert.Equal(recent, p.NextRequest(100, recent, now.AddSeconds(1)));
        p.Started(recent);
        p.Finished(recent, SunPictureStatus.NoPictureForDate, now.AddSeconds(2));
        Assert.Null(p.NextRequest(100, recent, now.AddSeconds(61)));
        Assert.Equal(recent, p.NextRequest(100, recent, now.AddSeconds(62)));

        var q = new SunDownloadPolicy();
        var old = Later.AddDays(-5);
        q.NextRequest(100, old, now);
        q.Started(old);
        q.Finished(old, SunPictureStatus.NoPictureForDate, now);
        Assert.Null(q.NextRequest(100, old, now.AddMinutes(10)));
    }

    [Fact]
    public void Policy_Offline_BlocksEveryKeyFor60s()
    {
        var p = new SunDownloadPolicy();
        var now = Later;
        p.NextRequest(100, T0, now);
        p.Started(T0.AddHours(0));
        p.Finished(T0, SunPictureStatus.Offline, now.AddSeconds(2));
        var other = T0.AddDays(3);
        p.NextRequest(100, other, now.AddSeconds(3));
        Assert.Null(p.NextRequest(100, other, now.AddSeconds(30)));
        Assert.Equal(other, p.NextRequest(100, other, now.AddSeconds(62)));
    }

    [Fact]
    public void Policy_NoSourceForClock_NullAndStaleResultNotShown()
    {
        var p = new SunDownloadPolicy();
        Assert.Null(p.NextRequest(100, Later.AddDays(2), Later));
        Assert.Null(p.NextRequest(100, Later.AddDays(2), Later.AddSeconds(5)));
        var p2 = new SunDownloadPolicy();
        p2.NextRequest(100, T0, Later);
        p2.Started(T0);
        p2.NextRequest(100, T0.AddHours(5), Later.AddSeconds(1));   // key changed while in flight
        Assert.False(p2.IsCurrent(T0));
        p2.Finished(T0, SunPictureStatus.Picture, Later.AddSeconds(2));
        p2.NextRequest(100, T0, Later.AddSeconds(3));
        Assert.Equal(T0, p2.NextRequest(100, T0, Later.AddSeconds(5)));   // the stale result was not marked as shown
    }

    /// <summary>While the archive is behind, its newest picture is looked for again each hour, also with a clock that stands still.</summary>
    [Fact]
    public void Policy_ALatePictureIsLookedForAgainAnHourLater()
    {
        foreach (bool isLate in new[] { true, false })
        {
            var p = new SunDownloadPolicy();
            p.NextRequest(100, T0, Later);
            var key = p.NextRequest(100, T0, Later.AddSeconds(2))!.Value;
            p.Started(key);
            p.Finished(key, SunPictureStatus.Picture, Later.AddSeconds(3), isLate);
            Assert.Null(p.NextRequest(100, T0, Later.AddMinutes(59)));
            Assert.Equal(isLate ? key : null, p.NextRequest(100, T0, Later.AddMinutes(61)));
        }
    }
}
