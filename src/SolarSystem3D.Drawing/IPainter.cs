namespace SolarSystem3D.Drawing;

/// <summary>Draws one kind of thing. What was set stays until it is set anew or taken away.</summary>
public interface IPainter : IDisposable
{
    void Draw(Frame frame);
}
