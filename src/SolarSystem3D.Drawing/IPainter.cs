namespace SolarSystem3D.Drawing;

/// <summary>Draws one kind of thing. What was set stays until it is set anew or taken away.</summary>
public interface IPainter : IDisposable
{
    /// <summary>Lets the card work out what has to be there before anything is painted. It is called for all painters before the first <see cref="Draw"/>.</summary>
    void Prepare(Frame frame) { }
    void Draw(Frame frame);
}
