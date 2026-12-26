using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.Drawing;

/// <summary>What is in a picture.</summary>
public interface IScene
{
    ViewCamera Camera { get; }
    double JdTT { get; }
    Rgb Background { get; }
    /// <summary>Makes the painters and gives them all that they have to draw. It is called again with a new card after <see cref="Close"/>.</summary>
    void Open(GraphicsCard card);
    /// <summary>Lets the painters go: the card is closed or lost. Also called after an <see cref="Open"/> that failed halfway.</summary>
    void Close();
    void Draw(Frame frame);
}

/// <summary>
/// Keeps a graphics card open for a scene. When the card is lost, for example because the computer has slept, a driver was renewed or a screen was unplugged, it opens it again, and the scene comes back
/// by itself. Only when that does not help does it give up.
/// </summary>
public sealed class Stage : IDisposable
{
    private const int MostLosses = 5; // in the time below
    private static readonly TimeSpan LossesCount = TimeSpan.FromMinutes(1), Wait = TimeSpan.FromSeconds(1), Patience = TimeSpan.FromSeconds(30);

    private readonly Func<GraphicsCard> _open;
    private readonly IScene _scene;
    private readonly TimeProvider _clock;
    private readonly Queue<long> _losses = new();
    private GraphicsCard? _card;
    private long? _without; // since when there is no card
    private long _asked;

    /// <summary>The card is let go now: what else was made with it has to go first.</summary>
    public event Action? Closing;

    /// <summary>The card was lost, and why, if that is known.</summary>
    public event Action<string?>? WasLost;

    public Stage(Func<GraphicsCard> open, IScene scene, TimeProvider? clock = null) => (_open, _scene, _clock) = (open, scene, clock ?? TimeProvider.System);

    public bool IsOpen => _card is not null;
    public GraphicsCard Card => _card ?? throw new InvalidOperationException("No card is open. Ask IsReady first.");

    /// <summary>Whether a picture can be drawn now. Ask before each one; if not, ask again a little later.</summary>
    /// <exception cref="NoGraphicsException">There is no way to draw on this computer, or no longer. The message is for the user.</exception>
    public bool IsReady()
    {
        if (_card is not null)
        {
            _card.Tend();
            string? trouble = _card.TakeTrouble();
            if (!_card.IsLost && trouble is null) return true;
            Lost(trouble);
        }
        else if (_without is not null && _clock.GetElapsedTime(_asked) < Wait) return false;
        _asked = _clock.GetTimestamp();
        try { _card = _open(); }
        catch (NoGraphicsException) when (HasPatience) { return false; }
        try { _scene.Open(_card); }
        catch (Exception e)
        {
            _scene.Close();
            _card.Dispose();
            _card = null;
            if (e is NoGraphicsException && HasPatience) return false;
            throw;
        }
        _without = null;
        return true;
    }

    /// <summary>After a loss the card may be away for some seconds.</summary>
    private bool HasPatience => _without is { } since && _clock.GetElapsedTime(since) < Patience;

    /// <summary>
    /// The card is lost. <see cref="IsReady"/> sees that itself between two pictures. Call this when something else sees it first: a picture that could not be drawn, or the window.
    /// </summary>
    /// <param name="why">In the card's words, or null.</param>
    /// <exception cref="NoGraphicsException">It is lost again and again.</exception>
    public void Lost(string? why)
    {
        WasLost?.Invoke(why);
        CloseCard();
        long now = _clock.GetTimestamp();
        _without ??= now;
        while (_losses.TryPeek(out long first) && _clock.GetElapsedTime(first, now) > LossesCount) _losses.Dequeue();
        _losses.Enqueue(now);
        if (_losses.Count > MostLosses) throw new NoGraphicsException($"The connection to the graphics card is lost again and again. {(why is null ? "" : $"({why.Trim()})")}".TrimEnd());
    }

    public void Draw(Target target)
    {
        using var frame = new Frame(Card, target, _scene.Camera, _scene.JdTT, _scene.Background);
        _scene.Draw(frame);
    }

    /// <summary>Lets the card go. <see cref="IsReady"/> opens one again.</summary>
    public void CloseCard()
    {
        if (_card is null) return;
        Closing?.Invoke();
        _scene.Close();
        _card.Dispose();
        _card = null;
    }

    public void Dispose() => CloseCard();
}
