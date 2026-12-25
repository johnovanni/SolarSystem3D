using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Rings;

namespace SolarSystem3D.App.Rendering;

/// <summary>
/// What of the look of a planet's wide rings never changes: how much each part hides, seen from every height, and for ever fewer dots across, each the average of two finer ones.
/// </summary>
internal sealed class RingProfile
{
    // Between these the light of a ring is worked out at some thicknesses only, evenly spread in the logarithm, and in between by a straight line.
    private const double LeastTau = 1e-3, GreatestTau = 10;
    private const int Thicknesses = 512;
    private static readonly double PerLogTau = (Thicknesses - 1) / Math.Log(GreatestTau / LeastTau);

    // For each dot: its thickness and what its place gives to its brightness; and where the thickness is among those above, or under 0 for what is thinner.
    private readonly double[] _tau, _shade;
    private readonly float[] _at;
    // What it hides from every height, and those of one dot together.
    private readonly float[] _hides;

    public RingProfile(RingSystem rings, double innerKm, double outerKm)
    {
        (Rings, InnerKm, OuterKm) = (rings, innerKm, outerKm);
        Most = rings.Look == RingLook.Brightened ? RingPaint.MostOfDust : RingPaint.Most;
        Halvings = (int)Math.Log2(Most / RingPaint.Fewest);
        (_tau, _shade, _at) = (new double[Most], new double[Most], new float[Most]);
        _hides = new float[Most * RingTable.Heights];
        for (int x = 0; x < Most; x++)
        {
            double radius = innerKm + (x + 0.5) * (outerKm - innerKm) / Most, tau = _tau[x] = rings.TauAt(radius);
            _shade[x] = RingPaint.Shade(rings, radius);
            _at[x] = tau < LeastTau ? -1 : (float)Math.Min(Thicknesses - 1.001, Math.Log(tau / LeastTau) * PerLogTau);
            for (int h = 0; h < RingTable.Heights; h++) _hides[x * RingTable.Heights + h] = (float)RingLight.Opacity(tau, RingTable.Sines[h]);
        }
    }

    public RingSystem Rings { get; }
    public double InnerKm { get; }
    public double OuterKm { get; }

    /// <summary>The most dots from the inner to the outer edge.</summary>
    public int Most { get; }

    /// <summary>The number of times that the dots across can be halved.</summary>
    public int Halvings { get; }

    /// <summary>
    /// What the rings hide and how bright they are on the screen, with the Sun at a height. For each number of dots across, from the most down: dot after dot, all heights of one together, and for each height the
    /// part hidden and the light side by side, so that the processor can work on both at once.
    /// </summary>
    public float[][] Looks(double sinSun, bool lit)
    {
        const int heights = RingTable.Heights;
        var looks = new float[2 * Most * heights];
        bool dust = Rings.Look == RingLook.Brightened;
        var light = new float[dust ? 0 : Thicknesses * heights];
        if (!dust)
            Parallel.For(0, 32, block =>
            {
                for (int t = block * Thicknesses / 32; t < (block + 1) * Thicknesses / 32; t++)
                    for (int h = 0; h < heights; h++) light[t * heights + h] = (float)RingPaint.Light(LeastTau * Math.Exp(t / PerLogTau), sinSun, RingTable.Sines[h], lit);
            });
        for (int x = 0; x < Most; x++)
        {
            var to = looks.AsSpan(2 * x * heights, 2 * heights);
            var hides = _hides.AsSpan(x * heights, heights);
            for (int h = 0; h < heights; h++) to[2 * h] = hides[h];
            float shade = (float)_shade[x];
            if (dust)
            {
                float level = (float)RingPaint.Level(_tau[x], Rings.GreatestTau);
                for (int h = 0; h < heights; h++) to[2 * h + 1] = level;
            }
            else if (_at[x] >= 0)
            {
                int t = (int)_at[x];
                float part = _at[x] - t;
                Span<float> thin = light.AsSpan(t * heights, heights), thick = light.AsSpan((t + 1) * heights, heights);
                for (int h = 0; h < heights; h++) to[2 * h + 1] = (thin[h] + (thick[h] - thin[h]) * part) * shade;
            }
            else if (_tau[x] > 0)
                for (int h = 0; h < heights; h++) to[2 * h + 1] = (float)RingPaint.Light(_tau[x], sinSun, RingTable.Sines[h], lit) * shade;
        }
        return Halved(looks);
    }

    private float[][] Halved(float[] finest)
    {
        var all = new float[Halvings + 1][];
        all[0] = finest;
        for (int level = 1; level <= Halvings; level++)
        {
            var finer = all[level - 1];
            var half = all[level] = new float[finer.Length / 2];
            const int one = 2 * RingTable.Heights;
            for (int x = 0; x < half.Length / one; x++)
            {
                var a = MemoryMarshal.Cast<float, Vector256<float>>(finer.AsSpan(2 * x * one, one));
                var b = MemoryMarshal.Cast<float, Vector256<float>>(finer.AsSpan((2 * x + 1) * one, one));
                var to = MemoryMarshal.Cast<float, Vector256<float>>(half.AsSpan(x * one, one));
                for (int k = 0; k < to.Length; k++) to[k] = (a[k] + b[k]) * 0.5f;
            }
        }
        return all;
    }
}

/// <summary>
/// How a planet's wide rings look from every height above their plane, with the Sun where it is. Where the camera is plays no part, so this is made again only when the Sun has moved.
/// </summary>
internal sealed class RingTable(RingProfile profile, double sinSun, bool lit)
{
    /// <summary>The number of heights, evenly spread in the logarithm of the sine, from <see cref="LeastSin"/> to straight above.</summary>
    public const int Heights = 64;
    private const double LeastSin = 1e-4;
    private static readonly double PerLog = (Heights - 1) / -Math.Log(LeastSin);

    /// <summary>The sines of the heights.</summary>
    public static readonly double[] Sines = [.. Enumerable.Range(0, Heights).Select(h => Math.Exp((h - (Heights - 1)) / PerLog))];

    private readonly float[][] _looks = profile.Looks(sinSun, lit);

    public RingProfile Profile => profile;

    /// <summary>Whether the rings look the same with the Sun at another height. Dust does wherever the Sun is.</summary>
    public bool IsFor(double sin, bool onLitSide) => profile.Rings.Look == RingLook.Brightened
        || lit == onLitSide && Math.Abs(sinSun - sin) <= Step(Math.Max(sinSun, sin));

    /// <summary>How much higher the Sun can be before the rings look brighter: by about one of the screen's 255. Low over the rings a larger part of its height is needed for that, as they are dark then.</summary>
    private static double Step(double sin) => Math.Max(1e-5, sin * Math.Max(0.02, 0.03 * Math.Pow(1000 * Math.Max(sin, 1e-9), -1 / 2.2)));

    /// <summary>Where a height is among those of the table.</summary>
    public static double HeightAt(double sin) => sin <= LeastSin ? 0 : Math.Min(Heights - 1, Heights - 1 + Math.Log(sin) * PerLog);

    /// <summary>What the ring hides and how bright it is on the screen, before the angle to the Sun is counted in.</summary>
    /// <param name="across">From 0 at the inner to 1 at the outer edge.</param>
    /// <param name="height">From <see cref="HeightAt"/>.</param>
    /// <param name="halvings">How often the dots are halved in number; in between it is a mix of the two.</param>
    public (float Hides, float Glows) At(double across, double height, double halvings)
    {
        int level = Math.Min((int)halvings, profile.Halvings - 1), low = Math.Min((int)height, Heights - 2);
        float coarser = (float)(halvings - level), up = (float)(height - low);
        var look = At(level, across, low);
        if (coarser > 0) look += (At(level + 1, across, low) - look) * coarser;
        float hides = look.GetElement(0), glows = look.GetElement(1);
        return (hides + (look.GetElement(2) - hides) * up, glows + (look.GetElement(3) - glows) * up);
    }

    /// <summary>Hidden and light at one of the heights, then the same at the next.</summary>
    private Vector128<float> At(int level, double across, int low)
    {
        int width = profile.Most >> level;
        double x = Math.Clamp(across * width - 0.5, 0, width - 1);
        int left = Math.Min((int)x, width - 2);
        var looks = _looks[level].AsSpan(2 * (left * Heights + low), 2 * Heights + 4);
        var a = Vector128.Create<float>(looks);
        return a + (Vector128.Create<float>(looks[(2 * Heights)..]) - a) * (float)(x - left);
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

    /// <summary>Whether a piece of the rings between two angles looks the same from another place: within 2% in height and one degree, seen from any part of it: that is at most one or two of the screen's 255. Dust hides next to nothing and is as bright from every height, so for it the height may change by 5%.</summary>
    public bool LooksLike(RingSeen other, RingProfile rings, double from, double to)
    {
        if (Alpha != other.Alpha || Math.Abs(PerRadian - other.PerRadian) > 0.01 * PerRadian) return false;
        double near = Math.Min(Nearest(rings.InnerKm, rings.OuterKm, from, to), other.Nearest(rings.InnerKm, rings.OuterKm, from, to));
        double least = 0.016, higher = 0.02;
        if (rings.Rings.Look == RingLook.Brightened)
        {
            higher = 0.05;
            // Straight toward the Sun the light of dust changes with every tenth of a degree.
            var (sin, cos) = Math.SinCos((from + to) / 2);
            for (int k = 0; k <= 2; k++)
            {
                var place = new Vector3d(cos, sin, 0) * (rings.InnerKm + (rings.OuterKm - rings.InnerKm) * k / 2);
                if (Math.Max(PhaseAt(place), other.PhaseAt(place)) > 155) least = 0.0015;
            }
        }
        return Math.Abs(Eye.Z - other.Eye.Z) <= higher * Math.Max(Math.Min(Math.Abs(Eye.Z), Math.Abs(other.Eye.Z)), 1e-3 * near)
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

/// <summary>A picture for one piece of a wide ring or for many, and the materials that show it: the ring in the Sun, and in the shadow of its planet, where it only hides what is behind it.</summary>
internal sealed class RingPicture
{
    private readonly ImageBrush _dark = RingPaint.Stretched(), _bright = RingPaint.Stretched();

    public RingPicture() => (Lit, Shaded) = (RingPaint.Surface(_dark, _bright), RingPaint.Surface(_dark, null));

    public Material Lit { get; }
    public Material Shaded { get; }
    public int Width { get; private set; }
    public int Rows { get; private set; }
    /// <summary>The dots: how much of what is behind them they hide, and their light.</summary>
    public byte[] Hides { get; private set; } = [];
    public byte[] Glows { get; private set; } = [];

    public void Resize(int width, int rows)
    {
        if (width == Width && rows == Rows) return;
        (Width, Rows) = (width, rows);
        (Hides, Glows) = (new byte[4 * width * rows], new byte[4 * width * rows]);
    }

    /// <summary>Puts the dots on the screen. That takes longer than to work out some thousand of them, so many pieces share a picture. To write into the picture shown is no way out: that waits for WPF to be done with it.</summary>
    public void Show()
    {
        _dark.ImageSource = Frozen(PixelFormats.Pbgra32, Hides);
        _bright.ImageSource = Frozen(PixelFormats.Bgr32, Glows);
    }

    private BitmapSource Frozen(PixelFormat format, byte[] dots)
    {
        var picture = BitmapSource.Create(Width, Rows, 96, 96, format, null, dots, 4 * Width);
        picture.Freeze();
        return picture;
    }
}

/// <summary>
/// Paints one piece of a wide ring for where the camera is: every dot by the height that it is seen from there, by the angle to the Sun there, and with no finer lines than the screen can show there.
/// WPF cannot do the last by itself, and without it the rings would glitter.
/// </summary>
internal sealed class RingSheet
{
    /// <summary>The rows of a piece in the picture that it shares with others.</summary>
    public const int SharedRows = 3;
    private const int SharedWidth = 256;

    private RingTable _table = null!;
    private double _from, _to;
    private int _places;

    /// <summary>From where the piece was painted.</summary>
    public RingSeen? PaintedFor { get; private set; }

    /// <summary>The dots from the inner to the outer edge that are needed.</summary>
    public int Width { get; private set; }

    /// <summary>The rows of dots around the planet that are needed.</summary>
    public int Rows { get; private set; }

    /// <summary>Whether the piece is so far from the camera that it can share a picture.</summary>
    public bool Shares => Width <= SharedWidth && Rows <= SharedRows;

    /// <summary>The picture that it is painted in, and its first row there. The first of its rows lies on one end of the piece and the last on the other, so that neighbors meet without a seam.</summary>
    public RingPicture? Picture { get; private set; }
    public int FirstRow { get; private set; }
    public int PaintedRows { get; private set; }

    /// <summary>Gives the piece its place in a picture; true if it had another one. Then <see cref="Work"/> is due for every row.</summary>
    public bool Put(RingPicture picture, int firstRow, int rows)
    {
        bool moved = picture != Picture || firstRow != FirstRow || rows != PaintedRows;
        (Picture, FirstRow, PaintedRows) = (picture, firstRow, rows);
        return moved;
    }

    /// <summary>Looks whether the piece must be painted again, and if so, how many dots it needs.</summary>
    /// <param name="exact">Whether it must be painted for just this place, and not for one that looks the same.</param>
    public bool Begin(RingTable table, RingSeen seen, double from, double to, bool exact)
    {
        if (table == _table && PaintedFor is { } before && (before == seen || !exact && before.LooksLike(seen, table.Profile, from, to))) return false;
        (_table, PaintedFor, _from, _to) = (table, seen, from, to);
        var rings = table.Profile;
        double span = rings.OuterKm - rings.InnerKm, near = seen.Nearest(rings.InnerKm, rings.OuterKm, from, to);
        double turns = (to - from) * rings.OuterKm / near;
        // The widest and the narrowest that the ring is seen, at both ends and in the middle.
        double most = 0;
        Span<double> ends = stackalloc double[3];
        for (int k = 0; k < 3; k++)
        {
            var (sin, cos) = Math.SinCos(from + (to - from) * k / 2);
            for (int i = 0; i <= 4; i++) most = Math.Max(most, seen.At(cos, sin, rings.InnerKm + span * i / 4).PerKm * span);
            ends[k] = Math.Log2(1e-9 + seen.At(cos, sin, rings.InnerKm + span / 2).PerKm);
        }
        double changes = Math.Max(Math.Abs(ends[1] - ends[0]), Math.Abs(ends[2] - ends[1]));
        Rows = turns > 4 && rings.Rings.Look != RingLook.Brightened ? 33 : turns > 1 || changes > 1 ? 17 : SharedRows;
        Width = RingPaint.Fewest;
        if (turns > 1) most = rings.Most; // so near that the places looked at may miss the widest
        while (Width < rings.Most && Width < most) Width *= 2;
        _places = turns <= 0.3 ? 8 : turns <= 1 ? 16 : rings.Rings.Look == RingLook.Brightened ? 64 : 128;
        return true;
    }

    /// <summary>Works out the dots of one row. This may be done on any thread.</summary>
    public void Work(int row)
    {
        var (table, rings, seen) = (_table, _table.Profile, PaintedFor!.Value);
        double span = rings.OuterKm - rings.InnerKm;
        // Heights and angles change slowly along the ring, so they are worked out at some places, and in between by a straight line.
        var (hidden, bright, width) = (Picture!.Hides, Picture.Glows, Picture.Width);
        int places = Math.Min(width, _places), each = width / places;
        Span<(double Height, double Halvings, double Sunward)> knots = stackalloc (double, double, double)[places + 1];
        var (red, green, blue) = rings.Rings.Color;
        var (sin, cos) = Math.SinCos(_from + (_to - _from) * row / (PaintedRows - 1));
        for (int k = 0; k <= places; k++)
        {
            double radius = rings.InnerKm + span * k / places;
            var (up, perKm) = seen.At(cos, sin, radius);
            knots[k] = (RingTable.HeightAt(up), Math.Clamp(Math.Log2(rings.Most / Math.Max(1e-9, perKm * span)), 0, rings.Halvings),
                RingPaint.Sunward(rings.Rings.Look, seen.PhaseAt(new Vector3d(radius * cos, radius * sin, 0))));
        }
        int at = 4 * width * (FirstRow + row);
        for (int k = 0; k < places; k++)
        {
            var (a, b) = (knots[k], knots[k + 1]);
            for (int i = 0; i < each; i++, at += 4)
            {
                double part = (i + 0.5) / each;
                var (hides, glows) = table.At((k + part) / places, a.Height + (b.Height - a.Height) * part, a.Halvings + (b.Halvings - a.Halvings) * part);
                double light = Math.Min(1, glows * (a.Sunward + (b.Sunward - a.Sunward) * part)) * seen.Alpha;
                hidden[at + 3] = Byte(hides * seen.Alpha);
                bright[at] = Byte(light * blue);
                bright[at + 1] = Byte(light * green);
                bright[at + 2] = Byte(light * red);
            }
        }

        static byte Byte(double part) => (byte)(255 * part + 0.5); // the parts are from 0 to 1 already
    }
}
