using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;

namespace SolarSystem3D.App.Tests;

/// <summary>
/// Notes every window of this process that Windows shows, however short: main windows, message boxes, tooltips and open lists. The owner works on
/// this computer, so a test must never show any. Nor may one take the keyboard, which even a hidden window can, so that is noted too. Windows itself reports them (SetWinEventHook), so a window that has closed again counts too.
/// </summary>
internal sealed class WindowWatch
{
    private const uint ObjectShow = 0x8002, Foreground = 0x0003; // EVENT_OBJECT_SHOW, EVENT_SYSTEM_FOREGROUND
    private const int TheWindow = 0, Client = -4; // OBJID_WINDOW, OBJID_CLIENT
    private const int MarkId = 777_001;

    public static readonly WindowWatch Instance = new();

    private readonly ConcurrentQueue<string> _shown = new();
    private readonly ManualResetEventSlim _marked = new();
    private readonly WinEventProc _noted; // kept, as Windows calls it

    private delegate void WinEventProc(IntPtr hook, uint what, IntPtr window, int objectId, int childId, uint thread, uint time);

    private WindowWatch()
    {
        _noted = (_, what, window, objectId, childId, _, _) =>
        {
            if (objectId == Client && childId == MarkId) _marked.Set();
            else if (what == Foreground) _shown.Enqueue("a window that took the keyboard");
            else if (objectId == TheWindow && childId == 0 && GetParentWindow(window, 1) is var parent && (parent == IntPtr.Zero || parent == GetDesktopWindow()))
            {
                var (name, kind) = (new StringBuilder(200), new StringBuilder(200));
                _ = GetWindowText(window, name, 200);
                _ = GetClassName(window, kind, 200);
                _shown.Enqueue($"\"{name}\" ({kind})"); // both empty if it has closed already
            }
        };
        using var ready = new ManualResetEventSlim();
        var hook = IntPtr.Zero;
        var thread = new Thread(() =>
        {
            hook = SetWinEventHook(ObjectShow, ObjectShow, IntPtr.Zero, _noted, (uint)Environment.ProcessId, 0, 0);
            if (SetWinEventHook(Foreground, Foreground, IntPtr.Zero, _noted, (uint)Environment.ProcessId, 0, 0) == IntPtr.Zero) hook = IntPtr.Zero;
            ready.Set();
            Dispatcher.Run(); // the reports come as messages to this thread
        }) { IsBackground = true, Name = "window watch" };
        thread.Start();
        ready.Wait();
        if (hook == IntPtr.Zero) throw new InvalidOperationException("The windows that tests show cannot be watched.");
    }

    /// <summary>The windows shown since the last time this was asked.</summary>
    /// <param name="mine">Any window of this process: a mark is sent by way of it, to be sure that every report before it has come in.</param>
    public List<string> Shown(IntPtr mine)
    {
        _marked.Reset();
        NotifyWinEvent(ObjectShow, mine, Client, MarkId);
        if (!_marked.Wait(TimeSpan.FromSeconds(10))) throw new TimeoutException("The window watch does not answer.");
        var shown = _shown.ToList();
        _shown.Clear();
        return shown;
    }

    /// <summary>Reports a window as shown, without showing it: to test the watch itself.</summary>
    public static void Pretend(IntPtr window) => NotifyWinEvent(ObjectShow, window, TheWindow, 0);

    /// <summary>Reports a window as having taken the keyboard, which it has not: to test the watch itself.</summary>
    public static void PretendKeyboard(IntPtr window) => NotifyWinEvent(Foreground, window, TheWindow, 0);

    [DllImport("user32.dll")]
    private static extern IntPtr SetWinEventHook(uint first, uint last, IntPtr module, WinEventProc proc, uint process, uint thread, uint flags);

    [DllImport("user32.dll")]
    private static extern void NotifyWinEvent(uint what, IntPtr window, int objectId, int childId);

    [DllImport("user32.dll", EntryPoint = "GetAncestor")]
    private static extern IntPtr GetParentWindow(IntPtr window, uint which);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDesktopWindow();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, StringBuilder text, int length);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, StringBuilder text, int length);
}
