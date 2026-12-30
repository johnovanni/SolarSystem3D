using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.SmallWorlds;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>
/// Found by the owner on Apollo 17 (2026-12-22): on the way home, on Auto, America stopped in the view and the Moon no longer shrank, while the clock ran faster. The time lapse, which holds a craft's marker
/// still while its orbits are too quick to show, took the way home for one more orbit of two hours.
/// </summary>
public class LeavingOrbitTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7, Frame = 1 / 30.0;

    private static IEnumerable<(Mission Mission, MissionCraft Craft, PathTrack Track, (double Start, double End, string CenterId) Stay)> Stays =>
        from m in MissionCatalog.All
        from c in m.Craft
        where PathData.Default.Contains(c.NaifId)
        let t = PathData.Default.Track(c.NaifId)
        from s in MissionPace.LongStays(t).Concat(MissionPace.SmallStays(t))
        select (m, c, t, s);

    public static IEnumerable<object[]> Ids => Stays.Select(s => new object[] { s.Mission.Id }).DistinctBy(o => o[0]);

    /// <summary>
    /// Every craft leaving a planet, a moon or a small world on Auto, and coming to one with the clock running backward: twice as far off as its orbit reached, it is never held.
    /// </summary>
    [Theory, MemberData(nameof(Ids))]
    public void ACraftThatFliesAwayIsNotHeld(string id)
    {
        var wrong = new List<string>();
        foreach (var (m, c, track, stay) in Stays.Where(s => s.Mission.Id == id))
        {
            var whole = track.TripsIn((stay.Start, stay.End)).Where(t => t.GoesRound && t.Turns > 0.999).ToList();
            if (whole.Count < 2) continue;
            foreach (bool backward in new[] { false, true })
            {
                // The orbit next to the last one, or to the first: the one at the very end can have a part of the way off in it.
                var orbit = backward ? whole[1] : whole[^2];
                double reach = Enumerable.Range(0, 65).Max(k => track.RelativeAt(orbit.From + k * (orbit.To - orbit.From) / 64).Length);
                bool small = SmallWorldCatalog.TryGet(stay.CenterId, out var world);
                // At a small world one orbit can be far from the next: OSIRIS-REx goes once round Apophis from 15 km down to 1.3, and then keeps within 2.
                if (small && (backward ? whole[0] : whole[^1]) is var at) reach = Math.Max(reach, Enumerable.Range(0, 65).Max(k => track.RelativeAt(at.From + k * (at.To - at.From) / 64).Length));
                double edge = backward ? stay.Start : stay.End, beside = backward ? orbit.From : orbit.To;
                if (track.RelativeAt(edge).Length < 2 * reach) continue;
                var ship = Spacecraft.For(c, Sky);
                var lapse = new TimeLapse();
                double held = 0, jd = beside, most = 0, seconds = 0;
                for (; backward ? jd > edge : jd < edge; seconds += Frame)
                {
                    double rate = MissionPace.At(m, c, TerrestrialTime.ToUtc(jd)).Rate * (backward ? -1 : 1);
                    lapse.Advance(jd, rate, Frame, ship, small ? world : null, small ? null : (stay.CenterId, Sky.Body(stay.CenterId).Name));
                    if (track.RelativeAt(jd).Length > 2 * reach && lapse.HoldsCraft)
                    {
                        held += Frame;
                        most = Math.Max(most, (track.RelativeAt(jd) - track.RelativeAt(lapse.CraftJd(jd))).Length * AuKm);
                    }
                    jd += rate * Frame / 86_400;
                    if (seconds > 600) break;
                }
                string said = $"{m.Id} {c.Name} {(backward ? "to" : "from")} {stay.CenterId}: orbit reached {reach * AuKm:N0} km, {track.RelativeAt(edge).Length * AuKm:N0} at the edge, {seconds:F0} s; held {held:F1} s, up to {most:N0} km off";
                output.WriteLine(said);
                if (held > 0) wrong.Add(said);
            }
        }
        Assert.True(wrong.Count == 0, string.Join("\n", wrong));
    }
}
