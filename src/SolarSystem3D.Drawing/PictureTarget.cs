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
    public byte[] Read()
    {
        int row = (Width * 4 + 255) / 256 * 256; // the card wants rows of a multiple of 256 bytes
        ulong size = (ulong)row * (ulong)Height;
        using var buffer = _card.MakeBuffer(size, BufferUsage.MapRead | BufferUsage.CopyDst);
        using (var encoder = new Owned<CommandEncoder>(wgpuDeviceCreateCommandEncoder(_card.Device, null), "a list of commands"))
        {
            var from = new TexelCopyTextureInfo { Texture = _texture };
            var to = new TexelCopyBufferInfo { Buffer = buffer, Layout = new() { BytesPerRow = (uint)row, RowsPerImage = (uint)Height } };
            var extent = new Extent3D { Width = (uint)Width, Height = (uint)Height, DepthOrArrayLayers = 1 };
            wgpuCommandEncoderCopyTextureToBuffer(encoder, &from, &to, &extent);
            using var commands = new Owned<CommandBuffer>(wgpuCommandEncoderFinish(encoder, null), "a list of commands");
            var one = commands.Handle;
            wgpuQueueSubmit(_card.Queue, 1, &one);
        }
        var answer = new GraphicsCard.Answer();
        _card.Wait(wgpuBufferMapAsync(buffer, MapMode.Read, 0, (nuint)size, new() { Mode = CallbackMode.WaitAnyOnly, Callback = &GraphicsCard.Mapped, Userdata1 = answer.Hand() }), answer);
        _card.ThrowIfRefused();
        if (answer.Object == 0) throw new NoGraphicsException($"The picture could not be read. ({answer.Text.Trim()})");
        byte* data = (byte*)wgpuBufferGetConstMappedRange(buffer, 0, (nuint)size);
        var picture = new byte[Width * Height * 4];
        for (int y = 0; y < Height; y++) new ReadOnlySpan<byte>(data + (long)y * row, Width * 4).CopyTo(picture.AsSpan(y * Width * 4));
        wgpuBufferUnmap(buffer);
        if (_card.Format == TextureFormat.BGRA8Unorm)
            for (int i = 0; i < picture.Length; i += 4) (picture[i], picture[i + 2]) = (picture[i + 2], picture[i]);
        return picture;
    }

    public void Dispose() { _view.Dispose(); _texture.Dispose(); }
}
