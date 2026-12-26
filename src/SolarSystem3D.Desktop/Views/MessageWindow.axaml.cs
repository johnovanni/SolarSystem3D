using Avalonia.Controls;

namespace SolarSystem3D.Desktop.Views;

/// <summary>A short message with an OK button, and at most one more.</summary>
public sealed partial class MessageWindow : Window
{
    /// <summary>So many wait at most. The first errors are those that tell something.</summary>
    private const int MostWaiting = 3;
    private static readonly Queue<(Window? Owner, string Title, string Text, (string Says, Action Does)? More)> Waiting = new();
    private static MessageWindow? _open;

    public MessageWindow()
    {
        InitializeComponent();
        Ok.Click += (_, _) => Close();
        Opened += (_, _) => Ok.Focus();
    }

    internal string Text => Words.Text ?? "";

    /// <summary>Shows a message, or keeps it until the one that is open is closed. The same text is not shown twice at a time: an error in every picture would otherwise fill the screen.</summary>
    /// <param name="more">What another button says and does.</param>
    public static void Tell(Window? owner, string title, string text, (string Says, Action Does)? more = null)
    {
        if (_open is not null)
        {
            if (text != _open.Text && Waiting.Count < MostWaiting && Waiting.All(w => w.Text != text)) Waiting.Enqueue((owner, title, text, more));
            return;
        }
        var window = _open = new MessageWindow { Title = title };
        window.Words.Text = text;
        if (more is { } other)
        {
            (window.More.Content, window.More.IsVisible) = (other.Says, true);
            window.More.Click += (_, _) => other.Does();
        }
        window.Closed += (_, _) =>
        {
            _open = null;
            if (Waiting.TryDequeue(out var next)) Tell(next.Owner, next.Title, next.Text, next.More);
        };
        if (owner is { IsVisible: true }) _ = window.ShowDialog(owner);
        else window.Show();
    }

    internal static MessageWindow? Showing => _open;
}
