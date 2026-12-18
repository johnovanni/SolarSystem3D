using AstroCore.Orbits;

namespace SolarSystem3D.Core.Missions;

/// <summary>An asteroid that a spacecraft passes.</summary>
/// <param name="Id">Its id in JPL's asteroid catalog, the app's built-in one and a downloaded one alike.</param>
/// <param name="TrackId">Its track in <see cref="PathData"/>.</param>
/// <param name="RadiusKm">The radius of a ball of the same volume as its published shape.</param>
/// <param name="RadiusSource">Where that shape is published.</param>
public sealed record MissionSmallBody(string Id, int TrackId, double RadiusKm, string RadiusSource);

/// <summary>
/// The asteroids that a spacecraft passes. The app's own orbits for asteroids carry one set of figures from today back with no pull from the planets, and so
/// miss these by 2 to 11 million km on the dates of the passes. They are in JPL's place from 1950 to 2050 instead, and glide to the app's own orbit over the year
/// outside, as the planets do.
/// </summary>
public static class MissionSmallBodies
{
    /// <summary>A year, as 1949 and 2050 are, over which the planets glide too. So a track must run from 1949-01-01 to 2051-01-01.</summary>
    private const double EaseDays = 365;

    private const string Thomas = "https://sbnarchive.psi.edu/pds4/non_mission/ast-sat.thomas.shape-models_V1_0/data/";

    public static readonly IReadOnlyList<MissionSmallBody> All =
    [
        new("20000951", 20000951, 6.1, $"Thomas et al. (1994), The shape of Gaspra; volume worked out from the shape model at {Thomas}951gaspra.tab"),
        new("20000243", 20000243, 15.7, $"Thomas et al. (1996), The shape of Ida; volume worked out from the shape model at {Thomas}243ida.tab"),
        new("20486958", 20486958, 9.95, "Porter et al. (2026), The Shape of (486958) Arrokoth, table 2 (a preprint): a sphere of equal volume is 19.896 km across; https://arxiv.org/abs/2605.30069"),
    ];

    /// <summary>The one with this id, or null.</summary>
    public static MissionSmallBody? Find(string id)
    {
        foreach (var b in All)
            if (b.Id == id) return b;
        return null;
    }

    /// <summary>The orbit to use: in JPL's place if there is a track, and otherwise the app's own.</summary>
    internal static IOrbitModel Orbit(MissionSmallBody body, IOrbitModel own, PathData paths) =>
        paths.Contains(body.TrackId) ? new FlybyMoonOrbit(paths.Track(body.TrackId), own, EaseDays) : own;
}
