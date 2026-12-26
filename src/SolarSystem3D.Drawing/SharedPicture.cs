using SolarSystem3D.Drawing.Dawn;
using static SolarSystem3D.Drawing.Dawn.DawnFunctions;

namespace SolarSystem3D.Drawing;

/// <summary>
/// A picture that the window shows without a copy: a Direct3D 11 texture on Windows, an IOSurface on the Mac. Draw between <see cref="Begin"/> and <see cref="End"/>. The card and the window take
/// turns: on Windows with a lock that belongs to the picture, on the Mac by waiting for each other's counters.
/// </summary>
public abstract unsafe class SharedPicture : Target, IDisposable
{
    private readonly GraphicsCard _card;
    private Owned<SharedTextureMemory>? _memory;
    private Owned<Texture>? _texture;
    private Owned<TextureView>? _view;
    private bool _drawn, _open, _gone;

    public override int Width { get; }
    public override int Height { get; }
    internal override TextureView View => _view!;

    /// <summary>What the system knows the picture by: a handle of Windows (NT handle), or an IOSurface.</summary>
    public nint Handle { get; private protected set; }

    /// <summary>On the Mac: the window has to wait until this event has this value. Known after <see cref="End"/>.</summary>
    public (nint Event, ulong Value) Drawn { get; private set; }

    /// <summary>On the Mac: the window has to give this event this value when it has read the picture. Known after <see cref="End"/>.</summary>
    public (nint Event, ulong Value) Seen { get; private set; }

    public static SharedPicture Make(GraphicsCard card, int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(Math.Max(width, height), card.LargestPicture);
        return OperatingSystem.IsMacOS() ? new MacPicture(card, width, height) : new WindowsPicture(card, width, height);
    }

    /// <param name="drawn">There is already something in it.</param>
    private protected SharedPicture(GraphicsCard card, int width, int height, bool drawn = false) => (_card, Width, Height, _drawn) = (card, width, height, drawn);

    /// <summary>Tells Dawn what the picture is.</summary>
    private protected void Take(ChainedStruct* what)
    {
        var d = new SharedTextureMemoryDescriptor { NextInChain = what };
        _memory = new(wgpuDeviceImportSharedTextureMemory(_card.Device, &d), "a picture for the window");
        _texture = new(wgpuSharedTextureMemoryCreateTexture(_memory, null), "a picture for the window");
        _view = _texture.MakeView();
    }

    public void Begin()
    {
        var d = new SharedTextureMemoryBeginAccessDescriptor { Initialized = _drawn ? 1u : 0 };
        SharedFence fence = default;
        ulong value = Seen.Value;
        if (_drawn && Seen.Event != 0)
        {
            fence = _card.Kept(() => new MacTurns(_card)).Fence;
            d.FenceCount = d.SignaledValueCount = 1;
            d.Fences = &fence;
            d.SignaledValues = &value;
        }
        if (wgpuSharedTextureMemoryBeginAccess(_memory!, _texture!, &d) != Status.Success) throw Refused("begun");
        _open = true;
    }

    /// <summary>The card works on the picture from now on, and the window can take it.</summary>
    public void End()
    {
        _open = false;
        SharedTextureMemoryEndAccessState state;
        if (wgpuSharedTextureMemoryEndAccess(_memory!, _texture!, &state) != Status.Success) throw Refused("ended");
        _drawn = true;
        try
        {
            if (!OperatingSystem.IsMacOS()) return;
            if (state.FenceCount == 0) throw Refused("ended with a sign for the window");
            var metal = new SharedFenceMTLSharedEventExportInfo { Chain = new() { SType = SType.SharedFenceMTLSharedEventExportInfo } };
            var info = new SharedFenceExportInfo { NextInChain = &metal.Chain };
            nuint last = state.FenceCount - 1;
            wgpuSharedFenceExportInfo(state.Fences[last], &info);
            Drawn = ((nint)metal.SharedEvent, state.SignaledValues[last]);
            Seen = _card.Kept(() => new MacTurns(_card)).Next();
        }
        finally { wgpuSharedTextureMemoryEndAccessStateFreeMembers(state); }
    }

    private NoGraphicsException Refused(string what) => new($"A picture for the window could not be {what}.");

    /// <summary>Red, green, blue and opacity of every dot. Between <see cref="Begin"/> and <see cref="End"/>, for tests.</summary>
    internal byte[] Read() => PictureTarget.Read(_card, _texture!, Width, Height);

    /// <summary>Gives back what belongs to the card, which is about to close. The window can go on showing the picture.</summary>
    public void LeaveCard()
    {
        if (_open && !_card.IsLost) End();
        _open = false;
        _view?.Dispose();
        _texture?.Dispose();
        _memory?.Dispose();
    }

    /// <summary>Gives everything back. The window must have let go of the picture.</summary>
    public void Dispose()
    {
        LeaveCard();
        if (_gone) return;
        _gone = true;
        GiveBack();
        Handle = 0;
    }

    private protected abstract void GiveBack();
}
