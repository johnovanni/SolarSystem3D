using Avalonia.Controls;

namespace SolarSystem3D.Desktop.Views;

/// <summary>A short message with an OK button.</summary>
public sealed partial class MessageWindow : Window
{
    /// <summary>So many wait at most. The first errors are those that tell something.</summary>
    private const int MostWaiting = 3;
    private static readonly Queue<(Window? Owner, string Title, string Text)> Waiting = new();
    private static MessageWindow? _open;

    public MessageWindow()
    {
        InitializeComponent();
        Ok.Click += (_, _) => Close();
        Opened += (_, _) => Ok.Focus();
    }

    internal string Text => Words.Text ?? "";

    /// <summary>Shows a message, or keeps it until the one that is open is closed. The same text is not shown twice at a time: an error in every picture would otherwise fill the screen.</summary>
    public static void Tell(Window? owner, string title, string text)
    {
        if (_open is not null)
        {
            if (text != _open.Text && Waiting.Count < MostWaiting && Waiting.All(w => w.Text != text)) Waiting.Enqueue((owner, title, text));
            return;
        }
        var window = _open = new MessageWindow { Title = title };
        window.Words.Text = text;
        window.Closed += (_, _) =>
        {
            _open = null;
            if (Waiting.TryDequeue(out var next)) Tell(next.Owner, next.Title, next.Text);
        };
        if (owner is { IsVisible: true }) _ = window.ShowDialog(owner);
        else window.Show();
    }

    internal static MessageWindow? Showing => _open;
}
