using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Desktop.Views;
using SolarSystem3D.Drawing;
using Vector3d = AstroCore.Astronomy.Vector3d;

namespace SolarSystem3D.Desktop.Tests;

public class WindowTests
{
    private sealed class RedBall : IScene
    {
        private BallPainter? _balls;
        public ViewCamera Camera { get; } = new() { RadiusKm = 1000, DistanceKm = 4000 };
        public double JdTT => 0;
        public Rgb Background => new(4, 6, 14);
        public void Open(GraphicsCard card) { _balls = new(card); _balls.Set([new Ball(Vector3d.Zero, 1000, new(250, 20, 10), true, 0)]); }
        public void Close() => _balls!.Dispose();
        public void Draw(Frame frame) => _balls!.Draw(frame);
    }

    private static Window Show(Control what, double width = 600, double height = 400)
    {
        var window = new Window { Width = width, Height = height, Content = what };
        window.Show();
        return window;
    }

    /// <summary>The color of a dot of the window, as it would be on the screen.</summary>
    private static (byte R, byte G, byte B) Dot(Window window, int x, int y)
    {
        Screen.Tick();
        using var frame = window.CaptureRenderedFrame()!;
        using var bits = frame.Lock();
        var p = new byte[4];
        System.Runtime.InteropServices.Marshal.Copy(bits.Address + y * bits.RowBytes + x * 4, p, 0, 4);
        return bits.Format == Avalonia.Platform.PixelFormat.Rgba8888 ? (p[0], p[1], p[2]) : (p[2], p[1], p[0]);
    }

    [Fact]
    public void ThePictureIsInTheWindowAndControlsLieOverIt() => Screen.Run(async () =>
    {
        var view = new SceneView(new RedBall());
        int before = 0, after = 0;
        view.BeforePicture += t => { Assert.True(t >= TimeSpan.Zero); Assert.Equal(before, after); before++; };
        view.AfterPicture += () => after++;
        var over = new Border { Width = 40, Height = 40, Background = Avalonia.Media.Brushes.Lime };
        var window = Show(new Panel { Children = { view, over } });
        await Screen.Until(() => after > 5, "pictures");
        Assert.True(view.CopiesPictures); // here; in a real window it does not
        Assert.Equal((0, 255, 0), Dot(window, 300, 200));
        Assert.Equal((250, 20, 10), Dot(window, 340, 200));
        Assert.Equal((4, 6, 14), Dot(window, 10, 10));
        window.Close();
        int drawn = after;
        for (int k = 0; k < 5; k++) Screen.Tick();
        Assert.Equal(drawn, after);
    });

    [Fact]
    public void ThePictureComesBackAfterTheCardWasLost() => Screen.Run(async () =>
    {
        var view = new SceneView(new RedBall());
        int after = 0;
        view.AfterPicture += () => after++;
        view.Failed += m => Assert.Fail(m);
        var window = Show(view);
        await Screen.Until(() => after > 2, "pictures");
        var card = view.Stage.Card;
        card.Lose();
        after = 0;
        await Screen.Until(() => after > 2, "pictures after the loss");
        Assert.NotSame(card, view.Stage.Card);
        Assert.Equal((250, 20, 10), Dot(window, 300, 200));
        window.Close();
    });

    [Theory]
    [InlineData(1.0), InlineData(1.25), InlineData(2.0)]
    public void ThePictureHasTheDotsOfTheScreen(double scale) => Screen.Run(async () =>
    {
        var view = new SceneView(new RedBall());
        int after = 0;
        view.AfterPicture += () => after++;
        var window = new Window { Width = 600, Height = 400, Content = view };
        window.SetRenderScaling(scale);
        window.Show();
        await Screen.Until(() => after > 2, "pictures");
        Assert.Equal(new PixelSize((int)(600 * scale), (int)(400 * scale)), view.Copy!.PixelSize);
        window.Close();
    });

    [Fact]
    public void VerySmallAndMinimizedWindowsAreNoTrouble() => Screen.Run(async () =>
    {
        var view = new SceneView(new RedBall()) { Width = 1, Height = 1 };
        int after = 0;
        view.AfterPicture += () => after++;
        view.Failed += m => Assert.Fail(m);
        var window = Show(view);
        await Screen.Until(() => after > 2, "a picture of one dot");
        Assert.Equal(new PixelSize(1, 1), view.Copy!.PixelSize);
        foreach (var (w, h) in new[] { (0.0, 0.0), (0, 100), (300, 0.2) }) { (view.Width, view.Height) = (w, h); for (int k = 0; k < 5; k++) Screen.Tick(); }
        window.WindowState = WindowState.Minimized;
        for (int k = 0; k < 5; k++) Screen.Tick();
        window.WindowState = WindowState.Normal;
        (view.Width, view.Height) = (200, 100);
        await Screen.Until(() => view.Copy!.PixelSize == new PixelSize(200, 100), "the picture is back");
        window.Close();
    });

    [Fact]
    public void WithoutACardTheWindowSaysWhyAndWhatToDo() => Screen.Run(async () =>
    {
        bool there = false;
        var window = new MainWindow(new Core.Data.CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache")), () => there ? GraphicsCard.Open() : throw new NoGraphicsException("No card today."));
        window.Show();
        await Screen.Until(() => window.NoGraphics is not null, "the sentence");
        Assert.Contains("No card today.", window.NoGraphics!.Text);
        if (OperatingSystem.IsWindows()) Assert.Contains("https://github.com/johnovanni/SolarSystem3D/releases/tag/v1.8.1", window.NoGraphics.Text);
        there = true; // a new driver, for example
        window.NoGraphics.Find<Button>("Again").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        int after = 0;
        window.View.AfterPicture += () => after++;
        await Screen.Until(() => after > 2, "pictures");
        Assert.Null(window.NoGraphics);
        window.Close();
    });

    [Fact]
    public void AMessageIsShownOnceAtATime() => Screen.Run(() =>
    {
        var window = Show(new Panel());
        MessageWindow.Tell(window, "Title", "First");
        MessageWindow.Tell(window, "Title", "Second");
        Assert.Equal("First", MessageWindow.Showing!.Text);
        MessageWindow.Showing.Find<Button>("Ok").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.Null(MessageWindow.Showing);
        window.Close();
    });
}
