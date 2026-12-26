using System.Runtime.InteropServices;

namespace SolarSystem3D.Drawing;

/// <summary>Windows' own way of drawing with the processor, "Microsoft Basic Render Driver". It is on every Windows computer, also on one without a graphics card.</summary>
internal static unsafe class WindowsSoftwareCard
{
    /// <summary>The number under which Windows knows it since the computer was started.</summary>
    public static (uint Low, uint High) Number()
    {
        Guid factory4 = new("1bc6ea02-ef36-464f-bf0c-21ca39e5168a"), adapter1 = new("29038f61-3839-4626-91fd-086879011a05");
        nint factory = 0, adapter = 0;
        try
        {
            Marshal.ThrowExceptionForHR(CreateDXGIFactory2(0, &factory4, &factory));
            Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)Method(factory, 27))(factory, &adapter1, &adapter)); // IDXGIFactory4.EnumWarpAdapter
            byte* described = stackalloc byte[312]; // DXGI_ADAPTER_DESC1: 128 letters, 4 numbers, 3 sizes, then the LUID
            Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, void*, int>)Method(adapter, 10))(adapter, described)); // IDXGIAdapter1.GetDesc1
            uint* number = (uint*)(described + 256 + 16 + 24);
            return (number[0], number[1]);
        }
        finally
        {
            if (adapter != 0) Marshal.Release(adapter);
            if (factory != 0) Marshal.Release(factory);
        }
    }

    private static nint Method(nint o, int k) => (*(nint**)o)[k];
    [DllImport("dxgi"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int CreateDXGIFactory2(uint flags, Guid* iid, nint* factory);
}
