namespace SolarSystem3D.Drawing;

/// <summary>Nothing can be drawn on this computer, or no longer. The message is for the user.</summary>
public sealed class NoGraphicsException : Exception
{
    public NoGraphicsException(string message, Exception? inner = null) : base(message, inner) { }

    /// <summary>The computer can draw, but a file of the app is missing or damaged.</summary>
    public bool IsAboutAFile { get; init; }
}
