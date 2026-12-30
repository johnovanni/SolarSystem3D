using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using SolarSystem3D.App.ViewModels;

namespace SolarSystem3D.Desktop.Views;

/// <summary>
/// The message about an event, over the top of the picture. It is a polite live region, named by the whole message: a screen reader reads each new one when it has finished what it was saying.
/// Its data is the <see cref="MissionsViewModel"/>.
/// </summary>
public sealed partial class MissionMessage : UserControl
{
    private MissionsViewModel? _missions;

    public MissionMessage() => InitializeComponent();

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_missions is not null) _missions.PropertyChanged -= OnChanged;
        _missions = DataContext as MissionsViewModel;
        if (_missions is not null) _missions.PropertyChanged += OnChanged;
        Show(_missions?.Message);
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e) { if (e.PropertyName == nameof(MissionsViewModel.Message)) Show(_missions!.Message); }

    private void Show(Core.Missions.MissionMessage? message)
    {
        IsVisible = message is not null;
        AutomationProperties.SetName(this, message is null ? "" : string.Join(". ", new[] { message.Title, message.DateText, message.Text }.Where(t => t != "")));
        // A message without a title, as Cassini's end note, has its text beside the button.
        bool titled = message is { Title: not "" };
        Head.IsVisible = titled;
        Grid.SetRow(Says, titled ? 1 : 0);
        Grid.SetColumnSpan(Says, titled ? 2 : 1);
        Says.Margin = titled ? new Thickness(0, 0, 6, 0) : new Thickness(0, 4, 8, 0);
    }
}
