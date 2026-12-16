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

    /// <summary>Starts a mission, or changes to another one.</summary>
    /// <param name="capture">Says what the app looks like now. Asked only if no mission is on, so the first answer is kept.</param>
    public void Start(Mission m, Func<BeforeMission> capture)
    {
        ArgumentNullException.ThrowIfNull(m);
        ArgumentNullException.ThrowIfNull(capture);
        if (Current is null) Before = capture();
        Current = m;
    }

    /// <summary>Ends the mission and returns what to restore, or null if none is on.</summary>
    public BeforeMission? Leave()
    {
        var before = Before;
        Current = null;
        Before = null;
        return before;
    }

    public MissionState StateAt(DateTime utc)
    {
        if (Current is null) return MissionState.None;
        var track = PathData.Default.Track(Current.NaifId);
        double jdTT = AstroTime.ToJulianDayTT(utc);
        if (jdTT < track.StartJd) return MissionState.BeforeLaunch;
        if (Current.Landing is { } site && jdTT >= site.LandedFromJd(track)) return utc <= Current.EndUtc ? MissionState.Landed : MissionState.AfterEnd;
        if (jdTT <= track.EndJd) return track.IsInGap(jdTT) ? MissionState.InOrbit : MissionState.Flying;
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
        var (track, jdTT) = (Current is null ? null : PathData.Default.Track(Current.NaifId), AstroTime.ToJulianDayTT(utc));
        string passed;
        switch (StateAt(utc))
        {
            case MissionState.Flying: passed = track!.CenterIdAt(jdTT); break;
            case MissionState.InOrbit: passed = track!.GapCenterIdAt(jdTT); break;
            case MissionState.Landed: passed = Current!.Landing!.BodyId; break;
            default: return PathFrame.Sun;
        }
        return passed != PathLines.SunId && (center.Id == passed || center.Parent?.Id == passed) ? PathFrame.Flyby : PathFrame.Sun;
    }

    /// <summary>
    /// The direction in which the craft leaves the body it was launched from, from that body, or null if the body in view is another one. It is
    /// where the craft is at the end of the launch's slow window.
    /// </summary>
    public Vector3d? LeavingDirection(string bodyId, DateTime utc)
    {
        if (StateAt(utc) != MissionState.Flying) return null;
        var launch = Current!.Events[0];
        var track = PathData.Default.Track(Current.NaifId);
        double jdTT = AstroTime.ToJulianDayTT(launch.Utc + launch.SlowHalfWidth);
        return launch.LookAtBodyId == bodyId && track.CenterIdAt(AstroTime.ToJulianDayTT(utc)) == bodyId && track.CenterIdAt(jdTT) == bodyId
            ? track.RelativeAt(jdTT).Normalized() : null;
    }

    /// <summary>
    /// The Horizons id of the planet or moon to keep in view while riding along: the one of the nearest event in whose slow window the clock is,
    /// or else the planet whose flyby window it is in. Null between flybys, outside the path, and with no mission.
    /// </summary>
    public string? BodyToWatch(DateTime utc)
    {
        if (StateAt(utc) != MissionState.Flying) return null;
        var near = Current!.Events.Where(e => e.LookAtBodyId is not null && (utc - e.Utc).Duration() <= e.SlowHalfWidth).MinBy(e => (utc - e.Utc).Duration());
        if (near is not null) return near.LookAtBodyId;
        string center = PathData.Default.Track(Current.NaifId).CenterIdAt(AstroTime.ToJulianDayTT(utc));
        return center == PathLines.SunId ? null : center;
    }
}
