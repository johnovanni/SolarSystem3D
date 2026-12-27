using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media.Immutable;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.Desktop.Views;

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

/// <summary>A color of the app's core as Avalonia draws it.</summary>
public sealed class RgbBrush : IValueConverter
{
    public static RgbBrush Instance { get; } = new();
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is Rgb c ? new ImmutableSolidColorBrush(Avalonia.Media.Color.FromRgb(c.R, c.G, c.B)) : null;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>What a body in the list is: "  (dwarf planet)".</summary>
public sealed class KindInWords : IValueConverter
{
    public static KindInWords Instance { get; } = new();
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch { BodyKind.DwarfPlanet => "  (dwarf planet)", BodyKind kind => $"  ({kind.ToString().ToLowerInvariant()})", _ => "" };
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>What the keys and the mouse do. A Mac's small keyboard has no Home, Page Up and Page Down.</summary>
public static class KeysInWords
{
    public static string OverviewTip => "Back to the whole solar system " + (OperatingSystem.IsMacOS() ? "(H)" : "(H or Home)");

    public static string Missions(bool mac) => $"{(mac ? "Command" : "Ctrl")}+Left: previous event\n{(mac ? "Command" : "Ctrl")}+Right: next event\nEsc: close the message";

    public static string Help(bool mac) => $"""
        Left-drag: go around
        Right-drag: slide the picture; near the ground, look around
        Click: select
        Mouse wheel, + and −: zoom toward it
        Double-click: center and zoom on an object
        Arrow keys: go around; with Shift: slide the picture
        Space: play/pause
        {(mac ? "H" : "H or Home")}: overview
        F: center on selected
        {(mac ? "Command" : "Ctrl")}+F: find an object
        The cube, or X, Y and N: look from that side; again: from the opposite side
        """;
}
