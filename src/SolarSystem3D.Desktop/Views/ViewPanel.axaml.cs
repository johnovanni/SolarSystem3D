using System.Globalization;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using SolarSystem3D.Core.Globes;

namespace SolarSystem3D.Desktop.Views;

/// <summary>The first switches of the picture, and what the map in the middle is. The whole panel of the app for Windows takes its place in a later stage. Its data is the MainViewModel.</summary>
public sealed partial class ViewPanel : UserControl
{
    private (string, string, string) _told = ("", "", "");

    public ViewPanel()
    {
        InitializeComponent();
        SunLimit.Text = $"The Sun stops at ×{GlobeLayers.StarScaleCap:0}: any larger would soon cover the planets near it.";
        AddHandler(PointerReleasedEvent, (_, _) => Dispatcher.UIThread.Post(() => Done?.Invoke()), RoutingStrategies.Bubble, handledEventsToo: true);
    }

    /// <summary>The mouse is done with a switch: the picture should have the keyboard again.</summary>
    public event Action? Done;

    /// <summary>What the map of the body in the middle shows, and whose it is.</summary>
    internal void TellOfMap((string Title, string Caption, string Credit) map)
    {
        if (map == _told) return;
        _told = map;
        foreach (var (box, text) in new[] { (MapOf, map.Title), (MapCaption, map.Caption), (MapCredit, map.Credit) }) (box.Text, box.IsVisible) = (text, text != "");
    }
}

/// <summary>For a slider: 0 is 1, 1 is 10, 2 is 100.</summary>
public sealed class PowerOfTen : IValueConverter
{
    public static PowerOfTen Instance { get; } = new();
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is double v and > 0 ? Math.Log10(v) : 0.0;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is double v ? Math.Pow(10, v) : 1.0;
}

/// <summary>Whether the Sun is drawn less enlarged than the rest.</summary>
public sealed class PastTheSunsLimit : IValueConverter
{
    public static PastTheSunsLimit Instance { get; } = new();
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is double v && Math.Round(v) > GlobeLayers.StarScaleCap;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
