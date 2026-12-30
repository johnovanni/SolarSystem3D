using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Rendering.Composition;
using Avalonia.Threading;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Views;

/// <summary>
/// The part of the window that the graphics card draws, one picture after another. Ordinary controls over it stay on top. A window that cannot take pictures from the card, because the processor
/// draws it (over a remote connection, for example), gets copies of them: slower, but it works.
/// </summary>
public sealed class SceneView : Control
{
    /// <summary>How often the window is asked whether it takes pictures from the card: while it has lost its own connection, and when something else is wrong.</summary>
    private const int WhileLost = 30, Otherwise = 3;
    /// <summary>So many errors one after another, and the pictures stop. The app tells of each in a message, and nobody could get past those.</summary>
    private const int MostErrors = 3;

    private readonly IScene _scene;
    private readonly Stage _stage;
    private WindowPictures? _window;
    private PictureTarget? _picture;
    private WriteableBitmap? _copy;
    private bool _running;
    private int _run; // counts the starts, so that an old one cannot go on beside a new one
    private long _last, _counted;
    private int _count, _errors;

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
    /// <summary>There are no more pictures. A <see cref="NoGraphicsException"/> says why nothing can be drawn; anything else is a mistake of the app.</summary>
    public event Action<Exception>? Failed;

    /// <summary>The mean of the last second.</summary>
    public double PicturesASecond { get; private set; }
    /// <summary>How the pictures reach the window.</summary>
    public bool CopiesPictures => _window is null;
    public string CardName => _stage.IsOpen ? _stage.Card.Name : "";
    internal Stage Stage => _stage;
    /// <summary>For tests: the way to the window's pictures, and the time between two tries.</summary>
    internal Func<Visual, Task<WindowPictures?>> OpenWindow { get; init; } = WindowPictures.OpenAsync;
    internal TimeSpan Pause { get; init; } = TimeSpan.FromSeconds(1);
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
        WindowPictures? window = null;
        for (int tries = 1; ; tries++)
        {
            bool again;
            try
            {
                window = await OpenWindow(this);
                again = false;
            }
            catch (Exception x) { again = tries < (x is WindowLostException ? WhileLost : Otherwise); } // after that the window gets copies, which always works
            if (again) await Task.Delay(Pause);
            if (run != _run) { window?.Close(this); return; }
            if (!again) break;
        }
        _window = window;
        _running = true;
        _errors = 0;
        _last = _counted = Stopwatch.GetTimestamp();
        Next();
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
        _stage.Lost("The window has lost it too.");
        Stop();
        Start();
    }

    private void Fail(Exception why)
    {
        Stop();
        Failed?.Invoke(why);
    }

    // ------------------------------------------------------------------ pictures

    private void Next()
    {
        if (!_running) return;
        int run = _run;
        void Go() { if (run == _run) Picture(); }
        if (_window is not null) ElementComposition.GetElementVisual(this)?.Compositor.RequestCompositionUpdate(Go);
        else if (Pace is { } pace) pace(Go);
        else TopLevel.GetTopLevel(this)?.RequestAnimationFrame(_ => Go());
    }

    /// <summary>Only for tests, which say themselves when it is time for the next picture. Without a screen Avalonia would draw one after the other before a click is even over.</summary>
    internal static Action<Action>? Pace { get; set; }

    private void Picture()
    {
        try
        {
            if (_window is { IsLost: true }) { Restart(); return; }
            double scale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
            int width = (int)Math.Round(Bounds.Width * scale), height = (int)Math.Round(Bounds.Height * scale);
            if (width <= 0 || height <= 0 || !_stage.IsReady()) return;
            try { Draw(Math.Min(width, _stage.Card.LargestPicture), Math.Min(height, _stage.Card.LargestPicture)); }
            catch (NoGraphicsException x) { _stage.Lost(x.Message); } // the picture itself can be the first to notice a loss
        }
        catch (NoGraphicsException x) { Fail(x); }
        catch (Exception x)
        {
            if (++_errors >= MostErrors) { Fail(x); return; }
            var what = ExceptionDispatchInfo.Capture(x); // thrown a little later: here it would stop Avalonia's own round of pictures for good
            Dispatcher.UIThread.Post(what.Throw);
        }
        finally { Next(); } // also after an error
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
        _errors = 0;
    }
}
