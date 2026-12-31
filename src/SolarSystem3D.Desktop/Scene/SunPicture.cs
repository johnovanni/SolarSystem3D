using System.Collections.Concurrent;
using System.Diagnostics;
using Avalonia.Media.Imaging;
using AstroCore.Astronomy;
using AstroCore.Orbits;
using SolarSystem3D.Core.Sun;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Scene;

/// <summary>
/// The Sun's picture for the date on the clock. <see cref="SunDownloadPolicy"/> says when to ask, <see cref="SunPictureService"/> gets it, and it is made into a map on another thread. The rules are
/// those of the app for Windows. A picture stays while it was taken within a day of the clock, also while that of the next hour comes. One that comes too late is not shown, but what became of it
/// counts, so that nothing is asked for again and again without a network. While the archive is behind, its newest picture is shown, some days old: it lies on the Sun's own longitudes, so its spots
/// have gone on with the Sun. Only the thread of the pictures calls it.
/// </summary>
internal sealed class SunPicture
{
    private readonly SunPictureService? _service;
    private readonly Func<DateTime> _now;
    private readonly Rgb _color;
    private readonly SunDownloadPolicy _policy = new();
    private readonly Dictionary<DateTime, SunPictureStatus> _outcomes = [];
    private readonly ConcurrentQueue<Action> _done = new();
    private DateTime? _coming;
    private (SunPictureInfo Info, DateTime Key, bool IsLate, bool IsCut)? _shown;
    private SunPictureInfo? _newest; // of an archive so far behind that its newest picture is not shown
    private bool _offline;
    private DateTime _clock;
    private double _pixels;

    /// <param name="service">Null for no pictures: the plain Sun only.</param>
    /// <param name="now">The time on the wall, in UTC.</param>
    public SunPicture(SunPictureService? service, Func<DateTime> now, Rgb? color = null) => (_service, _now, _color) = (service, now, color ?? new(255, 216, 77));

    /// <summary>The map that belongs on the Sun now, or null for the plain Sun.</summary>
    public MapPicture? Picture { get; private set; }
    /// <summary>What to say about the picture, or null while one is coming.</summary>
    public string? Status { get; private set; }
    /// <summary>Whose the picture is, or "" when none is shown.</summary>
    public string Credit { get; private set; } = "";

    /// <summary>None is coming, and none is still due for the date of the clock; one that waits for the clock to settle is due.</summary>
    public bool IsIdle => _coming is null && (!Due(_now()) || _offline || _outcomes.TryGetValue(SunPictureSources.RequestTime(_clock, _now()), out var o) && o != SunPictureStatus.Picture);

    /// <summary>For each picture of the app.</summary>
    /// <param name="pixels">How wide the Sun is seen, or 0 if it is out of view.</param>
    public void Update(double pixels, DateTime clockUtc)
    {
        (_pixels, _clock) = (pixels, clockUtc);
        while (_done.TryDequeue(out var next)) next();
        if (_shown is { } shown && !IsUsable(shown.Info, shown.IsLate))
        {
            _policy.Hidden(shown.Key); // so that it is asked for again when the clock comes back
            (_shown, Picture) = (null, null);
        }
        if (_service is not null && _policy.NextRequest(pixels, clockUtc, _now()) is { } key) Ask(key);
        Tell();
    }

    /// <summary>Whether Mercury or Venus is in a picture from that time (<see cref="SunTransits"/>). The app draws the planet itself.</summary>
    public Func<DateTime, bool> ShowsPlanet { get; set; } = _ => false;

    private bool IsUsable(SunPictureInfo info, bool isLate) => !ShowsPlanet(info.TakenUtc) && (SunPictureSources.IsUsable(_clock, info.TakenUtc) || isLate && SunPictureSources.IsUsableLate(_clock, info.TakenUtc));

    /// <summary>A picture is wanted for the date of the clock, and has not been tried or may be tried again.</summary>
    private bool Due(DateTime now)
    {
        if (_service is null || _pixels < SunDownloadPolicy.MinDiameterPx || SunPictureSources.For(_clock, now) == SunSource.None) return false;
        var key = SunPictureSources.RequestTime(_clock, now);
        if (_shown?.Key == key) return false;
        return !_outcomes.TryGetValue(key, out var o) || o != SunPictureStatus.NoPictureForDate || now - key <= SunDownloadPolicy.RecentNoPicture;
    }

    // ------------------------------------------------------------------ a picture on its way

    private void Ask(DateTime key)
    {
        _policy.Started(key);
        _coming = key;
        Task.Run(async () =>
        {
            SunPictureResult result;
            try { result = await _service!.GetAsync(key, CancellationToken.None); }
            catch (Exception x)
            {
                Debug.WriteLine($"The Sun's picture for {key:u}: {x}");
                result = new(SunPictureStatus.Failed, null, null);
            }
            _done.Enqueue(() => Came(key, result));
        });
    }

    private void Came(DateTime key, SunPictureResult result)
    {
        bool isLate = result.IsLate;
        _newest = isLate && result.Status == SunPictureStatus.NoPictureForDate ? result.Info : null;
        if (result is not { Status: SunPictureStatus.Picture, Info: { } info, Png: { } png }) { Finish(key, result.Status == SunPictureStatus.Picture ? SunPictureStatus.Failed : result.Status); return; }
        if (!_policy.IsCurrent(key)) { Finish(key, SunPictureStatus.Picture); return; } // the clock has gone on: it is on the disk for another time
        if (!IsUsable(info, isLate)) { Finish(key, SunPictureStatus.NoPictureForDate); return; }
        Task.Run(() =>
        {
            MapPicture? map = null;
            bool isCut = false;
            try { (map, isCut) = Build(png, info, _color); }
            catch (Exception x) { Debug.WriteLine($"The Sun's picture for {key:u} could not be used: {x}"); }
            _done.Enqueue(() =>
            {
                Finish(key, map is null ? SunPictureStatus.Failed : SunPictureStatus.Picture, isLate);
                if (map is null) return;
                if (_policy.IsCurrent(key) && IsUsable(info, isLate)) (_shown, Picture) = ((info, key, isLate, isCut), map);
                else _policy.Hidden(key);
            });
        });
    }

    private void Finish(DateTime key, SunPictureStatus status, bool isLate = false)
    {
        _coming = null;
        _policy.Finished(key, status, _now(), isLate);
        _outcomes[key] = status;
        _offline = status == SunPictureStatus.Offline;
    }

    private void Tell()
    {
        var now = _now();
        var source = SunPictureSources.For(_clock, now);
        Credit = _shown is { } shown ? SunCaption.Credit(shown.Info.Source != SunSource.None ? shown.Info.Source : source) : "";
        SunPictureStatus? status =
            _shown is not null ? SunPictureStatus.Picture :
            source == SunSource.None ? SunPictureStatus.NoPictureForDate :
            _service is null ? SunPictureStatus.Failed :
            _coming is not null ? null :
            _outcomes.TryGetValue(SunPictureSources.RequestTime(_clock, now), out var o) && o != SunPictureStatus.Picture ? o :
            _offline ? SunPictureStatus.Offline : null;
        Status = status is { } s ? SunCaption.Status(s, source, _clock, _shown?.Info ?? _newest, _shown?.IsLate ?? _newest is not null, _shown?.IsCut ?? false) : null;
    }

    // ------------------------------------------------------------------ the map

    /// <summary>Takes the darker edge out of a picture, lays it on the Sun's own longitudes and latitudes as Earth saw it then, and gives it the Sun's color. A part that never came is plain Sun.</summary>
    private static (MapPicture Map, bool IsCut) Build(byte[] png, SunPictureInfo info, Rgb color)
    {
        using var bitmap = new Bitmap(new MemoryStream(png, writable: false));
        var (w, h) = (bitmap.PixelSize.Width, bitmap.PixelSize.Height);
        var pixels = GlobeMaps.PixelsOf(bitmap);
        var gray = new byte[w * h];
        for (int k = 0; k < gray.Length; k++) gray[k] = pixels[4 * k + 2];
        double x = (w - 1) / 2.0, y = (h - 1) / 2.0, radius = info.RadiusPx(SunPictureService.ImageScale); // the picture was asked for with the Sun in its middle
        var gaps = SunGaps.Find(gray, w, h, x, y, radius);
        var flat = SunFlattening.Flatten(gray, w, h, x, y, radius, gaps);
        if (gaps is not null) SunGaps.Fade(flat, gaps, w, h, radius * Math.Sin(SunMapBuilder.BlendDeg * Math.PI / 180));
        var (b0, l0) = SunDisk.EarthView(info.TakenUtc, EarthMoonSystem.Earth.PositionAt(AstroTime.ToJulianDayTT(info.TakenUtc)));
        var map = SunMapBuilder.Build(flat, w, h, x, y, radius, b0, l0);
        var made = new byte[4 * map.Length];
        for (int k = 0; k < map.Length; k++)
        {
            double v = map[k];
            byte Tint(byte channel) => (byte)Math.Round(Math.Clamp(v * channel, 0, 255));
            (made[4 * k], made[4 * k + 1], made[4 * k + 2], made[4 * k + 3]) = (Tint(color.B), Tint(color.G), Tint(color.R), 255);
        }
        return (MapPicture.FromBgra(made, SunMapBuilder.MapWidth, SunMapBuilder.MapWidth / 2), gaps is not null);
    }
}
