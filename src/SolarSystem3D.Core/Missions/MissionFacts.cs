using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;

namespace SolarSystem3D.Core.Missions;

/// <summary>Which facts there are to show: they differ, as a craft in flight, coming down, in a gap of the path, or on the ground has different ones.</summary>
public enum MissionFactsKind
{
    /// <summary>The path covers the date and the craft is not coming down to a landing place: the facts of a craft in space.</summary>
    Flying,
    /// <summary>
    /// The craft is lower above the body it will land on than <see cref="GroundFacts.NearGroundKm"/> (Mars 1,000 km, Titan 1,500 km), and has not
    /// touched down: height and speed over the ground. So too Galileo's probe, sinking into Jupiter, which has no ground: how far above or below the cloud tops.
    /// </summary>
    Descending,
    /// <summary>The path has a gap, where the craft is in orbit and the orbit is not drawn: the facts of the planet it orbits.</summary>
    InOrbit,
    /// <summary>The craft has landed, and is at its landing place until the mission ends.</summary>
    OnTheGround,
}

/// <summary>A body near the spacecraft.</summary>
/// <param name="HeightKm">How far the craft is above its surface (<see cref="SurfaceHeight"/>).</param>
/// <param name="Speed">Of the craft relative to it, km/s.</param>
public sealed record NearBody(CelestialBody Body, double HeightKm, double Speed);

/// <summary>
/// What the app says about a spacecraft at a date. All of it is worked out for that date from the path and the bodies' orbits, so it does not
/// matter whether the bodies have been moved to it yet.
/// </summary>
/// <param name="Nearest">
/// The nearest of the eight planets and the five recognized dwarf planets: Ceres, Pluto, Haumea, Makemake and Eris. The candidates do not count, as
/// the app has only some of them. Beyond the planets it is a dwarf planet for decades: for Voyager 1, Haumea in 2026. Coming down and on the ground
/// it is the body landed on, which may be a moon (Titan); in a gap of the path, the planet orbited.
/// </param>
/// <param name="Moon">
/// The nearest of its moons that are exactly where JPL has them on this date: our Moon, or the main moons during a flyby. Null if there are none.
/// A planet and a moon are given side by side because a moon is often the nearer one while the craft passes the planet, as Io was at Jupiter.
/// </param>
/// <param name="SunKm">From the center of the Sun.</param>
/// <param name="EarthKm">From the center of Earth.</param>
/// <param name="SunSpeed">Relative to the Sun, km/s.</param>
public sealed record MissionFacts(NearBody Nearest, NearBody? Moon, double SunKm, double EarthKm, double SunSpeed, PathLabel Label)
{
    private const double AuKm = 149_597_870.7, LightKmPerSecond = 299_792.458;
    private const string EarthId = "399", JupiterId = "599";

    /// <summary>
    /// Which rows there are. For <see cref="MissionFactsKind.InOrbit"/> the nearest body is the planet orbited and for <see cref="MissionFactsKind.OnTheGround"/>
    /// the body landed on, with no height or speed.
    /// </summary>
    public MissionFactsKind Kind { get; init; } = MissionFactsKind.Flying;

    /// <summary>Where the path comes from, from <see cref="Mission.Source"/>.</summary>
    public string Source { get; init; } = "";

    /// <summary>What the mission adds to the sentence on accuracy, from <see cref="Mission.AccuracyNote"/>, or null.</summary>
    public string? AccuracyNote { get; init; }

    /// <summary>The craft's own names for some labels, from <see cref="MissionCraft.NameOf"/>, or null.</summary>
    public IReadOnlyDictionary<PathLabel, string>? NameOf { get; init; }

    /// <summary>What a body is called in a sentence: its name, but "comet 67P" for 67P/Churyumov-Gerasimenko, which is too long for a line of the facts, and "the Moon" for ours.</summary>
    /// <param name="first">As the first word.</param>
    public static string Called(CelestialBody body, bool first = false)
    {
        ArgumentNullException.ThrowIfNull(body);
        if (body.Id == MoonId) return first ? "The Moon" : "the Moon";
        if (body is not Comet || !SmallWorlds.SmallWorldCatalog.TryGet(body.Id, out var world)) return body.Name;
        return first ? world.Name : TimeLapse.InText(world);
    }

    /// <summary>The label as the user reads it.</summary>
    private string LabelText => NameOf?.GetValueOrDefault(Label) ?? Label.Text();

    /// <summary>The craft's own sentences on accuracy for some labels, from <see cref="MissionCraft.AccuracyOf"/>, or null.</summary>
    public IReadOnlyDictionary<PathLabel, string>? AccuracyOf { get; init; }

    /// <summary>
    /// The nearest of the asteroids that a craft passes (<see cref="MissionSmallBodies"/>), if it is within <see cref="AsteroidKm"/> and where JPL has it on this
    /// date. Null otherwise.
    /// </summary>
    public NearBody? Asteroid { get; init; }

    /// <summary>Where the craft is coming down or has landed. Null in flight.</summary>
    public LandingSite? Site { get; init; }

    /// <summary>For a descent: how far the craft is from its landing place in a straight line, km.</summary>
    public double SiteKm { get; init; }

    /// <summary>For a descent: speed over the ground, with the turning of the planet taken off, km/s.</summary>
    public double GroundSpeed { get; init; }

    /// <summary>On the ground: the local time at the landing place, in hours from 0 to 24 (<see cref="GroundFacts.LocalHours"/>).</summary>
    public double LocalHours { get; init; }

    /// <summary>The moment the facts are about.</summary>
    public DateTime Utc { get; init; }

    /// <summary>Our own Moon.</summary>
    public const string MoonId = "301";

    /// <summary>From here in, a distance says what it is measured to: the surface or the center.</summary>
    private const double CloseKm = 10_000_000;

    /// <summary>
    /// Pluto's four small moons, under 40 km across here. They are where JPL has them too, but only Charon is named as a main moon: Nix is nearer for a
    /// while during the flyby, and the rows would go over to it and back.
    /// </summary>
    private static readonly HashSet<string> TinyMoons = ["902", "903", "904", "905"];

    /// <summary>An asteroid is named from here in: farther off it is only a dot.</summary>
    private const double AsteroidKm = 1_000_000;

    /// <summary>
    /// A moon is named while its planet is nearer than this, 3 AU. From farther off it tells nothing, and it would come and go with another craft's passes: Saturn
    /// is the nearest planet to Pioneer 10 while Cassini is there. The Voyagers name one from up to 2.75 AU.
    /// </summary>
    private const double MoonKm = 3 * AuKm;

    /// <summary>For a path that falls freely from one position, forward or back in time: all of Tianwen-1's calculated parts above the atmosphere, and Pathfinder's 49 seconds.</summary>
    private const string Coasting = "Worked out from one position and gravity, not tracked.";

    /// <summary>Half the time step for speeds: short enough for the tightest flyby, long enough for the precision of a Julian date (0.04 ms).</summary>
    private const double HalfStepDays = 30 / 86400.0;

    /// <summary>Half the time step for speeds over the ground: a second, as a descent changes speed in seconds.</summary>
    private const double GroundHalfStepDays = 1 / 86400.0;

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>
    /// The facts at a date: those of a craft in flight, coming down, in orbit where the path has a gap, or on the ground. Null before the path
    /// starts and after it ends (for a lander, after the end of the mission).
    /// </summary>
    public static MissionFacts? At(Spacecraft craft, SolarSystem system, DateTime utc)
    {
        ArgumentNullException.ThrowIfNull(craft);
        ArgumentNullException.ThrowIfNull(system);
        double jd = AstroTime.ToJulianDayTT(utc);

        // On the ground from the touchdown (the one rule, shared with the state and the position), in orbit in a gap, and otherwise in flight.
        if (craft.Landing is { } site && craft.IsLandedAt(jd)) return OnTheGround(craft, system, site, utc, jd);
        if (craft.Track.IsInGap(jd)) return InOrbit(craft, system, utc, jd);
        if (!craft.Track.Covers(jd)) return null;

        var position = craft.PositionAt(jd);
        NearBody? NearestOf(IEnumerable<CelestialBody> bodies)
        {
            var near = bodies.Select(b => (Body: b, Km: SurfaceHeight.Km(b, position, utc))).OrderBy(b => b.Km).FirstOrDefault();
            return near.Body is null ? null : new NearBody(near.Body, near.Km, SpeedRelativeTo(craft, near.Body, utc));
        }

        var nearest = NearestOf(system.MajorBodies.Where(b => b is Planet or DwarfPlanet { IsIauRecognized: true }))!;
        var facts = new MissionFacts(nearest, nearest.HeightKm < MoonKm ? NearestOf(nearest.Body.Satellites.Where(m => !TinyMoons.Contains(m.Id) && IsWhereJplHasIt(m, jd))) : null,
            position.Length * AuKm, (position - system.PositionAt(EarthId, jd)).Length * AuKm, SpeedRelativeTo(craft, system.Sun, utc), craft.Track.LabelAt(jd))
        {
            // A note about the ground of a small world waits until the craft comes down on it.
            Source = craft.Source, AccuracyNote = craft.Landing is { BodyFixedKm: not null } ? null : craft.AccuracyNote, AccuracyOf = craft.AccuracyOf, NameOf = craft.NameOf, Utc = utc,
            Asteroid = NearestOf(system.PassedSmallBodies.Where(a => a.Orbit is FlybyMoonOrbit orbit && orbit.IsPreciseAt(jd))) is { HeightKm: < AsteroidKm } asteroid ? asteroid : null,
        };
        // Coming down when low above the body it lands on, a planet or a moon, and only if the unbroken run of the path that holds the date ends at the
        // touchdown: Tianwen-1 is just as near Mars, and low, in the minutes before its gap, three months before it lands. And only when it is low for the
        // last time: Chang'e 3 dips to 15 km on every turn for four days, and Chang'e 5 is low over Earth at its launch too. The body landed on takes the
        // place of the nearest planet; for a moon, its planet is its parent.
        if (craft.Landing is { } landing && system.Body(landing.BodyId) is var body && craft.Track.RunAt(jd).End >= landing.LandedFromJd(craft.Track)
            && jd >= craft.ComingDownFromJd(at => SurfaceHeight.Km(body, craft.PositionAt(at), utc.AddDays(at - jd))))
        {
            double siteKm = (position - (craft.BodyPositionAt(landing.BodyId, jd) + landing.FromCenterAt(jd))).Length * AuKm;
            return facts with
            {
                // Coming down on our Moon, the Moon is the body landed on, and is not named again as Earth's moon.
                Kind = MissionFactsKind.Descending, Nearest = body == nearest.Body ? nearest : NearestOf([body])!, Moon = facts.Moon?.Body == body ? null : facts.Moon, Site = landing, SiteKm = siteKm,
                GroundSpeed = SpeedOverTheGround(craft, landing, utc), AccuracyNote = craft.AccuracyNote,
            };
        }
        return facts;
    }

    /// <summary>
    /// The nearest body of all: <see cref="Nearest"/>, or <see cref="Moon"/> where that is nearer, as Titan is during a close pass, or <see cref="Asteroid"/>, as
    /// Gaspra is.
    /// </summary>
    public NearBody NearestBody => new[] { Nearest, Moon, Asteroid }.OfType<NearBody>().MinBy(b => b.HeightKm)!;

    private static MissionFacts OnTheGround(Spacecraft craft, SolarSystem system, LandingSite site, DateTime utc, double jd)
    {
        var ground = system.Body(site.BodyId);
        var position = craft.PositionAt(jd);
        return new MissionFacts(new NearBody(ground, 0, 0), null, position.Length * AuKm, (position - system.PositionAt(EarthId, jd)).Length * AuKm, 0,
            craft.Track.LabelAt(Math.Min(jd, craft.Track.EndJd)))
        {
            Kind = MissionFactsKind.OnTheGround, Source = craft.Source, AccuracyNote = craft.AccuracyNote, Site = site, Utc = utc,
            LocalHours = GroundFacts.For(site).LocalHours(site, ground.PositionAt(jd), jd),
        };
    }

    /// <summary>In a gap the craft has no place of its own, and its position is the center of the planet it orbits, so the distances are that planet's.</summary>
    private static MissionFacts InOrbit(Spacecraft craft, SolarSystem system, DateTime utc, double jd)
    {
        var planet = system.MajorBody(craft.Track.GapCenterIdAt(jd));
        var position = craft.PositionAt(jd);
        var before = craft.Track.Stretches.Last(t => t.End <= jd);
        return new MissionFacts(new NearBody(planet, 0, 0), null, position.Length * AuKm, (position - system.PositionAt(EarthId, jd)).Length * AuKm, 0, before.Label)
        {
            Kind = MissionFactsKind.InOrbit, Source = craft.Source, Utc = utc,
        };
    }

    /// <summary>
    /// The time of day at a place on Mars, in hours from 0 to 24: local MEAN solar time, in which the Sun is overhead at noon on average, and a
    /// Mars day is divided into 24 equal hours. It is what NASA's landing pages give (Curiosity 15:03, Perseverance 15:53, Ingenuity's first flight
    /// 12:33; tests check all three), so it is chosen over true solar time, which the Sun itself shows and which differs from it by up to about
    /// 50 minutes in the course of a Mars year (the equation of time). It counts from the mean Sun at the prime meridian, as in Allison and McEwen's
    /// (2000) formula for the Mars Sol Date, which is the one the Mars24 clock uses, and is later by an hour for every 15 degrees east.
    /// </summary>
    /// <param name="eastLongitudeDeg">East of the prime meridian.</param>
    /// <param name="jdTT">A TT Julian date.</param>
    public static double LocalMeanSolarHours(double eastLongitudeDeg, double jdTT)
    {
        double marsSolDate = (jdTT - 2451549.5) / 1.0274912517 + 44796.0 - 0.0009626;
        double coordinated = (marsSolDate - Math.Floor(marsSolDate)) * 24; // at the prime meridian
        double hours = (coordinated + eastLongitudeDeg / 15) % 24;
        return hours < 0 ? hours + 24 : hours;
    }

    /// <summary>
    /// How fast a descending craft moves relative to the ground, km/s: the change over two seconds around the date of its place in axes that turn
    /// with the planet, so that the turning of the planet is taken off. The two seconds stop at the ends of the unbroken run of the path that holds
    /// the date, and at the touchdown.
    /// </summary>
    public static double SpeedOverTheGround(Spacecraft craft, LandingSite site, DateTime utc)
    {
        ArgumentNullException.ThrowIfNull(craft);
        ArgumentNullException.ThrowIfNull(site);
        double jd = AstroTime.ToJulianDayTT(utc);
        var (runStart, runEnd) = craft.Track.Covers(jd) ? craft.Track.RunAt(jd) : (craft.Track.StartJd, craft.Track.EndJd);
        runEnd = Math.Min(runEnd, site.LandedFromJd(craft.Track));
        double from = Math.Max(runStart, jd - GroundHalfStepDays), to = Math.Min(runEnd, jd + GroundHalfStepDays);
        if (!(to > from)) return 0;
        Vector3d Fixed(double at) => site.ToBodyFixedKm(craft.PositionAt(at) - craft.BodyPositionAt(site.BodyId, at), at);
        return (Fixed(to) - Fixed(from)).Length / ((to - from) * 86400);
    }

    private static bool IsWhereJplHasIt(CelestialBody moon, double jd) =>
        moon.Id == MoonId || (int.TryParse(moon.Id, Inv, out int id) && PathData.Default.Contains(id) && PathData.Default.Track(id).Covers(jd));

    /// <summary>
    /// How fast the craft moves relative to a body, km/s: the change of place along both paths over a minute around the date. The minute stops at
    /// the ends of the unbroken run of the path that holds the date (a gap for orbit, or the touchdown), as the craft is elsewhere beyond them.
    /// </summary>
    public static double SpeedRelativeTo(Spacecraft craft, CelestialBody body, DateTime utc)
    {
        ArgumentNullException.ThrowIfNull(craft);
        ArgumentNullException.ThrowIfNull(body);
        double jd = AstroTime.ToJulianDayTT(utc);
        var (runStart, runEnd) = craft.Track.Covers(jd) ? craft.Track.RunAt(jd) : (craft.Track.StartJd, craft.Track.EndJd);
        if (craft.Landing is { } site) runEnd = Math.Min(runEnd, site.LandedFromJd(craft.Track));
        double from = Math.Max(runStart, jd - HalfStepDays), to = Math.Min(runEnd, jd + HalfStepDays);
        Vector3d Offset(double at) => craft.PositionAt(at) - body.PositionAt(at);
        return (Offset(to) - Offset(from)).Length * AuKm / ((to - from) * 86400);
    }

    // ------------------------------------------------------------------ the text

    /// <summary>The facts as the user reads them, in order.</summary>
    public IReadOnlyList<(string Label, string Value)> Rows => Kind switch
    {
        MissionFactsKind.Descending => DescentRows(),
        MissionFactsKind.InOrbit => OrbitRows(),
        MissionFactsKind.OnTheGround => GroundRows(),
        _ => FlyingRows(),
    };

    private List<(string, string)> FlyingRows()
    {
        var rows = new List<(string, string)>();
        // Never "nearest body", nor "nearest asteroid": another asteroid, a comet or a small moon may be nearer.
        if (Nearest.Body is DwarfPlanet) rows.Add(("Nearest planet or dwarf planet", $"{Called(Nearest.Body)}, a dwarf planet"));
        else rows.Add(("Nearest planet", Nearest.Body.Name));
        // Not "Distance to Earth", beside "Distance from Earth", which is from its center.
        rows.Add((Nearest.Body.Id == EarthId ? "Height above Earth" : $"Distance to {Called(Nearest.Body)}", Height(Nearest)));
        if (Moon is not null)
        {
            rows.Add(("Nearest main moon", Moon.Body.Id == MoonId ? "The Moon" : Moon.Body.Name)); // the planet also has small ones
            rows.Add(($"Distance to {(Moon.Body.Id == MoonId ? "the Moon" : Moon.Body.Name)}", Height(Moon)));
        }
        if (Asteroid is not null)
        {
            rows.Add((Asteroid.Body is Comet ? "Comet nearby" : "Asteroid nearby", Called(Asteroid.Body, true)));
            rows.Add(($"Distance to {Called(Asteroid.Body)}", IsAtASmallWorld ? Low(Asteroid.HeightKm) + " above the surface" : Height(Asteroid)));
        }
        rows.Add(("Distance from the Sun", Distance(SunKm)));
        rows.Add(("Distance from Earth", EarthKm < CloseKm ? Near(EarthKm, false) + " from its center" : Distance(EarthKm)));
        rows.Add(("Light time from Earth", LightTime(EarthKm / LightKmPerSecond)));
        rows.Add(("Speed relative to the Sun", Speed(SunSpeed)));
        rows.Add(($"Speed relative to {Called(Nearest.Body)}", Speed(Nearest.Speed)));
        if (Moon is not null) rows.Add(($"Speed relative to {(Moon.Body.Id == MoonId ? "the Moon" : Moon.Body.Name)}", Speed(Moon.Speed)));
        if (Asteroid is not null) rows.Add(($"Speed relative to {Called(Asteroid.Body)}", IsAtASmallWorld ? SlowSpeed(Asteroid.Speed) : Speed(Asteroid.Speed)));
        rows.Add(("Path", LabelText));
        rows.Add(("Accuracy", AccuracyText()));
        rows.Add(("Source", Source));
        return rows;
    }

    /// <summary>
    /// The body landed on, and for a moon its planet. Height above the landing place, which is on the body's smooth shape (the app's Mars), so it is
    /// the height above that shape; and the speed over the ground, the body's turning taken off. Not the speed relative to the body, of which most is
    /// its turning near the end. On the Moon the row says what it counts from: the landing places there are up to 6 km below that ball, and published heights count from the ground.
    /// </summary>
    private List<(string, string)> DescentRows() => Site is { HasGround: false } ? FallRows() : WithoutEarth(
    [
        Nearest.Body is NaturalSatellite { Parent: { } planet } ? ("Nearest moon", $"{Called(Nearest.Body)}, a moon of {planet.Name}")
            : Nearest.Body is Bodies.Asteroid or Comet ? ("Coming down on", Called(Nearest.Body, true)) : ("Nearest planet", Nearest.Body.Name),
        (Nearest.Body is Bodies.Asteroid or Comet ? "Height above the ground" : Nearest.Body.Id == MoonId ? "Height above the Moon's average surface" : Site is { IsAtSea: true } ? "Height above the sea" : "Height above the landing place", Low(Nearest.HeightKm)),
        ($"Distance to the {LandingPlace}", Low(SiteKm)),
        ("Speed over the ground", GroundSpeedText(GroundSpeed)),
        ("Distance from Earth", Distance(EarthKm)),
        ("Light time from Earth", LightTime(EarthKm / LightKmPerSecond)),
        ("Path", LabelText),
        ("Accuracy", AccuracyText()),
        ("Source", Source),
    ]);

    private string LandingPlace => Site is { IsAtSea: true } ? "splashdown place" : "landing place";

    /// <summary>The same for a planet with no ground: there is no landing place, and its height goes on below the cloud tops.</summary>
    private List<(string, string)> FallRows() =>
    [
        ("Nearest planet", Nearest.Body.Name),
        ("Height", string.Create(Inv, $"{Math.Abs(Nearest.HeightKm):N0} km {(Nearest.HeightKm < 0 ? "below" : "above")} the cloud tops (the 1-bar level)")),
        ("Speed over the turning planet", GroundSpeedText(GroundSpeed)),
        ("Distance from Earth", Distance(EarthKm)),
        ("Light time from Earth", LightTime(EarthKm / LightKmPerSecond)),
        ("Path", LabelText),
        ("Accuracy", AccuracyText()),
        ("Source", Source),
    ];

    private List<(string, string)> OrbitRows() =>
    [
        ("Where", $"In orbit around {Called(Nearest.Body)} (orbit not drawn)"),
        ("Distance from the Sun", Distance(SunKm)),
        ("Distance from Earth", Distance(EarthKm)),
        ("Light time from Earth", LightTime(EarthKm / LightKmPerSecond)),
        ("Accuracy", $"The orbit is not drawn, so these are the exact distances of {Called(Nearest.Body)} itself, which the craft stays near."),
        ("Source", Source),
    ];

    /// <summary>
    /// No speed, height or nearest planet: the craft is at one place, which turns with the body it is on. On a moon, first the moon and its planet
    /// ("Landed on Titan, a moon of Saturn"). Where a day is not near an Earth day, the label of the local time says how long it is.
    /// </summary>
    private List<(string, string)> GroundRows()
    {
        var site = Site!;
        var ground = GroundFacts.For(site);
        int minutes = (int)Math.Floor(LocalHours * 60);
        string accuracy = site.PlaceNote is { } note ? $"The marker is at the published {LandingPlace}, and it turns with {Called(Nearest.Body)}. {note}"
            : ground.IsSmallWorld || !site.IsPublished ? "It turns with " + Called(Nearest.Body) + "."
            : $"The marker is within 1 km of the published {LandingPlace}, and it turns with " + Called(Nearest.Body) + ".";
        string Degrees(double deg) => deg.ToString("F" + site.ShownDecimals.ToString(Inv), Inv) + "°";
        var rows = new List<(string, string)>();
        if (Nearest.Body is NaturalSatellite { Parent: { } planet }) rows.Add(("Where", $"Landed on {Called(Nearest.Body)}, a moon of {planet.Name}"));
        if (ground.IsSmallWorld) rows.Add(("Where", $"On {Called(Nearest.Body)}"));
        rows.AddRange(
        [
            (site.IsAtSea ? "Splashdown place" : "Landing place", !site.IsPlaceKnown ? $"{site.Place} (the exact place was not published)" : $"{site.Place}, {Degrees(Math.Abs(site.LatitudeDeg))} {(site.LatitudeDeg < 0 ? "S" : "N")}, {Degrees(Math.Abs(site.EastLongitudeDeg))} {(site.EastLongitudeDeg < 0 ? "W" : "E")}{(site.PlaceWord is { } word ? $" ({word})" : "")}"),
            (site.IsAtSea ? "Splashed down" : "On the surface since", string.Create(Inv, $"{site.TouchdownUtc:MMMM d, yyyy}, {site.TouchdownUtc:HH:mm} UTC")),
            (ground.LocalTimeLabel, string.Create(Inv, $"{minutes / 60 % 24:00}:{minutes % 60:00}, {ground.LocalTimeWords}")),
            ("Distance from Earth", Distance(EarthKm)),
            ("Light time from Earth", LightTime(EarthKm / LightKmPerSecond)),
            ("Accuracy", AccuracyNote is null ? accuracy : accuracy + " " + AccuracyNote),
            ("Source", Source),
        ]);
        return WithoutEarth(rows);
    }

    /// <summary>On Earth, or coming down on it, how far Earth is and how long its light takes say nothing.</summary>
    private List<(string Label, string Value)> WithoutEarth(List<(string Label, string Value)> rows) =>
        Nearest.Body.Id == EarthId ? rows.Where(r => r.Label is not ("Distance from Earth" or "Light time from Earth")).ToList() : rows;

    /// <summary>
    /// The sentence for the label, the craft's own if it has one, with the mission's note after it. A path predicted from a Chinese radioed position is
    /// not one predicted from the Voyagers' last tracking in 1992, which is what the label's own sentence says.
    /// </summary>
    private string AccuracyText()
    {
        if (AccuracyOf?.GetValueOrDefault(Label) is { } own) return AccuracyNote is null ? own : own + " " + AccuracyNote;
        if (Kind == MissionFactsKind.Descending && Label == PathLabel.Calculated) return CalculatedDescentText();
        if (Label == PathLabel.Calculated && Source != MissionCatalog.TianwenSource) return CalculatedStart;
        string sentence = IsTrackingInferred ? PathLabels.InferredTracking
            : Kind == MissionFactsKind.Descending && Label == PathLabel.Tracked && Site is { BodyFixedKm: null } ? $"Radio tracking as far as {Called(Nearest.Body)}, then a descent worked out from the craft's own sensors."
            : Label == PathLabel.Predicted && Source != MissionCatalog.VoyagerSource ? "Predicted from the last positions that the probe radioed. No official path from China was found."
            : Label == PathLabel.Calculated && Source == MissionCatalog.TianwenSource ? Coasting
            : Label.Accuracy();
        return AccuracyNote is null ? sentence : sentence + " " + AccuracyNote;
    }

    /// <summary>
    /// For Pathfinder's first two months, the only calculated part of a flight between the planets beside Tianwen-1's (MARS-CREDITS.md). It stands without the
    /// mission's note, which would say the same again.
    /// </summary>
    private const string CalculatedStart =
        "Worked out from the known dates and the Sun's gravity, not tracked. Earth's pull is left out, so the speed near Earth is much too low. " +
        "On other missions this method was up to 130,000 km off.";

    /// <summary>
    /// For the calculated parts of a descent, which two craft have: above the atmosphere both coast, and below it each path is made in its own way
    /// (MARS-CREDITS.md). It stands without the mission's note, which would say the same again. Any other calculated descent gets the label's own sentence.
    /// </summary>
    private string CalculatedDescentText() =>
        Nearest.HeightKm > GroundFacts.For(Site!).AtmosphereTopKm ? Coasting
        : Site == LandingSites.Tianwen1 ? "Height and speed are read from China's published flight data; the positions are worked out from them, not tracked."
        : Site == LandingSites.Pathfinder ? "A straight line to the landing place from where its sensors' record ends, slowing down as under a parachute; not measured."
        : Label.Accuracy();

    /// <summary>The two flybys of Jupiter are tracked by inference only (CREDITS.md). Every tracked part near Jupiter is one of them, and only the Voyagers went.</summary>
    private bool IsTrackingInferred => Label == PathLabel.Tracked && Nearest.Body.Id == JupiterId && Source == MissionCatalog.VoyagerSource;

    private string Height(NearBody near)
    {
        if (near.HeightKm >= CloseKm) return Distance(near.HeightKm);
        bool clouds = near.Body.Id is "599" or "699" or "799" or "899";
        return Near(near.HeightKm, clouds) + (clouds ? " above the cloud tops" : " above the surface");
    }

    /// <summary>
    /// A distance under <see cref="CloseKm"/>. On a path that is not tracked its error can be thousands of km, so two figures are enough. Cloud tops
    /// are not sharp, so a height above them has three. Farther off, <see cref="Distance"/> shows nothing as fine as the error.
    /// </summary>
    private string Near(double km, bool clouds) => Label != PathLabel.Tracked ? "About " + Distance(Rounded(km, 2)) : clouds ? "About " + Distance(Rounded(km, 3)) : Distance(km);

    private static double Rounded(double km, int figures)
    {
        if (!(km >= 1)) return 0;
        double unit = Math.Pow(10, Math.Floor(Math.Log10(km)) + 1 - figures);
        return unit <= 1 ? Math.Round(km) : Math.Round(km / unit) * unit;
    }

    private static string Speed(double kmPerSecond) => string.Create(Inv, $"{kmPerSecond:F1} km/s");

    /// <summary>The craft is within 1,000 km of the asteroid or comet, as no craft was that only passed one at a distance: the distance then has decimals, and the speed is in meters a second.</summary>
    private bool IsAtASmallWorld => Asteroid is { HeightKm: < 1000 };

    /// <summary>In meters a second where it is slow: an orbit around a small world is at a walking pace.</summary>
    private static string SlowSpeed(double kmPerSecond) =>
        kmPerSecond >= 1 ? Speed(kmPerSecond) : string.Create(Inv, $"{kmPerSecond * 1000:0.##} m/s");

    private string GroundSpeedText(double kmPerSecond) =>
        Nearest.Body is Bodies.Asteroid or Comet ? SlowSpeed(kmPerSecond) : kmPerSecond >= 1 ? Speed(kmPerSecond) : string.Create(Inv, $"{kmPerSecond * 1000:N0} m/s");

    /// <summary>
    /// A height or distance near the ground, in meters under 1 km and otherwise in km. Where the path is not tracked its error can be kilometers, so
    /// two figures are all there is, and it says "About". In a descent the path is good to about 1 km, so from 100 km up it has three figures: "About 125 km"
    /// beside a message that says 125 km, and "About 3,220 km".
    /// </summary>
    private string Low(double km)
    {
        double value = km < 1 ? Math.Max(0, km) * 1000 : km;
        string unit = km < 1 ? "m" : "km";
        bool exact = Label == PathLabel.Tracked;
        if (!exact && value >= 1)
        {
            double step = Math.Pow(10, Math.Floor(Math.Log10(value)) - 1);
            if (Kind == MissionFactsKind.Descending && unit == "km" && value >= 100) step = Math.Pow(10, Math.Floor(Math.Log10(value)) - 2);
            value = Math.Round(value / step, MidpointRounding.AwayFromZero) * step;
        }
        // Two figures are all a calculated path allows, so no decimal where the second figure is before the point: "About 45 km", not "45.0".
        string text = exact ? (value < 100 && unit == "km" ? string.Create(Inv, $"{value:F1} {unit}") : string.Create(Inv, $"{value:N0} {unit}"))
            : value < 10 ? string.Create(Inv, $"{value:0.#} {unit}") : string.Create(Inv, $"{value:N0} {unit}");
        return exact ? text : "About " + text;
    }

    /// <summary>In km when close, and otherwise in million or billion km, as the messages have it, with AU (kept on one line).</summary>
    public static string Distance(double km) => km switch
    {
        < CloseKm => string.Create(Inv, $"{km:N0} km"),
        < 1e9 => string.Create(Inv, $"{km / 1e6:F1} million km ({km / AuKm:F2}\u00A0AU)"),
        _ => string.Create(Inv, $"{km / 1e9:F2} billion km ({km / AuKm:F2}\u00A0AU)"),
    };

    public static string LightTime(double seconds)
    {
        if (seconds < 1) return "Less than 1 second";
        if (seconds < 59.5) return Count(Math.Round(seconds), "second");
        if (seconds < 3597) return string.Create(Inv, $"{seconds / 60:F1} minutes");
        double minutes = Math.Round(seconds / 60);
        return $"{Count(Math.Floor(minutes / 60), "hour")} {Count(minutes % 60, "minute")}";
    }

    private static string Count(double n, string what) => string.Create(Inv, $"{n:F0} {what}{(n == 1 ? "" : "s")}");
}
