using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AstroCore.Astronomy;
using AstroCore.Earth;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.SmallWorlds;

namespace SolarSystem3D.Core.Missions;

/// <summary>A place on a body's surface that turns with the body.</summary>
/// <param name="BodyId">The Horizons id of the body, such as "499" for Mars.</param>
/// <param name="LatitudeDeg">Planetocentric, as the rotation of the body gives it: the angle from the equator at the body's center.</param>
/// <param name="EastLongitudeDeg">East of the body's prime meridian, on the grid of AstroCore's rotation of the body.</param>
/// <param name="TouchdownUtc">When the craft touched down. The path of a craft that landed ends then.</param>
/// <param name="Place">Where it is, such as "Gale Crater".</param>
public sealed record LandingSite(string BodyId, double LatitudeDeg, double EastLongitudeDeg, DateTime TouchdownUtc, string Place)
{
    /// <summary>
    /// How many decimals of the latitude and longitude the facts show: as many as were published for Huygens (10.573° S, 167.665° E), so that every digit
    /// shown is the source's and none is made by rounding a double (167.665 is 167.66499... as a double, which two decimals would show as 167.66). The
    /// Mars sites show two, as they always have.
    /// </summary>
    public int ShownDecimals { get; init; } = 2;

    /// <summary>
    /// On Earth, the latitude as a map gives it and as it was published: the angle between the equator and the plumb line. It is up to 0.19 degrees, 21 km, more than
    /// <see cref="LatitudeDeg"/> at the same place, because Earth is flattened. Null on other bodies, whose maps count from the center, and there the panel shows <see cref="LatitudeDeg"/>.
    /// </summary>
    public double? MapLatitudeDeg { get; init; }

    /// <summary>The latitude for the panel, such as "26.13° N": on Earth a map's.</summary>
    public string LatitudeText => DegreesText(MapLatitudeDeg ?? LatitudeDeg, "N", "S");

    /// <summary>The longitude for the panel, such as "158.14° W".</summary>
    public string LongitudeText => DegreesText(EastLongitudeDeg, "E", "W");

    private string DegreesText(double deg, string above, string below) =>
        string.Create(CultureInfo.InvariantCulture, $"{Math.Abs(deg).ToString("F" + ShownDecimals, CultureInfo.InvariantCulture)}° {(deg < 0 ? below : above)}");

    /// <summary>The latitude from Earth's center of a place with this latitude on a map (WGS 84).</summary>
    public static double FromMapLatitude(double mapDeg)
    {
        const double flattening = 1 / 298.257223563;
        return Math.Atan((1 - flattening) * (1 - flattening) * Math.Tan(mapDeg * Frames.Deg)) / Frames.Deg;
    }

    /// <summary>
    /// False for a craft that sank into a planet with no ground: this is then the last known place of Galileo's probe, in Jupiter's air. Its path goes down there
    /// like any descent, but it does not land: nothing marks the place, the clock does not stop, and there is no time on the ground. Its path just ends.
    /// </summary>
    public bool HasGround { get; init; } = true;

    /// <summary>False where no exact landing place was published, and the place is where the calculated path comes down.</summary>
    public bool IsPublished { get; init; } = true;

    /// <summary>False where only the district was published: the place drawn is then a stand-in, and its latitude and longitude are not shown as the craft's own.</summary>
    public bool IsPlaceKnown { get; init; } = true;

    /// <summary>What to add after the latitude and longitude where the published place is itself not good to a kilometer: "approximate", "uncertain". Null where it is.</summary>
    public string? PlaceWord { get; init; }

    /// <summary>Whether it came down in the sea, as the Apollo capsules did: the panel then speaks of a splashdown, and not of a landing on the ground.</summary>
    public bool IsAtSea { get; init; }

    /// <summary>With <see cref="PlaceWord"/>: how well the place is known, for the panel, such as "It is known to about 150 km." Null where <see cref="PlaceWord"/> is.</summary>
    public string? PlaceNote { get; init; }

    /// <summary>
    /// For a craft on a small world: its place in the axes that turn with the world, in km from its center, on the measured shape. Latitude and longitude are then only for the text. Null on a
    /// planet or a large moon, where those say it all.
    /// </summary>
    public Vector3d? BodyFixedKm { get; init; }

    /// <summary>How long before the touchdown the way down to a small world begins, if the craft's own path does not begin later: NEAR left its orbit five hours before.</summary>
    private const double SmallWorldDescentDays = 5 / 24.0;

    /// <summary>
    /// From when a craft is coming down on a small world, as a TT Julian date: there is no air to enter. Null on a planet or a large moon, where the height says it.
    /// </summary>
    internal double? ComingDownFromJd(PathTrack track) =>
        BodyFixedKm is null ? null : Math.Max(track.RunAt(LandedFromJd(track)).Start, LandedFromJd(track) - SmallWorldDescentDays);

    /// <summary>Whether a path with this site (null for a craft with none) ends on the ground, where the craft then stays.</summary>
    public static bool IsOnTheGround([NotNullWhen(true)] LandingSite? site) => site is { HasGround: true };

    /// <summary>The place from the body's center, in AU, J2000 ecliptic, on the body's IAU ellipsoid.</summary>
    /// <param name="jdTT">A TT Julian date. The rotation of the body counts it as UTC, so it is turned back to UTC first.</param>
    public Vector3d FromCenterAt(double jdTT) => FromCenterAt(jdTT, 1);

    /// <summary>The same, for a body drawn <paramref name="drawScale"/> times its size: the place stays on its ground.</summary>
    public Vector3d FromCenterAt(double jdTT, double drawScale)
    {
        if (BodyFixedKm is { } km) return AxesAt(jdTT) * km * (drawScale / GlobeGeometry.AuKm);
        var shape = Shape;
        double latitude = LatitudeDeg * Frames.Deg;
        double radiusKm = shape.EquatorialKm * shape.PolarKm /
                          Math.Sqrt(Math.Pow(shape.PolarKm * Math.Cos(latitude), 2) + Math.Pow(shape.EquatorialKm * Math.Sin(latitude), 2));
        var onBody = new GeoPosition(LatitudeDeg, EastLongitudeDeg).ToUnitVector() * radiusKm;
        return AxesAt(jdTT) * onBody * (drawScale / GlobeGeometry.AuKm);
    }

    /// <summary>The axes that turn with the body, as a matrix from them to the J2000 ecliptic, at a TT Julian date. Their third axis is the body's north pole.</summary>
    public Matrix3d AxesAt(double jdTT) => (World?.Spin ?? Shape.Rotation).BodyFixedToEcliptic(TerrestrialTime.ToUtc(jdTT));

    /// <summary>The body's radius at its equator, where its ground is highest, in km.</summary>
    public double GreatestRadiusKm => World is { } world ? ViewLimits.GreatestKm(world) : Shape.EquatorialKm;

    /// <summary>The small world that this is on, or null.</summary>
    internal SmallWorld? World => BodyFixedKm is not null && SmallWorldCatalog.TryGet(BodyId, out var world) ? world : null;

    private GlobeSpec Shape => GlobeCatalog.TryGet(BodyId, out var spec) ? spec : throw new InvalidOperationException($"{BodyId} has no known shape.");

    /// <summary>
    /// A point in the axes that turn with the body, in km: from the body's center, in AU, J2000 ecliptic, at a TT Julian date. A craft's change of
    /// place in these axes is its movement over the ground.
    /// </summary>
    public Vector3d ToBodyFixedKm(Vector3d fromCenterAu, double jdTT) => AxesAt(jdTT).Transpose() * fromCenterAu * GlobeGeometry.AuKm;

    /// <summary>
    /// The first date, as a TT Julian date, from which the craft counts as landed: the end of its path or the published touchdown, whichever is
    /// earlier. The file's end and the published second differ by a millisecond or so, and the clock is often set to exactly the published time.
    /// This is the one rule for <see cref="Spacecraft.IsLanded"/>, <see cref="MissionState.Landed"/> and the position on the ground.
    /// </summary>
    public double LandedFromJd(PathTrack track) => Math.Min(track.EndJd, AstroTime.ToJulianDayTT(TouchdownUtc));
}
