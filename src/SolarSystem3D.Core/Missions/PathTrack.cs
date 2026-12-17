using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// The path of one spacecraft or moon, in pieces. Each piece has its own center (the Sun, Earth, or the planet being passed) and label.
/// A moon's track covers only the flybys, so it can have gaps between them. A spacecraft's has none, except one that went into orbit, whose
/// orbit is not drawn (<see cref="IsInGap"/>). Dates are TT Julian dates
/// (the file's are TDB, which is within 2 ms). Outside the track, and in a gap, the methods throw <see cref="ArgumentOutOfRangeException"/>.
/// </summary>
public sealed class PathTrack
{
    private const double AuKm = 149_597_870.7;
    private const string SunId = "10";

    /// <summary><c>Km</c> holds the Chebyshev coefficients of x, then y, then z, for time from -1 at the start to +1 at the end.</summary>
    internal sealed record Piece(double Start, double End, PathLabel Label, string CenterId, double[] Km);

    private readonly Piece[] _pieces;

    internal PathTrack(Piece[] pieces)
    {
        _pieces = pieces;
        var stretches = new List<(double Start, double End, PathLabel Label, string CenterId)>();
        foreach (var p in pieces)
        {
            if (stretches.Count > 0 && stretches[^1] is var last && last.End == p.Start && last.Label == p.Label && last.CenterId == p.CenterId)
                stretches[^1] = last with { End = p.End };
            else
                stretches.Add((p.Start, p.End, p.Label, p.CenterId));
        }
        Stretches = stretches;
    }

    /// <summary>The pieces in time order, for joining the tracks of a moon from several files.</summary>
    internal IReadOnlyList<Piece> Pieces => _pieces;

    public double StartJd => _pieces[0].Start;
    public double EndJd => _pieces[^1].End;

    /// <summary>Consecutive stretches with one label and one center, for drawing. A gap in a moon's track also starts a new one.</summary>
    public IReadOnlyList<(double Start, double End, PathLabel Label, string CenterId)> Stretches { get; }

    public bool Covers(double jdTT) => Find(jdTT) is not null;

    /// <summary>Whether the date is between the start and end of the track, in a stretch that it does not cover.</summary>
    public bool IsInGap(double jdTT) => StartJd < jdTT && jdTT < EndJd && Find(jdTT) is null;

    /// <summary>
    /// The first and last dates of the unbroken run of the track that holds the date: no gap inside it. Labels and centers may change within it.
    /// </summary>
    public (double Start, double End) RunAt(double jdTT)
    {
        int k = 0;
        while (k < Stretches.Count && !(Stretches[k].Start <= jdTT && jdTT <= Stretches[k].End)) k++;
        if (k == Stretches.Count) throw new ArgumentOutOfRangeException(nameof(jdTT), jdTT, "The path does not cover the date.");
        int first = k, last = k;
        while (first > 0 && Stretches[first - 1].End == Stretches[first].Start) first--;
        while (last + 1 < Stretches.Count && Stretches[last].End == Stretches[last + 1].Start) last++;
        return (Stretches[first].Start, Stretches[last].End);
    }

    /// <summary>The body that the track was centered on just before the gap that holds the date, by its Horizons id: the one the craft is orbiting.</summary>
    public string GapCenterIdAt(double jdTT)
    {
        if (!IsInGap(jdTT)) throw new ArgumentOutOfRangeException(nameof(jdTT), jdTT, "The date is not in a gap of the path.");
        return _pieces.Last(p => p.Start <= jdTT).CenterId;
    }

    /// <summary>The label at a date. Where two pieces meet, the later one counts.</summary>
    public PathLabel LabelAt(double jdTT) => PieceAt(jdTT).Label;

    /// <summary>The body <see cref="RelativeAt"/> counts from, by its Horizons id: "10" the Sun, "399" Earth, "599" Jupiter.</summary>
    public string CenterIdAt(double jdTT) => PieceAt(jdTT).CenterId;

    /// <summary>Position in AU, J2000 ecliptic, from the center of the body named by <see cref="CenterIdAt"/>.</summary>
    public Vector3d RelativeAt(double jdTT)
    {
        var piece = PieceAt(jdTT);
        double t = (jdTT - piece.Start - (piece.End - jdTT)) / (piece.End - piece.Start);
        return new Vector3d(Evaluate(piece.Km, 0, t), Evaluate(piece.Km, 1, t), Evaluate(piece.Km, 2, t)) / AuKm;
    }

    /// <summary>Position in AU, J2000 ecliptic, from the Sun.</summary>
    /// <param name="bodyPosition">Where a body is from the Sun, by its Horizons id, at this same date. Not asked for the Sun.</param>
    public Vector3d HeliocentricAt(double jdTT, Func<string, Vector3d> bodyPosition)
    {
        string center = CenterIdAt(jdTT);
        return center == SunId ? RelativeAt(jdTT) : bodyPosition(center) + RelativeAt(jdTT);
    }

    private Piece PieceAt(double jdTT) =>
        Find(jdTT) ?? throw new ArgumentOutOfRangeException(nameof(jdTT), jdTT,
            $"The path covers {StartJd} to {EndJd}, and may have gaps between flybys.");

    /// <summary>The last piece that starts by this date, if it reaches the date.</summary>
    private Piece? Find(double jdTT)
    {
        int low = 0, high = _pieces.Length; // pieces before low start by the date; those from high on start after it
        while (low < high)
        {
            int middle = (low + high) / 2;
            if (_pieces[middle].Start <= jdTT) low = middle + 1;
            else high = middle;
        }
        return low > 0 && jdTT <= _pieces[low - 1].End ? _pieces[low - 1] : null;
    }

    /// <summary>Clenshaw's recurrence for the Chebyshev series of one axis at <paramref name="t"/> in [-1, 1].</summary>
    private static double Evaluate(double[] km, int axis, double t)
    {
        int count = km.Length / 3, first = axis * count;
        double next = 0, afterNext = 0;
        for (int c = count - 1; c >= 1; c--)
        {
            double current = 2 * t * next - afterNext + km[first + c];
            afterNext = next;
            next = current;
        }
        return km[first] + t * next - afterNext;
    }
}
