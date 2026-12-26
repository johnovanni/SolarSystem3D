namespace SolarSystem3D.Drawing.Dawn;

// The numbers of webgpu.h, under its names without the prefix WGPU. DawnBridgeTests compares each with native/dawn/webgpu.h.

internal enum Status : uint { Success = 1, Error = 2 }
internal enum CallbackMode : uint { WaitAnyOnly = 1, AllowProcessEvents = 2, AllowSpontaneous = 3 }
internal enum WaitStatus : uint { Success = 1, TimedOut = 2, Error = 3 }
internal enum InstanceFeatureName : uint { TimedWaitAny = 1 }
internal enum FeatureLevel : uint { Undefined = 0, Compatibility = 1, Core = 2 }
internal enum PowerPreference : uint { Undefined = 0, LowPower = 1, HighPerformance = 2 }
internal enum BackendType : uint { Undefined = 0, D3D11 = 3, D3D12 = 4, Metal = 5 }
internal enum AdapterType : uint { DiscreteGPU = 1, IntegratedGPU = 2, CPU = 3, Unknown = 4 }
internal enum RequestAdapterStatus : uint { Success = 1 }
internal enum RequestDeviceStatus : uint { Success = 1 }
internal enum MapAsyncStatus : uint { Success = 1 }
internal enum QueueWorkDoneStatus : uint { Success = 1 }
internal enum PopErrorScopeStatus : uint { Success = 1 }
internal enum DeviceLostReason : uint { Unknown = 1, Destroyed = 2, CallbackCancelled = 3, FailedCreation = 4 }
internal enum ErrorType : uint { NoError = 1, Validation = 2, OutOfMemory = 3, Internal = 4, Unknown = 5 }
internal enum ErrorFilter : uint { Validation = 1, OutOfMemory = 2, Internal = 3 }

internal enum FeatureName : uint
{
    /// <summary>These three are Dawn's own.</summary>
    SharedTextureMemoryDXGISharedHandle = 0x50022,
    SharedTextureMemoryIOSurface = 0x50024,
    SharedFenceMTLSharedEvent = 0x5002A,
}

/// <summary>Which struct hangs on a chain.</summary>
internal enum SType : uint
{
    ShaderSourceWGSL = 2,
    /// <summary>These are Dawn's own.</summary>
    RequestAdapterOptionsLUID = 0x5000C,
    SharedTextureMemoryDXGISharedHandleDescriptor = 0x50021,
    SharedTextureMemoryIOSurfaceDescriptor = 0x50023,
    SharedFenceMTLSharedEventDescriptor = 0x50032,
    SharedFenceMTLSharedEventExportInfo = 0x50033,
}

internal enum SharedFenceType : uint { MTLSharedEvent = 5 }

internal enum OptionalBool : uint { False = 0, True = 1, Undefined = 2 }
internal enum TextureFormat : uint { Undefined = 0, R8Unorm = 1, RGBA8Unorm = 0x16, RGBA8UnormSrgb = 0x17, BGRA8Unorm = 0x1B, BGRA8UnormSrgb = 0x1C, RGBA16Float = 0x28, Depth32Float = 0x30 }
internal enum TextureDimension : uint { Undefined = 0, _2D = 2 }
internal enum TextureViewDimension : uint { Undefined = 0, _2D = 2 }
internal enum TextureAspect : uint { Undefined = 0, All = 1 }
internal enum AddressMode : uint { Undefined = 0, ClampToEdge = 1, Repeat = 2 }
internal enum FilterMode : uint { Undefined = 0, Nearest = 1, Linear = 2 }
internal enum MipmapFilterMode : uint { Undefined = 0, Nearest = 1, Linear = 2 }
internal enum CompareFunction : uint { Undefined = 0, Greater = 5, GreaterEqual = 7, Always = 8 }
internal enum StencilOperation : uint { Undefined = 0 }
internal enum PrimitiveTopology : uint { Undefined = 0, TriangleList = 4 }
internal enum IndexFormat : uint { Undefined = 0 }
internal enum FrontFace : uint { Undefined = 0, CCW = 1 }
internal enum CullMode : uint { Undefined = 0, None = 1, Back = 3 }
internal enum BlendOperation : uint { Undefined = 0, Add = 1 }
internal enum BlendFactor : uint { Undefined = 0, Zero = 1, One = 2, OneMinusSrcAlpha = 6 }
internal enum LoadOp : uint { Undefined = 0, Load = 1, Clear = 2 }
internal enum StoreOp : uint { Undefined = 0, Store = 1, Discard = 2 }

[Flags] internal enum BufferUsage : ulong { None = 0, MapRead = 1, CopySrc = 4, CopyDst = 8, Uniform = 0x40, Storage = 0x80 }
[Flags] internal enum TextureUsage : ulong { None = 0, CopySrc = 1, CopyDst = 2, TextureBinding = 4, StorageBinding = 8, RenderAttachment = 0x10 }
[Flags] internal enum MapMode : ulong { None = 0, Read = 1 }
[Flags] internal enum ColorWriteMask : ulong { None = 0, All = 0xF }
