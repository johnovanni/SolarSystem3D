using static SolarSystem3D.Drawing.Dawn.DawnFunctions;

namespace SolarSystem3D.Drawing.Dawn;

/// <summary>An object of Dawn. Each kind has a type of its own, so that one cannot be taken for another.</summary>
internal interface IDawnObject<T> where T : unmanaged, IDawnObject<T>
{
    nint Value { get; }
    /// <summary>Gives it back to Dawn, which then knows it no longer.</summary>
    static abstract void Release(T handle);
}

/// <summary>An object of Dawn that is ours to give back, once. It has no finalizer: Dawn is used on one thread only, and finalizers run on another.</summary>
internal sealed class Owned<T> : IDisposable where T : unmanaged, IDawnObject<T>
{
    private T _handle;

    /// <param name="what">What Dawn should have made, for the message if it did not.</param>
    public Owned(T handle, string what)
    {
        if (handle.Value == 0) throw new NoGraphicsException($"The graphics card could not make {what}.");
        _handle = handle;
    }

    public T Handle => _handle.Value != 0 ? _handle : throw new ObjectDisposedException(typeof(T).Name);

    public static implicit operator T(Owned<T> owned) => owned.Handle;

    public void Dispose()
    {
        var handle = _handle;
        _handle = default;
        if (handle.Value != 0) T.Release(handle);
    }
}

internal readonly record struct Instance(nint Value) : IDawnObject<Instance> { public static void Release(Instance handle) => wgpuInstanceRelease(handle); }
internal readonly record struct Adapter(nint Value) : IDawnObject<Adapter> { public static void Release(Adapter handle) => wgpuAdapterRelease(handle); }
internal readonly record struct Device(nint Value) : IDawnObject<Device> { public static void Release(Device handle) => wgpuDeviceRelease(handle); }
internal readonly record struct Queue(nint Value) : IDawnObject<Queue> { public static void Release(Queue handle) => wgpuQueueRelease(handle); }
internal readonly record struct Buffer(nint Value) : IDawnObject<Buffer> { public static void Release(Buffer handle) => wgpuBufferRelease(handle); }
internal readonly record struct Texture(nint Value) : IDawnObject<Texture> { public static void Release(Texture handle) => wgpuTextureRelease(handle); }
internal readonly record struct TextureView(nint Value) : IDawnObject<TextureView> { public static void Release(TextureView handle) => wgpuTextureViewRelease(handle); }
internal readonly record struct Sampler(nint Value) : IDawnObject<Sampler> { public static void Release(Sampler handle) => wgpuSamplerRelease(handle); }
internal readonly record struct ShaderModule(nint Value) : IDawnObject<ShaderModule> { public static void Release(ShaderModule handle) => wgpuShaderModuleRelease(handle); }
internal readonly record struct RenderPipeline(nint Value) : IDawnObject<RenderPipeline> { public static void Release(RenderPipeline handle) => wgpuRenderPipelineRelease(handle); }
internal readonly record struct ComputePipeline(nint Value) : IDawnObject<ComputePipeline> { public static void Release(ComputePipeline handle) => wgpuComputePipelineRelease(handle); }
internal readonly record struct BindGroup(nint Value) : IDawnObject<BindGroup> { public static void Release(BindGroup handle) => wgpuBindGroupRelease(handle); }
internal readonly record struct BindGroupLayout(nint Value) : IDawnObject<BindGroupLayout> { public static void Release(BindGroupLayout handle) => wgpuBindGroupLayoutRelease(handle); }
internal readonly record struct CommandEncoder(nint Value) : IDawnObject<CommandEncoder> { public static void Release(CommandEncoder handle) => wgpuCommandEncoderRelease(handle); }
internal readonly record struct CommandBuffer(nint Value) : IDawnObject<CommandBuffer> { public static void Release(CommandBuffer handle) => wgpuCommandBufferRelease(handle); }
internal readonly record struct RenderPassEncoder(nint Value) : IDawnObject<RenderPassEncoder> { public static void Release(RenderPassEncoder handle) => wgpuRenderPassEncoderRelease(handle); }
internal readonly record struct ComputePassEncoder(nint Value) : IDawnObject<ComputePassEncoder> { public static void Release(ComputePassEncoder handle) => wgpuComputePassEncoderRelease(handle); }
internal readonly record struct SharedTextureMemory(nint Value) : IDawnObject<SharedTextureMemory> { public static void Release(SharedTextureMemory handle) => wgpuSharedTextureMemoryRelease(handle); }
internal readonly record struct SharedFence(nint Value) : IDawnObject<SharedFence> { public static void Release(SharedFence handle) => wgpuSharedFenceRelease(handle); }
