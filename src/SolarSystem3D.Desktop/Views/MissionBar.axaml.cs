using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using SolarSystem3D.App.ViewModels;

namespace SolarSystem3D.Desktop.Views;

/// <summary>The bar under the picture during a mission: its events, the buttons that step through them, and the speed. Its data is the <see cref="MissionsViewModel"/>.</summary>
public sealed partial class MissionBar : UserControl
{
    /// <summary>With less room than this for each event, the longer names would take three lines or have their words broken.</summary>
    private const double EventWidth = 102;

    /// <summary>
    /// With less room than this the speed does not fit between the two buttons: the longest, "Speed: auto, slowed for entry into the atmosphere", would take two to four lines there, and the bar, and
    /// with it the picture above it, would change its height with every event.
    /// </summary>
    private const double SpeedBesideWidth = 620;

    /// <summary>In a window as low as this the bar keeps to its marks and buttons, and leaves the picture what room there is. The marks say what they are when the mouse is on them.</summary>
    private const double Low = 480;

    public static readonly DirectProperty<MissionBar, bool> IsNarrowProperty = AvaloniaProperty.RegisterDirect<MissionBar, bool>(nameof(IsNarrow), b => b.IsNarrow);
    public static readonly DirectProperty<MissionBar, bool> NamesTwoProperty = AvaloniaProperty.RegisterDirect<MissionBar, bool>(nameof(NamesTwo), b => b.NamesTwo);
    private bool _isNarrow, _namesTwo;

    public MissionBar()
    {
        InitializeComponent();
        foreach (var (button, other) in new[] { (PreviousButton, NextButton), (NextButton, PreviousButton) })
            button.PropertyChanged += (_, e) =>
            {
                // At the first and the last event one of the buttons has nothing to do. If it has the keyboard, the other gets it.
                if (e.Property == InputElement.IsEffectivelyEnabledProperty && !button.IsEffectivelyEnabled && button.IsFocused) other.Focus();
            };
    }

    /// <summary>There is no room to name every event. Then only their marks show, and the latest and the next event are named below them.</summary>
    public bool IsNarrow { get => _isNarrow; private set => SetAndRaise(IsNarrowProperty, ref _isNarrow, value); }

    /// <summary>And there is room for these two.</summary>
    public bool NamesTwo { get => _namesTwo; private set => SetAndRaise(NamesTwoProperty, ref _namesTwo, value); }

    protected override Size MeasureOverride(Size availableSize)
    {
        bool low = availableSize.Height < Low;
        IsNarrow = low || availableSize.Width < EventWidth * ((DataContext as MissionsViewModel)?.Timeline.Count ?? 0);
        NamesTwo = IsNarrow && !low;
        bool ownRow = NamesTwo || availableSize.Width < SpeedBesideWidth;
        Grid.SetRow(Speed, ownRow ? 1 : 0);
        Grid.SetColumn(Speed, ownRow ? 0 : 1);
        Grid.SetColumnSpan(Speed, ownRow ? 3 : 1);
        return base.MeasureOverride(availableSize);
    }
}
