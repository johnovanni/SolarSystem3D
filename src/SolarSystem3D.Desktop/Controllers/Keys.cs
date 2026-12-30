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
/// Mac, goes to the search. During a mission the same key with the arrows goes from event to event, and Escape closes the message. In a box that is typed in and in an open list they are what they
/// always are. Space does not press the button that has the keyboard, as in the app for Windows, but for those of the missions; and it changes a check box and opens a panel, which have the keyboard
/// only for one who works without a mouse.
/// </summary>
internal static class Keys
{
    /// <param name="find">Goes to the search.</param>
    public static void Listen(Window window, MainViewModel vm, Action find, Action<Vector3d> look)
    {
        (Key Key, long At) held = default; // an arrow that is held down goes only one event
        window.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (Mission(e, window, vm) is { } step)
            {
                bool again = held.Key == e.Key && Environment.TickCount64 - held.At < 1100; // should a system not tell when it comes up, the next press after a second counts
                held = (e.Key, Environment.TickCount64);
                if (!again && step.CanExecute(null)) step.Execute(null);
                e.Handled = true;
                return;
            }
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
        window.AddHandler(InputElement.KeyUpEvent, (_, e) =>
        {
            if (e.Key == held.Key) held = default;
            e.Handled |= e.Key == Key.Space && e.Source is Button and not ToggleButton && !IsPressedBySpace(e.Source); // a button is pressed when Space comes up
        }, RoutingStrategies.Tunnel);
    }

    /// <summary>The keys of a mission: the events, and the message closed. Not in an open list or calendar; and in a text the arrows are the text's.</summary>
    private static ICommand? Mission(KeyEventArgs e, Window window, MainViewModel vm)
    {
        if (e.Source is not Control focused || TopLevel.GetTopLevel(focused) != window || focused.FindAncestorOfType<ComboBox>(includeSelf: true) is { IsDropDownOpen: true }
            || focused.FindAncestorOfType<CalendarDatePicker>(includeSelf: true) is { IsDropDownOpen: true }) return null;
        if (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None && vm.Missions.Message is not null) return vm.Missions.CloseMessageCommand;
        if (e.KeyModifiers != CommandKey || !vm.Missions.IsOn || focused is TextBox) return null;
        return e.Key switch { Key.Left => vm.Missions.PreviousEventCommand, Key.Right => vm.Missions.NextEventCommand, _ => null };
    }

    /// <summary>The buttons of the missions, which the space bar presses as everywhere else.</summary>
    private static bool IsPressedBySpace(object? source) => source is Button button && (button.Classes.Contains("mission") || button.Classes.Contains("event"));

    private static KeyModifiers CommandKey => Avalonia.Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.Control;

    /// <summary>The sides of the view cube, for those who do not use the mouse.</summary>
    private static Vector3d? Side(KeyEventArgs e) => e.Key switch { Key.X => new(1, 0, 0), Key.Y => new(0, 1, 0), Key.N => new(0, 0, 1), _ => null };

    /// <summary>Not for the control that has the keyboard: a text, a list, a check box.</summary>
    private static bool IsForPicture(KeyEventArgs e, Window window)
    {
        if ((e.KeyModifiers & ~KeyModifiers.Shift) != 0 || e.Source is not Control focused || TopLevel.GetTopLevel(focused) != window) return false;
        if (focused is TextBox || focused.FindAncestorOfType<CalendarDatePicker>(includeSelf: true) is not null || focused is ListBoxItem) return false;
        if (focused is ComboBox box && (box.IsDropDownOpen || e.Key != Key.Space)) return false; // a closed list uses Home and letters to choose
        return e.Key != Key.Space || focused is not ToggleButton && !IsPressedBySpace(focused);
    }

    private static ICommand? Command(KeyEventArgs e, Window window, MainViewModel vm)
    {
        if (!IsForPicture(e, window)) return null;
        return e.Key switch { Key.Space => vm.TogglePlayCommand, Key.Home or Key.H => vm.ResetViewCommand, Key.F => vm.CenterOnSelectedCommand, _ => null };
    }
}
