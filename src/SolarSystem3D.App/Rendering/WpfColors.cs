using System.Windows.Media;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.App.Rendering;

/// <summary>The colors of <see cref="Palette"/> for WPF.</summary>
public static class WpfColors
{
    /// <summary>For App.xaml: <see cref="Palette.Mission"/>.</summary>
    public static readonly Color Mission = Palette.Mission.ToWpf();

    public static Color ToWpf(this Rgb c) => Color.FromRgb(c.R, c.G, c.B);
}
