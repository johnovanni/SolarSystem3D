using System.Runtime.InteropServices;

namespace SolarSystem3D.Drawing.Dawn;

/// <summary>
/// The functions of webgpu.h that the painters use, under its names. DawnBridgeTests compares each with native/dawn/webgpu.h and looks for it in the libraries of Windows and the Mac.
/// Add one only when it is needed.
/// </summary>
internal static unsafe class DawnFunctions
{
    private const string Lib = DawnLibrary.Name;

    // The card
    [DllImport(Lib)] public static extern Instance wgpuCreateInstance(InstanceDescriptor* descriptor);
    [DllImport(Lib)] public static extern Future wgpuInstanceRequestAdapter(Instance instance, RequestAdapterOptions* options, RequestAdapterCallbackInfo callbackInfo);
    [DllImport(Lib)] public static extern void wgpuInstanceProcessEvents(Instance instance);
    [DllImport(Lib)] public static extern WaitStatus wgpuInstanceWaitAny(Instance instance, nuint futureCount, FutureWaitInfo* futures, ulong timeoutNS);
    [DllImport(Lib)] public static extern void wgpuInstanceRelease(Instance instance);
    [DllImport(Lib)] public static extern Status wgpuAdapterGetInfo(Adapter adapter, AdapterInfo* info);
    [DllImport(Lib)] public static extern void wgpuAdapterInfoFreeMembers(AdapterInfo adapterInfo);
    [DllImport(Lib)] public static extern Status wgpuAdapterGetLimits(Adapter adapter, Limits* limits);
    [DllImport(Lib)] public static extern uint wgpuAdapterHasFeature(Adapter adapter, FeatureName feature);
    [DllImport(Lib)] public static extern Future wgpuAdapterRequestDevice(Adapter adapter, DeviceDescriptor* descriptor, RequestDeviceCallbackInfo callbackInfo);
    [DllImport(Lib)] public static extern void wgpuAdapterRelease(Adapter adapter);
    [DllImport(Lib)] public static extern Queue wgpuDeviceGetQueue(Device device);
    [DllImport(Lib)] public static extern void wgpuDevicePushErrorScope(Device device, ErrorFilter filter);
    [DllImport(Lib)] public static extern Future wgpuDevicePopErrorScope(Device device, PopErrorScopeCallbackInfo callbackInfo);
    [DllImport(Lib)] public static extern void wgpuDeviceDestroy(Device device);
    [DllImport(Lib)] public static extern void wgpuDeviceRelease(Device device);

    // What lies on it
    [DllImport(Lib)] public static extern Buffer wgpuDeviceCreateBuffer(Device device, BufferDescriptor* descriptor);
    [DllImport(Lib)] public static extern Future wgpuBufferMapAsync(Buffer buffer, MapMode mode, nuint offset, nuint size, BufferMapCallbackInfo callbackInfo);
    [DllImport(Lib)] public static extern void* wgpuBufferGetConstMappedRange(Buffer buffer, nuint offset, nuint size);
    [DllImport(Lib)] public static extern void wgpuBufferUnmap(Buffer buffer);
    [DllImport(Lib)] public static extern void wgpuBufferDestroy(Buffer buffer);
    [DllImport(Lib)] public static extern void wgpuBufferRelease(Buffer buffer);
    [DllImport(Lib)] public static extern Texture wgpuDeviceCreateTexture(Device device, TextureDescriptor* descriptor);
    [DllImport(Lib)] public static extern TextureView wgpuTextureCreateView(Texture texture, TextureViewDescriptor* descriptor);
    [DllImport(Lib)] public static extern void wgpuTextureDestroy(Texture texture);
    [DllImport(Lib)] public static extern void wgpuTextureRelease(Texture texture);
    [DllImport(Lib)] public static extern void wgpuTextureViewRelease(TextureView textureView);
    [DllImport(Lib)] public static extern Sampler wgpuDeviceCreateSampler(Device device, SamplerDescriptor* descriptor);
    [DllImport(Lib)] public static extern void wgpuSamplerRelease(Sampler sampler);

    // Programs
    [DllImport(Lib)] public static extern ShaderModule wgpuDeviceCreateShaderModule(Device device, ShaderModuleDescriptor* descriptor);
    [DllImport(Lib)] public static extern void wgpuShaderModuleRelease(ShaderModule shaderModule);
    [DllImport(Lib)] public static extern RenderPipeline wgpuDeviceCreateRenderPipeline(Device device, RenderPipelineDescriptor* descriptor);
    [DllImport(Lib)] public static extern BindGroupLayout wgpuRenderPipelineGetBindGroupLayout(RenderPipeline renderPipeline, uint groupIndex);
    [DllImport(Lib)] public static extern void wgpuRenderPipelineRelease(RenderPipeline renderPipeline);
    [DllImport(Lib)] public static extern ComputePipeline wgpuDeviceCreateComputePipeline(Device device, ComputePipelineDescriptor* descriptor);
    [DllImport(Lib)] public static extern BindGroupLayout wgpuComputePipelineGetBindGroupLayout(ComputePipeline computePipeline, uint groupIndex);
    [DllImport(Lib)] public static extern void wgpuComputePipelineRelease(ComputePipeline computePipeline);
    [DllImport(Lib)] public static extern BindGroup wgpuDeviceCreateBindGroup(Device device, BindGroupDescriptor* descriptor);
    [DllImport(Lib)] public static extern void wgpuBindGroupRelease(BindGroup bindGroup);
    [DllImport(Lib)] public static extern void wgpuBindGroupLayoutRelease(BindGroupLayout bindGroupLayout);

    // Drawing
    [DllImport(Lib)] public static extern CommandEncoder wgpuDeviceCreateCommandEncoder(Device device, void* descriptor);
    [DllImport(Lib)] public static extern RenderPassEncoder wgpuCommandEncoderBeginRenderPass(CommandEncoder commandEncoder, RenderPassDescriptor* descriptor);
    [DllImport(Lib)] public static extern ComputePassEncoder wgpuCommandEncoderBeginComputePass(CommandEncoder commandEncoder, void* descriptor);
    [DllImport(Lib)] public static extern void wgpuCommandEncoderCopyTextureToBuffer(CommandEncoder commandEncoder, TexelCopyTextureInfo* source, TexelCopyBufferInfo* destination, Extent3D* copySize);
    [DllImport(Lib)] public static extern CommandBuffer wgpuCommandEncoderFinish(CommandEncoder commandEncoder, void* descriptor);
    [DllImport(Lib)] public static extern void wgpuCommandEncoderRelease(CommandEncoder commandEncoder);
    [DllImport(Lib)] public static extern void wgpuCommandBufferRelease(CommandBuffer commandBuffer);
    [DllImport(Lib)] public static extern void wgpuRenderPassEncoderSetPipeline(RenderPassEncoder renderPassEncoder, RenderPipeline pipeline);
    [DllImport(Lib)] public static extern void wgpuRenderPassEncoderSetBindGroup(RenderPassEncoder renderPassEncoder, uint groupIndex, BindGroup group, nuint dynamicOffsetCount, uint* dynamicOffsets);
    [DllImport(Lib)] public static extern void wgpuRenderPassEncoderDraw(RenderPassEncoder renderPassEncoder, uint vertexCount, uint instanceCount, uint firstVertex, uint firstInstance);
    [DllImport(Lib)] public static extern void wgpuRenderPassEncoderEnd(RenderPassEncoder renderPassEncoder);
    [DllImport(Lib)] public static extern void wgpuRenderPassEncoderRelease(RenderPassEncoder renderPassEncoder);
    [DllImport(Lib)] public static extern void wgpuComputePassEncoderSetPipeline(ComputePassEncoder computePassEncoder, ComputePipeline pipeline);
    [DllImport(Lib)] public static extern void wgpuComputePassEncoderSetBindGroup(ComputePassEncoder computePassEncoder, uint groupIndex, BindGroup group, nuint dynamicOffsetCount, uint* dynamicOffsets);
    [DllImport(Lib)] public static extern void wgpuComputePassEncoderDispatchWorkgroups(ComputePassEncoder computePassEncoder, uint workgroupCountX, uint workgroupCountY, uint workgroupCountZ);
    [DllImport(Lib)] public static extern void wgpuComputePassEncoderEnd(ComputePassEncoder computePassEncoder);
    [DllImport(Lib)] public static extern void wgpuComputePassEncoderRelease(ComputePassEncoder computePassEncoder);
    [DllImport(Lib)] public static extern void wgpuQueueSubmit(Queue queue, nuint commandCount, CommandBuffer* commands);
    [DllImport(Lib)] public static extern void wgpuQueueWriteBuffer(Queue queue, Buffer buffer, ulong bufferOffset, void* data, nuint size);
    [DllImport(Lib)] public static extern void wgpuQueueWriteTexture(Queue queue, TexelCopyTextureInfo* destination, void* data, nuint dataSize, TexelCopyBufferLayout* dataLayout, Extent3D* writeSize);
    [DllImport(Lib)] public static extern Future wgpuQueueOnSubmittedWorkDone(Queue queue, QueueWorkDoneCallbackInfo callbackInfo);
    [DllImport(Lib)] public static extern void wgpuQueueRelease(Queue queue);

    // Pictures shared with the window: Dawn's own
    [DllImport(Lib)] public static extern SharedTextureMemory wgpuDeviceImportSharedTextureMemory(Device device, SharedTextureMemoryDescriptor* descriptor);
    [DllImport(Lib)] public static extern SharedFence wgpuDeviceImportSharedFence(Device device, SharedFenceDescriptor* descriptor);
    [DllImport(Lib)] public static extern Texture wgpuSharedTextureMemoryCreateTexture(SharedTextureMemory sharedTextureMemory, TextureDescriptor* descriptor);
    [DllImport(Lib)] public static extern Status wgpuSharedTextureMemoryBeginAccess(SharedTextureMemory sharedTextureMemory, Texture texture, SharedTextureMemoryBeginAccessDescriptor* descriptor);
    [DllImport(Lib)] public static extern Status wgpuSharedTextureMemoryEndAccess(SharedTextureMemory sharedTextureMemory, Texture texture, SharedTextureMemoryEndAccessState* descriptor);
    [DllImport(Lib)] public static extern void wgpuSharedTextureMemoryEndAccessStateFreeMembers(SharedTextureMemoryEndAccessState sharedTextureMemoryEndAccessState);
    [DllImport(Lib)] public static extern void wgpuSharedTextureMemoryRelease(SharedTextureMemory sharedTextureMemory);
    [DllImport(Lib)] public static extern void wgpuSharedFenceExportInfo(SharedFence sharedFence, SharedFenceExportInfo* info);
    [DllImport(Lib)] public static extern void wgpuSharedFenceRelease(SharedFence sharedFence);
}
