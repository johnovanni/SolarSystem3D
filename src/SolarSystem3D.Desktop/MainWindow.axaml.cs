using Avalonia.Controls;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Desktop.Views;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop;

/// <summary>The app's window: wires the parts together, no more.</summary>
public sealed partial class MainWindow : Window
{
    private readonly Func<GraphicsCard>? _open;

    public MainWindow() : this(new CatalogStore()) { }

    /// <param name="open">Opens another card than the window's, for tests.</param>
    internal MainWindow(CatalogStore store, Func<GraphicsCard>? open = null)
    {
        _open = open;
        InitializeComponent();
        View = new SceneView(new Empty(), _open);
        View.Failed += message =>
        {
            Picture.Children.Clear();
            var says = new NoGraphicsView(message);
            says.TryAgain += () => { Picture.Children.Clear(); Picture.Children.Add(View); };
            Picture.Children.Add(says);
        };
        Picture.Children.Add(View);
    }

    internal SceneView View { get; }
    internal NoGraphicsView? NoGraphics => Picture.Children.OfType<NoGraphicsView>().FirstOrDefault();

    private sealed class Empty : IScene
    {
        private BallPainter? _balls;
        public ViewCamera Camera { get; } = new() { RadiusKm = 6378, DistanceKm = 30000 };
        public double JdTT => 0;
        public Rgb Background => new(4, 6, 14);
        public void Open(GraphicsCard card) { _balls = new(card); _balls.Set([new Ball(default, 6378, new(70, 130, 220), true, 9)]); }
        public void Close() => _balls!.Dispose();
        public void Draw(Frame frame) => _balls!.Draw(frame);
    }
}
