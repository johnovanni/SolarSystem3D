using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// The long stays in orbit of one craft (<see cref="MissionPace.LongStays"/>) in the line of its whole path seen from the Sun: their parts, solid
/// (<see cref="StayLine"/>) and dashed (<see cref="StayDashes"/>). They are worked out once for the craft, and every line made for it uses them, also after the
/// view has followed another craft.
/// <para>
/// For Cassini's 13 years at Saturn that takes 0.3 to 1.4 seconds, which would stall the window. So the app starts it on another thread when the mission starts
/// (<see cref="Find"/>). A line that needs the parts before they are ready is drawn without the stays, and again once they are.
/// </para>
/// <para>
/// Every member is for one thread, the one that draws. The other thread makes the parts and then does not touch them again: they are handed over by the task.
/// </para>
/// </summary>
internal sealed class LongStays(PathTrack track, Func<string, double, Vector3d> bodyPositionAt, double shortestAu)
{
    private Task<IReadOnlyList<IStayPart>>? _work;

    /// <summary>
    /// Starts to work them out on another thread, unless that was done before. It only reads the path and the bodies' orbits. If nobody wants them any more,
    /// as the mission was left, it just ends.
    /// </summary>
    public Task Find() => _work ??= Task.Run(Parts);

    /// <summary>Whether they are still being worked out on another thread.</summary>
    public bool IsPending => _work is { IsCompleted: false };

    /// <summary>The parts in order of date, or null while another thread works them out. If that was never started, they are worked out now.</summary>
    public IReadOnlyList<IStayPart>? Ready()
    {
        _work ??= Task.FromResult(Parts());
        return IsPending ? null : _work.GetAwaiter().GetResult();
    }

    /// <summary>The parts of each stay, in order: solid stretches that touch together, and each dashed one.</summary>
    private IReadOnlyList<IStayPart> Parts()
    {
        var parts = new List<IStayPart>();
        foreach (var (start, end, _) in MissionPace.LongStays(track))
        {
            double? solidFrom = null;
            foreach (var t in track.Stretches.Where(t => t.Start >= start && t.End <= end))
            {
                if (t.Label.IsSolid())
                {
                    solidFrom ??= t.Start;
                    continue;
                }
                if (solidFrom is { } from) parts.Add(new StayLine(track, from, t.Start, bodyPositionAt, shortestAu));
                solidFrom = null;
                parts.Add(new StayDashes(track, t.Start, t.End, bodyPositionAt, shortestAu));
            }
            if (solidFrom is { } last) parts.Add(new StayLine(track, last, end, bodyPositionAt, shortestAu));
        }
        return parts;
    }
}
