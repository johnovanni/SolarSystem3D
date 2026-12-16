using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Viewing;

/// <summary>A drawn ball, in scene coordinates.</summary>
public readonly record struct Sphere(Vector3d Centre, double Radius);

/// <summary>Whether a point in the scene is hidden from the camera behind a drawn ball, for placing screen labels.</summary>
public static class Occlusion
{
    /// <summary>A point within this multiple of a ball's radius belongs to that ball (its centre, or a feature on its surface).</summary>
    public const double OwnMargin = 1.01;

    /// <summary>
    /// True when the straight line from <paramref name="eye"/> to <paramref name="point"/> passes through one of
    /// <paramref name="spheres"/>. A ball never hides points on or inside itself (see <see cref="OwnMargin"/>).
    /// </summary>
    public static bool IsHidden(Vector3d eye, Vector3d point, IReadOnlyList<Sphere> spheres)
    {
        var seg = point - eye;
        double segLen2 = seg.LengthSquared;
        foreach (var s in spheres)
        {
            double r2 = s.Radius * s.Radius;
            if ((point - s.Centre).LengthSquared <= r2 * OwnMargin * OwnMargin) continue;
            // The segment's closest approach to the centre.
            double t = segLen2 > 0 ? Math.Clamp(Vector3d.Dot(s.Centre - eye, seg) / segLen2, 0, 1) : 0;
            if ((eye + seg * t - s.Centre).LengthSquared < r2) return true;
        }
        return false;
    }

    /// <summary>The same for one ball that is flattened at its poles, such as Saturn.</summary>
    /// <param name="ball">The ball, with the radius of its equator.</param>
    /// <param name="pole">Unit vector along its axis.</param>
    /// <param name="polarRatio">Polar radius divided by equatorial radius.</param>
    public static bool IsHidden(Vector3d eye, Vector3d point, Sphere ball, Vector3d pole, double polarRatio) =>
        IsHidden(Stretched(eye, ball, pole, polarRatio), Stretched(point, ball, pole, polarRatio), [new Sphere(Vector3d.Zero, ball.Radius)]);

    /// <summary>
    /// The same for a place on the ball's own ground or above it, such as a craft that has landed: hidden as soon as it is round the edge. A point a hair
    /// below the ground counts as on it. As the ball turns, a place goes out of sight once and comes back once.
    /// </summary>
    public static bool IsOverTheHorizon(Vector3d eye, Vector3d point, Sphere ball, Vector3d pole, double polarRatio)
    {
        Vector3d from = Stretched(point, ball, pole, polarRatio), toEye = Stretched(eye, ball, pole, polarRatio) - from;
        double up = Vector3d.Dot(from, toEye);
        if (up >= 0) return false; // the way to the camera goes up from the ground
        double nearest = Math.Min(1, -up / toEye.LengthSquared); // where that way comes nearest to the center
        return (from + toEye * nearest).LengthSquared < ball.Radius * ball.Radius;
    }

    /// <summary>A point from the ball's center, with everything stretched along the axis: that makes the ball round and keeps straight lines straight.</summary>
    private static Vector3d Stretched(Vector3d p, Sphere ball, Vector3d pole, double polarRatio)
    {
        var offset = p - ball.Centre;
        return offset + pole * (Vector3d.Dot(offset, pole) * (1 / polarRatio - 1));
    }
}
