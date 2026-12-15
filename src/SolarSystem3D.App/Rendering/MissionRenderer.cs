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
    // The points are made relative to the scene's origin, in double precision. A Transform is never used: HelixToolkit draws a transformed
    // line as a wide band when the camera is close.
    private readonly LinesVisual3D _past = new() { Color = Palette.Mission, Thickness = 3 };
    private readonly LinesVisual3D _future = new() { Color = Palette.Mission, Thickness = 1.2 };
    private Spacecraft? _craft;
    private MissionLine? _line;
    private Vector3d _offset;

    public MissionRenderer(HelixViewport3D viewport)
    {
        viewport.Children.Add(_future);
        viewport.Children.Add(_past);
    }

    /// <summary>Where the path is seen from; takes effect at the next <see cref="Update"/>.</summary>
    public PathFrame Frame { get; set; }

    /// <summary>The Horizons id of the body the path is drawn around, or null while none shows.</summary>
    public string? FrameBodyId => _line?.FrameBodyId;

    public void Show(Spacecraft craft, PathFrame frame)
    {
        Hide();
        _craft = craft;
        _line = new MissionLine(craft.Track, craft.BodyPositionAt);
        Frame = frame;
    }

    public void Hide()
    {
        (_craft, _line) = (null, null);
        _past.Points = new Point3DCollection();
        _future.Points = new Point3DCollection();
    }

    /// <summary>Brings the lines up to date. Does nothing if the clock, the origin and the frame are the same and the camera is not much closer.</summary>
    /// <param name="eye">The camera, in scene coordinates.</param>
    /// <param name="origin">What is at the scene's (0,0,0), from the Sun.</param>
    public void Update(double jdTT, Vector3d eye, Vector3d origin)
    {
        if (_craft is null || _line is null) return;
        bool changed = _line.Update(jdTT, Frame, (_craft.Position - origin - eye).Length);
        // The path is drawn where the body it is seen from is now.
        var offset = (_line.FrameBodyId is { } id && id != PathLines.SunId ? _craft.BodyPositionAt(id, jdTT) : Vector3d.Zero) - origin;
        if (!changed && offset == _offset) return;
        _offset = offset;
        _past.Points = ToScene(_line.Past, offset);
        _future.Points = ToScene(_line.Future, offset);
    }

    private static Point3DCollection ToScene(IReadOnlyList<Vector3d> points, Vector3d offset)
    {
        var scene = new Point3DCollection(points.Count);
        foreach (var p in points) scene.Add(new Point3D(offset.X + p.X, offset.Y + p.Y, offset.Z + p.Z));
        return scene;
    }
}
