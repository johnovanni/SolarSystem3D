using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Globes;

namespace SolarSystem3D.Core.Missions;

/// <summary>
/// A spacecraft on its path. It is a body, so it can be selected, followed and clicked, but it belongs to <see cref="SolarSystem.Craft"/> or
/// <see cref="SolarSystem.OtherCraft"/> and not to the lists of bodies or the search. It has no orbit and no parent.
/// </summary>
public sealed class Spacecraft : CelestialBody
{
    /// <summary>Half the width of Voyager's 3.7 m dish, in km. Too small ever to be drawn as a ball: the app draws a marker.</summary>
    private const double DishRadiusKm = 0.00185;

    /// <summary>The closest the camera may come to a spacecraft, in km, as there is nothing to see closer up.</summary>
    public const double ClosestViewKm = 2_000;

    /// <summary>The same within <see cref="NearGroundKm"/> of the ground that the craft lands on.</summary>
    public const double ClosestNearGroundKm = 300;

    /// <summary>How near the ground that it lands on a craft must be for that, in km (<see cref="GroundFacts.NearGroundKm"/>). Zero for a craft that does not land.</summary>
    public double NearGroundKm => Landing is { } site ? GroundFacts.For(site).NearGroundKm : 0;

    /// <param name="bodyPositionAt">Where a body is from the Sun, by its Horizons id and TT Julian date.</param>
    /// <param name="landing">Where the path ends on the ground, or null if it does not.</param>
    /// <param name="endUtc">Where a landed craft stops being shown, or one that ends without a landing, such as Cassini in Saturn.</param>
    public Spacecraft(string id, string name, PathTrack track, Func<string, double, Vector3d> bodyPositionAt, LandingSite? landing = null, DateTime? endUtc = null)
        : base(id, name, DishRadiusKm, null, null)
    {
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(bodyPositionAt);
        Track = track;
        BodyPositionAt = bodyPositionAt;
        Landing = landing;
        LongStays = new LongStays(track, bodyPositionAt, landing is null ? PathLines.ShortestAu : PathLines.ShortestToTheGroundAu);
        StruckAt = landing is null ? PlaceStruck(track) : null;
        _endJd = endUtc is { } end ? AstroTime.ToJulianDayTT(end) : double.PositiveInfinity;
    }

    /// <summary>One craft of a mission. Give it to <see cref="SolarSystem.Craft"/> or <see cref="SolarSystem.OtherCraft"/> to have it move.</summary>
    public static Spacecraft For(MissionCraft craft, SolarSystem system)
    {
        ArgumentNullException.ThrowIfNull(craft);
        ArgumentNullException.ThrowIfNull(system);
        return new Spacecraft(craft.NaifId.ToString(CultureInfo.InvariantCulture), craft.Name, PathData.Default.Track(craft.NaifId), system.PositionAt,
            craft.Landing, craft.EndUtc) { Source = craft.Source, AccuracyNote = craft.AccuracyNote, AccuracyOf = craft.AccuracyOf, AccuracyWhere = craft.AccuracyWhere, NameOf = craft.NameOf };
    }

    public override BodyKind Kind => BodyKind.Spacecraft;
    public PathTrack Track { get; }
    public Func<string, double, Vector3d> BodyPositionAt { get; }

    /// <summary>Where the path ends on the ground, or null for a craft that does not land. Without ground (<see cref="LandingSite.HasGround"/>) it just ends there.</summary>
    public LandingSite? Landing { get; }

    /// <summary>Whether the path ends on the ground, where the craft then stays.</summary>
    [MemberNotNullWhen(true, nameof(Landing))]
    public bool Lands => LandingSite.IsOnTheGround(Landing);

    /// <summary>The craft's long stays in orbit, for every line of its whole path (<see cref="MissionLine"/>).</summary>
    internal LongStays LongStays { get; }

    /// <summary>The planet that the craft is on a long stay at (<see cref="MissionPace.LongStays"/>), by its id, at a TT Julian date, or null.</summary>
    public string? LongStayAt(double jdTT) => MissionPace.LongStays(Track).FirstOrDefault(s => s.Start <= jdTT && jdTT <= s.End).CenterId;

    /// <summary>
    /// Works out the craft's long stays in orbit for the line of its whole path on another thread, once: up to a second and more for Cassini's 13 years at Saturn.
    /// Until that has finished the line is drawn without them (<see cref="MissionLine.HasMoreToDraw"/>). If it is never started, the first line that needs them
    /// waits for them. Call it on the thread that draws.
    /// </summary>
    public Task FindStays() => LongStays.Find();

    /// <summary>Where the path comes from, from <see cref="MissionCraft.Source"/>, for the facts.</summary>
    public string Source { get; init; } = "";

    /// <summary>What the mission adds about how far the path can be trusted (<see cref="MissionCraft.AccuracyNote"/>), or null.</summary>
    public string? AccuracyNote { get; init; }

    /// <summary>The craft's own sentences for some labels (<see cref="MissionCraft.AccuracyOf"/>), or null.</summary>
    public IReadOnlyDictionary<PathLabel, string>? AccuracyOf { get; init; }

    /// <summary>The craft's own sentences for a part that the label does not tell apart (<see cref="MissionCraft.AccuracyWhere"/>), or null.</summary>
    public AccuracyWhere? AccuracyWhere { get; init; }

    /// <summary>The craft's own names for some labels (<see cref="MissionCraft.NameOf"/>), or null.</summary>
    public IReadOnlyDictionary<PathLabel, string>? NameOf { get; init; }

    private double _comingDownFromJd = double.NaN;

    /// <summary>
    /// From when the craft is coming down, as a TT Julian date: on a small world <see cref="LandingSite.ComingDownFromJd"/>; elsewhere the last time before the touchdown that it goes below
    /// <see cref="NearGroundKm"/>, on the part of its path that ends there. Worked out once. Only for a craft with a <see cref="Landing"/>.
    /// </summary>
    /// <param name="heightKm">Its height above the body it lands on, at a TT Julian date.</param>
    internal double ComingDownFromJd(Func<double, double> heightKm)
    {
        if (!double.IsNaN(_comingDownFromJd)) return _comingDownFromJd;
        if (Landing!.ComingDownFromJd(Track) is { } small) return _comingDownFromJd = small;
        const double step = 10 / 86400.0;
        double end = Math.Min(Landing.LandedFromJd(Track), Track.EndJd), start = Track.RunAt(end).Start, low = end;
        while (low > start && heightKm(low) < NearGroundKm) low = Math.Max(start, low - step);
        if (low > start)
            for (double high = low + step; high - low > 0.01 / 86400;)
            {
                double middle = (low + high) / 2;
                if (heightKm(middle) < NearGroundKm) high = middle;
                else low = middle;
            }
        return _comingDownFromJd = low;
    }

    private readonly double _endJd;

    /// <summary>The TT Julian date after which a landed craft is no longer shown. Infinite if none was given.</summary>
    internal double EndJd => _endJd;

    /// <summary>
    /// Whether the path covers the date last updated to, before the craft's end, or the craft is on the ground. If not, nothing of the craft is shown, and its
    /// <see cref="CelestialBody.Position"/> is where the path starts or ends, whichever is nearer in time, so that a view centered on it keeps
    /// still, beside the planet or moon that the path ended at. In a gap of the path, where the craft is in orbit and the orbit is not drawn, it is the center of
    /// the body being orbited.
    /// </summary>
    public bool HasPosition { get; private set; }

    /// <summary>Whether the date last updated to is after the touchdown, and the craft is still shown at its landing place.</summary>
    public bool IsLanded { get; private set; }

    /// <summary>
    /// Where the craft struck the ground at the end of its path, or null: for one that lands or flies on, and for one that ended above the ground or in a planet without any (Cassini in Saturn).
    /// Its mark stays there, and turns with the ground. The place is by the path.
    /// </summary>
    public LandingSite? StruckAt { get; }

    /// <summary>Whether the date last updated to is after the craft struck the ground (<see cref="StruckAt"/>).</summary>
    public bool IsWhereItStruck { get; private set; }

    /// <summary>How much higher than the body's greatest radius, as a part of it, a path may end and still have struck the ground: the real ground is not the app's smooth ball.</summary>
    private const double StruckWithin = 0.005;

    private static LandingSite? PlaceStruck(PathTrack track)
    {
        double end = track.EndJd;
        string body = track.CenterIdAt(end);
        if (body is PathLines.SunId or "599" or "699" or "799" or "899" || !GlobeCatalog.TryGet(body, out var globe)) return null;
        var km = track.RelativeAt(end) * GlobeGeometry.AuKm;
        if (km.Length > globe.EquatorialKm * (1 + StruckWithin)) return null;
        var utc = TerrestrialTime.ToUtc(end);
        var place = (globe.Rotation.BodyFixedToEcliptic(utc).Transpose() * km).Normalized();
        return new(body, Math.Asin(place.Z) / Frames.Deg, Math.Atan2(place.Y, place.X) / Frames.Deg, utc, "");
    }

    public override void UpdatePosition(double jdTT)
    {
        IsLanded = IsLandedAt(jdTT);
        IsWhereItStruck = StruckAt is not null && jdTT > Track.EndJd;
        // A craft that ends without a landing, as Cassini did in Saturn, is gone from its end on, though its path reaches it.
        HasPosition = IsLanded || (Track.Covers(jdTT) && (Lands || jdTT < _endJd));
        base.UpdatePosition(jdTT);
        ShowAsInTheLapse(jdTT);
    }

    /// <summary>
    /// Where the marker shows, while it or the world that it is at is held by the time lapse or catches up after it (<see cref="TimeLapse"/>). Only <see cref="CelestialBody.Position"/> follows
    /// it: <see cref="CelestialBody.PositionAt"/>, which the facts use, is always the true place.
    /// </summary>
    public TimeLapse Lapse { get; } = new();

    private void ShowAsInTheLapse(double jdTT)
    {
        if (!HasPosition) return;
        double world = Lapse.WorldJd(jdTT), craft = IsLanded ? jdTT : Lapse.CraftJd(jdTT);
        if (Landing is { BodyFixedKm: not null } site && (IsLanded || jdTT >= site.ComingDownFromJd(Track)))
        {
            // Over the ground, as the world is shown turned.
            if (world != jdTT) Position = BodyPositionAt(site.BodyId, jdTT) + site.AxesAt(world) * (site.AxesAt(jdTT).Transpose() * (Position - BodyPositionAt(site.BodyId, jdTT)));
        }
        else if (Lapse.BesideThePath is { } beside) Position = BodyPositionAt(Track.CenterIdAt(jdTT), jdTT) + beside;
        else if (craft != jdTT) Position = BodyPositionAt(Track.CenterIdAt(jdTT), jdTT) + Track.RelativeAt(craft);
    }

    /// <summary>
    /// Whether the craft is on the ground at a TT Julian date: from the touchdown (<see cref="LandingSite.LandedFromJd"/>, the one rule for it) to
    /// the end of the mission.
    /// </summary>
    public bool IsLandedAt(double jdTT) => Lands && jdTT >= Landing.LandedFromJd(Track) && jdTT <= _endJd;

    /// <summary>
    /// Position from the Sun. Outside the path's dates, where the path starts or ends; in a gap, the center of the body orbited. After a landing
    /// it is the landing place, which turns with its planet or moon, and after the end of the mission it is where the craft was then. After a path that ended
    /// at a planet or moon without a landing (in Jupiter, or an ascent stage that struck the Moon) it stays beside that body, where it was at the end, so that a view
    /// centered on it still has the body in it.
    /// </summary>
    public override Vector3d RelativePositionAt(double jdTT)
    {
        if (Lands && jdTT >= Landing.LandedFromJd(Track))
        {
            double jd = Math.Min(jdTT, _endJd);
            return BodyPositionAt(Landing.BodyId, jd) + Landing.FromCenterAt(jd);
        }
        if (Track.IsInGap(jdTT)) return BodyPositionAt(Track.GapCenterIdAt(jdTT), jdTT);
        if (jdTT > Track.EndJd && Track.CenterIdAt(Track.EndJd) is var last && last != PathLines.SunId) return BodyPositionAt(last, jdTT) + Track.RelativeAt(Track.EndJd);
        double date = Track.Covers(jdTT) ? jdTT : jdTT < Track.StartJd ? Track.StartJd : Track.EndJd;
        return Track.HeliocentricAt(date, id => BodyPositionAt(id, date));
    }
}
