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

    /// <summary>A program that only finds how near triangles are (<see cref="Frame.FindNearest"/>).</summary>
    public static Owned<RenderPipeline> MakeDepthPipeline(this GraphicsCard card, ShaderModule shader, string vertex)
    {
        byte[] v = Encoding.UTF8.GetBytes(vertex);
        return card.Checked($"the drawing program {vertex}", () =>
        {
            fixed (byte* pv = v)
            {
                var depth = new DepthStencilState
                {
                    Format = Canvas.DepthFormat, DepthWriteEnabled = OptionalBool.True, DepthCompare = CompareFunction.Greater, StencilReadMask = uint.MaxValue, StencilWriteMask = uint.MaxValue,
                };
                var d = new RenderPipelineDescriptor
                {
                    Vertex = new() { Module = shader, EntryPoint = new() { Data = pv, Length = (nuint)v.Length } }, Primitive = new() { Topology = PrimitiveTopology.TriangleList }, DepthStencil = &depth,
                    Multisample = new() { Count = 1, Mask = uint.MaxValue },
                };
                return new Owned<RenderPipeline>(wgpuDeviceCreateRenderPipeline(card.Device, &d), "a drawing program");
            }
        });
    }

    /// <summary>Compares a depth with those of a picture: 1 where it is as near as they are or nearer, and between where only some of four dots are farther.</summary>
    public static Owned<Sampler> MakeComparer(this GraphicsCard card)
    {
        var d = new SamplerDescriptor
        {
            AddressModeU = AddressMode.ClampToEdge, AddressModeV = AddressMode.ClampToEdge, AddressModeW = AddressMode.ClampToEdge, MagFilter = FilterMode.Linear, MinFilter = FilterMode.Linear,
            MipmapFilter = MipmapFilterMode.Nearest, Compare = CompareFunction.GreaterEqual, MaxAnisotropy = 1,
        };
        return new(wgpuDeviceCreateSampler(card.Device, &d), "a way of comparing");
    }

    /// <summary>A program that fills tables.</summary>
    public static Owned<ComputePipeline> MakeComputePipeline(this GraphicsCard card, ShaderModule shader, string entry)
    {
        byte[] e = Encoding.UTF8.GetBytes(entry);
        return card.Checked($"the program {entry}", () =>
        {
            fixed (byte* p = e)
            {
                var d = new ComputePipelineDescriptor { Compute = new() { Module = shader, EntryPoint = new() { Data = p, Length = (nuint)e.Length } } };
                return new Owned<ComputePipeline>(wgpuDeviceCreateComputePipeline(card.Device, &d), "a program");
            }
        });
    }

    /// <summary>How a program reads between the dots of a picture.</summary>
    /// <param name="goesRound">To the right of the right edge is the left edge, as on a map of the world.</param>
    /// <param name="sharpness">From 1 to 16: how well a picture is read that is seen at a slant.</param>
    public static Owned<Sampler> MakeSampler(this GraphicsCard card, bool goesRound = false, ushort sharpness = 1)
    {
        var d = new SamplerDescriptor
        {
            AddressModeU = goesRound ? AddressMode.Repeat : AddressMode.ClampToEdge, AddressModeV = AddressMode.ClampToEdge, AddressModeW = AddressMode.ClampToEdge,
            MagFilter = FilterMode.Linear, MinFilter = FilterMode.Linear, MipmapFilter = MipmapFilterMode.Linear, LodMaxClamp = 32, MaxAnisotropy = sharpness,
        };
        return new(wgpuDeviceCreateSampler(card.Device, &d), "a way of reading pictures");
    }

    /// <summary>Puts some rows into a picture on the card.</summary>
    public static void WriteRows(this GraphicsCard card, Texture texture, int level, int firstRow, int width, int rows, int bytesInARow, ReadOnlySpan<byte> data)
    {
        var to = new TexelCopyTextureInfo { Texture = texture, MipLevel = (uint)level, Origin = new() { Y = (uint)firstRow }, Aspect = TextureAspect.All };
        var layout = new TexelCopyBufferLayout { BytesPerRow = (uint)bytesInARow, RowsPerImage = (uint)rows };
        var size = new Extent3D { Width = (uint)width, Height = (uint)rows, DepthOrArrayLayers = 1 };
        fixed (byte* p = data) wgpuQueueWriteTexture(card.Queue, &to, p, (nuint)data.Length, &layout, &size);
    }

    /// <summary>The buffers and pictures of a program, by their binding numbers.</summary>
    public static Owned<BindGroup> MakeGroup(this GraphicsCard card, RenderPipeline pipeline, params Bound[] things) => card.MakeGroup(() => wgpuRenderPipelineGetBindGroupLayout(pipeline, 0), things);
    public static Owned<BindGroup> MakeGroup(this GraphicsCard card, ComputePipeline pipeline, params Bound[] things) => card.MakeGroup(() => wgpuComputePipelineGetBindGroupLayout(pipeline, 0), things);

    private static Owned<BindGroup> MakeGroup(this GraphicsCard card, Func<BindGroupLayout> layoutOf, Bound[] things) => card.Checked("a set of buffers", () =>
    {
        using var layout = new Owned<BindGroupLayout>(layoutOf(), "a layout");
        var entries = things.Select(b => b.Entry).ToArray();
        fixed (BindGroupEntry* p = entries)
        {
            var d = new BindGroupDescriptor { Layout = layout, EntryCount = (nuint)entries.Length, Entries = p };
            return new Owned<BindGroup>(wgpuDeviceCreateBindGroup(card.Device, &d), "a set of buffers");
        }
    });
}

/// <summary>A thing that a program uses, under its binding number.</summary>
internal sealed class Bound
{
    internal readonly BindGroupEntry Entry;
    private Bound(BindGroupEntry entry) => Entry = entry;
    public static implicit operator Bound((int Binding, Owned<Buffer> Is) b) => new(new() { Binding = (uint)b.Binding, Buffer = b.Is, Size = ulong.MaxValue });
    public static implicit operator Bound((int Binding, Owned<TextureView> Is) b) => new(new() { Binding = (uint)b.Binding, TextureView = b.Is });
    public static implicit operator Bound((int Binding, Owned<Sampler> Is) b) => new(new() { Binding = (uint)b.Binding, Sampler = b.Is });
}
