using System.Globalization;
using AstroCore.Astronomy;
using AstroCore.Bodies;
using SolarSystem3D.Core.SmallWorlds;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// When the clock runs so fast that a trip round a small world, or a turn of that world, takes less than <see cref="FastestSeconds"/> of real time, it would only flicker. Then the picture is a
/// time lapse: the world holds still, the orbit stands as a ring and the craft's marker rests on it, while the date and the facts go on. A craft that does not go round keeps moving.
/// <para>
/// Slow again, the marker and the world run on from where they rested to where they belong, always forward in the way of the clock and never faster than that. A date that is set is shown as it was,
/// with nothing to make up for (<see cref="Reset"/>). With the clock stopped nothing is too fast.
/// </para>
/// </summary>
public sealed class TimeLapse
{
    /// <summary>It begins where a turn takes less than the first number of real seconds, and ends where it takes more than the second, so that it does not switch to and fro.</summary>
    public const double FastestSeconds = 4, SlowAgainSeconds = 5;

    /// <summary>A marker that no longer goes round makes up for its rest in about this many seconds.</summary>
    private const double HoverSeconds = 1;

    private double _craftLag; // how far the marker is shown behind its true place, in days along the path: from 0 to one trip
    private double _worldLag; // and the world behind its true turn, in turns: from 0 to 1
    private Vector3d? _craftWay; // where the marker rests: its direction from the world
    private double? _worldTurns; // where the world rests: its angle in turns
    private Vector3d? _craftSeen;
    private double? _worldSeen; // where each was shown last
    private bool _backward;
    private SmallWorld? _world;
    private Spacecraft? _craft;

    /// <summary>The marker rests, as its trips round the world are too quick to show.</summary>
    public bool HoldsCraft => _craftWay is not null;

    /// <summary>The world holds still, as it turns too quickly to show.</summary>
    public bool HoldsWorld => _worldTurns is not null;

    /// <summary>Something is still on its way to its true place, though nothing is held: it goes on also while the clock stands still.</summary>
    public bool IsCatchingUp => (_craftLag > 0 && !HoldsCraft) || (_worldLag > 0 && !HoldsWorld);

    /// <summary>How long a trip round the world takes now, in hours, or null for a craft that does not go round one.</summary>
    public double? TripHours { get; private set; }

    /// <summary>What to say on the screen, or nothing.</summary>
    public string Note { get; private set; } = "";

    /// <summary>The world that may be held.</summary>
    public string? WorldId => _world?.Id;

    /// <summary>A date was set, or another view chosen: everything is at its true place again.</summary>
    public void Reset()
    {
        (_craftLag, _worldLag, _craftWay, _worldTurns, _craftSeen, _worldSeen) = (0, 0, null, null, null, null);
        (Note, _saidFor) = ("", double.PositiveInfinity);
    }

    /// <summary>Brings it up to date. Call once a frame, when the clock has moved.</summary>
    /// <param name="clockRate">Simulated seconds per real second; negative running backward, 0 with the clock stopped.</param>
    /// <param name="realSeconds">Since the last call.</param>
    /// <param name="world">The small world in or near the middle of the view, or null.</param>
    public void Advance(double jdTT, double clockRate, double realSeconds, Spacecraft? craft, SmallWorld? world)
    {
        if (craft != _craft || world != _world) Reset();
        (_craft, _world) = (craft, world);
        if (clockRate != 0 && clockRate < 0 != _backward) TurnRound(jdTT);
        double speed = Math.Abs(clockRate) / 86_400; // simulated days a real second

        AdvanceCraft(jdTT, speed, realSeconds);
        AdvanceWorld(jdTT, speed, realSeconds);
        Note = HoldsCraft ? $"{craft!.Name} circles {InText(world)} about every {Hours(SaidHours(TripHours!.Value, realSeconds))}: too fast to show"
            : HoldsWorld ? $"{world!.Name} turns once in {Hours(24 * TurnDays(world.Spin!, jdTT))}: too fast to show" : "";
    }

    /// <summary>The clock runs the other way now. What is shown stays, and what was behind by a part of a turn is now behind by the rest of it.</summary>
    private void TurnRound(double jdTT)
    {
        _backward = !_backward;
        _worldLag = _worldLag > 0 ? 1 - _worldLag : 0;
        _craftLag = _craftLag > 0 && _craft!.Track.TripAt(jdTT) is { Trip: { GoesRound: true } trip } ? Math.Max(0, trip.TurnDays - _craftLag) : 0;
    }

    private double _saidHours, _saidFor = double.PositiveInfinity; // the length of a trip in the note, and for how many real seconds it has been there

    /// <summary>
    /// The length of a trip to say: the orbits change all the time, and several pass in a second, so a figure stays while it is right to a tenth, and for three seconds at least.
    /// </summary>
    private double SaidHours(double hours, double realSeconds)
    {
        const double leastSeconds = 3, rightTo = 0.1;
        _saidFor += Math.Max(0, realSeconds);
        if (_saidFor >= leastSeconds && Math.Abs(_saidHours / hours - 1) > rightTo) (_saidHours, _saidFor) = (hours >= 10 ? Math.Round(hours) : hours, 0);
        return _saidHours;
    }

    private void AdvanceCraft(double jdTT, double speed, double realSeconds)
    {
        TripHours = null;
        // The world in the middle is the one that the trips are around.
        if (_craft is null || _world is null || !_craft.Track.Covers(jdTT) || _craft.Track.CenterIdAt(jdTT) != _world.Id || _craft.Track.TripAt(jdTT) is not { } now)
        {
            (_craftWay, _craftLag, _craftSeen) = (null, 0, null);
            return;
        }
        var track = _craft.Track;
        bool goesRound = now.Trip.GoesRound;
        double days = now.Trip.TurnDays, turnsASecond = goesRound ? speed / days : 0;
        if (goesRound) TripHours = 24 * days;
        if (turnsASecond > 1 / (HoldsCraft ? SlowAgainSeconds : FastestSeconds))
        {
            // It rests where it was seen last: in the frame that brought the new speed the clock has already moved on by a good part of a trip.
            _craftWay ??= _craftSeen ?? Way(track, jdTT - Sign * _craftLag);
            _craftLag = LagTo(track, _craftWay.Value, jdTT, days, (now.All[0].From, now.All[^1].To));
            return;
        }
        _craftWay = null;
        Vector3d Shown(double lag) => Way(track, Inside(jdTT - Sign * lag, now.All));
        if (_craftLag > 0)
        {
            // As much as it can make up for in this time without going faster than once round in that time. The way there is not even: an orbit can be long, and the fall to the ground is steep.
            double less = Math.Max(0, realSeconds) * (goesRound ? days / FastestSeconds : now.All.Where(t => t.GoesRound).Select(t => t.TurnDays).DefaultIfEmpty(1).Min() / HoverSeconds);
            double most = Math.Cos(Math.Min(1, Math.Max(0, realSeconds) / FastestSeconds) * Math.Tau), target = Math.Max(0, _craftLag - less);
            if (goesRound && _craftSeen is { } seen)
                for (int k = 0; k < 12 && Vector3d.Dot(seen, Shown(target)) < most; k++) target = (target + _craftLag) / 2;
            _craftLag = target;
        }
        _craftSeen = Shown(_craftLag);
    }

    private static Vector3d Way(PathTrack track, double jdTT) => track.RelativeAt(jdTT).Normalized();

    private static double Inside(double jdTT, IReadOnlyList<PathTrack.Trip> trips) => Math.Clamp(jdTT, trips[0].From, trips[^1].To);

    /// <summary>
    /// How long ago, in the last trip, the craft was in a direction from the world, in days: so the marker rests at one place on the screen while the orbits go by, also when they change. Looked for at
    /// 32 dates and then between the two beside the nearest.
    /// </summary>
    private double LagTo(PathTrack track, Vector3d way, double jdTT, double tripDays, (double From, double To) stay)
    {
        const int steps = 32;
        double Off(double lag) => jdTT - Sign * lag is var jd && jd >= stay.From && jd <= stay.To ? -Vector3d.Dot(Way(track, jd), way) : 2;
        double step = tripDays / steps;
        int best = Enumerable.Range(0, steps + 1).MinBy(k => Off(k * step));
        // Now and a whole trip ago it was in nearly the same direction: then the place can be just after the one or just before the other.
        double lag = Between(Math.Max(0, best - 1), Math.Min(steps, best + 1));
        if (best is 0 or steps && Between(best == 0 ? steps - 1 : 0, best == 0 ? steps : 1) is var other && Off(other) < Off(lag)) lag = other;
        return lag;

        double Between(int from, int to)
        {
            double low = from * step, high = to * step;
            while (high - low > 1e-4 * tripDays)
            {
                double a = low + (high - low) / 3, b = high - (high - low) / 3;
                if (Off(a) < Off(b)) high = b;
                else low = a;
            }
            return (low + high) / 2;
        }
    }

    private void AdvanceWorld(double jdTT, double speed, double realSeconds)
    {
        if (_world?.Spin is not { } spin)
        {
            (_worldTurns, _worldLag, _worldSeen) = (null, 0, null);
            return;
        }
        double turnsASecond = speed / TurnDays(spin, jdTT), turns = TurnsAt(spin, jdTT);
        if (turnsASecond > 1 / (HoldsWorld ? SlowAgainSeconds : FastestSeconds))
        {
            _worldTurns ??= _worldSeen ?? turns - Sign * _worldLag;
            _worldLag = Wrapped(Sign * (turns - _worldTurns.Value));
            return;
        }
        _worldTurns = null;
        _worldLag = Less(_worldLag, 1 / FastestSeconds - turnsASecond, realSeconds);
        _worldSeen = turns - Sign * _worldLag;
    }

    private double Sign => _backward ? -1 : 1;

    private static double Less(double lag, double turnsASecond, double seconds) => Math.Max(0, lag - Math.Max(0, turnsASecond) * Math.Max(0, seconds));

    private static double Wrapped(double turns) => turns - Math.Floor(turns);

    /// <summary>The date whose place on the path the marker is shown at: the date itself, or one up to a trip before it.</summary>
    public double CraftJd(double jdTT) =>
        _craftLag == 0 || _craft?.Track.TripAt(jdTT) is not { } now ? jdTT : Inside(jdTT - Sign * _craftLag, now.All);

    /// <summary>The date whose turn of the world is shown: the date itself, or one up to a turn away.</summary>
    public double WorldJd(double jdTT) => _worldLag == 0 || _world?.Spin is not { } spin ? jdTT : jdTT - Sign * _worldLag * TurnDays(spin, jdTT);

    /// <summary>How long a turn of a world takes about a date, in days.</summary>
    internal static double TurnDays(IBodyRotation spin, double jdTT) => 1 / Math.Abs(TurnsAt(spin, jdTT + 0.5) - TurnsAt(spin, jdTT - 0.5));

    /// <summary>The angle of the prime meridian in turns, growing with time, whichever way the world's own figures count it.</summary>
    private static double TurnsAt(IBodyRotation spin, double jdTT) => spin switch
    {
        IauRotationModel steady => Math.CopySign(1, steady.Elements.W.C1) * steady.AnglesAt(jdTT).WDeg / 360,
        TabledSpin table => table.AnglesAt(jdTT).WDeg / 360,
        _ => throw new NotSupportedException($"{spin.GetType().Name} has no angle to count."),
    };

    /// <summary>The name of a world inside a sentence: "Eros", "comet 67P".</summary>
    internal static string InText(SmallWorld? world) => world is null ? "" : world.Name.StartsWith("Comet ", StringComparison.Ordinal) ? "c" + world.Name[1..] : world.Name;

    /// <summary>"5 hours", "4.3 hours", "3 days", with as many figures as tell one from another.</summary>
    internal static string Hours(double hours) => hours < 72
        ? string.Create(CultureInfo.InvariantCulture, $"{hours:0.#} hours")
        : string.Create(CultureInfo.InvariantCulture, $"{hours / 24:0.#} days");
}
