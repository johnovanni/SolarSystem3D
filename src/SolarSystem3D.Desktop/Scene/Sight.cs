using Avalonia;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.SmallWorlds;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.Desktop.Scene;

/// <summary>What the camera sees, in units of the window, and what is behind a ball.</summary>
internal sealed class Sight
{
    /// <summary>A ball smaller than this hides nothing.</summary>
    private const double HidesFrom = 3;

    private readonly SceneContent _scene;
    private readonly List<(CelestialBody Body, Sphere Ball, Vector3d Pole, double PolarRatio)> _balls = [];

    public Sight(SceneContent scene)
    {
        _scene = scene;
        Size = new(scene.Camera.Width / scene.DotsPerPixel, scene.Camera.Height / scene.DotsPerPixel);
        Shapes = scene.ShapesInView();
        foreach (var (body, ball) in scene.Balls)
        {
            if (scene.PixelsAcross(2 * ball.RadiusKm, ball.Km) < HidesFrom) continue;
            var (sphere, pole, ratio) = scene.FormOf(body, ball);
            _balls.Add((body, sphere, pole, ratio));
        }
    }

    public Size Size { get; }
    /// <summary>The worlds with measured shapes that are large enough to hide a name.</summary>
    public List<(CelestialBody Body, SmallWorld World, ShapeInView Shape)> Shapes { get; }

    /// <summary>Where a place is in the view, or null: outside it by more than a margin, or behind a ball. The middle of a ball is not hidden by that ball.</summary>
    public Point? Visible(Vector3d km, double margin = 0, CelestialBody? onTheGroundOf = null) =>
        InView(km, margin) is { } at && !_balls.Exists(b => Occlusion.IsHidden(_scene.Camera.EyeKm, km, b.Ball, b.Pole, b.PolarRatio)) && !Shapes.Exists(s => s.Shape.Hides(km, s.Body == onTheGroundOf)) ? at : null;

    /// <summary>
    /// Where a spacecraft is in the view, or null: it has no position on this date, or is out of view or behind a ball. However low it flies, it is hidden as soon as it is round the edge. Only a
    /// planet drawn too large does not hide a craft that is inside it, and none hides anything while the eye is inside.
    /// </summary>
    public Point? Visible(Spacecraft craft)
    {
        if (!craft.HasPosition) return null;
        Vector3d eye = _scene.Camera.EyeKm, km = _scene.At(craft);
        if (InView(km, 0) is not { } at || Shapes.Exists(s => s.Shape.Hides(km))) return null;
        foreach (var (body, ball, pole, ratio) in _balls)
        {
            if (Shapes.Exists(s => s.Body == body) || IsInside(eye, ball, pole, ratio)) continue;
            bool tooLarge = GlobeLayers.DrawScale(body, _scene.Options.BodyScale) > 1.001 && IsInside(km, ball, pole, ratio);
            if (tooLarge ? Occlusion.IsHidden(eye, km, ball, pole, ratio) : Occlusion.IsOverTheHorizon(eye, km, ball, pole, ratio)) return null;
        }
        return at;
    }

    private Point? InView(Vector3d km, double margin) =>
        _scene.Camera.Project(km) is { } p && _scene.Camera.IsInPicture(p, margin * _scene.DotsPerPixel) ? new(p.X / _scene.DotsPerPixel, p.Y / _scene.DotsPerPixel) : null;

    /// <summary>Whether a place is inside a ball that is flattened at its poles.</summary>
    private static bool IsInside(Vector3d km, Sphere ball, Vector3d pole, double ratio)
    {
        var from = km - ball.Centre;
        return (from + pole * (Vector3d.Dot(from, pole) * (1 / ratio - 1))).Length < ball.Radius;
    }
}
