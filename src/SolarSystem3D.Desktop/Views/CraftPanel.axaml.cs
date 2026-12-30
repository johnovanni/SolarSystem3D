using System.ComponentModel;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.VisualTree;
using SolarSystem3D.App.ViewModels;

namespace SolarSystem3D.Desktop.Views;

/// <summary>
/// The panel on the right while the spacecraft is selected: who flew it, for a mission with two craft a button for each, the two views, the way out of the mission, and the facts. Its data is the
/// <see cref="MainViewModel"/>.
/// </summary>
public sealed partial class CraftPanel : UserControl
{
    private MissionsViewModel? _missions;

    public CraftPanel()
    {
        InitializeComponent();
        KeysText.Text = KeysInWords.Missions(OperatingSystem.IsMacOS());
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_missions is not null) _missions.PropertyChanged -= OnChanged;
        _missions = (DataContext as MainViewModel)?.Missions;
        if (_missions is not null) _missions.PropertyChanged += OnChanged;
        MarkViews();
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MissionsViewModel.View)) MarkViews();
        if (e.PropertyName == nameof(MissionsViewModel.CraftNote)) KeepTheKeyboard();
    }

    private void MarkViews()
    {
        foreach (var (button, name, on) in new[] { (RideButton, "Ride along", _missions?.IsRideAlong == true), (PathButton, "Whole path", _missions?.IsWholePath == true) })
        {
            button.Content = on ? "✓ " + name : name;
            AutomationProperties.SetName(button, on ? name + ", on" : name);
        }
    }

    /// <summary>A craft's button that turns gray while it has the keyboard, as Huygens' does when the clock runs back into Cassini: the other craft's button gets it, so that it is not lost.</summary>
    private void KeepTheKeyboard()
    {
        var buttons = CraftButtons.GetVisualDescendants().OfType<Button>().ToList();
        static bool CanFollow(Button b) => b.DataContext is CraftChoice { CanFollow: true }; // the button itself turns gray only after this, and has lost the keyboard by then
        if (buttons.Exists(b => b.IsFocused && !CanFollow(b))) buttons.Find(CanFollow)?.Focus();
    }
}
