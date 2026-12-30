using System.Runtime.InteropServices;

namespace SolarSystem3D.Drawing.Dawn;

// The structs of webgpu.h, with its fields in its order and under its names without the prefix WGPU. DawnBridgeTests compares each with native/dawn/webgpu.h.
// A function pointer is a delegate* here; a chain of extras is a ChainedStruct*.

[StructLayout(LayoutKind.Sequential)] internal unsafe struct StringView { public byte* Data; public nuint Length; public override readonly string ToString() => DawnLibrary.Text(this); }
[StructLayout(LayoutKind.Sequential)] internal unsafe struct ChainedStruct { public ChainedStruct* Next; public SType SType; }
[StructLayout(LayoutKind.Sequential)] internal struct Origin3D { public uint X, Y, Z; }
[StructLayout(LayoutKind.Sequential)] internal struct Extent3D { public uint Width, Height, DepthOrArrayLayers; }
[StructLayout(LayoutKind.Sequential)] internal struct Color { public double R, G, B, A; }
[StructLayout(LayoutKind.Sequential)] internal struct Future { public ulong Id; }
[StructLayout(LayoutKind.Sequential)] internal struct FutureWaitInfo { public Future Future; public uint Completed; }

// ------------------------------------------------------------------ the card

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct InstanceDescriptor { public ChainedStruct* NextInChain; public nuint RequiredFeatureCount; public InstanceFeatureName* RequiredFeatures; public void* RequiredLimits; }

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct RequestAdapterOptions
{
    public ChainedStruct* NextInChain; public FeatureLevel FeatureLevel; public PowerPreference PowerPreference; public uint ForceFallbackAdapter; public BackendType BackendType;
    public void* CompatibleSurface;
}

/// <summary>Dawn's own: the card that has this number in Windows.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct RequestAdapterOptionsLUID { public ChainedStruct Chain; public uint AdapterLUIDLowPart, AdapterLUIDHighPart; }

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct RequestAdapterCallbackInfo
{
    public ChainedStruct* NextInChain; public CallbackMode Mode; public delegate* unmanaged<RequestAdapterStatus, Adapter, StringView, void*, void*, void> Callback;
    public void* Userdata1, Userdata2;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct RequestDeviceCallbackInfo
{
    public ChainedStruct* NextInChain; public CallbackMode Mode; public delegate* unmanaged<RequestDeviceStatus, Device, StringView, void*, void*, void> Callback;
    public void* Userdata1, Userdata2;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct DeviceLostCallbackInfo
{
    public ChainedStruct* NextInChain; public CallbackMode Mode; public delegate* unmanaged<Device*, DeviceLostReason, StringView, void*, void*, void> Callback;
    public void* Userdata1, Userdata2;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct UncapturedErrorCallbackInfo
{
    public ChainedStruct* NextInChain; public delegate* unmanaged<Device*, ErrorType, StringView, void*, void*, void> Callback;
    public void* Userdata1, Userdata2;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct PopErrorScopeCallbackInfo
{
    public ChainedStruct* NextInChain; public CallbackMode Mode; public delegate* unmanaged<PopErrorScopeStatus, ErrorType, StringView, void*, void*, void> Callback;
    public void* Userdata1, Userdata2;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct BufferMapCallbackInfo
{
    public ChainedStruct* NextInChain; public CallbackMode Mode; public delegate* unmanaged<MapAsyncStatus, StringView, void*, void*, void> Callback;
    public void* Userdata1, Userdata2;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct QueueWorkDoneCallbackInfo
{
    public ChainedStruct* NextInChain; public CallbackMode Mode; public delegate* unmanaged<QueueWorkDoneStatus, StringView, void*, void*, void> Callback;
    public void* Userdata1, Userdata2;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct AdapterInfo
{
    public ChainedStruct* NextInChain; public StringView Vendor, Architecture, Device, Description; public BackendType BackendType; public AdapterType AdapterType;
    public uint VendorID, DeviceID, SubgroupMinSize, SubgroupMaxSize;
}

[StructLayout(LayoutKind.Sequential)] internal unsafe struct QueueDescriptor { public ChainedStruct* NextInChain; public StringView Label; }

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct DeviceDescriptor
{
    public ChainedStruct* NextInChain; public StringView Label; public nuint RequiredFeatureCount; public FeatureName* RequiredFeatures; public Limits* RequiredLimits;
    public QueueDescriptor DefaultQueue; public DeviceLostCallbackInfo DeviceLostCallbackInfo; public UncapturedErrorCallbackInfo UncapturedErrorCallbackInfo;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct Limits
{
    public ChainedStruct* NextInChain;
    public uint MaxTextureDimension1D, MaxTextureDimension2D, MaxTextureDimension3D, MaxTextureArrayLayers, MaxBindGroups, MaxBindGroupsPlusVertexBuffers, MaxBindingsPerBindGroup,
        MaxDynamicUniformBuffersPerPipelineLayout, MaxDynamicStorageBuffersPerPipelineLayout, MaxSampledTexturesPerShaderStage, MaxSamplersPerShaderStage, MaxStorageBuffersPerShaderStage,
        MaxStorageTexturesPerShaderStage, MaxUniformBuffersPerShaderStage;
    public ulong MaxUniformBufferBindingSize, MaxStorageBufferBindingSize;
    public uint MinUniformBufferOffsetAlignment, MinStorageBufferOffsetAlignment, MaxVertexBuffers;
    public ulong MaxBufferSize;
    public uint MaxVertexAttributes, MaxVertexBufferArrayStride, MaxInterStageShaderVariables, MaxColorAttachments, MaxColorAttachmentBytesPerSample, MaxComputeWorkgroupStorageSize,
        MaxComputeInvocationsPerWorkgroup, MaxComputeWorkgroupSizeX, MaxComputeWorkgroupSizeY, MaxComputeWorkgroupSizeZ, MaxComputeWorkgroupsPerDimension, MaxImmediateSize;
}

// ------------------------------------------------------------------ what lies on the card

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct BufferDescriptor { public ChainedStruct* NextInChain; public StringView Label; public BufferUsage Usage; public ulong Size; public uint MappedAtCreation; }

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct TextureDescriptor
{
    public ChainedStruct* NextInChain; public StringView Label; public TextureUsage Usage; public TextureDimension Dimension; public Extent3D Size; public TextureFormat Format;
    public uint MipLevelCount, SampleCount; public nuint ViewFormatCount; public TextureFormat* ViewFormats;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct TextureViewDescriptor
{
    public ChainedStruct* NextInChain; public StringView Label; public TextureFormat Format; public TextureViewDimension Dimension; public uint BaseMipLevel, MipLevelCount, BaseArrayLayer, ArrayLayerCount;
    public TextureAspect Aspect; public TextureUsage Usage;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct SamplerDescriptor
{
    public ChainedStruct* NextInChain; public StringView Label; public AddressMode AddressModeU, AddressModeV, AddressModeW; public FilterMode MagFilter, MinFilter; public MipmapFilterMode MipmapFilter;
    public float LodMinClamp, LodMaxClamp; public CompareFunction Compare; public ushort MaxAnisotropy;
}

[StructLayout(LayoutKind.Sequential)] internal struct TexelCopyBufferLayout { public ulong Offset; public uint BytesPerRow, RowsPerImage; }
[StructLayout(LayoutKind.Sequential)] internal struct TexelCopyBufferInfo { public TexelCopyBufferLayout Layout; public Buffer Buffer; }
[StructLayout(LayoutKind.Sequential)] internal struct TexelCopyTextureInfo { public Texture Texture; public uint MipLevel; public Origin3D Origin; public TextureAspect Aspect; }

// ------------------------------------------------------------------ programs

[StructLayout(LayoutKind.Sequential)] internal unsafe struct ShaderModuleDescriptor { public ChainedStruct* NextInChain; public StringView Label; }
[StructLayout(LayoutKind.Sequential)] internal struct ShaderSourceWGSL { public ChainedStruct Chain; public StringView Code; }

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct VertexState
{ public ChainedStruct* NextInChain; public ShaderModule Module; public StringView EntryPoint; public nuint ConstantCount; public void* Constants; public nuint BufferCount; public void* Buffers; }

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct FragmentState
{ public ChainedStruct* NextInChain; public ShaderModule Module; public StringView EntryPoint; public nuint ConstantCount; public void* Constants; public nuint TargetCount; public ColorTargetState* Targets; }

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct ComputeState { public ChainedStruct* NextInChain; public ShaderModule Module; public StringView EntryPoint; public nuint ConstantCount; public void* Constants; }

[StructLayout(LayoutKind.Sequential)] internal struct BlendComponent { public BlendOperation Operation; public BlendFactor SrcFactor, DstFactor; }
[StructLayout(LayoutKind.Sequential)] internal struct BlendState { public BlendComponent Color, Alpha; }
[StructLayout(LayoutKind.Sequential)] internal unsafe struct ColorTargetState { public ChainedStruct* NextInChain; public TextureFormat Format; public BlendState* Blend; public ColorWriteMask WriteMask; }

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct PrimitiveState
{ public ChainedStruct* NextInChain; public PrimitiveTopology Topology; public IndexFormat StripIndexFormat; public FrontFace FrontFace; public CullMode CullMode; public uint UnclippedDepth; }

[StructLayout(LayoutKind.Sequential)] internal struct StencilFaceState { public CompareFunction Compare; public StencilOperation FailOp, DepthFailOp, PassOp; }

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct DepthStencilState
{
    public ChainedStruct* NextInChain; public TextureFormat Format; public OptionalBool DepthWriteEnabled; public CompareFunction DepthCompare; public StencilFaceState StencilFront, StencilBack;
    public uint StencilReadMask, StencilWriteMask; public int DepthBias; public float DepthBiasSlopeScale, DepthBiasClamp;
}

[StructLayout(LayoutKind.Sequential)] internal unsafe struct MultisampleState { public ChainedStruct* NextInChain; public uint Count, Mask, AlphaToCoverageEnabled; }

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct RenderPipelineDescriptor
{
    public ChainedStruct* NextInChain; public StringView Label; public void* Layout; public VertexState Vertex; public PrimitiveState Primitive; public DepthStencilState* DepthStencil;
    public MultisampleState Multisample; public FragmentState* Fragment;
}

[StructLayout(LayoutKind.Sequential)] internal unsafe struct ComputePipelineDescriptor { public ChainedStruct* NextInChain; public StringView Label; public void* Layout; public ComputeState Compute; }

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct BindGroupEntry { public ChainedStruct* NextInChain; public uint Binding; public Buffer Buffer; public ulong Offset, Size; public Sampler Sampler; public TextureView TextureView; }

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct BindGroupDescriptor { public ChainedStruct* NextInChain; public StringView Label; public BindGroupLayout Layout; public nuint EntryCount; public BindGroupEntry* Entries; }

// ------------------------------------------------------------------ drawing

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct RenderPassColorAttachment
{ public ChainedStruct* NextInChain; public TextureView View; public uint DepthSlice; public TextureView ResolveTarget; public LoadOp LoadOp; public StoreOp StoreOp; public Color ClearValue; }

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct RenderPassDepthStencilAttachment
{
    public ChainedStruct* NextInChain; public TextureView View; public LoadOp DepthLoadOp; public StoreOp DepthStoreOp; public float DepthClearValue; public uint DepthReadOnly;
    public LoadOp StencilLoadOp; public StoreOp StencilStoreOp; public uint StencilClearValue, StencilReadOnly;
}

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct RenderPassDescriptor
{
    public ChainedStruct* NextInChain; public StringView Label; public nuint ColorAttachmentCount; public RenderPassColorAttachment* ColorAttachments;
    public RenderPassDepthStencilAttachment* DepthStencilAttachment; public void* OcclusionQuerySet; public void* TimestampWrites;
}

// ------------------------------------------------------------------ pictures shared with the window: Dawn's own

[StructLayout(LayoutKind.Sequential)] internal unsafe struct SharedTextureMemoryDescriptor { public ChainedStruct* NextInChain; public StringView Label; }
[StructLayout(LayoutKind.Sequential)] internal unsafe struct SharedTextureMemoryDXGISharedHandleDescriptor { public ChainedStruct Chain; public void* Handle; public uint UseKeyedMutex; }
[StructLayout(LayoutKind.Sequential)] internal unsafe struct SharedTextureMemoryIOSurfaceDescriptor { public ChainedStruct Chain; public void* IoSurface; public uint AllowStorageBinding; }
[StructLayout(LayoutKind.Sequential)] internal unsafe struct SharedFenceDescriptor { public ChainedStruct* NextInChain; public StringView Label; }
[StructLayout(LayoutKind.Sequential)] internal unsafe struct SharedFenceMTLSharedEventDescriptor { public ChainedStruct Chain; public void* SharedEvent; }
[StructLayout(LayoutKind.Sequential)] internal unsafe struct SharedFenceMTLSharedEventExportInfo { public ChainedStruct Chain; public void* SharedEvent; }
[StructLayout(LayoutKind.Sequential)] internal unsafe struct SharedFenceExportInfo { public ChainedStruct* NextInChain; public SharedFenceType Type; }

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct SharedTextureMemoryBeginAccessDescriptor
{ public ChainedStruct* NextInChain; public uint ConcurrentRead, Initialized; public nuint FenceCount; public SharedFence* Fences; public nuint SignaledValueCount; public ulong* SignaledValues; }

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct SharedTextureMemoryEndAccessState
{ public ChainedStruct* NextInChain; public uint Initialized; public nuint FenceCount; public SharedFence* Fences; public nuint SignaledValueCount; public ulong* SignaledValues; }
