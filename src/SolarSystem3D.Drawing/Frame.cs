using System.Numerics;
using System.Runtime.InteropServices;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Drawing.Dawn;
using static SolarSystem3D.Drawing.Dawn.DawnFunctions;

namespace SolarSystem3D.Drawing;

/// <summary>What every program is told, as <c>Scene</c> in common.wgsl.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct SceneNumbers
{
    public ViewNumbers View;
    /// <summary>The eye from the origin in km, in two parts: together they have 14 digits.</summary>
    public Vector4 EyeHigh, EyeLow;
}

/// <summary>One picture being made. The painters draw on it one after another, and <see cref="Dispose"/> finishes it.</summary>
public sealed unsafe class Frame : IDisposable
{
    private readonly Target _target;
    private readonly Rgb _background;
    private readonly Owned<CommandEncoder> _encoder;
    private Owned<RenderPassEncoder>? _pass;
    private bool _finished;

    public GraphicsCard Card { get; }
    public ViewCamera Camera { get; }
    public double JdTT { get; }

    public Frame(GraphicsCard card, Target target, ViewCamera camera, double jdTT, Rgb background = default)
    {
        (Card, _target, Camera, JdTT, _background) = (card, target, camera, jdTT, background);
        camera.Resize(target.Width, target.Height);
        var (high, low) = Split(camera.EyeKm);
        SceneNumbers numbers = new() { View = camera.ForTheCard(), EyeHigh = high, EyeLow = low };
        card.Write(card.Scene, new ReadOnlySpan<SceneNumbers>(in numbers));
        _encoder = new(wgpuDeviceCreateCommandEncoder(card.Device, null), "a list of commands");
    }

    /// <summary>A place in two parts, each of which fits the card's short numbers.</summary>
    internal static (Vector4 High, Vector4 Low) Split(Vector3d v, float highW = 0, float lowW = 0)
    {
        Vector4 high = new((float)v.X, (float)v.Y, (float)v.Z, highW);
        return (high, new((float)(v.X - high.X), (float)(v.Y - high.Y), (float)(v.Z - high.Z), lowW));
    }

    /// <summary>Lets the card fill a table. Only before anything is painted.</summary>
    internal void Compute(ComputePipeline pipeline, BindGroup group, int x, int y)
    {
        if (_pass is not null) throw new InvalidOperationException("The picture has been begun.");
        using var pass = new Owned<ComputePassEncoder>(wgpuCommandEncoderBeginComputePass(_encoder, null), "a pass");
        wgpuComputePassEncoderSetPipeline(pass, pipeline);
        wgpuComputePassEncoderSetBindGroup(pass, 0, group, 0, null);
        wgpuComputePassEncoderDispatchWorkgroups(pass, (uint)x, (uint)y, 1);
        wgpuComputePassEncoderEnd(pass);
    }

    /// <summary>Lets the card find how near triangles are, and nothing else: for what lies in shadow. Only before anything is painted.</summary>
    /// <param name="depth">It is cleared to 0, which is infinitely far.</param>
    internal void FindNearest(TextureView depth, RenderPipeline pipeline, BindGroup group, int corners, int first)
    {
        if (_pass is not null) throw new InvalidOperationException("The picture has been begun.");
        var near = new RenderPassDepthStencilAttachment { View = depth, DepthLoadOp = LoadOp.Clear, DepthStoreOp = StoreOp.Store, DepthClearValue = 0 };
        var d = new RenderPassDescriptor { DepthStencilAttachment = &near };
        using var pass = new Owned<RenderPassEncoder>(wgpuCommandEncoderBeginRenderPass(_encoder, &d), "a pass");
        wgpuRenderPassEncoderSetPipeline(pass, pipeline);
        wgpuRenderPassEncoderSetBindGroup(pass, 0, group, 0, null);
        wgpuRenderPassEncoderDraw(pass, (uint)corners, 1, 0, (uint)first);
        wgpuRenderPassEncoderEnd(pass);
    }

    /// <summary>Paints triangles.</summary>
    /// <param name="first">The number of the first of the things that are painted.</param>
    internal void Paint(RenderPipeline pipeline, BindGroup group, int corners, int times = 1, int first = 0)
    {
        if (corners <= 0 || times <= 0) return;
        var pass = Pass();
        wgpuRenderPassEncoderSetPipeline(pass, pipeline);
        wgpuRenderPassEncoderSetBindGroup(pass, 0, group, 0, null);
        wgpuRenderPassEncoderDraw(pass, (uint)corners, (uint)times, 0, (uint)first);
    }

    private RenderPassEncoder Pass()
    {
        if (_pass is not null) return _pass;
        var canvas = Card.CanvasFor(_target.Width, _target.Height);
        var color = new RenderPassColorAttachment
        {
            View = canvas.Color, DepthSlice = uint.MaxValue, ResolveTarget = _target.View, LoadOp = LoadOp.Clear, StoreOp = StoreOp.Discard,
            ClearValue = new() { R = _background.R / 255.0, G = _background.G / 255.0, B = _background.B / 255.0, A = 1 },
        };
        var depth = new RenderPassDepthStencilAttachment { View = canvas.Depth, DepthLoadOp = LoadOp.Clear, DepthStoreOp = StoreOp.Discard, DepthClearValue = 0 };
        var d = new RenderPassDescriptor { ColorAttachmentCount = 1, ColorAttachments = &color, DepthStencilAttachment = &depth };
        return _pass = new(wgpuCommandEncoderBeginRenderPass(_encoder, &d), "a pass");
    }

    /// <summary>Finishes the picture: the card begins with it now.</summary>
    public void Dispose()
    {
        if (_finished) return;
        _finished = true;
        wgpuRenderPassEncoderEnd(Pass());
        _pass!.Dispose();
        using (var commands = new Owned<CommandBuffer>(wgpuCommandEncoderFinish(_encoder, null), "a list of commands"))
        {
            var one = commands.Handle;
            wgpuQueueSubmit(Card.Queue, 1, &one);
        }
        _encoder.Dispose();
    }
}
