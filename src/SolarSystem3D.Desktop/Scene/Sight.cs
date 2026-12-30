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
    /// Where a spacecraft is in the view, or null: it has no position on this date, or is out of view or behind a ball. One that has landed, or struck the ground, is on the ground of its world as that is drawn.
    /// </summary>
    public Point? Visible(Spacecraft craft)
    {
        if (craft.IsWhereItStruck) return Visible(craft.StruckAt!);
        if (!craft.HasPosition) return null;
        if (craft.IsLanded) return Visible(craft.Landing!);
        var km = _scene.At(craft);
        // Galileo's probe sinks below Jupiter's cloud tops, just inside the globe as it is drawn. Its mark shows as long as the cloud tops straight above it do.
        return InView(km, 0) is { } at && !IsBehind(CloudTopsAbove(craft) ?? km, craft.Landing) ? at : null;
    }

    /// <summary>Where a landing place is in the view, or null if it is out of view, round the edge of its world, or behind another ball.</summary>
    public Point? Visible(LandingSite site)
    {
        if (_scene.WorldOf(site.BodyId) is not { } world) return null;
        var km = _scene.At(world) + site.FromCenterAt(_scene.TurnedAsOnJd(site.BodyId), GlobeLayers.DrawScale(world, _scene.Options.BodyScale)) * GlobeGeometry.AuKm;
        return InView(km, 0) is { } at && !IsBehind(km, site) ? at : null;
    }

    /// <summary>
    /// Whether a craft at a place is behind a ball. However low it flies, it is hidden as soon as it is round the edge. Only a planet drawn too large does not hide a craft that is inside it, and none
    /// hides anything while the eye is inside.
    /// </summary>
    /// <param name="near">A landing place that it is at, or may be near: the planet there hides everything round its edge, down to the ground.</param>
    private bool IsBehind(Vector3d km, LandingSite? near)
    {
        var eye = _scene.Camera.EyeKm;
        if (Shapes.Exists(s => s.Shape.Hides(km, onTheGround: s.Body.Id == near?.BodyId))) return true;
        foreach (var (body, ball, pole, ratio) in _balls)
        {
            if (Shapes.Exists(s => s.Body == body) || IsInside(eye, ball, pole, ratio)) continue;
            double scale = GlobeLayers.DrawScale(body, _scene.Options.BodyScale);
            if (body.Id == near?.BodyId && GlobeCatalog.TryGet(body.Id, out var ground))
            {
                if (Occlusion.IsOverTheHorizon(eye, km, ball with { Radius = ground.EquatorialKm * scale }, near.AxesAt(_scene.JdTT) * new Vector3d(0, 0, 1), ground.PolarRatio)) return true;
            }
            else if (scale > 1.001 && IsInside(km, ball, pole, ratio) ? Occlusion.IsHidden(eye, km, ball, pole, ratio) : Occlusion.IsOverTheHorizon(eye, km, ball, pole, ratio)) return true;
        }
        return false;
    }

    /// <summary>
    /// The place on the globe straight above a craft that has sunk a little way into a planet with no ground, or null: for any other craft, for one still outside, and with the planet drawn too large.
    /// </summary>
    private Vector3d? CloudTopsAbove(Spacecraft craft)
    {
        if (craft.Landing is not { HasGround: false } site || _scene.WorldOf(site.BodyId) is not { } planet || GlobeLayers.DrawScale(planet, _scene.Options.BodyScale) > 1.001) return null;
        double height = SurfaceHeight.Km(planet, craft.Position, _scene.Utc);
        return height < 0 ? _scene.At(craft) - (craft.Position - planet.Position).Normalized() * height : null;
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
