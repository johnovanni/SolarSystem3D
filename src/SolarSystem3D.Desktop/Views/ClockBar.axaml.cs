using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.App.ViewModels;

namespace SolarSystem3D.Desktop.Views;

/// <summary>The date, the time, the steps and the speed. Its data is the <see cref="MainViewModel"/>.</summary>
public sealed partial class ClockBar : UserControl
{
    public ClockBar()
    {
        InitializeComponent();
        // A day more on each side: in local time, the first and last moments can fall on another day.
        (DateBox.DisplayDateStart, DateBox.DisplayDateEnd) = (SimulationClock.MinTime.AddDays(-1), SimulationClock.MaxTime.AddDays(1));
        TimeBox.LostFocus += (_, _) => Dispatcher.UIThread.Post(ShowTime); // once the binding has taken the text
    }

    /// <summary>The user is done with a box: the picture should have the keyboard again.</summary>
    public event Action? Done;

    /// <summary>The clock pauses while the date or the time is edited, so that the text does not change meanwhile.</summary>
    private void OnEditTime(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.Clock.IsRunning = false;
    }

    private void OnTimeKey(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        BindingOperations.GetBindingExpressionBase(TimeBox, TextBox.TextProperty)?.UpdateSource();
        Done?.Invoke();
    }

    /// <summary>What is no time, or not written as the app writes it, gives way to the time that it is.</summary>
    private void ShowTime() => BindingOperations.GetBindingExpressionBase(TimeBox, TextBox.TextProperty)?.UpdateTarget();
}
