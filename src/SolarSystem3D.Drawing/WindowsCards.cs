using System.Runtime.InteropServices;

namespace SolarSystem3D.Drawing;

/// <summary>The graphics cards as Windows knows them: each has a number (LUID) from the start of the computer until its end.</summary>
internal static unsafe class WindowsCards
{
    /// <summary>
    /// Windows' own way of drawing with the processor, "Microsoft Basic Render Driver". It is on every Windows computer, also on one without a graphics card.
    /// </summary>
    public static (uint Low, uint High) SoftwareNumber()
    {
        Guid iid = Adapter1;
        nint adapter = 0;
        using var factory = new Factory();
        Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)Method(factory.Pointer, 27))(factory.Pointer, &iid, &adapter)); // IDXGIFactory4.EnumWarpAdapter
        try
        {
            byte* described = stackalloc byte[312]; // DXGI_ADAPTER_DESC1: 128 letters, 4 numbers, 3 sizes, then the LUID
            Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, void*, int>)Method(adapter, 10))(adapter, described)); // IDXGIAdapter1.GetDesc1
            uint* number = (uint*)(described + 256 + 16 + 24);
            return (number[0], number[1]);
        }
        finally { Marshal.Release(adapter); }
    }

    /// <summary>A Direct3D 11 device on the card with this number, or on the first one.</summary>
    public static nint OpenDevice((uint Low, uint High)? number)
    {
        nint adapter = 0, device;
        if (number is { } n)
        {
            Guid iid = Adapter1;
            using var factory = new Factory();
            Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, ulong, Guid*, nint*, int>)Method(factory.Pointer, 26))(factory.Pointer, n.Low | (ulong)n.High << 32, &iid, &adapter)); // EnumAdapterByLuid
        }
        try
        {
            Marshal.ThrowExceptionForHR(D3D11CreateDevice(adapter, adapter != 0 ? 0u : 1 /* hardware */, 0, 0x20 /* also BGRA */, null, 0, 7, &device, null, null));
            return device;
        }
        finally { if (adapter != 0) Marshal.Release(adapter); }
    }

    /// <summary>A function of a COM object, by its place in the table.</summary>
    public static nint Method(nint o, int k) => (*(nint**)o)[k];

    private static readonly Guid Adapter1 = new("29038f61-3839-4626-91fd-086879011a05");

    private readonly ref struct Factory
    {
        public readonly nint Pointer;
        public Factory()
        {
            Guid factory4 = new("1bc6ea02-ef36-464f-bf0c-21ca39e5168a");
            nint made;
            Marshal.ThrowExceptionForHR(CreateDXGIFactory2(0, &factory4, &made));
            Pointer = made;
        }
        public void Dispose() => Marshal.Release(Pointer);
    }

    [DllImport("dxgi"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int CreateDXGIFactory2(uint flags, Guid* iid, nint* factory);
    [DllImport("d3d11"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int D3D11CreateDevice(nint adapter, uint type, nint software, uint flags, void* levels, uint count, uint sdk, nint* device, void* level, nint* context);
}
