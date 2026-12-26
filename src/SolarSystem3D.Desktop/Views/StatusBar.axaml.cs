using Avalonia.Controls;

namespace SolarSystem3D.Desktop.Views;

/// <summary>What the camera looks at, a warning about the date, and the speed of the pictures. Its data is the <see cref="App.ViewModels.MainViewModel"/>.</summary>
public sealed partial class StatusBar : UserControl
{
    public StatusBar() => InitializeComponent();
}
