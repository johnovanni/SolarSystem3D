using System.Windows;
using System.Windows.Controls;
using SolarSystem3D.App.ViewModels;

namespace SolarSystem3D.App.Views;

/// <summary>The bar under the 3D view during a mission: its events, the buttons that step through them, and the speed.</summary>
public partial class MissionBar : UserControl
{
    /// <summary>With less room than this for each event, the longer names would take three lines or have their words broken.</summary>
    private const double EventWidth = 102;

    /// <summary>
    /// With less room than this the speed does not fit between the two buttons: the longest, "Speed: auto, slowed for entry into the atmosphere", needs
    /// about 340 pixels, and the buttons about 200. In the middle column it would take two to four lines, and the bar, and with it the view above it,
    /// would change its height with every event.
    /// </summary>
    private const double SpeedBesideWidth = 620;

    private static readonly DependencyPropertyKey SpeedOnOwnRowKey =
        DependencyProperty.RegisterReadOnly(nameof(SpeedOnOwnRow), typeof(bool), typeof(MissionBar), new PropertyMetadata(false));

    public static readonly DependencyProperty SpeedOnOwnRowProperty = SpeedOnOwnRowKey.DependencyProperty;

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

    /// <summary>The speed has a row of its own, under the buttons: there is no room for it between them, or the names are not shown either.</summary>
    public bool SpeedOnOwnRow => (bool)GetValue(SpeedOnOwnRowProperty);

    protected override Size MeasureOverride(Size constraint)
    {
        bool narrow = constraint.Width < EventWidth * (int)GetValue(EventsProperty);
        SetValue(IsNarrowKey, narrow);
        SetValue(SpeedOnOwnRowKey, narrow || constraint.Width < SpeedBesideWidth);
        return base.MeasureOverride(constraint);
    }

    /// <summary>At the first and the last event one of the buttons has nothing to do. If it has the keyboard focus, the other gets it.</summary>
    private void OnButtonEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is Button { IsEnabled: false, IsKeyboardFocused: true }) (sender == NextButton ? PreviousButton : NextButton).Focus();
    }
}
