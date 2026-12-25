using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;

namespace SolarSystem3D.App.Rendering;

/// <summary>Flat ring surfaces, in the plane z = 0 around the planet's center. The first texture coordinate goes from 0 at the inner to 1 at the outer edge.</summary>
internal static class RingShape
{
    /// <summary>So many corners that the edge is never more than 1.5 km off a circle at Saturn's rings.</summary>
    public const int Steps = 720;

    /// <summary>
    /// How far from the planet's center its shadow on the plane reaches in one direction; 0 on the day side. In the units of <paramref name="equatorial"/>.
    /// </summary>
    /// <param name="sun">The direction of the Sun, along the plane's axes.</param>
    /// <param name="polarRatio">The planet's polar radius in equatorial ones.</param>
    public static double ShadowReach(Vector3d sun, double equatorial, double polarRatio, double angle)
    {
        // With the heights stretched the planet is a ball, and a point is in its shadow if the line to the Sun passes the center nearer than the ball's radius.
        double along = sun.X * Math.Cos(angle) + sun.Y * Math.Sin(angle);
        if (along >= 0) return 0;
        double z = sun.Z / polarRatio, length = sun.X * sun.X + sun.Y * sun.Y + z * z;
        double missed = 1 - along * along / length;
        return missed <= 1e-12 ? double.PositiveInfinity : equatorial / Math.Sqrt(missed);
    }

    /// <summary>
    /// One of <paramref name="parts"/> equal pieces around the ring, cut in two along the edge of the planet's shadow: what is in the Sun and what is in the shadow. Null for one that is empty.
    /// </summary>
    /// <param name="reach">How far the shadow reaches at an angle; null if no shadow is drawn.</param>
    public static (MeshGeometry3D? Lit, MeshGeometry3D? Shaded) Cut(double inner, double outer, Func<double, double>? reach, int part, int parts, int rows = 2, int first = 0, int all = 0)
    {
        double Edge(double angle) => reach is null ? inner : Math.Clamp(reach(angle), inner, outer);
        double Across(double r) => (r - inner) / (outer - inner);
        int steps = Steps / parts, from = part * steps;
        return (Between(a => (Edge(a), outer), Across, from, from + steps, rows, first, all), reach is null ? null : Between(a => (inner, Edge(a)), Across, from, from + steps, rows, first, all));
    }

    /// <summary>A strip around the planet, from one distance to another at each angle; null if it is empty.</summary>
    /// <param name="from">Where it begins, in <see cref="Steps"/> around.</param>
    /// <param name="rows">The rows of dots that it has in its picture. The strip goes from the middle of the first to the middle of the last.</param>
    /// <param name="first">The first of its rows.</param>
    /// <param name="all">All the rows in the picture; 0 if there are no others.</param>
    public static MeshGeometry3D? Between(Func<double, (double From, double To)> at, Func<double, double>? texture = null, int from = 0, int to = Steps, int rows = 1, int first = 0, int all = 0)
    {
        var positions = new Point3DCollection(2 * (to - from) + 2);
        var places = new PointCollection(2 * (to - from) + 2);
        var corners = new Int32Collection(6 * (to - from));
        bool before = false;
        for (int k = from; k <= to; k++)
        {
            double angle = 2 * Math.PI * k / Steps, cos = Math.Cos(angle), sin = Math.Sin(angle);
            var (near, far) = at(angle);
            positions.Add(new Point3D(near * cos, near * sin, 0));
            positions.Add(new Point3D(far * cos, far * sin, 0));
            double row = (first + 0.5 + (rows - 1.0) * (k - from) / (to - from)) / Math.Max(all, rows);
            places.Add(new Point(texture?.Invoke(near) ?? 0, row));
            places.Add(new Point(texture?.Invoke(far) ?? 1, row));
            bool wide = far > near;
            if (k > from && (wide || before))
            {
                int i = 2 * (k - from) - 2;
                foreach (int corner in new[] { i, i + 1, i + 2, i + 2, i + 1, i + 3 }) corners.Add(corner);
            }
            before = wide;
        }
        if (corners.Count == 0) return null;
        var mesh = new MeshGeometry3D { Positions = positions, TextureCoordinates = places, TriangleIndices = corners };
        mesh.Freeze();
        return mesh;
    }
}
