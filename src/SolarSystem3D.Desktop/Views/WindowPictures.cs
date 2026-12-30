using Avalonia;
using Avalonia.Platform;
using Avalonia.Rendering.Composition;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Views;

/// <summary>The window has no connection to the graphics card at the moment. It gets one again by itself.</summary>
internal sealed class WindowLostException() : Exception("The window has lost its connection to the graphics card.");

/// <summary>The pictures that go back and forth between the graphics card's drawing and the window's, without a copy.</summary>
internal sealed class WindowPictures
{
    private const int Most = 4; // of one size

    private sealed class Picture(SharedPicture shared, ICompositionImportedGpuImage taken)
    {
        public SharedPicture Shared { get; } = shared;
        public ICompositionImportedGpuImage Taken { get; } = taken;
        /// <summary>Done when the window needs it no longer.</summary>
        public Task Shown = taken.ImportCompleted;
    }

    private readonly ICompositionGpuInterop _window;
    private readonly CompositionDrawingSurface _surface;
    private readonly CompositionSurfaceVisual _visual;
    private readonly List<Picture> _pictures = [];
    private readonly Dictionary<nint, ICompositionImportedGpuSemaphore> _events = []; // of the Mac

    private WindowPictures(Visual at, Compositor compositor, ICompositionGpuInterop window)
    {
        _window = window;
        _surface = compositor.CreateDrawingSurface();
        _visual = compositor.CreateSurfaceVisual();
        _visual.Surface = _surface;
        ElementComposition.SetElementChildVisual(at, _visual);
    }

    /// <summary>Null if this window cannot take pictures, for example because it is drawn by the processor.</summary>
    /// <exception cref="WindowLostException">Not now: ask again a little later.</exception>
    public static async Task<WindowPictures?> OpenAsync(Visual at)
    {
        if (ElementComposition.GetElementVisual(at)?.Compositor is not { } compositor) return null;
        string kind = OperatingSystem.IsMacOS() ? KnownPlatformGraphicsExternalImageHandleTypes.IOSurfaceRef : KnownPlatformGraphicsExternalImageHandleTypes.D3D11TextureNtHandle;
        if (await compositor.TryGetCompositionGpuInterop() is not { } window) return null;
        if (window.IsLost) throw new WindowLostException();
        return window.SupportedImageHandleTypes.Contains(kind) ? new(at, compositor, window) : null;
    }

    /// <summary>The number of the card that the window is drawn with, on Windows.</summary>
    public byte[]? CardNumber => _window.DeviceLuid;

    /// <summary>The window has lost its own connection to the card. All has to be opened anew.</summary>
    public bool IsLost => _window.IsLost || _pictures.Exists(p => p.Shown.IsFaulted);

    /// <summary>A picture of this size that nobody uses now, or null: then ask again at the next one.</summary>
    public SharedPicture? Free(GraphicsCard card, int width, int height)
    {
        for (int i = _pictures.Count - 1; i >= 0; i--)
            if ((_pictures[i].Shared.Width != width || _pictures[i].Shared.Height != height) && _pictures[i].Shown.IsCompleted) Drop(i);
        if (_pictures.Find(p => p.Shared.Width == width && p.Shared.Height == height && p.Shown.IsCompletedSuccessfully) is { } free) return free.Shared;
        if (_pictures.Count(p => p.Shared.Width == width && p.Shared.Height == height) < Most) _pictures.Add(Make(card, width, height));
        return null;
    }

    private Picture Make(GraphicsCard card, int width, int height)
    {
        bool mac = OperatingSystem.IsMacOS();
        var shared = SharedPicture.Make(card, width, height);
        return new(shared, _window.ImportImage(new PlatformHandle(shared.Handle, mac ? KnownPlatformGraphicsExternalImageHandleTypes.IOSurfaceRef : KnownPlatformGraphicsExternalImageHandleTypes.D3D11TextureNtHandle),
            new PlatformGraphicsExternalImageProperties
            {
                Width = width, Height = height, TopLeftOrigin = true, Format = mac ? PlatformGraphicsExternalImageFormat.B8G8R8A8UNorm : PlatformGraphicsExternalImageFormat.R8G8B8A8UNorm,
            }));
    }

    public void Show(SharedPicture shared, Size size)
    {
        var picture = _pictures.Find(p => p.Shared == shared)!;
        picture.Shown = OperatingSystem.IsMacOS()
            ? _surface.UpdateWithTimelineSemaphoresAsync(picture.Taken, Event(shared.Drawn.Event), shared.Drawn.Value, Event(shared.Seen.Event), shared.Seen.Value)
            : _surface.UpdateWithKeyedMutexAsync(picture.Taken, 0, 0);
        _visual.Size = new(size.Width, size.Height);
    }

    private ICompositionImportedGpuSemaphore Event(nint number)
    {
        if (_events.TryGetValue(number, out var known)) return known;
        Mac.Retain(number);
        return _events[number] = _window.ImportSemaphore(new PlatformHandle(number, KnownPlatformGraphicsExternalSemaphoreHandleTypes.MetalSharedEvent));
    }

    private Task Drop(int i)
    {
        var picture = _pictures[i];
        _pictures.RemoveAt(i);
        return LetGoAsync(picture);
    }

    private static async Task LetGoAsync(Picture picture)
    {
        try { await picture.Shown; } catch (Exception) { } // it was not shown: nothing to do about that now
        try { await picture.Taken.DisposeAsync(); } catch (Exception) { }
        picture.Shared.Dispose();
    }

    /// <summary>The card closes: gives back at once what belongs to it. The window keeps the last picture until the next one comes.</summary>
    public void LeaveCard()
    {
        List<Task> going = [];
        for (int i = _pictures.Count - 1; i >= 0; i--)
        {
            _pictures[i].Shared.LeaveCard();
            going.Add(Drop(i));
        }
        var events = _events.ToArray();
        _events.Clear();
        if (events.Length > 0) _ = LetGoOf(events, going);

        static async Task LetGoOf(KeyValuePair<nint, ICompositionImportedGpuSemaphore>[] events, List<Task> going)
        {
            await Task.WhenAll(going);
            foreach (var (number, taken) in events)
            {
                try { await taken.DisposeAsync(); } catch (Exception) { }
                Mac.Release(number);
            }
        }
    }

    /// <summary>After <see cref="LeaveCard"/>.</summary>
    public void Close(Visual at)
    {
        ElementComposition.SetElementChildVisual(at, null);
        _surface.Dispose();
    }
}
