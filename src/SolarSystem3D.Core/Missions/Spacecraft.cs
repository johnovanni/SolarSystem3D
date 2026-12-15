using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// A spacecraft on its path. It is a body, so it can be selected, followed and clicked, but it belongs to <see cref="SolarSystem.Craft"/>
/// and not to the lists of bodies or the search. It has no orbit and no parent.
/// </summary>
public sealed class Spacecraft : CelestialBody
{
    /// <summary>Half the width of Voyager's 3.7 m dish, in km. Too small ever to be drawn as a ball: the app draws a marker.</summary>
    private const double DishRadiusKm = 0.00185;

    /// <summary>The closest the camera may come to a spacecraft, in km, as there is nothing to see closer up.</summary>
    public const double ClosestViewKm = 2_000;

    /// <param name="bodyPositionAt">Where a body is from the Sun, by its Horizons id and TT Julian date.</param>
    public Spacecraft(string id, string name, PathTrack track, Func<string, double, Vector3d> bodyPositionAt)
        : base(id, name, DishRadiusKm, null, null)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(bodyPositionAt);
        Track = track;
        BodyPositionAt = bodyPositionAt;
    }

    /// <summary>The spacecraft of a mission. Give it to <see cref="SolarSystem.Craft"/> to have it move.</summary>
    public static Spacecraft For(Mission mission, SolarSystem system)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(system);
        return new Spacecraft(mission.NaifId.ToString(CultureInfo.InvariantCulture), mission.Name, PathData.Default.Track(mission.NaifId), system.PositionAt);
    }

    public override BodyKind Kind => BodyKind.Spacecraft;
    public PathTrack Track { get; }
    public Func<string, double, Vector3d> BodyPositionAt { get; }

    /// <summary>
    /// Whether the path covers the date last updated to. If not, nothing of the craft is shown, and its <see cref="CelestialBody.Position"/>
    /// is where the path starts or ends, whichever is nearer in time, so that a view centered on it keeps still.
    /// </summary>
    public bool HasPosition { get; private set; }

    public override void UpdatePosition(double jdTT)
    {
        HasPosition = Track.Covers(jdTT);
        base.UpdatePosition(jdTT);
    }

    /// <summary>Position from the Sun. Outside the path's dates, where the path starts or ends.</summary>
    public override Vector3d RelativePositionAt(double jdTT)
    {
        double jd = Track.Covers(jdTT) ? jdTT : jdTT < Track.StartJd ? Track.StartJd : Track.EndJd;
        return Track.HeliocentricAt(jd, id => BodyPositionAt(id, jd));
    }
}
