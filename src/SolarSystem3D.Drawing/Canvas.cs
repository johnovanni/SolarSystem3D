using SolarSystem3D.Drawing.Dawn;

namespace SolarSystem3D.Drawing;

/// <summary>The layers that a picture is painted on before it is finished: four samples of color for each dot, so that edges are smooth, and how near each of them is.</summary>
internal sealed class Canvas : IDisposable
{
    public const uint Samples = 4;
    /// <summary>1 at the nearest distance, 0 at infinity: in this order the numbers are finest far away.</summary>
    public const TextureFormat DepthFormat = TextureFormat.Depth32Float;

    private readonly Owned<Texture> _color, _depth;
    public int Width { get; }
    public int Height { get; }
    public Owned<TextureView> Color { get; }
    public Owned<TextureView> Depth { get; }

    public Canvas(GraphicsCard card, int width, int height)
    {
        (Width, Height) = (width, height);
        _color = card.MakeTexture(width, height, card.Format, TextureUsage.RenderAttachment, (int)Samples);
        _depth = card.MakeTexture(width, height, DepthFormat, TextureUsage.RenderAttachment, (int)Samples);
        (Color, Depth) = (_color.MakeView(), _depth.MakeView());
    }

    public void Dispose() { Color.Dispose(); Depth.Dispose(); _color.Dispose(); _depth.Dispose(); }
}
