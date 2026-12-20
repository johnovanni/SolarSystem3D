using AstroCore.Astronomy;

namespace SolarSystem3D.Core.SmallWorlds;

/// <summary>
/// The triangles of a world in its own turning axes, in km from its center. Corners are wound so that their normals point outward. The triangles are sorted into
/// boxes within boxes when the first height is asked for (<see cref="Prepare"/>), so that a height takes some hundredths of a millisecond at most.
/// </summary>
public sealed class BodyShape
{
    private const int MostInABox = 4;

    private readonly Vector3d[] _corners;
    private readonly int[] _triangles;
    private readonly Lazy<Boxes> _boxes;

    public BodyShape(IReadOnlyList<Vector3d> cornersKm, IReadOnlyList<int> triangles)
    {
        ArgumentNullException.ThrowIfNull(cornersKm);
        ArgumentNullException.ThrowIfNull(triangles);
        if (triangles.Count == 0 || triangles.Count % 3 != 0) throw new ArgumentException("A shape needs whole triangles.", nameof(triangles));
        (_corners, _triangles) = (cornersKm.ToArray(), triangles.ToArray());
        GreatestRadiusKm = _corners.Max(c => c.Length);
        _boxes = new Lazy<Boxes>(() => new Boxes(_corners, _triangles));
    }

    /// <summary>A smooth shape with three radii, in km, along the axes that turn with the world; the last is the one to the poles.</summary>
    /// <param name="around">How many corners around the equator; half as many steps from pole to pole.</param>
    public static BodyShape Ellipsoid(double aKm, double bKm, double cKm, int around)
    {
        int rows = around / 2;
        var corners = new List<Vector3d> { new(0, 0, cKm) };
        for (int row = 1; row < rows; row++)
            for (int k = 0; k < around; k++)
            {
                double polar = Math.PI * row / rows, longitude = 2 * Math.PI * k / around;
                corners.Add(new(aKm * Math.Sin(polar) * Math.Cos(longitude), bKm * Math.Sin(polar) * Math.Sin(longitude), cKm * Math.Cos(polar)));
            }
        corners.Add(new(0, 0, -cKm));
        int At(int row, int k) => 1 + (row - 1) * around + k % around;
        var triangles = new List<int>();
        for (int k = 0; k < around; k++)
        {
            triangles.AddRange([0, At(1, k), At(1, k + 1)]);
            for (int row = 1; row < rows - 1; row++) triangles.AddRange([At(row, k), At(row + 1, k), At(row + 1, k + 1), At(row, k), At(row + 1, k + 1), At(row, k + 1)]);
            triangles.AddRange([corners.Count - 1, At(rows - 1, k + 1), At(rows - 1, k)]);
        }
        return new BodyShape(corners, triangles);
    }

    public IReadOnlyList<Vector3d> CornersKm => _corners;

    /// <summary>Corner numbers, three to a triangle, counterclockwise seen from outside.</summary>
    public IReadOnlyList<int> Triangles => _triangles;

    public double GreatestRadiusKm { get; }

    /// <summary>Sorts the triangles now. It may run on any thread, away from the one that draws.</summary>
    public void Prepare() => _ = _boxes.Value;

    /// <summary>Whether that has been done.</summary>
    public bool IsPrepared => _boxes.IsValueCreated;

    /// <summary>How far a point is from the nearest point of the surface, in km; negative inside.</summary>
    public double HeightKm(Vector3d bodyFixedKm)
    {
        var (point, normal) = _boxes.Value.Nearest(bodyFixedKm);
        var away = bodyFixedKm - point;
        return Vector3d.Dot(away, normal) < 0 ? -away.Length : away.Length;
    }

    /// <summary>The point of the surface nearest to a point, in km.</summary>
    public Vector3d NearestGround(Vector3d bodyFixedKm) => _boxes.Value.Nearest(bodyFixedKm).Point;

    /// <summary>Where the line from the center through a point meets the surface, the outermost if it does more than once. Null for the center itself.</summary>
    public Vector3d? GroundBelow(Vector3d bodyFixedKm) =>
        bodyFixedKm.LengthSquared > 0 ? _boxes.Value.Outermost(bodyFixedKm.Normalized()) : null;

    /// <summary>
    /// The way up of the ground around a place on the surface: the mean outward normal of the triangles whose middles are within a distance of it, each counted by its size and less toward the edge,
    /// so that it changes smoothly as the place moves.
    /// </summary>
    public Vector3d MeanNormal(Vector3d placeKm, double withinKm)
    {
        var sum = Vector3d.Zero;
        for (int k = 0; k < _triangles.Length; k += 3)
        {
            var (a, b, c) = (_corners[_triangles[k]], _corners[_triangles[k + 1]], _corners[_triangles[k + 2]]);
            double off = ((a + b + c) / 3 - placeKm).LengthSquared / (withinKm * withinKm);
            if (off < 1) sum += Vector3d.Cross(b - a, c - a) * ((1 - off) * (1 - off));
        }
        return sum.Length > 0 ? sum.Normalized() : placeKm.Normalized();
    }

    /// <summary>Whether the surface lies between two points. What is nearer than a margin to either of them does not count, as one may be on the ground.</summary>
    public bool IsBetween(Vector3d fromKm, Vector3d toKm, double marginKm = 0)
    {
        double length = (toKm - fromKm).Length;
        return length > 2 * marginKm && _boxes.Value.IsCrossed(fromKm, (toKm - fromKm) / length, marginKm, length - marginKm);
    }

    /// <summary>The outward normal at every corner, of length 1: that of the triangles around it, each counted by its angle there. For smooth shading.</summary>
    public IReadOnlyList<Vector3d> CornerNormals() => Array.ConvertAll(_boxes.Value.CornerNormals, n => n.Normalized());

    /// <summary>A tree of boxes around the triangles: each holds either two smaller boxes or a few triangles.</summary>
    private sealed class Boxes
    {
        private readonly Vector3d[] _corners;
        private readonly int[] _triangles, _order;
        private readonly Vector3d[] _faceNormals, _cornerNormals;
        private readonly Dictionary<(int, int), Vector3d> _sideNormals;
        private readonly struct Node(Vector3d low, Vector3d high, int first, int count, int next)
        {
            public readonly Vector3d Low = low, High = high;
            public readonly int First = first, Count = count, Next = next;
        }

        private readonly Node[] _nodes;

        public Boxes(Vector3d[] corners, int[] triangles)
        {
            (_corners, _triangles) = (corners, triangles);
            int count = triangles.Length / 3;
            _order = Enumerable.Range(0, count).ToArray();
            _faceNormals = new Vector3d[count];
            _cornerNormals = new Vector3d[corners.Length];
            _sideNormals = new Dictionary<(int, int), Vector3d>(3 * count / 2);
            var middles = new Vector3d[count];
            for (int t = 0; t < count; t++)
            {
                var (ia, ib, ic) = (triangles[3 * t], triangles[3 * t + 1], triangles[3 * t + 2]);
                var (a, b, c) = (corners[ia], corners[ib], corners[ic]);
                middles[t] = (a + b + c) / 3;
                var cross = Vector3d.Cross(b - a, c - a);
                var normal = cross.Length > 0 ? cross / cross.Length : Vector3d.Zero;
                _faceNormals[t] = normal;
                // A side belongs to two faces and a corner to several. Their normals together, each corner's by its angle, tell inside from outside
                // (Baerentzen and Aanaes, 2005).
                foreach (var side in new[] { Side(ia, ib), Side(ib, ic), Side(ic, ia) })
                    _sideNormals[side] = _sideNormals.GetValueOrDefault(side, Vector3d.Zero) + normal;
                _cornerNormals[ia] += normal * Angle(b - a, c - a);
                _cornerNormals[ib] += normal * Angle(c - b, a - b);
                _cornerNormals[ic] += normal * Angle(a - c, b - c);
            }
            var nodes = new List<Node>();
            Build(0, count, middles, nodes);
            _nodes = nodes.ToArray();
        }

        /// <summary>Not of length 1.</summary>
        public Vector3d[] CornerNormals => _cornerNormals;

        private static (int, int) Side(int a, int b) => a < b ? (a, b) : (b, a);

        private static double Angle(Vector3d a, Vector3d b) => Math.Atan2(Vector3d.Cross(a, b).Length, Vector3d.Dot(a, b));

        private static double Along(Vector3d v, int axis) => axis == 0 ? v.X : axis == 1 ? v.Y : v.Z;

        private static Vector3d Least(Vector3d a, Vector3d b) => new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Min(a.Z, b.Z));
        private static Vector3d Most(Vector3d a, Vector3d b) => new(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y), Math.Max(a.Z, b.Z));

        /// <summary>One box and everything in it. The first smaller box follows it directly in the list; Next is the number of the second, or 0 for a box of triangles.</summary>
        private int Build(int first, int count, Vector3d[] middles, List<Node> nodes)
        {
            var (low, high) = (new Vector3d(1e300, 1e300, 1e300), new Vector3d(-1e300, -1e300, -1e300));
            for (int k = first; k < first + count; k++)
                for (int c = 0; c < 3; c++)
                {
                    var corner = _corners[_triangles[3 * _order[k] + c]];
                    (low, high) = (Least(low, corner), Most(high, corner));
                }
            int me = nodes.Count;
            nodes.Add(new(low, high, first, count, 0));
            if (count <= MostInABox) return me;
            var size = high - low;
            int axis = size.X >= size.Y && size.X >= size.Z ? 0 : size.Y >= size.Z ? 1 : 2;
            Array.Sort(_order, first, count, Comparer<int>.Create((a, b) => Along(middles[a], axis).CompareTo(Along(middles[b], axis))));
            int half = count / 2;
            Build(first, half, middles, nodes);
            int second = Build(first + half, count - half, middles, nodes);
            nodes[me] = new(low, high, 0, 0, second);
            return me;
        }

        private static double SquaredDistance(in Vector3d p, in Node box)
        {
            ref readonly var low = ref box.Low;
            ref readonly var high = ref box.High;
            double x = Math.Max(0, Math.Max(low.X - p.X, p.X - high.X)), y = Math.Max(0, Math.Max(low.Y - p.Y, p.Y - high.Y)), z = Math.Max(0, Math.Max(low.Z - p.Z, p.Z - high.Z));
            return x * x + y * y + z * z;
        }

        public (Vector3d Point, Vector3d Normal) Nearest(Vector3d p)
        {
            double best = double.MaxValue;
            int triangle = 0;
            Span<(int Node, double Distance)> todo = stackalloc (int, double)[64];
            int left = 1;
            todo[0] = (0, 0);
            while (left > 0)
            {
                var (n, distance) = todo[--left];
                if (distance >= best) continue;
                ref readonly var node = ref _nodes[n];
                if (node.Next == 0)
                {
                    for (int k = node.First; k < node.First + node.Count; k++)
                    {
                        double d = (p - NearestOnTriangle(p, _order[k]).Point).LengthSquared;
                        if (d < best) (best, triangle) = (d, _order[k]);
                    }
                    continue;
                }
                double one = SquaredDistance(p, _nodes[n + 1]), two = SquaredDistance(p, _nodes[node.Next]);
                // the nearer box last, so that it comes off the pile first
                if (one < two) (todo[left++], todo[left++]) = ((node.Next, two), (n + 1, one));
                else (todo[left++], todo[left++]) = ((n + 1, one), (node.Next, two));
            }
            var (point, part) = NearestOnTriangle(p, triangle);
            return (point, NormalAt(triangle, part));
        }

        private enum Part { A, B, C, AB, BC, CA, Face }

        private Vector3d NormalAt(int t, Part part)
        {
            int a = _triangles[3 * t], b = _triangles[3 * t + 1], c = _triangles[3 * t + 2];
            return part switch
            {
                Part.A => _cornerNormals[a], Part.B => _cornerNormals[b], Part.C => _cornerNormals[c],
                Part.AB => _sideNormals[Side(a, b)], Part.BC => _sideNormals[Side(b, c)], Part.CA => _sideNormals[Side(c, a)],
                _ => _faceNormals[t],
            };
        }

        /// <summary>The nearest point of one triangle, and on what part of it that is (Ericson, Real-Time Collision Detection, 5.1.5).</summary>
        private (Vector3d Point, Part On) NearestOnTriangle(in Vector3d p, int t)
        {
            var (a, b, c) = (_corners[_triangles[3 * t]], _corners[_triangles[3 * t + 1]], _corners[_triangles[3 * t + 2]]);
            var (ab, ac, ap) = (b - a, c - a, p - a);
            double d1 = Vector3d.Dot(ab, ap), d2 = Vector3d.Dot(ac, ap);
            if (d1 <= 0 && d2 <= 0) return (a, Part.A);
            var bp = p - b;
            double d3 = Vector3d.Dot(ab, bp), d4 = Vector3d.Dot(ac, bp);
            if (d3 >= 0 && d4 <= d3) return (b, Part.B);
            double vc = d1 * d4 - d3 * d2;
            if (vc <= 0 && d1 >= 0 && d3 <= 0) return (a + ab * (d1 / (d1 - d3)), Part.AB);
            var cp = p - c;
            double d5 = Vector3d.Dot(ab, cp), d6 = Vector3d.Dot(ac, cp);
            if (d6 >= 0 && d5 <= d6) return (c, Part.C);
            double vb = d5 * d2 - d1 * d6;
            if (vb <= 0 && d2 >= 0 && d6 <= 0) return (a + ac * (d2 / (d2 - d6)), Part.CA);
            double va = d3 * d6 - d5 * d4;
            if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return (b + (c - b) * ((d4 - d3) / (d4 - d3 + (d5 - d6))), Part.BC);
            double total = va + vb + vc;
            return (a + ab * (vb / total) + ac * (vc / total), Part.Face);
        }

        /// <summary>The farthest point from the center where the surface crosses the half line from the center along a direction of length 1.</summary>
        public Vector3d? Outermost(Vector3d direction)
        {
            double best = double.NegativeInfinity;
            Span<int> todo = stackalloc int[64];
            int left = 1;
            todo[0] = 0;
            while (left > 0)
            {
                int n = todo[--left];
                var node = _nodes[n];
                if (!(LastInside(direction, node.Low, node.High) > best)) continue;
                if (node.Next == 0)
                    for (int k = node.First; k < node.First + node.Count; k++) best = Math.Max(best, Crossing(direction, _order[k]));
                else (todo[left++], todo[left++]) = (n + 1, node.Next);
            }
            return best > 0 ? direction * best : null;
        }

        /// <summary>Whether the line from a point along a direction of length 1 meets the surface between two distances.</summary>
        public bool IsCrossed(Vector3d from, Vector3d direction, double nearest, double farthest)
        {
            Span<int> todo = stackalloc int[64];
            int left = 1;
            todo[0] = 0;
            while (left > 0)
            {
                int n = todo[--left];
                ref readonly var node = ref _nodes[n];
                if (!(LastInside(direction, node.Low - from, node.High - from) >= nearest)) continue;
                if (node.Next == 0)
                {
                    for (int k = node.First; k < node.First + node.Count; k++)
                        if (Crossing(direction, _order[k], from) is var at && at >= nearest && at <= farthest) return true;
                }
                else (todo[left++], todo[left++]) = (n + 1, node.Next);
            }
            return false;
        }

        /// <summary>How far along the half line it leaves a box, or minus infinity if it misses it.</summary>
        private static double LastInside(Vector3d d, Vector3d low, Vector3d high)
        {
            double near = 0, far = double.PositiveInfinity;
            for (int axis = 0; axis < 3; axis++)
            {
                double speed = Along(d, axis), a = Along(low, axis), b = Along(high, axis);
                if (speed == 0)
                {
                    if (a > 0 || b < 0) return double.NegativeInfinity;
                    continue;
                }
                double ta = a / speed, tb = b / speed;
                (near, far) = (Math.Max(near, Math.Min(ta, tb)), Math.Min(far, Math.Max(ta, tb)));
            }
            return near <= far * (1 + 1e-12) ? far * (1 + 1e-12) : double.NegativeInfinity;
        }

        /// <summary>How far along the half line it crosses a triangle, or minus infinity (Möller and Trumbore). Its sides belong to it, so nothing slips between two.</summary>
        private double Crossing(Vector3d d, int t, Vector3d from = default)
        {
            var (a, b, c) = (_corners[_triangles[3 * t]], _corners[_triangles[3 * t + 1]], _corners[_triangles[3 * t + 2]]);
            var (ab, ac) = (b - a, c - a);
            var h = Vector3d.Cross(d, ac);
            double det = Vector3d.Dot(ab, h);
            if (det == 0) return double.NegativeInfinity;
            var s = from - a;
            double u = Vector3d.Dot(s, h) / det;
            var q = Vector3d.Cross(s, ab);
            double v = Vector3d.Dot(d, q) / det;
            const double edge = -1e-9;
            return u >= edge && v >= edge && u + v <= 1 - edge ? Vector3d.Dot(ac, q) / det : double.NegativeInfinity;
        }
    }
}
