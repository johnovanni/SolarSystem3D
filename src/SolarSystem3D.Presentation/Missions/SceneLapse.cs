using AstroCore.Astronomy;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.SmallWorlds;

namespace SolarSystem3D.App.Missions;

/// <summary>
/// The time lapses of the scene (<see cref="TimeLapse"/>): holds the small world that the mission's craft is at, or that is in the middle of the view, and the markers of the craft that go round
/// it, while the clock runs too fast to show their turns.
/// </summary>
internal sealed class SceneLapse
{
    /// <summary>For a small world in the middle of the view that the mission's craft is not at, or without a mission. A spacecraft has its own.</summary>
    private readonly TimeLapse _lapse = new();
    private double _seconds; // of real time since it was brought up to date

    /// <summary>The worlds that are not shown as they are turned at the clock's date: as they were at another one, or with other axes.</summary>
    public IReadOnlyList<(string Id, DateTime Utc, Matrix3d? Axes)> Held { get; private set; } = [];

    /// <summary>What to say about what is held in view, or nothing.</summary>
    public string Note { get; private set; } = "";

    /// <summary>It goes on for a moment also when the clock has stopped.</summary>
    public bool IsCatchingUp { get; private set; }

    /// <summary>A date was set: everything is shown where it was then, with nothing to make up for.</summary>
    public void Reset(SolarSystem? system)
    {
        _lapse.Reset();
        if (system is null) return;
        system.Craft?.Lapse.Reset();
        foreach (var other in system.OtherCraft) other.Lapse.Reset();
        Held = [];
    }

    /// <summary>Some real time has gone by, at most a quarter of a second of which counts.</summary>
    public void Pass(double seconds) => _seconds = Math.Min(0.25, _seconds + seconds);

    /// <summary>Call before the bodies are moved to the clock's date.</summary>
    /// <param name="clockWaits">For the camera to arrive at an event.</param>
    /// <param name="isDrawnAsShape">Whether a world is large enough in view to see it turn.</param>
    public void Advance(SolarSystem system, SimulationClock clock, bool clockWaits, CelestialBody? center, Func<CelestialBody, bool> isDrawnAsShape)
    {
        double seconds = _seconds, jd = clock.JulianDateTT;
        _seconds = 0;
        double rate = clock.IsRunning && !clockWaits ? (clock.AutoSecondsPerSecond ?? clock.Rate.SecondsPerSecond) * (clock.IsReversed ? -1 : 1) : 0;
        var craft = system.Craft;
        string? WorldOf(Spacecraft c) => c.IsLandedAt(jd) ? c.Landing!.BodyId : c.Track.Covers(jd) ? c.Track.CenterIdAt(jd) : null;
        string? id = craft is null ? null : WorldOf(craft), inTheMiddle = center?.Id;
        IsHeldWorld(id ?? "", out var world);
        IsHeldWorld(inTheMiddle ?? "", out var middle);
        if (middle == world) middle = null;
        // At a planet only the trips round it are held, never the planet (Cassini's last orbits took a week).
        (string, string)? PlanetOf(Spacecraft c) => c.LongStayAt(jd) is { } at && WorldOf(c) == at && system.MajorBodies.FirstOrDefault(b => b.Id == at) is { } p ? (p.Id, p.Name) : null;
        craft?.Lapse.Advance(jd, rate, seconds, craft, world, craft is null ? null : PlanetOf(craft));
        foreach (var other in system.OtherCraft)
        {
            var at = middle is not null && WorldOf(other) == middle.Id ? middle : world; // MASCOT lies on Ryugu also when Hayabusa2 has left
            other.Lapse.Advance(jd, rate, seconds, other, at, at is null ? PlanetOf(other) : null);
        }
        _lapse.Advance(jd, rate, seconds, null, middle);
        var held = new List<(string, DateTime, Matrix3d?)>();
        foreach (var lapse in new[] { craft?.Lapse, _lapse })
            if (lapse?.WorldId is { } shownId && (lapse.WorldJd(jd), lapse.WorldAxes(jd)) is var (shown, axes) && (shown != jd || axes is not null)) held.Add((shownId, TerrestrialTime.ToUtc(shown), axes));
        Held = held;
        // What a time lapse says, if that can be seen: not about the turns of a world that is only a dot.
        string NoteOf(TimeLapse lapse) =>
            lapse.HoldsCraft || (lapse.HoldsWorld && system.PassedSmallBodies.Concat(system.DwarfPlanets).FirstOrDefault(b => b.Id == lapse.WorldId) is { } shown && isDrawnAsShape(shown)) ? lapse.Note : "";
        // Of what is in view: the craft and the world that it is at, or the other world in the middle.
        Note = middle is not null ? NoteOf(_lapse)
            : craft is not null && (inTheMiddle == craft.Id || (inTheMiddle == id && (world is not null || craft.Lapse.HoldsCraft))) ? NoteOf(craft.Lapse) : "";
        IsCatchingUp = _lapse.IsCatchingUp || craft is { Lapse.IsCatchingUp: true } || system.OtherCraft.Any(c => c.Lapse.IsCatchingUp);
    }

    /// <summary>
    /// Whether a body is a small world where a time lapse can be: not a moon, which keeps one face to its planet while it goes round. The craft's trips are held also round a world whose own
    /// turning is not known (Apophis).
    /// </summary>
    private static bool IsHeldWorld(string id, out SmallWorld? world) => SmallWorldCatalog.TryGet(id, out world) && world.TrackId is not null || (world = null) is not null;
}
