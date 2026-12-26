using System.Windows.Media;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.ViewModels;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.App.Tests;

public class PaletteTests
{
    [Fact]
    public void ColorsAreAsInVersion181()
    {
        Assert.Equal(new Rgb(4, 6, 14), Palette.Background);
        Assert.Equal(new Rgb(30, 240, 195), Palette.Mission);
        Assert.Equal(new Rgb(255, 96, 80), Palette.ColorOf(Palette.AsteroidGroup.NearEarth));
    }

    [Fact]
    public void WpfGetsTheSameColorAndSolid() => Assert.Equal(Color.FromArgb(255, 30, 240, 195), Palette.Mission.ToWpf());

    [Fact]
    public void DimRoundsDownAsBefore() => Assert.Equal(new Rgb(35, 33, 31), new Rgb(176, 168, 158).Dim(0.2));

    [Fact]
    public void EveryBodyIsSolid() // Rgb has no transparency, so none may be lost
    {
        TestApp.ViewModel(out var system);
        Assert.All(system.AllBodies.Concat(system.PassedSmallBodies), b => Assert.Equal(0xFFu, b.ColorArgb >> 24));
    }

    [Fact]
    public void TheLegendGetsABrush()
    {
        var brush = Assert.IsType<SolidColorBrush>(new ColorToBrushConverter().Convert(new Rgb(1, 2, 3), typeof(Brush), null!, null!));
        Assert.Equal(Color.FromRgb(1, 2, 3), brush.Color);
    }
}
