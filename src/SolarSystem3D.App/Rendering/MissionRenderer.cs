using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using HelixToolkit.Wpf;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// Draws the path of the mission that is on: bright and thick where the spacecraft has been, thin where it is going. <see cref="MissionLine"/>
/// works out the pieces. The marker and the name are in <see cref="LabelOverlay"/>.
/// </summary>
public sealed class MissionRenderer
{
    // The points are relative to the scene's origin, worked out in double precision by MissionLine. A Transform is never used: HelixToolkit draws a transformed
    // line as a wide band when the camera is close.
    private readonly ThinLines _past = new() { Color = Palette.Mission, Thickness = 3 };
    private readonly ThinLines _future = new() { Color = Palette.Mission, Thickness = 1.2 };
    private MissionLine? _line;

    public MissionRenderer(HelixViewport3D viewport)
    {
        viewport.Children.Add(_future);
        viewport.Children.Add(_past);
    }

    /// <summary>Where the path is seen from; takes effect at the next <see cref="Update"/>.</summary>
    public PathFrame Frame { get; set; }

    /// <summary>The Horizons id of the body the path is drawn around, or null while none shows.</summary>
    public string? FrameBodyId => _line?.FrameBodyId;

    /// <summary>Whether the path is drawn over the turning ground of the planet that the craft lands on.</summary>
    public bool TurnsWithTheGround => _line is { TurnsWithTheGround: true };

    /// <param name="landing">The landing of the craft, or null if it does not land.</param>
    public void Show(Spacecraft craft, PathFrame frame, LandingView? landing)
    {
        Hide();
        _line = new MissionLine(craft, landing);
        Frame = frame;
    }

    public void Hide()
    {
        _line = null;
        _past.Points = new Point3DCollection();
        _future.Points = new Point3DCollection();
    }

    /// <summary>Brings the lines up to date. Does nothing if the clock, the origin and the frame are the same and the camera has hardly moved.</summary>
    /// <param name="origin">What is at the scene's (0,0,0), from the Sun.</param>
    /// <param name="view">The camera, in scene coordinates.</param>
    public void Update(double jdTT, Vector3d origin, PathView view)
    {
        if (_line is null) return;
        bool changed = _line.Update(jdTT, Frame, origin, view);
        // During a flyby the path can go behind the planet and its moons. Twice as far as the planet there is nothing more that would show.
        _past.ClearFrom = _future.ClearFrom = FrameBodyId is null or PathLines.SunId ? double.PositiveInfinity : 2 * (_line.CenterInScene - view.Eye).Length;
        if (!changed) return;
        _past.Points = Points(_line.InScene(_line.Past));
        _future.Points = Points(_line.InScene(_line.Future));
    }

    private static Point3DCollection Points(IEnumerable<Vector3d> points) => new(points.Select(p => new Point3D(p.X, p.Y, p.Z)));
}
