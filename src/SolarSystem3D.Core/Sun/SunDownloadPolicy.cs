namespace SolarSystem3D.Core.Sun;

/// <summary>
/// Decides when a Sun picture may be requested: big enough, settled, one at a time, no repeats, no hammering after failures.
/// Not thread-safe: drive it from one thread (the UI thread).
/// </summary>
public sealed class SunDownloadPolicy
{
    public const double MinDiameterPx = 24;
    public static readonly TimeSpan Settle = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan Retry = TimeSpan.FromSeconds(60);
    /// <summary>A "no picture" answer for a key this recent may be only a lag in the archive, so it is retried like a failure.</summary>
    public static readonly TimeSpan RecentNoPicture = TimeSpan.FromDays(2);
    /// <summary>While the archive is behind, a newer picture is looked for after this time.</summary>
    public static readonly TimeSpan RetryLate = TimeSpan.FromHours(1);

    private DateTime? _lastKey;
    private DateTime _keyChangedAt;
    private bool _inFlight;
    private DateTime? _shown;
    private DateTime? _lateAt; // the picture shown is the newest of an archive that is behind, looked for then
    private DateTime? _offlineAt;
    private readonly HashSet<DateTime> _noPicture = new();
    private readonly Dictionary<DateTime, DateTime> _failed = new();

    /// <summary>The request time to start now, or null.</summary>
    public DateTime? NextRequest(double sunDiameterPx, DateTime clockUtc, DateTime nowUtc)
    {
        var key = SunPictureSources.RequestTime(clockUtc, nowUtc);
        if (_lastKey != key) { _lastKey = key; _keyChangedAt = nowUtc; }
        if (sunDiameterPx < MinDiameterPx) return null;
        if (SunPictureSources.For(clockUtc, nowUtc) == SunSource.None) return null;
        if (_inFlight) return null;
        if (nowUtc - _keyChangedAt < Settle) return null;
        if (_offlineAt is { } off && nowUtc - off < Retry) return null;
        if (_shown == key && !(_lateAt is { } late && nowUtc - late >= RetryLate) || _noPicture.Contains(key)) return null;
        if (_failed.TryGetValue(key, out var when) && nowUtc - when < Retry) return null;
        return key;
    }

    /// <summary>True when <paramref name="key"/> is still the request time of the latest clock seen; the App checks this before showing a result.</summary>
    public bool IsCurrent(DateTime key) => _lastKey == key;

    public void Started(DateTime key) => _inFlight = true;

    /// <summary>
    /// The App stopped showing the picture for <paramref name="key"/> (the clock moved more than a day away), so it may be asked
    /// for again when the clock comes back to that hour (the disk cache then answers at once).
    /// </summary>
    public void Hidden(DateTime key)
    {
        if (_shown == key) _shown = null;
    }

    /// <param name="isLate">The archive is behind, and its newest picture is shown (<see cref="SunPictureResult.IsLate"/>).</param>
    public void Finished(DateTime key, SunPictureStatus status, DateTime nowUtc, bool isLate = false)
    {
        _inFlight = false;
        switch (status)
        {
            case SunPictureStatus.Picture:
                _failed.Remove(key);
                if (key == _lastKey) (_shown, _lateAt) = (key, isLate ? nowUtc : null);
                break;
            case SunPictureStatus.NoPictureForDate:
                if (nowUtc - key <= RecentNoPicture) _failed[key] = nowUtc; else _noPicture.Add(key);
                break;
            case SunPictureStatus.Offline:
                _offlineAt = nowUtc; _failed[key] = nowUtc; break;
            case SunPictureStatus.Failed: _failed[key] = nowUtc; break;
        }
    }
}
