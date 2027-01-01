using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;

namespace SolarSystem3D.Core.Missions;

/// <summary>What the app looked like before the first mission, to be restored on leaving. Core does not look inside <c>View</c>.</summary>
public sealed record BeforeMission(DateTime Utc, bool IsRunning, bool IsReversed, string RateName, string? SelectedBodyId, object? View);

public enum MissionState
{
    /// <summary>No mission is on.</summary>
    None,
    /// <summary>The path has not started. It starts about an hour after the real launch, so this includes that hour.</summary>
    BeforeLaunch,
    /// <summary>
    /// The craft's own path has not started, as it is still carried by another craft, which is flying: Huygens before its separation from Cassini. Or it is docked with
    /// another craft, in a gap of its path: an Apollo ascent stage back with its command module (<see cref="MissionCraft.DocksWithId"/>).
    /// </summary>
    Carried,
    /// <summary>The path covers the date, so the spacecraft can be shown.</summary>
    Flying,
    /// <summary>The spacecraft is in orbit, where the path has a gap: no spacecraft is shown, and the orbit is not drawn.</summary>
    InOrbit,
    /// <summary>The spacecraft has landed, and is at its landing place until the mission ends.</summary>
    Landed,
    /// <summary>The path has ended.</summary>
    AfterEnd,
}

/// <summary>The mission that is on, if any, and what to go back to when it is left.</summary>
public sealed class MissionSession
{
    public Mission? Current { get; private set; }
    public BeforeMission? Before { get; private set; }

    /// <summary>The craft the view follows: the main one after <see cref="Start"/>, and null with no mission.</summary>
    public MissionCraft? Following { get; private set; }

    /// <summary>Starts a mission, or changes to another one. Either way the view follows its main craft.</summary>
    /// <param name="capture">Says what the app looks like now. Asked only if no mission is on, so the first answer is kept.</param>
    public void Start(Mission m, Func<BeforeMission> capture)
    {
        ArgumentNullException.ThrowIfNull(m);
        ArgumentNullException.ThrowIfNull(capture);
        if (Current is null) Before = capture();
        Current = m;
        Following = m.Main;
    }

    /// <summary>Follows one of the mission's craft, by its <see cref="MissionCraft.Id"/>. Throws <see cref="ArgumentException"/> if there is none.</summary>
    public void Follow(string craftId)
    {
        ArgumentNullException.ThrowIfNull(craftId);
        if (Current is null) throw new InvalidOperationException("No mission is on.");
        Following = Current.CraftFor(craftId);
    }

    /// <summary>
    /// Follows the craft that an event belongs to, when it is chosen or the clock reaches it: Huygens for its separation, Cassini for Enceladus. A craft
    /// that is still carried at the event's date is not followed, as there is nothing of it to see.
    /// </summary>
    public void FollowFor(MissionEvent e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (Current is null) return;
        var craft = Current.CraftFor(e.CraftId);
        if (StateAt(craft, e.Utc) != MissionState.Carried) Following = craft;
    }

    /// <summary>
    /// The event of another craft than the one followed whose slow window the clock has just entered, going either way from one moment to another, if that
    /// craft can be seen then (flying or on the ground): Cassini's pass of Enceladus while the view is on Huygens on Titan. The view goes to it there, so
    /// that the approach is seen as for any event, and not only at the event's moment. Null for none, with one craft, and with no mission. Of two, the one
    /// nearest in time. An event with no slow window has none to enter.
    /// </summary>
    public MissionEvent? WindowEntered(DateTime from, DateTime to)
    {
        if (Current is not { } m || Following is not { } following || m.Craft.Count < 2) return null;
        bool Inside(MissionEvent e, DateTime utc) => (utc - e.Utc).Duration() <= e.SlowHalfWidth;
        return m.Events.Where(e => e.SlowHalfWidth > TimeSpan.Zero && Inside(e, to) && !Inside(e, from) && m.CraftFor(e.CraftId) is var craft && craft != following
                                   && StateAt(craft, to) is MissionState.Flying or MissionState.Landed)
            .MinBy(e => (to - e.Utc).Duration());
    }

    /// <summary>Ends the mission and returns what to restore, or null if none is on.</summary>
    public BeforeMission? Leave()
    {
        var before = Before;
        Current = null;
        Before = null;
        Following = null;
        return before;
    }

    /// <summary>The state of the craft followed.</summary>
    public MissionState StateAt(DateTime utc) => Following is { } craft ? StateAt(craft, utc) : MissionState.None;

    /// <summary>The state of one of the mission's craft. It depends on the date only, so it is the same with the clock running either way.</summary>
    public MissionState StateAt(MissionCraft craft, DateTime utc)
    {
        ArgumentNullException.ThrowIfNull(craft);
        if (Current is null) return MissionState.None;
        var track = PathData.Default.Track(craft.NaifId);
        double jdTT = AstroTime.ToJulianDayTT(utc);
        if (jdTT < track.StartJd)
            return craft.CarriedById is { } carrier && StateAt(Current.CraftFor(carrier), utc) != MissionState.BeforeLaunch
                ? MissionState.Carried : MissionState.BeforeLaunch;
        if (craft.Lands && jdTT >= craft.Landing.LandedFromJd(track)) return utc <= craft.EndUtc ? MissionState.Landed : MissionState.AfterEnd;
        // A craft that ends without a landing, as Cassini did in Saturn at 10:32 UTC, is gone from that moment, though its path reaches it.
        // In a gap the craft is in orbit with no path, or docked with another craft, which carries it.
        if (jdTT <= track.EndJd && (craft.Lands || utc < craft.EndUtc))
            return !track.IsInGap(jdTT) ? MissionState.Flying : craft.DocksWithId is null ? MissionState.InOrbit : MissionState.Carried;
        // A path that ends at the craft it docks with: carried by it until the craft's end (Apollo 11's ascent stage, until it was cast off).
        if (craft.DocksWithId is not null && jdTT > track.EndJd && utc < craft.EndUtc) return MissionState.Carried;
        return MissionState.AfterEnd;
    }

    /// <summary>The place in <see cref="Mission.Events"/> of the latest event reached, or -1 before the first or with no mission.</summary>
    public int EventIndexAt(DateTime utc)
    {
        int index = -1;
        if (Current is not null)
            while (index + 1 < Current.Events.Count && Current.Events[index + 1].Utc <= utc) index++;
        return index;
    }

    /// <summary>The first event after this moment.</summary>
    public MissionEvent? Next(DateTime utc) => Current?.Events.FirstOrDefault(e => e.Utc > utc);

    /// <summary>
    /// Where "Previous event" goes: the latest event reached, or the one before it while the clock is still in that event's slow window, so
    /// that pressing again steps back even with the clock running. Nothing comes before the launch, so in its window that is the launch.
    /// </summary>
    public MissionEvent? Previous(DateTime utc)
    {
        int k = EventIndexAt(utc);
        if (k < 0) return null;
        var latest = Current!.Events[k];
        if (k == 0) return utc > latest.Utc ? latest : null;
        return utc - latest.Utc <= latest.SlowHalfWidth ? Current.Events[k - 1] : latest;
    }

    /// <summary>
    /// How to draw the path with this body in the middle of the view: as seen from the planet being passed, orbited or landed on if it is the craft, that
    /// planet or one of its moons, and otherwise the whole path.
    /// </summary>
    public PathFrame FrameFor(CelestialBody center, DateTime utc)
    {
        ArgumentNullException.ThrowIfNull(center);
        if (center is Spacecraft) return PathFrame.Flyby;
        var (track, jdTT) = (Following is null ? null : PathData.Default.Track(Following.NaifId), AstroTime.ToJulianDayTT(utc));
        string passed;
        switch (StateAt(utc))
        {
            case MissionState.Flying: passed = track!.SeenFromIdAt(jdTT); break;
            case MissionState.InOrbit: passed = track!.GapCenterIdAt(jdTT); break;
            case MissionState.Landed: passed = Following!.Landing!.BodyId; break;
            case MissionState.AfterEnd: passed = track!.CenterIdAt(track.EndJd); break;
            default: return PathFrame.Sun;
        }
        return passed != PathLines.SunId && (center.Id == passed || center.Parent?.Id == passed) ? PathFrame.Flyby : PathFrame.Sun;
    }

    /// <summary>
    /// The direction in which the craft leaves the body it was launched from, from that body, or null if the body in view is another one. It is
    /// where the craft is at the end of the launch's slow window. Also when the craft passes that body again on its way, as Juno does, but not when it comes home to it: that
    /// is seen as any other arrival.
    /// </summary>
    public Vector3d? LeavingDirection(string bodyId, DateTime utc)
    {
        if (StateAt(utc) != MissionState.Flying) return null;
        var launch = Current!.Events[0];
        var track = PathData.Default.Track(Following!.NaifId);
        double jdTT = AstroTime.ToJulianDayTT(launch.Utc + launch.SlowHalfWidth);
        // A craft that was carried, and is let go near Earth years later, has not left it.
        double now = AstroTime.ToJulianDayTT(utc);
        return launch.LookAtBodyId == bodyId && track.Covers(jdTT) && track.CenterIdAt(now) == bodyId && track.CenterIdAt(jdTT) == bodyId
            && !(track.CenterIdAt(track.EndJd) == bodyId && track.Stretches.Any(s => s.CenterId != bodyId && s.Start < now))
            ? track.RelativeAt(jdTT).Normalized() : null;
    }

    /// <summary>An asteroid that the mission passes is shown from this long before its event until this long after it.</summary>
    private static readonly TimeSpan AsteroidShown = TimeSpan.FromDays(1);

    /// <summary>The Horizons ids of all worlds that the mission passes or stays at, from its first day to its last: planets and moons too. None with no mission.</summary>
    public IReadOnlyList<string> Worlds => Current is null ? []
        : [.. Current.Events.Select(e => e.LookAtBodyId).Concat(Current.Craft.Select(c => c.Landing?.BodyId)).OfType<string>().Distinct()];

    /// <summary>
    /// The ids of the asteroids (<see cref="MissionSmallBodies"/>) to show with their names now, also with all asteroids switched off: those that an event of the
    /// mission passes, around that event, and the one that the followed craft's path is seen from. None with no mission.
    /// </summary>
    public IReadOnlyList<string> AsteroidsToShow(DateTime utc)
    {
        if (Current is null) return [];
        var ids = Current.Events.Where(e => (utc - e.Utc).Duration() <= AsteroidShown).Select(e => e.LookAtBodyId);
        if (StateAt(utc) == MissionState.Landed) ids = ids.Append(Following!.Landing!.BodyId);
        if (StateAt(utc) == MissionState.Flying) ids = ids.Append(PathData.Default.Track(Following!.NaifId).CenterIdAt(AstroTime.ToJulianDayTT(utc)));
        var shown = ids.OfType<string>().Where(id => MissionSmallBodies.Find(id) is not null).ToList();
        // Two that go round each other are shown together.
        var others = MissionSmallBodies.Companions.SelectMany(w => shown.Contains(w.Id) ? [w.Beside!.LeadId] : shown.Contains(w.Beside!.LeadId) ? new[] { w.Id } : []).ToList();
        return shown.Concat(others).Distinct().ToList();
    }

    /// <summary>
    /// The Horizons id of the planet, moon or asteroid to keep in view while riding along: the one of the nearest event in whose slow window the clock is,
    /// or else the planet whose flyby window it is in. On the way to the Moon, from halfway on, always the Moon (<see cref="PathTrack.WaysToTheMoon"/>), as the path is seen from it: the day of "Toward the Moon", which
    /// looks at Earth, can still run then. Null between flybys, outside the path, and with no mission.
    /// </summary>
    public string? BodyToWatch(DateTime utc)
    {
        if (StateAt(utc) != MissionState.Flying) return null;
        var track = PathData.Default.Track(Following!.NaifId);
        double jdTT = AstroTime.ToJulianDayTT(utc);
        if (track.WayToTheMoonAt(jdTT) is not null) return PathLines.MoonId;
        var near = Current!.Events.Where(e => e.LookAtBodyId is not null && (utc - e.Utc).Duration() <= e.SlowHalfWidth).MinBy(e => (utc - e.Utc).Duration());
        if (near is not null) return near.LookAtBodyId;
        string center = track.CenterIdAt(jdTT);
        return center == PathLines.SunId ? null : center;
    }
}
