using Avalonia.Controls;
using Avalonia.Platform.Storage;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Data;

namespace SolarSystem3D.Desktop.Views;

/// <summary>What this app is, its version, whom it thanks, and the licenses.</summary>
public sealed partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        DataContext = new AboutViewModel(Launcher.LaunchUriAsync, OpenAsync, CatalogStore.DefaultFolder, NoticesFile(AppContext.BaseDirectory));
        Shut.Click += (_, _) => Close();
        Opened += (_, _) => Scroll.Focus(); // the arrow keys scroll, and Enter and Escape close
    }

    /// <summary>The license texts are beside the program, but in a Mac's application where such texts belong: Contents/Resources, and the program is in Contents/MacOS.</summary>
    internal static string NoticesFile(string program)
    {
        string beside = Path.Combine(program, AboutViewModel.NoticesFileName), inside = Path.GetFullPath(Path.Combine(program, "..", "Resources", AboutViewModel.NoticesFileName));
        return File.Exists(inside) && !File.Exists(beside) ? inside : beside;
    }

    internal AboutViewModel Vm => (AboutViewModel)DataContext!;

    /// <summary>Opens the window over another, never higher than the screen. If it is open, it comes to the front.</summary>
    public static AboutWindow Open(Window owner)
    {
        if (owner.OwnedWindows.OfType<AboutWindow>().FirstOrDefault() is { } open)
        {
            open.Activate();
            return open;
        }
        var window = new AboutWindow();
        if (owner.Screens.ScreenFromWindow(owner) is { } screen) window.Height = Math.Min(window.Height, screen.WorkingArea.Height / screen.Scaling - 60); // its title bar needs room too
        _ = window.ShowDialog(owner);
        return window;
    }

    private Task<bool> OpenAsync(string path)
    {
        if (File.Exists(path)) return Launcher.LaunchFileInfoAsync(new FileInfo(path));
        if (path != Vm.DataFolder) throw new FileNotFoundException("it is not there");
        return Launcher.LaunchDirectoryInfoAsync(Directory.CreateDirectory(path)); // before the first download there is none
    }
}
