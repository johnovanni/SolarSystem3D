using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using SolarSystem3D.Drawing.Dawn;
using static SolarSystem3D.Drawing.Dawn.DawnFunctions;

namespace SolarSystem3D.Drawing;

public enum CardChoice
{
    /// <summary>The fastest one of this computer.</summary>
    Best,
    /// <summary>None: the processor does the work. Slow, but there is one on every Windows computer.</summary>
    Software,
}

/// <summary>
/// The graphics card, opened for drawing. Use it on one thread at a time. It can be lost at any moment, for example when the computer has slept: then <see cref="Lost"/> is raised by
/// <see cref="Tend"/>, all that was made with it is worth nothing, and a new one has to be opened.
/// </summary>
public sealed unsafe class GraphicsCard : IDisposable
{
    private const ulong Patience = 20_000_000_000; // nanoseconds
    private static readonly ConcurrentDictionary<nint, GraphicsCard> Open_ = new(); // by the number that Dawn's calls bring back
    private static long _lastNumber;

    private readonly nint _number = (nint)Interlocked.Increment(ref _lastNumber);
    private readonly Owned<Instance> _instance;
    private Owned<Adapter>? _adapter;
    private Owned<Device>? _device;
    private Owned<Queue>? _queue;
    private Canvas? _canvas;
    private volatile string? _lost;
    private string? _trouble;
    private readonly Dictionary<Type, IDisposable> _kept = [];
    private bool _lostSaid, _closing;

    /// <summary>For people: "Intel(R) Iris(R) Xe Graphics".</summary>
    public string Name { get; private set; } = "";
    /// <summary>For a report: the name, the way it is used, and its driver.</summary>
    public string Description { get; private set; } = "";
    /// <summary>There is no card: the processor does the work.</summary>
    public bool IsSoftware { get; private set; }
    /// <summary>The most dots that a picture can have on a side.</summary>
    public int LargestPicture { get; private set; }

    public bool IsLost => _lost is not null;
    /// <summary>Raised once, by <see cref="Tend"/>.</summary>
    public event EventHandler? Lost;

    /// <summary>How a dot of a finished picture is stored: as the window of this system takes it.</summary>
    internal TextureFormat Format { get; } = OperatingSystem.IsMacOS() ? TextureFormat.BGRA8Unorm : TextureFormat.RGBA8Unorm;
    internal Device Device => _device!.Handle;
    internal Queue Queue => _queue!.Handle;
    /// <summary>The number that Windows knows the card by, if it was asked for by its number.</summary>
    internal (uint Low, uint High)? WindowsNumber { get; }
    /// <summary>What every program is told about the picture that is being made.</summary>
    internal Owned<Dawn.Buffer> Scene { get; private set; } = null!;

    /// <exception cref="NoGraphicsException">This computer has no card that can be used, or a file is missing. The message is for the user.</exception>
    public static GraphicsCard Open(CardChoice choice = CardChoice.Best)
    {
        DawnLibrary.Load();
        return new GraphicsCard(choice == CardChoice.Best ? null : OperatingSystem.IsWindows() ? WindowsCards.SoftwareNumber() : throw new NoGraphicsException("Drawing without a graphics card is there on Windows only."));
    }

    /// <summary>Opens the card that the window is drawn with: on a computer with two, a picture can be handed over only on the same one.</summary>
    /// <param name="windowsNumber">The number that Windows knows it by (LUID, 8 bytes), or null for the best card.</param>
    /// <exception cref="NoGraphicsException">As above.</exception>
    public static GraphicsCard Open(byte[]? windowsNumber)
    {
        DawnLibrary.Load();
        return new GraphicsCard(windowsNumber is { Length: 8 } n && OperatingSystem.IsWindows() ? (BitConverter.ToUInt32(n, 0), BitConverter.ToUInt32(n, 4)) : null);
    }

    private GraphicsCard((uint Low, uint High)? number)
    {
        WindowsNumber = number;
        var timed = InstanceFeatureName.TimedWaitAny;
        var instance = new InstanceDescriptor { RequiredFeatureCount = 1, RequiredFeatures = &timed };
        _instance = new(wgpuCreateInstance(&instance), "a beginning");
        Open_[_number] = this;
        try
        {
            FindAdapter();
            FindDevice();
            _queue = new(wgpuDeviceGetQueue(Device), "a queue");
            Scene = this.MakeBuffer((ulong)sizeof(SceneNumbers), BufferUsage.Uniform);
        }
        catch { Dispose(); throw; }
    }

    private void FindAdapter()
    {
        var options = new RequestAdapterOptions
        {
            FeatureLevel = FeatureLevel.Core, PowerPreference = PowerPreference.HighPerformance, BackendType = OperatingSystem.IsMacOS() ? BackendType.Metal : BackendType.D3D11,
        };
        var numbered = new RequestAdapterOptionsLUID { Chain = new() { SType = SType.RequestAdapterOptionsLUID } };
        if (WindowsNumber is { } n)
        {
            (numbered.AdapterLUIDLowPart, numbered.AdapterLUIDHighPart) = n;
            options.NextInChain = &numbered.Chain; // Dawn's "fallback" is never one of Direct3D
        }
        var answer = new Answer();
        Wait(wgpuInstanceRequestAdapter(_instance, &options, new() { Mode = CallbackMode.WaitAnyOnly, Callback = &AdapterFound, Userdata1 = answer.Hand() }), answer);
        if (answer.Object == 0) throw new NoGraphicsException($"No graphics card was found that this app can draw with. ({answer.Text.Trim()})");
        _adapter = new(new Adapter(answer.Object), "an adapter");
        AdapterInfo info;
        if (wgpuAdapterGetInfo(_adapter, &info) != Status.Success) return;
        Name = info.Device.ToString();
        IsSoftware = info.AdapterType == AdapterType.CPU;
        Description = $"{Name}, {info.BackendType}, {info.AdapterType}, {info.Description}";
        wgpuAdapterInfoFreeMembers(info);
    }

    private void FindDevice()
    {
        var features = stackalloc FeatureName[3];
        nuint count = 0;
        foreach (var f in new[] { FeatureName.SharedTextureMemoryDXGISharedHandle, FeatureName.SharedTextureMemoryIOSurface, FeatureName.SharedFenceMTLSharedEvent })
            if (wgpuAdapterHasFeature(_adapter!, f) != 0) features[count++] = f;
        Limits limits = new(); // as much as the card can do, not the least that all can
        if (wgpuAdapterGetLimits(_adapter!, &limits) != Status.Success) throw new NoGraphicsException("The graphics card does not say what it can do.");
        LargestPicture = (int)limits.MaxTextureDimension2D;
        var asked = new DeviceDescriptor
        {
            RequiredFeatureCount = count, RequiredFeatures = features, RequiredLimits = &limits,
            DeviceLostCallbackInfo = new() { Mode = CallbackMode.AllowSpontaneous, Callback = &DeviceLost, Userdata1 = (void*)_number },
            UncapturedErrorCallbackInfo = new() { Callback = &ErrorCame, Userdata1 = (void*)_number },
        };
        var answer = new Answer();
        Wait(wgpuAdapterRequestDevice(_adapter!, &asked, new() { Mode = CallbackMode.WaitAnyOnly, Callback = &DeviceFound, Userdata1 = answer.Hand() }), answer);
        if (answer.Object == 0) throw new NoGraphicsException($"The graphics card {Name} cannot be used for drawing. ({answer.Text.Trim()})");
        _device = new(new Device(answer.Object), "a device");
    }

    // ------------------------------------------------------------------ while it is open

    /// <summary>Call this once for every picture: it hears what the card has to say, and raises <see cref="Lost"/>.</summary>
    public void Tend()
    {
        wgpuInstanceProcessEvents(_instance);
        if (_lost is null || _lostSaid) return;
        _lostSaid = true;
        Lost?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Says so if the card has refused something since the last time: a mistake in this app, or too little memory.</summary>
    /// <exception cref="NoGraphicsException">With what Dawn said.</exception>
    public void ThrowIfRefused()
    {
        wgpuInstanceProcessEvents(_instance);
        if (_lost is { } lost) throw new NoGraphicsException($"The connection to the graphics card was lost. ({lost.Trim()})");
        if (TakeTrouble() is { } trouble) throw new NoGraphicsException($"The graphics card refused a command. ({trouble.Trim()})");
    }

    /// <summary>What the card has refused since the last time, in Dawn's words, or null.</summary>
    internal string? TakeTrouble() => Interlocked.Exchange(ref _trouble, null);

    /// <summary>Waits until the card has done all that it was told.</summary>
    public void Finish()
    {
        var answer = new Answer();
        Wait(wgpuQueueOnSubmittedWorkDone(Queue, new() { Mode = CallbackMode.WaitAnyOnly, Callback = &WorkDone, Userdata1 = answer.Hand() }), answer);
    }

    /// <summary>Makes something, and throws with Dawn's own words if it will not have it.</summary>
    internal T Checked<T>(string what, Func<T> make)
    {
        wgpuDevicePushErrorScope(Device, ErrorFilter.Validation);
        wgpuDevicePushErrorScope(Device, ErrorFilter.Internal);
        T made;
        string said;
        try { made = make(); }
        finally { said = Pop() + Pop(); }
        if (said == "") return made;
        (made as IDisposable)?.Dispose();
        throw new NoGraphicsException($"The graphics card refused {what}. ({said.Trim()})");

        string Pop()
        {
            var answer = new Answer();
            Wait(wgpuDevicePopErrorScope(Device, new() { Mode = CallbackMode.WaitAnyOnly, Callback = &ScopeEnded, Userdata1 = answer.Hand() }), answer);
            return answer.Text;
        }
    }

    internal void Wait(Future future, Answer answer)
    {
        var wait = new FutureWaitInfo { Future = future };
        var status = wgpuInstanceWaitAny(_instance, 1, &wait, Patience);
        if (status != WaitStatus.Success || !answer.Came) throw new NoGraphicsException($"The graphics card does not answer. ({status})");
    }

    /// <summary>The layers under a picture of this size, kept until another size is asked for.</summary>
    internal Canvas CanvasFor(int width, int height)
    {
        if (_canvas is { } c && c.Width == width && c.Height == height) return c;
        _canvas?.Dispose();
        return _canvas = new Canvas(this, width, height);
    }

    /// <summary>Something that is made once for this card and closed with it.</summary>
    internal T Kept<T>(Func<T> make) where T : class, IDisposable
    {
        if (_kept.TryGetValue(typeof(T), out var made)) return (T)made;
        var one = make();
        _kept[typeof(T)] = one;
        return one;
    }

    /// <summary>Loses the card, as sleep or a driver's update does. For tests.</summary>
    internal void Lose() => wgpuDeviceDestroy(Device);

    public void Dispose()
    {
        if (_closing) return;
        _closing = true;
        foreach (var one in _kept.Values) one.Dispose();
        _canvas?.Dispose();
        Scene?.Dispose();
        _queue?.Dispose();
        if (_device is not null) wgpuDeviceDestroy(Device);
        _device?.Dispose();
        _adapter?.Dispose();
        wgpuInstanceProcessEvents(_instance);
        _instance.Dispose();
        Open_.TryRemove(_number, out _);
    }

    // ------------------------------------------------------------------ what Dawn calls

    /// <summary>What a call of Dawn brings back. It lives until that call has come, even if nobody waits any longer.</summary>
    internal sealed class Answer
    {
        public bool Came { get; private set; }
        public nint Object { get; private set; }
        public string Text { get; private set; } = "";

        public void* Hand() => (void*)GCHandle.ToIntPtr(GCHandle.Alloc(this));

        public static void Give(void* hand, nint made, StringView text)
        {
            try
            {
                var handle = GCHandle.FromIntPtr((nint)hand);
                var answer = (Answer)handle.Target!;
                handle.Free();
                (answer.Object, answer.Text, answer.Came) = (made, text.ToString(), true);
            }
            catch (Exception) { } // an exception must not go into Dawn; Came stays false
        }
    }

    [UnmanagedCallersOnly] private static void AdapterFound(RequestAdapterStatus status, Adapter adapter, StringView message, void* a, void* b) => Answer.Give(a, adapter.Value, message);
    [UnmanagedCallersOnly] private static void DeviceFound(RequestDeviceStatus status, Device device, StringView message, void* a, void* b) => Answer.Give(a, device.Value, message);
    [UnmanagedCallersOnly] private static void ScopeEnded(PopErrorScopeStatus status, ErrorType type, StringView message, void* a, void* b) => Answer.Give(a, 0, type == ErrorType.NoError ? default : message);
    [UnmanagedCallersOnly] private static void WorkDone(QueueWorkDoneStatus status, StringView message, void* a, void* b) => Answer.Give(a, (nint)status, message);
    [UnmanagedCallersOnly] internal static void Mapped(MapAsyncStatus status, StringView message, void* a, void* b) => Answer.Give(a, status == MapAsyncStatus.Success ? 1 : 0, message);

    [UnmanagedCallersOnly]
    private static void DeviceLost(Device* device, DeviceLostReason reason, StringView message, void* number, void* b)
    {
        try { if (Open_.TryGetValue((nint)number, out var card) && !card._closing) card._lost = $"{reason}: {message}"; }
        catch (Exception) { }
    }

    [UnmanagedCallersOnly]
    private static void ErrorCame(Device* device, ErrorType type, StringView message, void* number, void* b)
    {
        try { if (Open_.TryGetValue((nint)number, out var card)) Interlocked.CompareExchange(ref card._trouble, $"{type}: {message}", null); }
        catch (Exception) { }
    }
}
