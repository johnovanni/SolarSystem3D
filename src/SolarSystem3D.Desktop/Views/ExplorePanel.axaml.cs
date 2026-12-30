using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;

namespace SolarSystem3D.Desktop.Views;

/// <summary>The panel on the left: the search, where to go, and the switches of the picture. Its data is the <see cref="MainViewModel"/>.</summary>
public sealed partial class ExplorePanel : UserControl
{
    private MainViewModel? _vm;

    public ExplorePanel()
    {
        InitializeComponent();
        SunLimit.Text = $"The Sun stops at ×{GlobeLayers.StarScaleCap:0}: any larger would soon cover the planets near it.";
        SearchBox.AddHandler(KeyDownEvent, OnSearchKey, RoutingStrategies.Tunnel);
        Results.AddHandler(KeyDownEvent, OnListKey, RoutingStrategies.Tunnel);
        Results.Tapped += (_, e) => { if (BodyOf(e.Source) is { } body && _vm is not null) _vm.SelectedBody = body; }; // also the one that is chosen in the list already
        Results.DoubleTapped += (_, e) => GoTo(BodyOf(e.Source));
        Missions.AddHandler(Button.ClickEvent, (_, _) => Dispatcher.UIThread.Post(() => Done?.Invoke())); // a mission starts: Space is to pause it, and not to start it again
        AddHandler(PointerReleasedEvent, (_, e) =>
        {
            // The mouse is done with a switch, a slider or a button. The search, its list and the sizes of the catalogs keep the keyboard.
            if (e.Source is Visual on && (on.FindAncestorOfType<Button>(true) is not null || on.FindAncestorOfType<Slider>(true) is not null || on.FindAncestorOfType<Expander>(true) is { } && on.FindAncestorOfType<ComboBox>(true) is null))
                Dispatcher.UIThread.Post(() => Done?.Invoke());
        }, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    /// <summary>The user is done here: the picture should have the keyboard again.</summary>
    public event Action? Done;

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        _vm = DataContext as MainViewModel;
        if (_vm is null) return;
        _vm.SelectedCatalogOption ??= _vm.AsteroidCatalogOptions[0];
    }

    /// <summary>The keyboard goes to the search.</summary>
    public void Find()
    {
        Tabs.SelectedIndex = 0;
        UpdateLayout();
        SearchBox.BringIntoView();
        SearchBox.Focus(NavigationMethod.Directional);
        SearchBox.SelectAll();
    }

    /// <summary>The list of the missions is open, and not the search and the switches.</summary>
    public bool ShowsMissions { get => Tabs.SelectedIndex == 1; set => Tabs.SelectedIndex = value ? 1 : 0; }

    private static CelestialBody? BodyOf(object? source) => (source as StyledElement)?.DataContext as CelestialBody;

    private void GoTo(CelestialBody? body)
    {
        if (body is null || _vm is null) return;
        _vm.SelectedBody = body;
        _vm.CenterOnSelectedCommand.Execute(null);
        Done?.Invoke();
    }

    private void OnSearchKey(object? sender, KeyEventArgs e)
    {
        if (_vm is null) return;
        switch (e.Key)
        {
            case Key.Enter: GoTo(_vm.SelectedSearchResult ?? _vm.SearchResults.FirstOrDefault()); break;
            case Key.Down when _vm.SearchResults.Count > 0: Choose(Math.Max(0, Results.SelectedIndex)); break;
            case Key.Escape when _vm.SearchText != "": _vm.SearchText = ""; break;
            case Key.Escape: Done?.Invoke(); break;
            default: return;
        }
        e.Handled = true;
    }

    private void OnListKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) GoTo(_vm?.SelectedSearchResult);
        else if (e.Key == Key.Escape || e.Key == Key.Up && Results.SelectedIndex <= 0) SearchBox.Focus(NavigationMethod.Directional);
        else return;
        e.Handled = true;
    }

    private void Choose(int index)
    {
        Results.SelectedIndex = index;
        Results.ScrollIntoView(index);
        Dispatcher.UIThread.Post(() => Results.ContainerFromIndex(index)?.Focus(NavigationMethod.Directional), DispatcherPriority.Loaded);
    }
}
