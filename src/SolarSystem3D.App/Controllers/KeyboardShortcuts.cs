using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SolarSystem3D.App.ViewModels;

namespace SolarSystem3D.App.Controllers;

public enum Shortcut { None, PlayPause, Overview, CenterOnSelected, PreviousEvent, NextEvent, CloseMessage }

/// <summary>
/// The keys that work in the whole window. Space plays and pauses, except in a box that is typed in, in an open list, and on a button of the missions,
/// where it presses that button. After a click
/// with the mouse on such a button the focus goes back to the 3D view, so that Space then plays and pauses as ever.
/// </summary>
public sealed class KeyboardShortcuts
{
    /// <summary>Set on a part of the window whose buttons Space should press. Everything inside has it too.</summary>
    public static readonly DependencyProperty SpacePressesButtonsProperty = DependencyProperty.RegisterAttached(
        "SpacePressesButtons", typeof(bool), typeof(KeyboardShortcuts), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    public static bool GetSpacePressesButtons(DependencyObject o) => (bool)o.GetValue(SpacePressesButtonsProperty);
    public static void SetSpacePressesButtons(DependencyObject o, bool value) => o.SetValue(SpacePressesButtonsProperty, value);

    private readonly UIElement _view;
    private readonly MainViewModel _vm;

    /// <param name="window">Where the keys are caught.</param>
    /// <param name="view">The 3D view, which gets the focus when the button that had it goes away.</param>
    public KeyboardShortcuts(UIElement window, UIElement view, MainViewModel vm)
    {
        (_view, _vm) = (view, vm);
        vm.Missions.ClockStoppedForLanding += OnClockStopped;
        Listen(window);
    }

    internal void Listen(UIElement window)
    {
        window.PreviewKeyDown += (_, e) => e.Handled = Press(e.Key, Keyboard.Modifiers, e.IsRepeat);
        window.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnClick));
    }

    /// <summary>What a key means with the focus on an element.</summary>
    /// <param name="inPopup">The element is in an open list or calendar, which needs Escape and the arrows itself.</param>
    public static Shortcut For(Key key, ModifierKeys modifiers, object? focused, bool isMissionOn, bool hasMessage, bool inPopup = false)
    {
        if (!inPopup)
        {
            if (key == Key.Escape && hasMessage) return Shortcut.CloseMessage;
            // In a text box, Ctrl+arrow moves by a word.
            if (modifiers == ModifierKeys.Control && isMissionOn && focused is not TextBoxBase)
            {
                if (key == Key.Left) return Shortcut.PreviousEvent;
                if (key == Key.Right) return Shortcut.NextEvent;
            }
        }
        if (inPopup || focused is TextBox or DatePicker) return Shortcut.None;
        // A closed list of choices, such as the speeds, uses Home, End and letters to choose, but not Space.
        if (focused is ComboBox box && (key != Key.Space || box.IsDropDownOpen || box.IsEditable)) return Shortcut.None;
        return key switch
        {
            Key.Space => IsMissionButton(focused) ? Shortcut.None : Shortcut.PlayPause,
            Key.Home => Shortcut.Overview,
            Key.F => Shortcut.CenterOnSelected,
            _ => Shortcut.None,
        };
    }

    private static bool IsMissionButton(object? element) => element is ButtonBase button && GetSpacePressesButtons(button);

    /// <summary>Does what a key means now. Returns false if it means nothing here, and is for the control with the focus.</summary>
    internal bool Press(Key key, ModifierKeys modifiers, bool isRepeat)
    {
        var focused = Keyboard.FocusedElement;
        bool inPopup = focused is Visual visual && PresentationSource.FromVisual(visual) != PresentationSource.FromVisual(_view);
        var shortcut = For(key, modifiers, focused, _vm.Missions.IsOn, _vm.Missions.Message is not null, inPopup);
        ICommand? command = shortcut switch
        {
            Shortcut.PlayPause => _vm.TogglePlayCommand,
            Shortcut.Overview => _vm.ResetViewCommand,
            Shortcut.CenterOnSelected => _vm.CenterOnSelectedCommand,
            Shortcut.PreviousEvent => _vm.Missions.PreviousEventCommand,
            Shortcut.NextEvent => _vm.Missions.NextEventCommand,
            Shortcut.CloseMessage => _vm.Missions.CloseMessageCommand,
            _ => null,
        };
        if (command is null) return false;
        // Holding the keys down would run through all the events and their messages.
        if (isRepeat && shortcut is (Shortcut.PreviousEvent or Shortcut.NextEvent)) return true;
        if (command.CanExecute(null)) command.Execute(null);
        if (IsMissionButton(focused)) KeepFocus((ButtonBase)focused!);
        return true;
    }

    /// <summary>
    /// The clock stopped by itself after a landing. If a button of the missions has the keyboard, the view takes it, so that the space bar plays and does
    /// not press the button. A box that is typed in keeps it: the rest of the typing would be read as shortcuts.
    /// </summary>
    private void OnClockStopped(object? sender, EventArgs e)
    {
        if (IsMissionButton(Keyboard.FocusedElement)) _view.Focus();
    }

    private void OnClick(object sender, RoutedEventArgs e)
    {
        if (!IsMissionButton(e.OriginalSource)) return;
        if (InputManager.Current.MostRecentInputDevice is KeyboardDevice) KeepFocus((ButtonBase)e.OriginalSource);
        else _view.Focus();
    }

    /// <summary>
    /// The button keeps the focus, unless it is gone once its work is done, as "Close" is, or it has started a mission: then the view gets it, and
    /// Space pauses.
    /// </summary>
    private void KeepFocus(ButtonBase button) => button.Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
    {
        if (!button.IsVisible || button.DataContext is MissionItem) _view.Focus();
    });
}
