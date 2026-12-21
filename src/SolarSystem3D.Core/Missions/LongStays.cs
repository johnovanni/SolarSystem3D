using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// The long stays in orbit of one craft (<see cref="MissionPace.LongStays"/>) in the line of its whole path seen from the Sun: their parts, solid
/// (<see cref="StayLine"/>) and dashed (<see cref="StayDashes"/>). They are worked out once for the craft, and every line made for it uses them, also after the
/// view has followed another craft. With them go the dashed orbits for the view of the whole path at the planet (<see cref="DashedOrbits"/>).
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
    private Task<(IReadOnlyList<IStayPart> Parts, IReadOnlyList<(string BodyId, StayDashes Dashes)> Orbits)>? _work;

    /// <summary>
    /// Starts to work them out on another thread, unless that was done before. It only reads the path and the bodies' orbits. If nobody wants them any more,
    /// as the mission was left, it just ends.
    /// </summary>
    public Task Find() => _work ??= Task.Run(Work);

    /// <summary>Whether they are still being worked out on another thread.</summary>
    public bool IsPending => _work is { IsCompleted: false };

    /// <summary>The parts in order of date, or null while another thread works them out. If that was never started, they are worked out now.</summary>
    public IReadOnlyList<IStayPart>? Ready()
    {
        _work ??= Task.FromResult(Work());
        return IsPending ? null : _work.GetAwaiter().GetResult().Parts;
    }

    /// <summary>
    /// Each dashed orbit as seen from the body orbited, from one farthest point to the next, in order of date; at the ends of a dashed stretch, the part of the
    /// orbit that is in it. Ask for it when <see cref="Ready"/> has given the parts.
    /// </summary>
    public IReadOnlyList<(string BodyId, StayDashes Dashes)> Orbits => _work is { IsCompleted: true } work ? work.GetAwaiter().GetResult().Orbits : [];

    private (IReadOnlyList<IStayPart>, IReadOnlyList<(string, StayDashes)>) Work() => (Parts(), DashedOnes());

    /// <summary>The parts of each stay, in order: solid stretches that touch together, and each dashed one.</summary>
    private IReadOnlyList<IStayPart> Parts()
    {
        var parts = new List<IStayPart>();
        foreach (var (start, end, center) in MissionPace.LongStays(track))
        {
            if (center == track.WholeFrameId) continue; // seen from Earth, a stay around Earth is drawn as any other part
            // A tight stay is drawn from the Sun in long pieces along with its planet (PathLines): its runs are kept short in space, or each would sweep half the planet's orbit.
            double spread = MissionPace.TightStays(track).Any(s => s.Start <= start && end <= s.End) ? StayLine.TightRunAu : double.PositiveInfinity;
            double? solidFrom = null;
            foreach (var t in track.Stretches.Where(t => t.Start >= start && t.End <= end))
            {
                if (t.Label.IsSolid())
                {
                    solidFrom ??= t.Start;
                    continue;
                }
                if (solidFrom is { } from) parts.Add(new StayLine(track, from, t.Start, bodyPositionAt, shortestAu, spread));
                solidFrom = null;
                parts.Add(new StayDashes(track, t.Start, t.End, bodyPositionAt, shortestAu, track.WholeFrameId));
            }
            if (solidFrom is { } last) parts.Add(new StayLine(track, last, end, bodyPositionAt, shortestAu, spread));
        }
        return parts;
    }

    private IReadOnlyList<(string, StayDashes)> DashedOnes()
    {
        var orbits = new List<(string, StayDashes)>();
        foreach (var (start, end, body) in MissionPace.LongStays(track))
            foreach (var t in track.Stretches.Where(t => t.Start >= start && t.End <= end && !t.Label.IsSolid()))
            {
                double[] cuts = [t.Start, .. track.ApoapsesIn((start, end)).Where(jd => jd > t.Start && jd < t.End), t.End];
                orbits.AddRange(cuts.Zip(cuts.Skip(1), (from, to) => (body, new StayDashes(track, from, to, bodyPositionAt, shortestAu, body))));
            }
        return orbits;
    }
}
