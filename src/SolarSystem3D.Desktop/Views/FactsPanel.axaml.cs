using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using SolarSystem3D.App.ViewModels;

namespace SolarSystem3D.Desktop.Views;

/// <summary>The panel on the right: what is selected, the facts about it, and what the keys and the mouse do. Its data is the <see cref="MainViewModel"/>.</summary>
public sealed partial class FactsPanel : UserControl
{
    private MainViewModel? _vm;

    public FactsPanel()
    {
        InitializeComponent();
        Help.Text = KeysInWords.Help(OperatingSystem.IsMacOS());
        AddHandler(PointerReleasedEvent, (_, _) => Dispatcher.UIThread.Post(() => Done?.Invoke()), RoutingStrategies.Bubble, handledEventsToo: true);
    }

    /// <summary>The mouse is done with a button: the picture should have the keyboard again.</summary>
    public event Action? Done;

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_vm is not null) _vm.PropertyChanged -= OnChanged;
        _vm = DataContext as MainViewModel;
        if (_vm is not null) _vm.PropertyChanged += OnChanged;
    }

    /// <summary>Another body: its facts are read from the top.</summary>
    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.SelectedBody)) Scroll.Offset = default;
    }
}
