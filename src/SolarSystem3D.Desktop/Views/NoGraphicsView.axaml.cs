using Avalonia.Controls;

namespace SolarSystem3D.Desktop.Views;

/// <summary>What the window shows when nothing can be drawn: why, and what one can do.</summary>
public sealed partial class NoGraphicsView : UserControl
{
    public const string OlderVersion = "https://github.com/johnovanni/SolarSystem3D/releases/tag/v1.8.1";

    public event Action? TryAgain;

    public NoGraphicsView() : this("") { }

    public NoGraphicsView(string reason)
    {
        InitializeComponent();
        Reason.Text = reason;
        Again.Click += (_, _) => TryAgain?.Invoke();
        OpenPage.Click += async (_, _) => { if (TopLevel.GetTopLevel(this) is { } top) await top.Launcher.LaunchUriAsync(new Uri(OlderVersion)); };
        if (OperatingSystem.IsWindows())
        {
            Advice.Text = "A newer driver for the graphics card may help. Version 1.8.1 of this app draws in another way and runs on nearly every Windows computer. You find it here:";
            Address.Text = OlderVersion;
        }
        else
        {
            Advice.Text = "This app needs a Mac with an Apple chip (M1 or later) and macOS 26 or later.";
            Address.IsVisible = OpenPage.IsVisible = false; // the older version is for Windows only
        }
    }

    internal string Text => string.Join("\n", Reason.Text, Advice.Text, Address.Text);
}
