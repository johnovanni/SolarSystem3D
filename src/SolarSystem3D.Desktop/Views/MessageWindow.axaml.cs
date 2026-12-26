using Avalonia.Controls;

namespace SolarSystem3D.Desktop.Views;

/// <summary>A short message with one button.</summary>
public sealed partial class MessageWindow : Window
{
    private static MessageWindow? _open;

    public MessageWindow()
    {
        InitializeComponent();
        Ok.Click += (_, _) => Close();
        Opened += (_, _) => Ok.Focus();
    }

    internal string Text => Words.Text ?? "";

    /// <summary>Shows a message. While one is open, further ones are not shown: an error in every picture would otherwise fill the screen.</summary>
    public static void Tell(Window? owner, string title, string text)
    {
        if (_open is not null) return;
        var window = _open = new MessageWindow { Title = title };
        window.Words.Text = text;
        window.Closed += (_, _) => _open = null;
        if (owner is { IsVisible: true }) _ = window.ShowDialog(owner);
        else window.Show();
    }

    internal static MessageWindow? Showing => _open;
}
