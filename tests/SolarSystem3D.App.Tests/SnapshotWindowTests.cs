using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using SolarSystem3D.Core.Diagnostics;

namespace SolarSystem3D.App.Tests;

/// <summary>A <c>--snapshot</c> draws the real window, but the person at the computer must not notice it.</summary>
public class SnapshotWindowTests
{
    private static MainWindow WindowFor(params string[] flags)
    {
        var window = new MainWindow(TestApp.BuiltIn, SnapshotOptions.Parse(["--snapshot", "Jupiter", "1979-03-05T12:04:00Z", "v1.png", .. flags]));
        TestApp.MakeFramesByHand(window.Controller);
        return window;
    }

    [Theory]
    [InlineData]
    [InlineData("--bench")]
    [InlineData("--from-sun", "--no-globes")]
    [InlineData("--mission", "voyager-1")]
    [InlineData("--mission", "voyager-2", "--whole-path", "--size", "1000x640")]
    public void ASnapshotNeverShowsOnTheScreen(params string[] flags) => TestWindow.Run(() =>
    {
        var window = WindowFor(flags);
        Assert.Equal(WindowState.Normal, window.WindowState); // maximized, it would cover a screen wherever it is put
        Assert.Equal(WindowStartupLocation.Manual, window.WindowStartupLocation);
        Assert.False(window.ShowActivated);
        Assert.False(window.ShowInTaskbar);
        Assert.Equal(WindowStyle.ToolWindow, window.WindowStyle); // not in the list of Alt+Tab either
        var screens = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        Assert.False(screens.IntersectsWith(new Rect(window.Left, window.Top, window.Width, window.Height)));
    });

    [Fact]
    public void TheWindowHasTheSizeAskedForOrThatOfAMaximizedOne() => TestWindow.Run(() =>
    {
        var window = WindowFor("--size", "1100x700");
        Assert.Equal((1100, 700), (window.Width, window.Height));
        window = WindowFor();
        Assert.Equal((SystemParameters.MaximizedPrimaryScreenWidth, SystemParameters.MaximizedPrimaryScreenHeight), (window.Width, window.Height));
    });

    /// <summary>
    /// Giving a control the focus would otherwise bring the window to the foreground, and the keys pressed at this computer would go to it.
    /// </summary>
    [Fact]
    public void ASnapshotCannotTakeTheKeyboard() => TestWindow.Run(() =>
    {
        var window = WindowFor("--mission", "voyager-1");
        var handle = new WindowInteropHelper(window).EnsureHandle(); // made, but not shown
        Assert.NotEqual(0, GetWindowLong(handle, ExtendedStyle) & NoActivate);
        window.Close();
    });

    private const int ExtendedStyle = -20, NoActivate = 0x08000000;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr window, int index);

    [Fact]
    public void WithoutASnapshotTheWindowIsAsEver() => TestWindow.Run(() =>
    {
        var window = new MainWindow(TestApp.BuiltIn);
        TestApp.MakeFramesByHand(window.Controller);
        Assert.True(window.ShowActivated && window.ShowInTaskbar);
        Assert.Equal(WindowStyle.SingleBorderWindow, window.WindowStyle);
    });
}
