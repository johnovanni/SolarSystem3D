using Avalonia;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;

namespace SolarSystem3D.Desktop.Scene;

/// <summary>Finds the body that a click means.</summary>
internal static class Picker
{
    /// <summary>Just over the ring of a spacecraft's mark.</summary>
    private const double OnTheMark = 10;

    /// <summary>The body drawn nearest to a place in the view (in units of the window), or null. What is behind the globe that is clicked on is not meant.</summary>
    public static CelestialBody? At(SceneContent scene, Point click)
    {
        if (scene.System is not { } system) return null;
        // The mark of a spacecraft is drawn over everything, so a click on it means the craft, also in front of a planet.
        if (scene.Mission.Marks().Craft is { } mark && (mark.X - click.X) * (mark.X - click.X) + (mark.Y - click.Y) * (mark.Y - click.Y) <= OnTheMark * OnTheMark) return system.Craft;
        scene.UpdateSmallBodies(); // the card moves their dots: Core's places can be old
        var camera = scene.Camera;
        var (options, scale, eye) = (scene.Options, scene.DotsPerPixel, camera.EyeKm);
        var way = camera.WayTo(click.X * scale, click.Y * scale);

        // The globe that the click is on, and how far it is.
        CelestialBody? on = null;
        double ground = double.PositiveInfinity;
        var shapes = scene.ShapesInView();
        foreach (var (body, _, shape) in shapes) if (shape.FarAlong(way) is { } far && far < ground) (on, ground) = (body, far);
        foreach (var (body, ball) in scene.Balls)
        {
            if (shapes.Exists(s => s.Body == body)) continue;
            var (sphere, pole, ratio) = scene.FormOf(body, ball);
            Vector3d Round(Vector3d v) => v + pole * (Vector3d.Dot(v, pole) * (1 / ratio - 1)); // stretched along its axis it is a ball, and straight ways stay straight
            Vector3d from = Round(sphere.Centre - eye), to = Round(way);
            double r2 = sphere.Radius * sphere.Radius, along = Vector3d.Dot(from, to), square = to.LengthSquared, under = along * along - square * (from.LengthSquared - r2);
            if (along <= 0 || under <= 0 || from.LengthSquared <= r2) continue; // beside it, behind the eye, or the eye is inside it, where nothing of it shows
            double far = (along - Math.Sqrt(under)) / square;
            if (far < ground) (on, ground) = (body, far);
        }

        CelestialBody? best = null;
        double bestScore = double.MaxValue;
        Consider(system.Sun, 14, 0);
        foreach (var p in system.Planets) Consider(p, 14, 0);
        if (options.ShowDwarfPlanets) foreach (var d in system.DwarfPlanets) Consider(d, 12, 1);
        foreach (var m in scene.VisibleMoons) Consider(m, 10, 2);
        foreach (var body in scene.ShownApart) Consider(body, 10, 2);
        if (scene.Origin is Asteroid or Comet) Consider(scene.Origin, 10, 2);
        if (options.ShowComets) foreach (var c in system.Comets) if (c.HasDot(scene.JdTT)) Consider(c, 7, 4);
        if (options.ShowAsteroids) foreach (var a in scene.AsteroidsByBrightness) Consider(a, 7, 5);
        return best;

        void Consider(CelestialBody body, double tolerance, double handicap)
        {
            var at = scene.At(body);
            if (camera.Project(at) is not { } dots) return;
            double x = dots.X / scale - click.X, y = dots.Y / scale - click.Y, off = Math.Sqrt(x * x + y * y);
            if (body != on && off > tolerance && (off > scene.PixelsAcross(scene.DrawnRadius(body), at) || shapes.Exists(s => s.Body == body))) return;
            if (off + handicap >= bestScore || (body != on && (at - eye).Length > ground)) return;
            (best, bestScore) = (body, off + handicap);
        }
    }
}
