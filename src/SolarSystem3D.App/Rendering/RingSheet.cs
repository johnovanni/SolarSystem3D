using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Rings;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// How a planet's wide rings look from every height above their plane, with the Sun where it is: from the inner to the outer edge, and for ever fewer dots across, each the average of two finer ones.
/// Where the camera is plays no part, so this is made again only when the Sun has moved.
/// </summary>
internal sealed class RingTable
{
    /// <summary>The number of heights, evenly spread in the logarithm of the sine, from <see cref="LeastSin"/> to straight above.</summary>
    private const int Heights = 64;
    private const double LeastSin = 1e-4;
    private static readonly double PerLog = (Heights - 1) / -Math.Log(LeastSin);

    /// <summary>The number of times that the dots across can be halved.</summary>
    public static readonly int Halvings = (int)Math.Log2(RingPaint.Most / RingPaint.Fewest);

    // For each number of dots across: dot after dot, all heights of one together.
    private readonly float[][] _hides, _glows;

    public RingTable(RingSystem rings, double innerKm, double outerKm, double sinSun, bool lit)
    {
        (Rings, InnerKm, OuterKm, SinSun, Lit) = (rings, innerKm, outerKm, sinSun, lit);
        _hides = new float[Halvings + 1][];
        _glows = new float[Halvings + 1][];
        var sines = Enumerable.Range(0, Heights).Select(h => Math.Exp((h - (Heights - 1)) / PerLog)).ToArray();
        var hides = _hides[0] = new float[RingPaint.Most * Heights];
        var glows = _glows[0] = new float[RingPaint.Most * Heights];
        double step = (outerKm - innerKm) / RingPaint.Most;
        Parallel.For(0, 32, block =>
        {
            for (int x = block * RingPaint.Most / 32; x < (block + 1) * RingPaint.Most / 32; x++)
            {
                double radius = innerKm + (x + 0.5) * step;
                for (int h = 0; h < Heights; h++)
                {
                    var (hidden, light) = RingPaint.At(rings, radius, sinSun, sines[h], lit);
                    hides[x * Heights + h] = (float)hidden;
                    glows[x * Heights + h] = (float)light;
                }
            }
        });
        for (int level = 1; level <= Halvings; level++) (_hides[level], _glows[level]) = (Halved(_hides[level - 1]), Halved(_glows[level - 1]));
    }

    public RingSystem Rings { get; }
    public double InnerKm { get; }
    public double OuterKm { get; }
    public double SinSun { get; }
    public bool Lit { get; }

    private static float[] Halved(float[] finer)
    {
        var half = new float[finer.Length / 2];
        for (int to = 0, from = 0; to < half.Length; from += Heights)
            for (int h = 0; h < Heights; h++, from++, to++) half[to] = (finer[from] + finer[from + Heights]) / 2;
        return half;
    }

    /// <summary>Where a height is among those of the table.</summary>
    public static double HeightAt(double sin) => sin <= LeastSin ? 0 : Math.Min(Heights - 1, Heights - 1 + Math.Log(sin) * PerLog);

    /// <summary>What the ring hides and how bright it is on the screen, before the angle to the Sun is counted in.</summary>
    /// <param name="across">From 0 at the inner to 1 at the outer edge.</param>
    /// <param name="height">From <see cref="HeightAt"/>.</param>
    /// <param name="halvings">How often the dots are halved in number; in between it is a mix of the two.</param>
    public (float Hides, float Glows) At(double across, double height, double halvings)
    {
        int level = Math.Min((int)halvings, Halvings - 1);
        float coarse = (float)(halvings - level);
        var fine = At(level, across, height);
        if (coarse <= 0) return fine;
        var other = At(level + 1, across, height);
        return (fine.Hides + (other.Hides - fine.Hides) * coarse, fine.Glows + (other.Glows - fine.Glows) * coarse);
    }

    private (float Hides, float Glows) At(int level, double across, double height)
    {
        int width = RingPaint.Most >> level;
        double x = Math.Clamp(across * width - 0.5, 0, width - 1);
        int left = Math.Min((int)x, width - 2), low = Math.Min((int)height, Heights - 2);
        float right = (float)(x - left), up = (float)(height - low);
        int at = left * Heights + low;
        return (Mixed(_hides[level], at, right, up), Mixed(_glows[level], at, right, up));
    }

    private static float Mixed(float[] of, int at, float right, float up)
    {
        float a = of[at] + (of[at + 1] - of[at]) * up, b = of[at + Heights] + (of[at + Heights + 1] - of[at + Heights]) * up;
        return a + (b - a) * right;
    }
}

/// <summary>From where the wide rings are seen: all lengths in km along the axes of the rings.</summary>
/// <param name="Eye">The camera.</param>
/// <param name="Sun">The direction of the Sun.</param>
/// <param name="PerRadian">The dots of the screen for a small angle.</param>
/// <param name="Alpha">How much of the rings is there, 0 to 1, while they fade in.</param>
internal readonly record struct RingSeen(Vector3d Eye, Vector3d Sun, double PerRadian, double Alpha)
{
    /// <summary>How far the camera is from the nearest part of a flat ring, or of a piece of it between two angles; not under a kilometer.</summary>
    public double Nearest(double innerKm, double outerKm, double from = 0, double to = 2 * Math.PI)
    {
        double flat = Math.Sqrt(Eye.X * Eye.X + Eye.Y * Eye.Y), middle = (from + to) / 2;
        double aside = Math.IEEERemainder(Math.Atan2(Eye.Y, Eye.X) - middle, 2 * Math.PI);
        double angle = middle + Math.Clamp(aside, from - middle, to - middle), off = Math.Cos(middle + aside - angle);
        double r = Math.Clamp(flat * off, innerKm, outerKm);
        return Math.Max(1, (Eye - new Vector3d(r * Math.Cos(angle), r * Math.Sin(angle), 0)).Length);
    }

    /// <summary>Whether the rings look the same from another place: within 1% in height and half a degree, seen from any part of them.</summary>
    public bool LooksLike(RingSeen other, RingTable table)
    {
        if (Alpha != other.Alpha || Math.Abs(PerRadian - other.PerRadian) > 0.01 * PerRadian) return false;
        double near = Math.Min(Nearest(table.InnerKm, table.OuterKm), other.Nearest(table.InnerKm, table.OuterKm));
        // Straight toward the Sun the light of dust changes with every tenth of a degree.
        double least = table.Rings.Look == RingLook.Brightened && Math.Max(PhaseAt(default), other.PhaseAt(default)) > 160 ? 0.0015 : 0.008;
        return Math.Abs(Eye.Z - other.Eye.Z) <= 0.01 * Math.Max(Math.Min(Math.Abs(Eye.Z), Math.Abs(other.Eye.Z)), 1e-3 * near)
            && (Eye - other.Eye).Length <= least * near && (Sun - other.Sun).Length <= least;
    }

    /// <summary>The angle at a place between the Sun and the camera, in degrees: 180 where the camera looks straight at the Sun.</summary>
    public double PhaseAt(Vector3d place)
    {
        var way = Eye - place;
        double length = way.Length;
        return length > 0 ? Math.Acos(Math.Clamp(Vector3d.Dot(way, Sun) / length, -1, 1)) / Frames.Deg : 0;
    }

    /// <summary>How the ring's plane is seen at a place: the sine of the camera's height above it there, and how many dots of the screen a kilometer outward is wide, counted straight across the ring's lines.</summary>
    public (double Sin, double PerKm) At(double cos, double sin, double radiusKm)
    {
        var way = Eye - new Vector3d(radiusKm * cos, radiusKm * sin, 0);
        double length = Math.Max(way.Length, 1);
        double up = Math.Min(1, Math.Abs(way.Z) / length), along = (way.Y * cos - way.X * sin) / length;
        return (up, PerRadian / length * up / Math.Sqrt(Math.Max(1e-12, 1 - along * along)));
    }
}

/// <summary>
/// Paints one piece of a wide ring for where the camera is: every dot by the height that it is seen from there, by the angle to the Sun there, and with no finer lines than the screen can show there.
/// WPF cannot do the last by itself, and without it the rings would glitter.
/// </summary>
internal sealed class RingSheet
{
    private byte[] _hides = [], _glows = [];

    /// <summary>The dots from the inner to the outer edge.</summary>
    public int Width { get; private set; }

    /// <summary>The rows of dots around the planet. The first lies on one end of the piece and the last on the other, so that neighbors meet without a seam.</summary>
    public int Rows { get; private set; }

    /// <summary>Works out the dots. This may be done on any thread.</summary>
    public void Work(RingTable table, RingSeen seen, double from, double to)
    {
        double span = table.OuterKm - table.InnerKm, near = seen.Nearest(table.InnerKm, table.OuterKm, from, to);
        double turns = (to - from) * table.OuterKm / near;
        // The widest and the narrowest that the ring is seen, at both ends and in the middle.
        double most = 0;
        Span<double> ends = stackalloc double[3];
        for (int k = 0; k < 3; k++)
        {
            var (sin, cos) = Math.SinCos(from + (to - from) * k / 2);
            for (int i = 0; i <= 4; i++) most = Math.Max(most, seen.At(cos, sin, table.InnerKm + span * i / 4).PerKm * span);
            ends[k] = Math.Log2(1e-9 + seen.At(cos, sin, table.InnerKm + span / 2).PerKm);
        }
        double changes = Math.Max(Math.Abs(ends[1] - ends[0]), Math.Abs(ends[2] - ends[1]));
        Rows = turns > 4 ? 33 : turns > 1 || changes > 1 ? 17 : turns > 0.3 || changes > 0.3 ? 5 : 2;
        Width = RingPaint.Fewest;
        if (turns > 1) most = RingPaint.Most; // so near that the places looked at may miss the widest
        while (Width < RingPaint.Most && Width < most) Width *= 2;
        if (_hides.Length != 4 * Width * Rows) (_hides, _glows) = (new byte[4 * Width * Rows], new byte[4 * Width * Rows]);

        // Heights and angles change slowly along the ring, so they are worked out at some places, and in between by a straight line.
        int places = Math.Min(Width, turns > 1 ? 128 : 16), each = Width / places;
        var knots = new (double Height, double Halvings, double Sunward)[places + 1];
        var (red, green, blue) = table.Rings.Color;
        for (int row = 0; row < Rows; row++)
        {
            var (sin, cos) = Math.SinCos(from + (to - from) * row / (Rows - 1));
            for (int k = 0; k <= places; k++)
            {
                double radius = table.InnerKm + span * k / places;
                var (up, perKm) = seen.At(cos, sin, radius);
                knots[k] = (RingTable.HeightAt(up), Math.Clamp(Math.Log2(RingPaint.Most / Math.Max(1e-9, perKm * span)), 0, RingTable.Halvings),
                    RingPaint.Sunward(table.Rings.Look, seen.PhaseAt(new Vector3d(radius * cos, radius * sin, 0))));
            }
            int at = 4 * Width * row;
            for (int k = 0; k < places; k++)
            {
                var (a, b) = (knots[k], knots[k + 1]);
                for (int i = 0; i < each; i++, at += 4)
                {
                    double part = (i + 0.5) / each;
                    var (hides, glows) = table.At((k + part) / places, a.Height + (b.Height - a.Height) * part, a.Halvings + (b.Halvings - a.Halvings) * part);
                    double light = Math.Min(1, glows * (a.Sunward + (b.Sunward - a.Sunward) * part)) * seen.Alpha;
                    _hides[at + 3] = RingPaint.ToByte(hides * seen.Alpha);
                    _glows[at] = RingPaint.ToByte(light * blue);
                    _glows[at + 1] = RingPaint.ToByte(light * green);
                    _glows[at + 2] = RingPaint.ToByte(light * red);
                }
            }
        }
    }

    /// <summary>What the dots worked out look like: the ring in the Sun, and in the shadow of its planet, where it only hides what is behind it.</summary>
    public (Material Lit, Material Shaded) Paint()
    {
        var dark = RingPaint.Stretched(BitmapSource.Create(Width, Rows, 96, 96, PixelFormats.Pbgra32, null, _hides, 4 * Width));
        var bright = RingPaint.Stretched(BitmapSource.Create(Width, Rows, 96, 96, PixelFormats.Bgr32, null, _glows, 4 * Width));
        return (RingPaint.Surface(dark, bright), RingPaint.Surface(dark, null));
    }
}
