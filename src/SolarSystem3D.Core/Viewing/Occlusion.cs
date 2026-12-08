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
}
