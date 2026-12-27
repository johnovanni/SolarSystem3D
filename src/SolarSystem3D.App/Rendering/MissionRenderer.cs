using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using HelixToolkit.Wpf;
using SolarSystem3D.App.Missions;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.App.Rendering;

/// <summary>Draws the lines of the mission that is on, as <see cref="MissionPaths"/> works them out. The markers and the names are in <see cref="LabelOverlay"/>.</summary>
public sealed class MissionRenderer
{
    // The points are relative to the scene's origin, worked out in double precision by MissionLine. A Transform is never used: HelixToolkit draws a transformed
    // line as a wide band when the camera is close.
    private readonly ThinLines[] _lines = [Line(Palette.Mission, 3), Line(Palette.Mission, 1.2), Line(Palette.Mission, 1.2), Line(Palette.MissionOrbits, 1.2), Line(Palette.MissionOrbits, 1.2)];
    private static ThinLines Line(Rgb color, double width) => new() { Color = color.ToWpf(), Thickness = width };

    public MissionRenderer(HelixViewport3D viewport)
    {
        Paths = new((part, points) => _lines[(int)part].Points = new Point3DCollection(points.Select(p => new Point3D(p.X, p.Y, p.Z)).ToArray())); // from an array, whose size is known
        foreach (var part in new[] { PathPart.Orbits, PathPart.Dashes, PathPart.Others, PathPart.Future, PathPart.Past }) viewport.Children.Add(_lines[(int)part]);
    }

    internal MissionPaths Paths { get; }

    /// <summary>The Horizons id of the body the path is drawn around, or null while none shows.</summary>
    public string? FrameBodyId => Paths.FrameBodyId;

    internal bool HasMoreToDraw => Paths.HasMoreToDraw;

    /// <summary>Brings the lines up to date. Does nothing if the clock, the origin and the frame are the same and the camera has hardly moved.</summary>
    /// <param name="origin">What is at the scene's (0,0,0), from the Sun.</param>
    /// <param name="view">The camera, in scene coordinates.</param>
    public void Update(double jdTT, Vector3d origin, PathView view)
    {
        Paths.Update(jdTT, origin, view);
        foreach (var part in new[] { PathPart.Past, PathPart.Future, PathPart.Others, PathPart.Orbits }) _lines[(int)part].ClearFrom = Paths.ClearFrom;
    }

    internal Point3DCollection PastPoints => _lines[(int)PathPart.Past].Points;
    internal Point3DCollection FuturePoints => _lines[(int)PathPart.Future].Points;
    internal Point3DCollection OrbitPoints => _lines[(int)PathPart.Orbits].Points;
    internal Point3DCollection OrbitDashPoints => _lines[(int)PathPart.Dashes].Points;
    internal Point3DCollection OtherPoints => _lines[(int)PathPart.Others].Points;
    internal IReadOnlyList<Vector3d> OrbitLines => Paths.OrbitLines;
}
