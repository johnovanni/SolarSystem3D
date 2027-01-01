using AstroCore.Astronomy;
using AstroCore.Orbits;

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
        _sameDirections = new(FindSameDirections);
        WholeFrameId = stretches.All(s => s.CenterId is EarthId or MoonId) && stretches.Any(s => s.CenterId == MoonId) ? EarthId : SunId;
        _wayHome = new Lazy<double?>(FindWayHome);
        _moonOrbits = new Lazy<IReadOnlyList<(double From, double To)>>(FindMoonOrbits);
        _waysToTheMoon = new Lazy<IReadOnlyList<(double From, double To)>>(FindWaysToTheMoon);
    }

    private const string EarthId = "399", MoonId = "301";

    /// <summary>
    /// What the whole path is drawn as seen from: Earth ("399") for a craft that goes to the Moon and never leaves Earth and the Moon, as every piece of its track is centered
    /// on one of them and some on the Moon (the missions to the Moon); otherwise the Sun ("10"), also for a craft only ever near Earth, as OSIRIS-REx's capsule. Seen from
    /// the Sun, a trip of days to the Moon would be a smear along Earth's own path.
    /// </summary>
    public string WholeFrameId { get; }

    /// <summary>
    /// For a craft that goes to the Moon and comes home to Earth: when it set off for home, its last closest pass of the Moon, as a TT Julian date. Null for any other, also for one that ends in a
    /// high orbit of Earth, as Chandrayaan-3's propulsion module does.
    /// </summary>
    public double? WayHomeFromJd => _wayHome.Value;

    private readonly Lazy<double?> _wayHome;

    /// <summary>A path that ends this near Earth's center, in AU, has come home. Not on the ground: the files of Artemis I and II end some minutes before the splashdown, still above the air.</summary>
    private const double HomeAu = 20_000 / 149_597_870.7;

    private double? FindWayHome()
    {
        if (WholeFrameId != EarthId || Stretches[^1].CenterId != EarthId || RelativeAt(EndJd).Length > HomeAu) return null;
        const double step = 1 / 1440.0;
        int last = Stretches.Count - 1;
        while (Stretches[last].CenterId != MoonId) last--;
        int first = last; // stretches with other labels before it are the same stay (Artemis I's last pass is in one, and a dashed one follows it)
        while (first > 0 && Stretches[first - 1].CenterId == MoonId && Stretches[first - 1].End == Stretches[first].Start) first--;
        double start = Stretches[first].Start, end = Stretches[last].End;
        double jd = end - step, away = RelativeAt(jd).Length;
        for (double before = jd - step; before >= start && RelativeAt(before).Length is var nearer && nearer < away; before -= step) (jd, away) = (before, nearer);
        return jd;
    }

    /// <summary>
    /// The times that the craft goes round the Moon, each from its first closest pass there to its last one, as TT Julian dates, in order. Without the way there and the way off. Empty for a craft that only
    /// passes the Moon (Apollo 13, Artemis II).
    /// </summary>
    internal IReadOnlyList<(double From, double To)> MoonOrbits => _moonOrbits.Value;

    private readonly Lazy<IReadOnlyList<(double From, double To)>> _moonOrbits;

    private IReadOnlyList<(double From, double To)> FindMoonOrbits() => WholeFrameId != EarthId ? [] :
        MissionPace.LongStays(this).Where(s => s.CenterId == MoonId).Select(s => (ClosestAfter(s.Start, s.End, ShortestStepDays), ClosestBefore(s.End, s.Start, ShortestStepDays))).ToList().AsReadOnly();

    /// <summary>
    /// The last part of each way to the Moon, as TT Julian dates, in order: from where the craft is nearer to the Moon than to Earth, and stays so, to where its path is stored from the Moon. There the Moon is
    /// what matters: it is kept in view and the path is seen from it (the owner, 2026-12-23: "The flight path is changing due to the moon's gravity. Where is the moon?"). A path is stored from the Moon only within
    /// 66,000 km of it. Artemis I went round farther out, so its time there between two close passes is one of these too. The way home has none. Empty for any craft but one of a mission to the Moon.
    /// </summary>
    internal IReadOnlyList<(double From, double To)> WaysToTheMoon => _waysToTheMoon.Value;

    private readonly Lazy<IReadOnlyList<(double From, double To)>> _waysToTheMoon;

    private IReadOnlyList<(double From, double To)> FindWaysToTheMoon()
    {
        var ways = new List<(double From, double To)>();
        if (WholeFrameId != EarthId) return ways;
        const double step = 1 / 144.0; // ten minutes
        bool Nearer(double jd) => RelativeAt(jd) is var fromEarth && (fromEarth - EarthMoonSystem.Moon.PositionAt(jd)).Length < fromEarth.Length;
        for (int k = 1; k < Stretches.Count; k++)
        {
            if (Stretches[k].CenterId != MoonId || Stretches[k - 1].CenterId != EarthId || Stretches[k - 1].End != Stretches[k].Start) continue;
            int first = k - 1; // stretches with other labels before it are the same way
            while (first > 0 && Stretches[first - 1].CenterId == EarthId && Stretches[first - 1].End == Stretches[first].Start) first--;
            double start = Stretches[first].Start, to = Stretches[k].Start, near = to - Inside, far = near;
            if (!Nearer(near)) continue;
            while (near > start && Nearer(far = Math.Max(start, near - step))) near = far;
            if (near > start)
                while (near - far > 1e-6)
                    if ((near + far) / 2 is var middle && Nearer(middle)) near = middle;
                    else far = middle;
            ways.Add((Math.Max(start, near), to));
        }
        return ways.AsReadOnly();
    }

    /// <summary>
    /// The body that the craft is watched beside, and its path seen from, at a date, by its Horizons id: the Moon on the last part of the way there (<see cref="WaysToTheMoon"/>), and otherwise the one that the path is
    /// stored from (<see cref="CenterIdAt"/>).
    /// </summary>
    public string SeenFromIdAt(double jdTT) => CenterIdAt(jdTT) is var center && center == EarthId && WayToTheMoonAt(jdTT) is not null ? MoonId : center;

    /// <summary>The last part of a way to the Moon that holds a date, without its very end, or null.</summary>
    internal (double From, double To)? WayToTheMoonAt(double jdTT)
    {
        foreach (var way in WaysToTheMoon)
            if (way.From <= jdTT && jdTT < way.To) return way;
        return null;
    }

    /// <summary>Just inside a stretch: at its very end the path may already be told from another body.</summary>
    private const double Inside = 1e-6;

    /// <summary>From a date on, where the craft first stops coming nearer to what it goes round.</summary>
    private double ClosestAfter(double jd, double latest, double step)
    {
        jd += Inside;
        for (double away = RelativeAt(jd).Length; jd + step < latest && RelativeAt(jd + step).Length is var next && next < away; away = next) jd += step;
        return jd;
    }

    /// <summary>The same back from a date: the last closest pass before it, or the date itself if the craft was coming nearer.</summary>
    private double ClosestBefore(double jd, double earliest, double step)
    {
        jd -= Inside;
        for (double away = RelativeAt(jd).Length; jd - step > earliest && RelativeAt(jd - step).Length is var next && next < away; away = next) jd -= step;
        return jd;
    }

    /// <summary>
    /// Within a stay in orbit, from when to when the craft goes round: without the way there and the way off, which a stay begins and ends with as long as the path is told from the body (the Moon: from 66,000 km).
    /// A way off is one from the last closest pass to <see cref="LeavesAt"/> times as far as the orbit before it reached; a stay that ends while the craft still goes round has none, as Cassini's.
    /// </summary>
    internal (double From, double To) RoundIn((double Start, double End) run) => _round.GetOrAdd(run, FindRound);

    private readonly System.Collections.Concurrent.ConcurrentDictionary<(double Start, double End), (double From, double To)> _round = new();

    private const double LeavesAt = 1.5;

    private (double From, double To) FindRound((double Start, double End) run)
    {
        var whole = TripsIn(run).Where(t => t.GoesRound && t.Turns > 0.999).ToList();
        if (whole.Count < 2) return run;
        double Reach(double from, double to) => Enumerable.Range(0, 65).Max(k => RelativeAt(from + k * (to - from) / 64).Length);
        double Step(Trip t) => Math.Clamp(t.TurnDays / 64, ShortestStepDays, LongestStepDays);

        // The trip at the very end can have a part of the way off in it, so the one next to it says how long an orbit is. A craft that winds its way out goes round until its last whole trip is over.
        var (first, last) = (whole[1], whole[^2]);
        double off = ClosestBefore(run.End, run.Start, Step(last));
        if (off < whole[^1].From) off = whole[^1].To;
        double on = ClosestAfter(run.Start, run.End, Step(first));
        if (on > whole[0].To) on = whole[0].From;
        bool leaves = RelativeAt(run.End - Inside).Length > LeavesAt * Reach(Math.Max(run.Start, off - last.TurnDays), off);
        bool comes = RelativeAt(run.Start + Inside).Length > LeavesAt * Reach(on, Math.Min(run.End, on + first.TurnDays));
        return (comes ? on : run.Start, leaves ? off : run.End);
    }

    /// <summary>The pieces in time order, for joining the tracks of a moon from several files.</summary>
    internal IReadOnlyList<Piece> Pieces => _pieces;

    public double StartJd => _pieces[0].Start;
    public double EndJd => _pieces[^1].End;

    /// <summary>Consecutive stretches with one label and one center, for drawing. A gap in a moon's track also starts a new one.</summary>
    public IReadOnlyList<(double Start, double End, PathLabel Label, string CenterId)> Stretches { get; }

    public bool Covers(double jdTT) => Find(jdTT) is not null;

    /// <summary>
    /// The farthest points of a craft's orbits around a body, found once per track: the dates where its distance from the center is greatest, in a run
    /// centered on that body longer than <see cref="MissionPace.OrbitStayDays"/> (Cassini's 13 years at Saturn). Empty for any other run, such as a flyby
    /// window. TT Julian dates, in order. The ends of the run do not count: the craft is still coming in at the start and goes no farther out at the end.
    /// </summary>
    /// <param name="run">The first and last dates of the stretches centered on one body that touch one another, as <see cref="PathLines.Span"/> finds them.</param>
    public IReadOnlyList<double> ApoapsesIn((double Start, double End) run) => _apoapses.GetOrAdd(run, FindApoapses);

    private readonly System.Collections.Concurrent.ConcurrentDictionary<(double Start, double End), IReadOnlyList<double>> _apoapses = new();

    /// <summary>
    /// Finds the farthest points of the orbits of every long stay now (<see cref="ApoapsesIn"/>), so that the first line drawn in one does not wait for
    /// them: about a tenth of a second for Cassini's 13 years. It may run on any thread.
    /// </summary>
    public void FindOrbits()
    {
        foreach (var (start, end, _) in MissionPace.LongStays(this)) ApoapsesIn((start, end));
        foreach (var (start, end, _) in MissionPace.SmallStays(this)) ApoapsesIn((start, end));
        foreach (var (start, end, _) in MissionPace.LongStays(this)) TripsIn((start, end)); // for the time lapse (TimeLapse)
    }

    private bool IsSmallStay((double Start, double End) run) => MissionPace.SmallStays(this).Any(s => s.Start == run.Start && s.End == run.End);

    private bool IsLongStay((double Start, double End) run) => MissionPace.LongStays(this).Any(s => s.Start == run.Start && s.End == run.End);

    /// <summary>
    /// A stay at a small world in trips around it, one after the other: each ends where the craft has gone once around since it began. A craft that does not go around, as
    /// Hayabusa2 over Ryugu, has trips of <see cref="LongestTripDays"/> that are not whole turns. Their ends take the place of the farthest points (<see cref="ApoapsesIn"/>), as these orbits are
    /// near to circles. The same for a long stay at a planet (<see cref="MissionPace.LongStays"/>), for the time lapse; there the farthest points stay as they are. Worked out once. Empty for any other run.
    /// </summary>
    internal IReadOnlyList<Trip> TripsIn((double Start, double End) run) => _trips.GetOrAdd(run, r => IsSmallStay(r) || IsLongStay(r) ? FindTrips(r) : []);

    private readonly System.Collections.Concurrent.ConcurrentDictionary<(double Start, double End), IReadOnlyList<Trip>> _trips = new();

    /// <summary>
    /// Where a craft that goes around the Sun more than once without tracking is in the same directions from it at every turn, an eighth of a turn apart. Its dashes are cut there, so those of turns
    /// that lie on each other lie on each other too, and their gaps stay open (Giotto's five from Halley's Comet to Earth). Worked out once. Empty for any other path.
    /// </summary>
    internal IReadOnlyList<double> SameDirections => _sameDirections.Value;

    private readonly Lazy<IReadOnlyList<double>> _sameDirections;

    private List<double> FindSameDirections()
    {
        const double StepDays = 5;
        var dates = new List<double>();
        double turns = 0;
        foreach (var (start, end, label, center) in Stretches)
        {
            if (center != SunId || label.IsSolid()) continue;
            double Eighths(double jd)
            {
                var at = RelativeAt(jd);
                return Math.Atan2(at.Y, at.X) * 4 / Math.PI;
            }
            int steps = (int)Math.Ceiling((end - start) / StepDays);
            double step = (end - start) / steps, before = Eighths(start);
            for (int k = 1; k <= steps; k++)
            {
                double from = start + (k - 1) * step, to = k == steps ? end : start + k * step, first = before, moved = Math.IEEERemainder(Eighths(to) - first, 8);
                (before, turns) = (first + moved, turns + Math.Abs(moved) / 8);
                if (Math.Floor(first) == Math.Floor(before)) continue;
                double edge = Math.Max(Math.Floor(first), Math.Floor(before));
                for (int n = 0; n < 40; n++)
                {
                    double middle = (from + to) / 2;
                    if (first + Math.IEEERemainder(Eighths(middle) - first, 8) < edge == moved > 0) from = middle;
                    else to = middle;
                }
                dates.Add(to);
            }
        }
        return turns > 1 ? dates : [];
    }

    /// <summary>The trip that the craft is on at a date, with its place in the list of them, or null outside a stay at a small world or a long stay at a planet.</summary>
    /// <returns>Also whether the craft goes round at that date: not on its way there or off (<see cref="RoundIn"/>), nor while it hovers.</returns>
    internal (Trip Trip, int Index, IReadOnlyList<Trip> All, bool GoesRound)? TripAt(double jdTT)
    {
        foreach (var (start, end, _) in MissionPace.SmallStays(this).Concat(MissionPace.LongStays(this)))
        {
            if (!(start <= jdTT && jdTT <= end)) continue;
            var trips = TripsIn((start, end));
            int low = 0, high = trips.Count - 1;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                if (trips[middle].From <= jdTT) low = middle;
                else high = middle - 1;
            }
            var (from, to) = RoundIn((start, end));
            return (trips[low], low, trips, from <= jdTT && jdTT <= to && (trips[low].GoesRound || (low == trips.Count - 1 && low > 0 && trips[low - 1].GoesRound)));
        }
        return null;
    }

    /// <summary>One way around a small world, or a part of the stay there without one.</summary>
    /// <param name="Turns">How far around it goes: 1, or less for the last one, and for a craft that hovers.</param>
    internal sealed record Trip(double From, double To, double Turns)
    {
        /// <summary>How long a whole turn takes at that pace, in days.</summary>
        public double TurnDays => Turns > 0 ? (To - From) / Turns : double.PositiveInfinity;

        /// <summary>The craft goes round the world, and does not just hover over it.</summary>
        public bool GoesRound => TurnDays <= LongestTripDays;
    }

    /// <summary>NEAR's first orbits around Eros took 22 days. A craft that has not gone around in this time is hovering.</summary>
    private const double LongestTripDays = 40;

    /// <summary>The steps are this part of a turn, and between a minute and six hours long.</summary>
    private const double TripStepTurns = 1 / 40.0, ShortestStepDays = 1 / 1440.0, LongestStepDays = 0.25;

    private List<Trip> FindTrips((double Start, double End) run)
    {
        var trips = new List<Trip>();
        double at = run.Start, from = at, swept = 0, step = ShortestStepDays;
        var place = RelativeAt(at).Normalized();
        var normal = Vector3d.Zero; // of the plane that it goes round in: the sum of those of this trip's steps, so that swaying to and fro adds up to nothing
        while (at < run.End)
        {
            double next = Math.Min(run.End, at + step);
            var to = RelativeAt(next).Normalized();
            var across = Vector3d.Cross(place, to);
            double angle = Math.Atan2(across.Length, Vector3d.Dot(place, to));
            normal += across;
            double signed = Vector3d.Dot(across, normal) < 0 ? -angle : angle;
            if (swept + signed >= Math.Tau)
            {
                double end = at + (next - at) * (Math.Tau - swept) / signed;
                trips.Add(new Trip(from, end, 1));
                (from, swept, normal) = (end, swept + signed - Math.Tau, across);
            }
            else if (next - from >= LongestTripDays)
            {
                trips.Add(new Trip(from, next, Math.Max(0, swept) / Math.Tau));
                (from, swept, normal) = (next, 0, Vector3d.Zero);
            }
            else swept += signed;
            double turnsADay = angle / Math.Tau / (next - at);
            step = Math.Clamp(turnsADay > 0 ? TripStepTurns / turnsADay : LongestStepDays, ShortestStepDays, Math.Min(LongestStepDays, 2 * step));
            (at, place) = (next, to);
        }
        if (from < run.End) trips.Add(new Trip(from, run.End, Math.Max(0, swept) / Math.Tau));
        return trips;
    }

    /// <summary>A sample every 6 hours: the shortest of Cassini's orbits, 6.5 days, has 26.</summary>
    private const double ApoapsisStepDays = 0.25;

    /// <summary>
    /// Between two farthest points of different orbits the craft comes in to under this part of the distance of the nearer one. A moon passed near the
    /// farthest point can bend the distance into two small humps, as Titan did on April 20, 2009 (a dip of 0.3%): those are one orbit. Two humps three quarters
    /// of a turn apart or more are two orbits all the same: a nearly round orbit, as Magellan's after the aerobraking, comes in by only a few percent.
    /// </summary>
    private const double ComesIn = 0.9;

    private IReadOnlyList<double> FindApoapses((double Start, double End) run)
    {
        if (IsSmallStay(run)) return TripsIn(run).Skip(1).Select(t => t.From).ToList().AsReadOnly();
        if (!MissionPace.LongStays(this).Any(s => s.Start == run.Start && s.End == run.End)) return [];
        double Distance(double jd) => RelativeAt(jd).LengthSquared;
        var dates = new List<double>();
        // A sixteenth of the shortest orbit, and no more than 6 hours: Magellan went round Venus every 3¼ hours.
        double shortest = TripsIn(run).Where(t => t.GoesRound && t.Turns > 0.999).Select(t => t.TurnDays).DefaultIfEmpty(double.PositiveInfinity).Min(), step = Math.Min(ApoapsisStepDays, shortest / 16);
        // How long a turn takes at a date: by the trip that it is in, or the shortest one if that is not a whole turn.
        var whole = TripsIn(run).Where(t => t.GoesRound && t.Turns > 0.999).ToList();
        double TurnDaysAt(double jd) => whole.FirstOrDefault(t => t.From <= jd && jd <= t.To)?.TurnDays ?? shortest;
        for (double jd = run.Start; jd < run.End; jd += step) dates.Add(jd);
        dates.Add(run.End);
        var far = dates.ConvertAll(Distance);

        // Every sample farther than both of its neighbors; the ends of the run do not count.
        var humps = Enumerable.Range(1, dates.Count - 2).Where(k => far[k] > far[k - 1] && far[k] >= far[k + 1]).ToList();
        for (bool merged = true; merged;)
        {
            merged = false;
            for (int h = 0; h + 1 < humps.Count; h++)
            {
                int a = humps[h], b = humps[h + 1];
                double least = Enumerable.Range(a, b - a + 1).Min(k => far[k]);
                if (least < ComesIn * ComesIn * Math.Min(far[a], far[b])) continue; // squared distances
                if (dates[b] - dates[a] >= 0.75 * TurnDaysAt(dates[a])) continue; // about a turn apart: two orbits, however round (Magellan's last ones come in by 5%)
                humps.RemoveAt(far[a] >= far[b] ? h + 1 : h);
                merged = true;
            }
        }

        // Each narrowed to about a second by thirds: the distance has one greatest value between the samples on either side.
        var found = new List<double>();
        foreach (int k in humps)
        {
            double low = dates[k - 1], high = dates[k + 1];
            while (high - low > 1e-5)
            {
                double a = low + (high - low) / 3, b = high - (high - low) / 3;
                if (Distance(a) > Distance(b)) high = b;
                else low = a;
            }
            found.Add((low + high) / 2);
        }
        return found.AsReadOnly();
    }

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

    /// <summary>How many days it is from a date that the path covers to the next gap, forward or backward in time. Infinite if there is none that way, or if the path does not cover the date.</summary>
    public double DaysToGap(double jdTT, bool backward)
    {
        if (Find(jdTT) is null) return double.PositiveInfinity;
        var (start, end) = RunAt(jdTT);
        return backward ? start > StartJd ? jdTT - start : double.PositiveInfinity : end < EndJd ? end - jdTT : double.PositiveInfinity;
    }

    /// <summary>The body that the track was centered on just before the gap that holds the date, by its Horizons id: the one the craft is orbiting.</summary>
    public string GapCenterIdAt(double jdTT)
    {
        if (!IsInGap(jdTT)) throw new ArgumentOutOfRangeException(nameof(jdTT), jdTT, "The date is not in a gap of the path.");
        return _pieces.Last(p => p.Start <= jdTT).CenterId;
    }

    /// <summary>
    /// How many times the craft goes all the way round its center between two dates with no gap between them, in the plane it goes round in, sampled at eight
    /// places in each piece: a piece fitted as long as it can go may take a good part of a short orbit.
    /// </summary>
    internal double TurnsAround(double start, double end)
    {
        double swept = 0;
        Vector3d? place = null;
        var normal = Vector3d.Zero;
        foreach (var piece in _pieces)
        {
            if (piece.End <= start || piece.Start >= end) continue;
            double a = Math.Max(piece.Start, start), b = Math.Min(piece.End, end);
            for (int k = place is null ? 0 : 1; k <= 8; k++)
            {
                var to = RelativeAt(a + (b - a) * k / 8).Normalized();
                if (place is { } from)
                {
                    var across = Vector3d.Cross(from, to);
                    double angle = Math.Atan2(across.Length, Vector3d.Dot(from, to));
                    normal += across;
                    swept += Vector3d.Dot(across, normal) < 0 ? -angle : angle;
                }
                place = to;
            }
        }
        return Math.Abs(swept) / Math.Tau;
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
