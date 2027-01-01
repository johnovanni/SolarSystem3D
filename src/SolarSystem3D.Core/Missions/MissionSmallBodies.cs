using AstroCore.Orbits;
using SolarSystem3D.Core.SmallWorlds;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// The asteroids, the comet and the dwarf planet that a spacecraft passes or stays at: the worlds of <see cref="SmallWorldCatalog"/> with a track. The app's own
/// orbits for them carry one set of figures from today back with no pull from the planets, and so miss by 2 to 11 million km on the dates of the passes. Each is in
/// JPL's place over its track instead, from 1950 to 2050 for all but the comets, and glides to the app's own orbit over the year outside, as the planets do.
/// </summary>
public static class MissionSmallBodies
{
    /// <summary>A year, as 1949 and 2050 are, over which the planets glide too. So a track of an asteroid must run from 1949-01-01 to 2051-01-01.</summary>
    private const double EaseDays = 365;

    internal const string HalleyId = "1000036";

    public static readonly IReadOnlyList<SmallWorld> All = SmallWorldCatalog.All.Where(w => w.TrackId is not null).ToList();

    /// <summary>The comets among them, by the form of their ids in JPL's catalogs: comets have seven figures, asteroids eight.</summary>
    internal static readonly IReadOnlyList<SmallWorld> Comets = All.Where(w => w.Id.Length == 7).ToList();

    /// <summary>Those that the app counts as asteroids: neither a comet nor a dwarf planet.</summary>
    internal static readonly IReadOnlyList<SmallWorld> Asteroids = All.Where(w => w.Id.Length == 8 && w.Beside is null && !Data.MajorBodyCatalog.DwarfPlanets.ContainsKey(w.Id)).ToList();

    /// <summary>Those that go round one of the others. No catalog has them.</summary>
    internal static readonly IReadOnlyList<SmallWorld> Companions = All.Where(w => w.Beside is not null).ToList();

    /// <summary>The one with this id, or null.</summary>
    public static SmallWorld? Find(string id)
    {
        foreach (var b in All)
            if (b.Id == id) return b;
        return null;
    }

    /// <summary>The orbit to use: in JPL's place if there is a track, and otherwise the app's own.</summary>
    internal static IOrbitModel Orbit(SmallWorld body, IOrbitModel own, PathData paths) =>
        body.TrackId is { } track && paths.Contains(track) ? new FlybyMoonOrbit(paths.Track(track), own, EaseDays) : own;

    /// <summary>Those that go round one of these asteroids, each where JPL has it on the days of a mission, and on a circle otherwise.</summary>
    internal static IEnumerable<Bodies.Asteroid> CompanionsOf(IReadOnlyCollection<Bodies.Asteroid> asteroids, PathData paths)
    {
        foreach (var world in Companions)
        {
            if (asteroids.FirstOrDefault(a => a.Id == world.Beside!.LeadId) is not { Orbit: { } lead } other) continue;
            var beside = world.TrackId is { } track && paths.Contains(track) ? new FlybyMoonOrbit(paths.Track(track), world.Beside!.Orbit, world.Beside.Days) : world.Beside!.Orbit;
            yield return new(world.Id, world.Name, world.MeanRadiusKm, new CompanionOrbit(lead, beside), double.NaN, other.OrbitClass, radiusIsEstimate: false)
            {
                Beside = (Find(other.Id)!.Name, world.Beside),
            };
        }
    }

    /// <summary>Whether the place of one of these bodies on a date is JPL's alone.</summary>
    internal static bool IsPreciseAt(Bodies.CelestialBody body, double jdTT) => body.Orbit switch
    {
        FlybyMoonOrbit orbit => orbit.IsPreciseAt(jdTT),
        CompanionOrbit { Lead: FlybyMoonOrbit lead, Beside: FlybyMoonOrbit beside } => lead.IsPreciseAt(jdTT) && beside.IsPreciseAt(jdTT),
        _ => false,
    };
}
