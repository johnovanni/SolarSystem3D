using SolarSystem3D.Drawing.Dawn;
using static SolarSystem3D.Drawing.Dawn.DawnFunctions;

namespace SolarSystem3D.Drawing;

/// <summary>What a <see cref="Frame"/> is painted on: a picture to be read, or one that the window shows.</summary>
public abstract class Target
{
    public abstract int Width { get; }
    public abstract int Height { get; }
    internal abstract TextureView View { get; }
}

/// <summary>A picture that can be read back, dot by dot.</summary>
public sealed unsafe class PictureTarget : Target, IDisposable
{
    private readonly GraphicsCard _card;
    private readonly Owned<Texture> _texture;
    private readonly Owned<TextureView> _view;

    public override int Width { get; }
    public override int Height { get; }
    internal override TextureView View => _view;

    public PictureTarget(GraphicsCard card, int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(Math.Max(width, height), card.LargestPicture);
        (_card, Width, Height) = (card, width, height);
        _texture = card.MakeTexture(width, height, card.Format, TextureUsage.RenderAttachment | TextureUsage.CopySrc);
        _view = _texture.MakeView();
    }

    /// <summary>Red, green, blue and opacity of every dot, row by row from the top.</summary>
    public byte[] Read() => Read(_card, _texture, Width, Height);

    internal static byte[] Read(GraphicsCard card, Texture texture, int width, int height)
    {
        int row = (width * 4 + 255) / 256 * 256; // the card wants rows of a multiple of 256 bytes
        ulong size = (ulong)row * (ulong)height;
        using var buffer = card.MakeBuffer(size, BufferUsage.MapRead | BufferUsage.CopyDst);
        using (var encoder = new Owned<CommandEncoder>(wgpuDeviceCreateCommandEncoder(card.Device, null), "a list of commands"))
        {
            var from = new TexelCopyTextureInfo { Texture = texture };
            var to = new TexelCopyBufferInfo { Buffer = buffer, Layout = new() { BytesPerRow = (uint)row, RowsPerImage = (uint)height } };
            var extent = new Extent3D { Width = (uint)width, Height = (uint)height, DepthOrArrayLayers = 1 };
            wgpuCommandEncoderCopyTextureToBuffer(encoder, &from, &to, &extent);
            using var commands = new Owned<CommandBuffer>(wgpuCommandEncoderFinish(encoder, null), "a list of commands");
            var one = commands.Handle;
            wgpuQueueSubmit(card.Queue, 1, &one);
        }
        var answer = new GraphicsCard.Answer();
        card.Wait(wgpuBufferMapAsync(buffer, MapMode.Read, 0, (nuint)size, new() { Mode = CallbackMode.WaitAnyOnly, Callback = &GraphicsCard.Mapped, Userdata1 = answer.Hand() }), answer);
        card.ThrowIfRefused();
        if (answer.Object == 0) throw new NoGraphicsException($"The picture could not be read. ({answer.Text.Trim()})");
        byte* data = (byte*)wgpuBufferGetConstMappedRange(buffer, 0, (nuint)size);
        var picture = new byte[width * height * 4];
        for (int y = 0; y < height; y++) new ReadOnlySpan<byte>(data + (long)y * row, width * 4).CopyTo(picture.AsSpan(y * width * 4));
        wgpuBufferUnmap(buffer);
        if (card.Format == TextureFormat.BGRA8Unorm)
            for (int i = 0; i < picture.Length; i += 4) (picture[i], picture[i + 2]) = (picture[i + 2], picture[i]);
        return picture;
    }

    public void Dispose() { _view.Dispose(); _texture.Dispose(); }
}
