using System.Windows.Input;
using AstroCore.Astronomy;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using SolarSystem3D.App.ViewModels;

namespace SolarSystem3D.Desktop.Controllers;

/// <summary>
/// The keys that work in the whole window: Space plays and pauses, H and Home show the overview (a Mac's small keyboard has no Home), F centers on the selected body, and Ctrl+F, or Command+F on a
/// Mac, goes to the search. In a box that is typed in and in an open list they are what they always are. Space does not press the button that has the keyboard, as in the app for Windows; but it
/// does change a check box and open a panel, which have the keyboard only for one who works without a mouse.
/// </summary>
internal static class Keys
{
    /// <param name="find">Goes to the search.</param>
    public static void Listen(Window window, MainViewModel vm, Action find, Action<Vector3d> look)
    {
        window.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.F && e.KeyModifiers == CommandKey && e.Source is Control from && TopLevel.GetTopLevel(from) == window)
            {
                find();
                e.Handled = true;
                return;
            }
            if (Side(e) is { } side && IsForPicture(e, window))
            {
                look(side);
                e.Handled = true;
                return;
            }
            if (Command(e, window, vm) is not { } command) return;
            if (command.CanExecute(null)) command.Execute(null);
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        window.AddHandler(InputElement.KeyUpEvent, (_, e) => e.Handled |= e.Key == Key.Space && e.Source is Button and not ToggleButton, RoutingStrategies.Tunnel); // a button is pressed when Space comes up
    }

    private static KeyModifiers CommandKey => Avalonia.Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.Control;

    /// <summary>The sides of the view cube, for those who do not use the mouse.</summary>
    private static Vector3d? Side(KeyEventArgs e) => e.Key switch { Key.X => new(1, 0, 0), Key.Y => new(0, 1, 0), Key.N => new(0, 0, 1), _ => null };

    /// <summary>Not for the control that has the keyboard: a text, a list, a check box.</summary>
    private static bool IsForPicture(KeyEventArgs e, Window window)
    {
        if ((e.KeyModifiers & ~KeyModifiers.Shift) != 0 || e.Source is not Control focused || TopLevel.GetTopLevel(focused) != window) return false;
        if (focused is TextBox || focused.FindAncestorOfType<CalendarDatePicker>(includeSelf: true) is not null || focused is ListBoxItem) return false;
        if (focused is ComboBox box && (box.IsDropDownOpen || e.Key != Key.Space)) return false; // a closed list uses Home and letters to choose
        return !(focused is ToggleButton && e.Key == Key.Space);
    }

    private static ICommand? Command(KeyEventArgs e, Window window, MainViewModel vm)
    {
        if (!IsForPicture(e, window)) return null;
        return e.Key switch { Key.Space => vm.TogglePlayCommand, Key.Home or Key.H => vm.ResetViewCommand, Key.F => vm.CenterOnSelectedCommand, _ => null };
    }
}
