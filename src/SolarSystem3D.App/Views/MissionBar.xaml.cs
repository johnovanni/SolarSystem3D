using System.Windows;
using System.Windows.Controls;
using SolarSystem3D.App.ViewModels;

namespace SolarSystem3D.App.Views;

/// <summary>The bar under the 3D view during a mission: its events, the buttons that step through them, and the speed.</summary>
public partial class MissionBar : UserControl
{
    /// <summary>With less room than this for each event, the longer names would take three lines or have their words broken.</summary>
    private const double EventWidth = 102;

    private static readonly DependencyPropertyKey IsNarrowKey =
        DependencyProperty.RegisterReadOnly(nameof(IsNarrow), typeof(bool), typeof(MissionBar), new PropertyMetadata(false));

    public static readonly DependencyProperty IsNarrowProperty = IsNarrowKey.DependencyProperty;

    private static readonly DependencyProperty EventsProperty = DependencyProperty.Register("Events", typeof(int), typeof(MissionBar),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public MissionBar()
    {
        InitializeComponent();
        SetBinding(EventsProperty, $"{nameof(MissionsViewModel.Timeline)}.Count");
    }

    /// <summary>There is no room to name every event. Then only their marks show, and the latest and the next event are named below them.</summary>
    public bool IsNarrow => (bool)GetValue(IsNarrowProperty);

    protected override Size MeasureOverride(Size constraint)
    {
        SetValue(IsNarrowKey, constraint.Width < EventWidth * (int)GetValue(EventsProperty));
        return base.MeasureOverride(constraint);
    }

    /// <summary>At the first and the last event one of the buttons has nothing to do. If it has the keyboard focus, the other gets it.</summary>
    private void OnButtonEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is Button { IsEnabled: false, IsKeyboardFocused: true }) (sender == NextButton ? PreviousButton : NextButton).Focus();
    }
}
