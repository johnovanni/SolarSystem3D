using System.Runtime.InteropServices;
using System.Text;
using static SolarSystem3D.Drawing.Dawn.DawnFunctions;

namespace SolarSystem3D.Drawing.Dawn;

/// <summary>What the painters make on the card, in the few ways that they need.</summary>
internal static unsafe class Making
{
    public static Owned<Buffer> MakeBuffer(this GraphicsCard card, ulong size, BufferUsage usage)
    {
        var d = new BufferDescriptor { Size = (size + 3) / 4 * 4, Usage = usage | (usage.HasFlag(BufferUsage.MapRead) ? 0 : BufferUsage.CopyDst) };
        return new(wgpuDeviceCreateBuffer(card.Device, &d), "a buffer");
    }

    public static void Write<T>(this GraphicsCard card, Buffer buffer, ReadOnlySpan<T> data, ulong at = 0) where T : unmanaged
    {
        if (data.Length == 0) return;
        fixed (T* p = data) wgpuQueueWriteBuffer(card.Queue, buffer, at, p, (nuint)data.Length * (nuint)sizeof(T));
    }

    public static Owned<Texture> MakeTexture(this GraphicsCard card, int width, int height, TextureFormat format, TextureUsage usage, int samples = 1, int levels = 1)
    {
        var d = new TextureDescriptor
        {
            Size = new() { Width = (uint)width, Height = (uint)height, DepthOrArrayLayers = 1 }, Format = format, Usage = usage, Dimension = TextureDimension._2D, SampleCount = (uint)samples,
            MipLevelCount = (uint)levels,
        };
        return new(wgpuDeviceCreateTexture(card.Device, &d), "a texture");
    }

    public static Owned<TextureView> MakeView(this Owned<Texture> texture) => new(wgpuTextureCreateView(texture, null), "a view");

    /// <summary>A program of the files that are named, one after another. They are in this assembly.</summary>
    public static Owned<ShaderModule> MakeShader(this GraphicsCard card, params string[] files) => card.MakeShaderFrom(string.Join(", ", files), string.Concat(files.Select(ShaderText)));

    public static Owned<ShaderModule> MakeShaderFrom(this GraphicsCard card, string name, string text)
    {
        var utf8 = Encoding.UTF8.GetBytes(text);
        return card.Checked($"the drawing program {name}", () =>
        {
            fixed (byte* p = utf8)
            {
                var code = new ShaderSourceWGSL { Chain = new() { SType = SType.ShaderSourceWGSL }, Code = new() { Data = p, Length = (nuint)utf8.Length } };
                var d = new ShaderModuleDescriptor { NextInChain = &code.Chain };
                return new Owned<ShaderModule>(wgpuDeviceCreateShaderModule(card.Device, &d), "a drawing program");
            }
        });
    }

    private static string ShaderText(string file)
    {
        using var stream = typeof(Making).Assembly.GetManifestResourceStream(file + ".wgsl") ?? throw new ArgumentException($"There is no {file}.wgsl.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd() + "\n";
    }

    /// <summary>A way of painting triangles on the <see cref="Canvas"/>. Colors are multiplied by their opacity before they are laid over what is there.</summary>
    public static Owned<RenderPipeline> MakePipeline(this GraphicsCard card, ShaderModule shader, string vertex, string fragment, bool over, CompareFunction compare, bool writesDepth)
    {
        byte[] v = Encoding.UTF8.GetBytes(vertex), f = Encoding.UTF8.GetBytes(fragment);
        return card.Checked($"the drawing program {vertex}, {fragment}", () =>
        {
            fixed (byte* pv = v, pf = f)
            {
                var component = new BlendComponent { Operation = BlendOperation.Add, SrcFactor = BlendFactor.One, DstFactor = BlendFactor.OneMinusSrcAlpha };
                var blend = new BlendState { Color = component, Alpha = component };
                var target = new ColorTargetState { Format = card.Format, Blend = over ? &blend : null, WriteMask = ColorWriteMask.All };
                var painted = new FragmentState { Module = shader, EntryPoint = new() { Data = pf, Length = (nuint)f.Length }, TargetCount = 1, Targets = &target };
                var depth = new DepthStencilState
                {
                    Format = Canvas.DepthFormat, DepthWriteEnabled = writesDepth ? OptionalBool.True : OptionalBool.False, DepthCompare = compare, StencilReadMask = uint.MaxValue, StencilWriteMask = uint.MaxValue,
                };
                var d = new RenderPipelineDescriptor
                {
                    Vertex = new() { Module = shader, EntryPoint = new() { Data = pv, Length = (nuint)v.Length } }, Primitive = new() { Topology = PrimitiveTopology.TriangleList }, DepthStencil = &depth,
                    Multisample = new() { Count = Canvas.Samples, Mask = uint.MaxValue }, Fragment = &painted,
                };
                return new Owned<RenderPipeline>(wgpuDeviceCreateRenderPipeline(card.Device, &d), "a drawing program");
            }
        });
    }

    /// <summary>The buffers of a program, by their binding numbers.</summary>
    public static Owned<BindGroup> MakeGroup(this GraphicsCard card, RenderPipeline pipeline, params (uint Binding, Buffer Buffer)[] buffers) => card.Checked("a set of buffers", () =>
    {
        using var layout = new Owned<BindGroupLayout>(wgpuRenderPipelineGetBindGroupLayout(pipeline, 0), "a layout");
        var entries = buffers.Select(b => new BindGroupEntry { Binding = b.Binding, Buffer = b.Buffer, Size = ulong.MaxValue }).ToArray();
        fixed (BindGroupEntry* p = entries)
        {
            var d = new BindGroupDescriptor { Layout = layout, EntryCount = (nuint)entries.Length, Entries = p };
            return new Owned<BindGroup>(wgpuDeviceCreateBindGroup(card.Device, &d), "a set of buffers");
        }
    });
}
