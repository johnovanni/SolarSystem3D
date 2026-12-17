using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SolarSystem3D.App.Views;

/// <summary>
/// The panel on the right while the spacecraft is selected: who flew it, for a mission with two craft a button for each, the two views, the way out of the
/// mission, and the facts.
/// </summary>
public partial class CraftPanel : UserControl
{
    public CraftPanel() => InitializeComponent();

    /// <summary>
    /// A craft button that is greyed while it has the keyboard focus, as Huygens' is when the clock runs back into Cassini: the other craft's button gets
    /// the focus, so that it is not lost.
    /// </summary>
    private void OnCraftButtonEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not Button { IsEnabled: false, IsKeyboardFocused: true } greyed) return;
        Buttons(CraftButtons).FirstOrDefault(b => b != greyed && b.IsEnabled)?.Focus();
    }

    private static IEnumerable<Button> Buttons(DependencyObject inside)
    {
        for (int k = 0; k < VisualTreeHelper.GetChildrenCount(inside); k++)
        {
            var child = VisualTreeHelper.GetChild(inside, k);
            if (child is Button button) yield return button;
            else foreach (var inner in Buttons(child)) yield return inner;
        }
    }
}
