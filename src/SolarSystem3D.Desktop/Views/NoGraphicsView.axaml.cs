using Avalonia.Controls;
using SolarSystem3D.App;
using SolarSystem3D.Drawing;

namespace SolarSystem3D.Desktop.Views;

/// <summary>What the window shows when there are no pictures: why, and what one can do.</summary>
public sealed partial class NoGraphicsView : UserControl
{
    public const string OlderVersion = "https://github.com/johnovanni/SolarSystem3D/releases/tag/v1.8.1";

    public event Action? TryAgain;

    public NoGraphicsView() : this(new NoGraphicsException("")) { }

    public NoGraphicsView(Exception why)
    {
        InitializeComponent();
        Reason.Text = why.Message;
        Again.Click += (_, _) => TryAgain?.Invoke();
        OpenPage.Click += async (_, _) => { if (TopLevel.GetTopLevel(this) is { } top) await top.Launcher.LaunchUriAsync(new Uri(OlderVersion)); };
        Heading.Text = $"{AppInfo.DisplayName} cannot draw on this computer";
        Address.IsVisible = OpenPage.IsVisible = false;
        if (why is NoGraphicsException { IsAboutAFile: true })
        {
            Heading.Text = $"A part of {AppInfo.DisplayName} is missing or damaged";
            Advice.IsVisible = false; // the reason says what to do
        }
        else if (why is not NoGraphicsException)
        {
            Heading.Text = $"An error keeps {AppInfo.DisplayName} from drawing";
            Advice.Text = "It may help to choose another date above and then press “Try again”.";
        }
        else if (OperatingSystem.IsWindows())
        {
            Advice.Text = "A newer driver for the graphics card may help. Version 1.8.1 of this app draws in another way and runs on nearly every Windows computer. You find it here:";
            Address.Text = OlderVersion;
            Address.IsVisible = OpenPage.IsVisible = true; // the older version is for Windows only
        }
        else
            Advice.Text = "This app needs a Mac with an Apple chip (M1 or later) and macOS 26 or later.";
    }

    internal string Text => string.Join("\n", Heading.Text, Reason.Text, Advice.Text, Address.Text);
}
