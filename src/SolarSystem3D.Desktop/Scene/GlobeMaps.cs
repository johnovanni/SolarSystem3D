using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Scene;

/// <summary>
/// The maps of the globes, and of the small worlds that have one: reads them on another thread when a globe is large enough to show one (<see cref="MapLoadPolicy"/>), and gives them to the card. Only the thread of the pictures calls it.
/// The large ones take 43 MB each on the card. So there are only so many of them, and the one that has not been seen for the longest time becomes a small one again.
/// </summary>
internal sealed class GlobeMaps
{
    public const int FullWidth = 4096, MostLarge = 8;

    private sealed class Entry(GlobeSpec spec)
    {
        public GlobeSpec Spec { get; } = spec;
        public int Number { get; } = NumberOf(spec);
        public MapLoadPolicy Policy = new();
        public MapPicture? Small;
        public BlackAreas? Black;
        public bool BlackShows, IsLarge;
        public long Seen;
    }

    private readonly Layers _layers;
    private readonly Func<string, int, MapPicture> _read;
    private readonly Dictionary<GlobeSpec, Entry> _entries = new(ReferenceEqualityComparer.Instance);
    private readonly ConcurrentQueue<(Entry Entry, MapLoadPolicy For, int Width, MapPicture? Map, BlackAreas? Black)> _done = new();
    private readonly SemaphoreSlim _two = new(2); // each needs 75 MB while it is read
    private int _running, _cards;
    private long _pictures;

    /// <param name="read">Reads a map in a width. It is called on another thread.</param>
    public GlobeMaps(Layers layers, Func<string, int, MapPicture> read) => (_layers, _read) = (layers, read);

    /// <summary>The number of a globe's map in the <see cref="Layers"/>.</summary>
    public static int NumberOf(GlobeSpec spec)
    {
        for (int k = 0; k < GlobeCatalog.All.Count; k++) if (ReferenceEquals(GlobeCatalog.All[k], spec)) return k;
        for (int k = 0; k < SmallWorlds.Maps.Count; k++) if (ReferenceEquals(SmallWorlds.Maps[k], spec)) return GlobeCatalog.All.Count + k;
        throw new ArgumentException($"{spec.Name} is not in the catalog.");
    }

    /// <summary>No map is being read or on its way to the card.</summary>
    public bool IsIdle => _running == 0 && !_layers.MapsAreComing;

    /// <summary>Before the globes of a picture are gone through.</summary>
    public void Begin()
    {
        _pictures++;
        if (_layers.Cards != _cards) // a new card has no maps
        {
            _cards = _layers.Cards;
            foreach (var e in _entries.Values.Where(e => e.Policy.CurrentState != MapLoadPolicy.State.Failed || e.Small is not null)) BeSmall(e);
        }
        while (_done.TryDequeue(out var done))
        {
            _running--;
            var (e, policy, width, map, black) = done;
            e.Black ??= black;
            if (policy != e.Policy) continue; // it was for a card that is gone
            if (map is null) { policy.Failed(); continue; }
            e.Small ??= map.Smaller(GlobeThresholds.PreviewWidth);
            e.IsLarge = width > GlobeThresholds.PreviewWidth;
            policy.Completed(width);
            _layers.SetMap(e.Number, map);
            if (e.IsLarge && _entries.Values.Count(x => x.IsLarge) > MostLarge && _entries.Values.Where(x => x.IsLarge && x != e).MinBy(x => x.Seen) is { } oldest) BeSmall(oldest);
        }
    }

    private void BeSmall(Entry e)
    {
        (e.Policy, e.IsLarge) = (new(), false);
        if (e.Small is null || !_layers.SetMap(e.Number, e.Small)) return;
        e.Policy.Completed(GlobeThresholds.PreviewWidth);
    }

    /// <summary>A globe is in view, so many dots wide.</summary>
    public void Want(GlobeSpec spec, double dots)
    {
        if (spec.MapFile is not { } file || !_layers.IsOpen) return;
        if (!_entries.TryGetValue(spec, out var e)) _entries[spec] = e = new(spec);
        e.Seen = _pictures;
        if (dots >= GlobeThresholds.FullResPx && !e.IsLarge && !HasRoom()) dots = GlobeThresholds.FullResPx - 1;
        if (e.Policy.NextRequest(dots, FullWidth) is not { } width) return;
        _running++;
        var policy = e.Policy;
        bool findBlack = spec.HasBlackAreas && e.Black is null;
        Task.Run(async () =>
        {
            MapPicture? map = null;
            BlackAreas? black = null;
            await _two.WaitAsync();
            try
            {
                var read = _read(file, width);
                if (findBlack)
                {
                    // In a small picture of Ceres' map the thin black strips are averaged away: 5 parts in 100 of what is seen from the south are black then, and 13 in the full one.
                    var whole = width < FullWidth && SmallWorlds.MapsById.ContainsKey(spec.BodyId) ? _read(file, FullWidth) : read;
                    black = new(whole.Levels[0], whole.Width, whole.Height, spec.FilledNorthOf, spec.PlainColor);
                }
                map = read;
            }
            catch (Exception x) { Debug.WriteLine($"The map {file} ({width}) could not be read: {x}"); } // the globe stays as it is
            finally { _two.Release(); }
            _done.Enqueue((e, policy, width, map, black));
        });
    }

    /// <summary>There are fewer large maps than there may be, or one of them is out of view. With "Body size" very large, more globes can be large at once than there is room for.</summary>
    private bool HasRoom()
    {
        int large = 0;
        foreach (var x in _entries.Values)
        {
            if (x.IsLarge && x.Seen < _pictures - 1) return true;
            if (x.IsLarge || x.Policy.CurrentState == MapLoadPolicy.State.Loading) large++;
        }
        return large < MostLarge;
    }

    /// <summary>A clear part of what is seen of a globe has no picture in its map.</summary>
    /// <param name="eye">From its middle, in its own turning axes, in radii of its equator.</param>
    public bool ShowsBlackAreas(GlobeSpec spec, Vector3d eye)
    {
        if (!_entries.TryGetValue(spec, out var e) || e.Black is not { } black || _layers.MapWidth(e.Number) == 0) return false;
        return e.BlackShows = black.PartOfDisk(eye, spec.PolarRatio) >= (e.BlackShows ? BlackAreas.NoteUntil : BlackAreas.NoteFrom);
    }

    // ------------------------------------------------------------------ files

    /// <summary>Reads one of the app's maps.</summary>
    public static MapPicture Read(string file, int width)
    {
        using var stream = AssetLoader.Open(new Uri($"avares://SolarSystem3D.Desktop/Assets/Maps/{file}"));
        using var read = width < FullWidth ? Bitmap.DecodeToWidth(stream, width) : new Bitmap(stream);
        // A file with shades of gray only, as those of Vesta and Ceres, stays in a form that cannot be copied. Another picture of the same size, made from it, has the usual one.
        using var usual = read.Format is null ? read.CreateScaledBitmap(read.PixelSize) : null;
        var bitmap = usual ?? read;
        return MapPicture.FromBgra(PixelsOf(bitmap), bitmap.PixelSize.Width, bitmap.PixelSize.Height);
    }

    /// <summary>The dots of a picture: blue, green, red and opacity.</summary>
    public static byte[] PixelsOf(Bitmap bitmap)
    {
        var (width, height) = (bitmap.PixelSize.Width, bitmap.PixelSize.Height);
        var pixels = new byte[4 * width * height];
        var pin = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        try { bitmap.CopyPixels(new PixelRect(bitmap.PixelSize), pin.AddrOfPinnedObject(), pixels.Length, 4 * width); }
        finally { pin.Free(); }
        if (bitmap.Format == PixelFormat.Rgba8888) for (int k = 0; k < pixels.Length; k += 4) (pixels[k], pixels[k + 2]) = (pixels[k + 2], pixels[k]);
        else if (bitmap.Format != PixelFormat.Bgra8888) throw new NotSupportedException($"The picture has the format {bitmap.Format}.");
        return pixels;
    }
}
