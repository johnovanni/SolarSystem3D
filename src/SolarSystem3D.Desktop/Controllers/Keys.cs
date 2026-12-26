using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using SolarSystem3D.App.ViewModels;

namespace SolarSystem3D.Desktop.Controllers;

/// <summary>
/// The keys that work in the whole window: Space plays and pauses, Home shows the overview, F centers on the selected body. In a box that is typed in and in an open list they are what they always
/// are. Space does not press the button that has the keyboard, as in the app for Windows.
/// </summary>
internal static class Keys
{
    public static void Listen(Window window, MainViewModel vm)
    {
        window.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (Command(e, window, vm) is not { } command) return;
            if (command.CanExecute(null)) command.Execute(null);
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        window.AddHandler(InputElement.KeyUpEvent, (_, e) => e.Handled |= e.Key == Key.Space && e.Source is Button, RoutingStrategies.Tunnel); // a button is pressed when Space comes up
    }

    private static ICommand? Command(KeyEventArgs e, Window window, MainViewModel vm)
    {
        if ((e.KeyModifiers & ~KeyModifiers.Shift) != 0 || e.Source is not Control focused || TopLevel.GetTopLevel(focused) != window) return null;
        if (focused is TextBox || focused.FindAncestorOfType<CalendarDatePicker>(includeSelf: true) is not null || focused is ListBoxItem) return null;
        if (focused is ComboBox box && (box.IsDropDownOpen || e.Key != Key.Space)) return null; // a closed list uses Home and letters to choose
        return e.Key switch { Key.Space => vm.TogglePlayCommand, Key.Home => vm.ResetViewCommand, Key.F => vm.CenterOnSelectedCommand, _ => null };
    }
}
