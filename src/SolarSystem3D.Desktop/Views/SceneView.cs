using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Rendering.Composition;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Views;

/// <summary>
/// The part of the window that the graphics card draws, one picture after another. Ordinary controls over it stay on top. A window that cannot take pictures from the card, because the processor
/// draws it (over a remote connection, for example), gets copies of them: slower, but it works.
/// </summary>
public sealed class SceneView : Control
{
    private const int MostRestarts = 5; // in a minute

    private readonly IScene _scene;
    private readonly Stage _stage;
    private readonly Queue<long> _restarts = new();
    private WindowPictures? _window;
    private PictureTarget? _picture;
    private WriteableBitmap? _copy;
    private bool _running;
    private int _run; // counts the starts, so that an old one cannot go on beside a new one
    private long _last, _counted;
    private int _count;

    public SceneView(IScene scene) : this(scene, null) { }

    /// <param name="open">Opens another card than the window's, for tests.</param>
    internal SceneView(IScene scene, Func<GraphicsCard>? open)
    {
        _scene = scene;
        _stage = new Stage(open ?? (() => GraphicsCard.Open(_window?.CardNumber)), scene);
        _stage.Closing += LeaveCard;
        ClipToBounds = true;
    }

    /// <summary>Raised before each picture, with the time since the last one: whatever moves is moved now.</summary>
    public event Action<TimeSpan>? BeforePicture;
    /// <summary>Raised after each picture: what lies over it, such as names, is put in its place now.</summary>
    public event Action? AfterPicture;
    /// <summary>Nothing can be drawn. The sentence is for the user.</summary>
    public event Action<string>? Failed;

    /// <summary>The mean of the last second.</summary>
    public double PicturesASecond { get; private set; }
    /// <summary>How the pictures reach the window.</summary>
    public bool CopiesPictures => _window is null;
    public string CardName => _stage.IsOpen ? _stage.Card.Name : "";
    internal Stage Stage => _stage;
    internal WriteableBitmap? Copy => _copy;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Start();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Stop();
        base.OnDetachedFromVisualTree(e);
    }

    /// <summary>Also so that the mouse finds this control: an empty one would let it through.</summary>
    public override void Render(DrawingContext context)
    {
        var b = _scene.Background;
        context.FillRectangle(new SolidColorBrush(Avalonia.Media.Color.FromRgb(b.R, b.G, b.B)), new Rect(Bounds.Size));
        if (_window is null && _copy is not null) context.DrawImage(_copy, new Rect(_copy.Size), new Rect(Bounds.Size));
    }

    // ------------------------------------------------------------------ starting and stopping

    private async void Start()
    {
        int run = ++_run;
        try
        {
            var window = await WindowPictures.OpenAsync(this);
            if (run != _run) { window?.Close(this); return; }
            _window = window;
            _running = true;
            _last = _counted = Stopwatch.GetTimestamp();
            Next();
        }
        catch (NoGraphicsException x) { Fail(x.Message); }
    }

    private void Stop()
    {
        _run++;
        _running = false;
        _stage.CloseCard();
        _window?.Close(this);
        _window = null;
        _copy?.Dispose();
        _copy = null;
    }

    private void LeaveCard()
    {
        _window?.LeaveCard();
        _picture?.Dispose();
        _picture = null;
    }

    private void Restart()
    {
        long now = Stopwatch.GetTimestamp();
        while (_restarts.TryPeek(out long first) && Stopwatch.GetElapsedTime(first, now) > TimeSpan.FromMinutes(1)) _restarts.Dequeue();
        _restarts.Enqueue(now);
        Stop();
        if (_restarts.Count > MostRestarts) Fail("The window loses its connection to the graphics card again and again.");
        else Start();
    }

    private void Fail(string message)
    {
        Stop();
        Failed?.Invoke(message);
    }

    // ------------------------------------------------------------------ pictures

    private void Next()
    {
        if (!_running) return;
        int run = _run;
        void Go() { if (run == _run) Picture(); }
        if (_window is not null) ElementComposition.GetElementVisual(this)?.Compositor.RequestCompositionUpdate(Go);
        else TopLevel.GetTopLevel(this)?.RequestAnimationFrame(_ => Go());
    }

    private void Picture()
    {
        try
        {
            if (_window is { IsLost: true }) { Restart(); return; }
            double scale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
            int width = (int)Math.Round(Bounds.Width * scale), height = (int)Math.Round(Bounds.Height * scale);
            if (width > 0 && height > 0 && _stage.IsReady()) Draw(Math.Min(width, _stage.Card.LargestPicture), Math.Min(height, _stage.Card.LargestPicture));
        }
        catch (NoGraphicsException x) { Fail(x.Message); }
        finally { Next(); } // also after an unexpected error, which goes on to the app's message
    }

    private void Draw(int width, int height)
    {
        if (_window is null) { DrawCopy(width, height); return; }
        if (_window.Free(_stage.Card, width, height) is not { } picture) return; // all are in use: this one is left out
        Before();
        picture.Begin();
        try { _stage.Draw(picture); }
        finally { picture.End(); }
        _window.Show(picture, Bounds.Size);
        After();
    }

    private void DrawCopy(int width, int height)
    {
        if (_picture is null || _picture.Width != width || _picture.Height != height)
        {
            _picture?.Dispose();
            _picture = new PictureTarget(_stage.Card, width, height);
        }
        Before();
        _stage.Draw(_picture);
        if (_copy is null || _copy.PixelSize != new PixelSize(width, height))
        {
            _copy?.Dispose();
            _copy = new WriteableBitmap(new PixelSize(width, height), new Vector(96, 96), PixelFormat.Rgba8888, AlphaFormat.Opaque);
        }
        byte[] dots = _picture.Read();
        using (var to = _copy.Lock())
            for (int y = 0; y < height; y++) Marshal.Copy(dots, y * width * 4, to.Address + y * to.RowBytes, width * 4);
        InvalidateVisual();
        After();
    }

    private void Before()
    {
        long now = Stopwatch.GetTimestamp();
        var since = Stopwatch.GetElapsedTime(_last, now);
        _last = now;
        BeforePicture?.Invoke(since);
    }

    private void After()
    {
        _count++;
        var since = Stopwatch.GetElapsedTime(_counted);
        if (since.TotalSeconds >= 1)
        {
            PicturesASecond = _count / since.TotalSeconds;
            (_count, _counted) = (0, Stopwatch.GetTimestamp());
        }
        AfterPicture?.Invoke();
    }
}
