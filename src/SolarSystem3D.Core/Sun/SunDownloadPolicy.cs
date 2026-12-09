namespace SolarSystem3D.Core.Sun;

/// <summary>Decides when a Sun picture may be requested: big enough, settled, one at a time, no repeats, no hammering after failures.</summary>
public sealed class SunDownloadPolicy
{
    public const double MinDiameterPx = 24;
    public static readonly TimeSpan Settle = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan Retry = TimeSpan.FromSeconds(60);

    private DateTime? _lastKey;
    private DateTime _keyChangedAt;
    private bool _inFlight;
    private DateTime? _shown;
    private readonly HashSet<DateTime> _noPicture = new();
    private readonly Dictionary<DateTime, DateTime> _failed = new();

    /// <summary>The request time to start now, or null.</summary>
    public DateTime? NextRequest(double sunDiameterPx, DateTime clockUtc, DateTime nowUtc)
    {
        var key = SunPictureSources.RequestTime(clockUtc);
        if (_lastKey != key) { _lastKey = key; _keyChangedAt = nowUtc; }
        if (sunDiameterPx < MinDiameterPx) return null;
        if (_inFlight) return null;
        if (nowUtc - _keyChangedAt < Settle) return null;
        if (_shown == key || _noPicture.Contains(key)) return null;
        if (_failed.TryGetValue(key, out var when) && nowUtc - when < Retry) return null;
        return key;
    }

    public void Started(DateTime key) => _inFlight = true;

    public void Finished(DateTime key, SunPictureStatus status, DateTime nowUtc)
    {
        _inFlight = false;
        switch (status)
        {
            case SunPictureStatus.Picture: _shown = key; _failed.Remove(key); break;
            case SunPictureStatus.NoPictureForDate: _noPicture.Add(key); break;
            case SunPictureStatus.Offline:
            case SunPictureStatus.Failed: _failed[key] = nowUtc; break;
        }
    }
}
