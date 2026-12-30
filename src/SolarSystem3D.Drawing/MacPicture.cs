using System.Runtime.InteropServices;
using SolarSystem3D.Drawing.Dawn;
using static SolarSystem3D.Drawing.Dawn.DawnFunctions;

namespace SolarSystem3D.Drawing;

/// <summary>An IOSurface of the Mac.</summary>
internal sealed unsafe class MacPicture : SharedPicture
{
    public MacPicture(GraphicsCard card, int width, int height) : base(card, width, height)
    {
        Handle = Mac.MakeSurface(width, height);
        try
        {
            var chain = new SharedTextureMemoryIOSurfaceDescriptor { Chain = new() { SType = SType.SharedTextureMemoryIOSurfaceDescriptor }, IoSurface = (void*)Handle };
            Take(&chain.Chain);
        }
        catch { Dispose(); throw; }
    }

    private protected override void GiveBack() => Mac.CFRelease(Handle);
}

/// <summary>The counter that the window raises when it has read a picture, one for all pictures of a card.</summary>
internal sealed unsafe class MacTurns : IDisposable
{
    private readonly nint _event;
    private readonly Owned<SharedFence> _fence;
    private ulong _last;

    public SharedFence Fence => _fence;

    public MacTurns(GraphicsCard card)
    {
        nint device = Mac.MTLCreateSystemDefaultDevice();
        _event = Mac.Send(device, "newSharedEvent");
        Mac.Send(device, "release");
        if (_event == 0) throw new NoGraphicsException("The Mac could not make a counter for its pictures.");
        var metal = new SharedFenceMTLSharedEventDescriptor { Chain = new() { SType = SType.SharedFenceMTLSharedEventDescriptor }, SharedEvent = (void*)_event };
        var d = new SharedFenceDescriptor { NextInChain = &metal.Chain };
        _fence = new(wgpuDeviceImportSharedFence(card.Device, &d), "a counter for the window");
    }

    public (nint, ulong) Next() => (_event, ++_last);

    public void Dispose()
    {
        _fence.Dispose();
        Mac.Send(_event, "release");
    }
}

/// <summary>The few functions of the Mac's system that are needed.</summary>
public static unsafe class Mac
{
    private const string CF = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation", IO = "/System/Library/Frameworks/IOSurface.framework/IOSurface",
        Metal = "/System/Library/Frameworks/Metal.framework/Metal", ObjC = "/usr/lib/libobjc.A.dylib";

    /// <summary>Keeps an object of the Mac's system until <see cref="Release"/>.</summary>
    public static void Retain(nint o) => Send(o, "retain");
    public static void Release(nint o) => Send(o, "release");

    internal static nint MakeSurface(int width, int height)
    {
        nint cf = NativeLibrary.Load(CF), io = NativeLibrary.Load(IO);
        nint d = CFDictionaryCreateMutable(0, 0, NativeLibrary.GetExport(cf, "kCFTypeDictionaryKeyCallBacks"), NativeLibrary.GetExport(cf, "kCFTypeDictionaryValueCallBacks"));
        int stride = (width * 4 + 255) & ~255;
        foreach (var (key, value) in new[] { ("kIOSurfaceWidth", width), ("kIOSurfaceHeight", height), ("kIOSurfaceBytesPerElement", 4), ("kIOSurfaceBytesPerRow", stride), ("kIOSurfaceAllocSize", stride * height), ("kIOSurfacePixelFormat", 0x42475241 /* BGRA */) })
        {
            int v = value;
            nint number = CFNumberCreate(0, 3 /* of 32 bits */, &v);
            CFDictionarySetValue(d, *(nint*)NativeLibrary.GetExport(io, key), number);
            CFRelease(number);
        }
        nint surface = IOSurfaceCreate(d);
        CFRelease(d);
        return surface != 0 ? surface : throw new NoGraphicsException("The Mac could not make a picture for the window.");
    }

    internal static nint Send(nint o, string selector) => objc_msgSend(o, sel_registerName(selector));

    [DllImport(CF)] private static extern nint CFDictionaryCreateMutable(nint allocator, nint capacity, nint keys, nint values);
    [DllImport(CF)] private static extern void CFDictionarySetValue(nint dictionary, nint key, nint value);
    [DllImport(CF)] private static extern nint CFNumberCreate(nint allocator, nint type, void* value);
    [DllImport(CF)] internal static extern void CFRelease(nint o);
    [DllImport(IO)] private static extern nint IOSurfaceCreate(nint properties);
    [DllImport(Metal)] internal static extern nint MTLCreateSystemDefaultDevice();
    [DllImport(ObjC)] private static extern nint sel_registerName(string name);
    [DllImport(ObjC)] private static extern nint objc_msgSend(nint o, nint selector);
}
