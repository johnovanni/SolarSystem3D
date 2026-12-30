using System.Runtime.InteropServices;
using SolarSystem3D.Drawing.Dawn;
using static SolarSystem3D.Drawing.WindowsCards;

namespace SolarSystem3D.Drawing;

/// <summary>A Direct3D 11 texture with a lock (keyed mutex, always with the key 0). It is made with a device of our own, as Dawn does not hand out its textures.</summary>
internal sealed unsafe class WindowsPicture : SharedPicture
{
    private nint _texture;

    private sealed class Maker((uint, uint)? number) : IDisposable
    {
        public nint Device { get; } = OpenDevice(number);
        public void Dispose() => Marshal.Release(Device);
    }

    public WindowsPicture(GraphicsCard card, int width, int height) : base(card, width, height)
    {
        try
        {
            nint device = card.Kept(() => new Maker(card.WindowsNumber)).Device, texture, resource, handle;
            // D3D11_TEXTURE2D_DESC: RGBA of 8 bits, to be drawn on and read by programs, shared with a keyed mutex by an NT handle
            uint* desc = stackalloc uint[] { (uint)width, (uint)height, 1, 1, 28, 1, 0, 0, 0x28, 0, 0x100 | 0x800 };
            Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, uint*, void*, nint*, int>)Method(device, 5))(device, desc, null, &texture)); // ID3D11Device.CreateTexture2D
            _texture = texture;
            Guid resource1 = new("30961379-4609-4a41-998e-54fe567ee0c1");
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(texture, in resource1, out resource));
            try { Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, void*, uint, char*, nint*, int>)Method(resource, 13))(resource, null, 0x80000001 /* read, write */, null, &handle)); } // CreateSharedHandle
            finally { Marshal.Release(resource); }
            Handle = handle;
            Take(handle);
        }
        catch (COMException e) { Dispose(); throw new NoGraphicsException($"The graphics card could not make a picture for the window. ({e.Message.Trim()})", e); }
        catch { Dispose(); throw; }
    }

    private WindowsPicture(GraphicsCard card, int width, int height, nint handle) : base(card, width, height, drawn: true) => Take(handle);

    /// <summary>The same picture on another card object, as the window has it. The handle stays with whoever made it.</summary>
    internal static WindowsPicture Open(GraphicsCard card, nint handle, int width, int height) => new(card, width, height, handle);

    private void Take(nint handle)
    {
        var chain = new SharedTextureMemoryDXGISharedHandleDescriptor { Chain = new() { SType = SType.SharedTextureMemoryDXGISharedHandleDescriptor }, Handle = (void*)handle, UseKeyedMutex = 1 };
        Take(&chain.Chain);
    }

    private protected override void GiveBack()
    {
        if (Handle != 0) CloseHandle(Handle);
        if (_texture != 0) Marshal.Release(_texture);
        _texture = 0;
    }

    [DllImport("kernel32")] private static extern int CloseHandle(nint handle);
}
