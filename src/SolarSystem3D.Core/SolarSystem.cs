using System.Text.RegularExpressions;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.Core;

/// <summary>
/// The collection of all simulated bodies. <see cref="Update"/> recomputes every position for a given
/// instant, updating parents before their satellites.
/// </summary>
public sealed partial class SolarSystem
{
    private readonly List<CelestialBody> _majorBodies = new();   // Sun, planets, dwarf planets, moons (ordered by depth)
    private readonly List<CelestialBody> _smallBodies = new();   // asteroids and comets (all heliocentric)
    private readonly Dictionary<string, CelestialBody> _byName = new(StringComparer.OrdinalIgnoreCase);

    public SolarSystem(Star sun)
    {
        Sun = sun;
        Register(sun);
    }

    public Star Sun { get; }
    public double JulianDateTT { get; private set; } = double.NaN;

    public IReadOnlyList<CelestialBody> MajorBodies => _majorBodies;
    public IReadOnlyList<CelestialBody> SmallBodies => _smallBodies;
    public IEnumerable<CelestialBody> AllBodies => _majorBodies.Concat(_smallBodies);

    public IEnumerable<Planet> Planets => _majorBodies.OfType<Planet>();
    public IEnumerable<DwarfPlanet> DwarfPlanets => _majorBodies.OfType<DwarfPlanet>();
    public IEnumerable<NaturalSatellite> Moons => _majorBodies.OfType<NaturalSatellite>();
    public IEnumerable<Asteroid> Asteroids => _asteroids ??= [.. _smallBodies.OfType<Asteroid>()];
    public IEnumerable<Comet> Comets => _comets ??= [.. _smallBodies.OfType<Comet>()];
    /// <summary>Kept until the small bodies change: every picture goes through the comets, and there can be 200,000 asteroids among which to find them.</summary>
    private Asteroid[]? _asteroids;
    private Comet[]? _comets;
    private void SmallBodiesChange() => (_asteroids, _comets) = (null, null);

    /// <summary>The asteroids and the comet that a spacecraft passes (<see cref="MissionSmallBodies"/>). Kept apart, as there can be 200,000 others to look through.</summary>
    public IReadOnlyList<CelestialBody> PassedSmallBodies => _passedSmallBodies;
    /// <summary>Never changed in place, always put there anew: the work in the background that finds a long stay may be reading it.</summary>
    private volatile CelestialBody[] _passedSmallBodies = [];

    /// <summary>
    /// The spacecraft of the mission that is on, or null. It moves with the clock, but it is in none of the lists above and not in the search.
    /// </summary>
    public Spacecraft? Craft
    {
        get => _craft;
        set
        {
            _craft = value;
            PlaceComets();
            if (!double.IsNaN(JulianDateTT)) _craft?.UpdatePosition(JulianDateTT);
        }
    }
    private Spacecraft? _craft;

    /// <summary>
    /// The mission's other spacecraft, such as Huygens while the view follows Cassini: shown and moved with the clock like <see cref="Craft"/>, but not
    /// followed. Empty for a mission with one craft, and with none.
    /// </summary>
    public IReadOnlyList<Spacecraft> OtherCraft
    {
        get => _otherCraft;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _otherCraft = value;
            PlaceComets();
            if (!double.IsNaN(JulianDateTT)) foreach (var c in value) c.UpdatePosition(JulianDateTT);
        }
    }
    private IReadOnlyList<Spacecraft> _otherCraft = [];

    /// <summary>Raised after the set of bodies changes (e.g. catalogs reloaded).</summary>
    public event EventHandler? BodiesChanged;

    public void Add(CelestialBody body)
    {
        SmallBodiesChange();
        if (body is Asteroid or Comet) _smallBodies.Add(body);
        else
        {
            _majorBodies.Add(body);
            // Keep parents ahead of children.
            _majorBodies.Sort((a, b) => a.Depth.CompareTo(b.Depth));
        }
        Register(body);
    }

    public void AddRange(IEnumerable<CelestialBody> bodies)
    {
        foreach (var b in bodies)
        {
            if (b is Asteroid or Comet) _smallBodies.Add(b);
            else _majorBodies.Add(b);
            Register(b);
        }
        SmallBodiesChange();
        // Stable sort by depth so planets stay in their natural order.
        var ordered = _majorBodies.OrderBy(b => b.Depth).ToList();
        _majorBodies.Clear();
        _majorBodies.AddRange(ordered);
        BodiesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Replaces all asteroids and comets (e.g. after downloading a larger catalog).</summary>
    public void ReplaceSmallBodies(IEnumerable<CelestialBody> bodies)
    {
        foreach (var b in _smallBodies) _byName.Remove(b.Name);
        _smallBodies.Clear();
        foreach (var b in bodies)
        {
            _smallBodies.Add(b);
            _byName.TryAdd(b.Name, b);
        }
        SmallBodiesChange();
        _passedSmallBodies = _smallBodies.Where(IsPassed).ToArray();
        PlaceComets();
        if (!double.IsNaN(JulianDateTT)) Update(JulianDateTT);
        BodiesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// This body if it is still here, or else the asteroid or comet with its id, as a catalog reload puts new ones in place of the old. Null if
    /// it is gone.
    /// </summary>
    public CelestialBody? Current(CelestialBody body) =>
        body == Sun || _majorBodies.Contains(body) || _smallBodies.Contains(body) ? body : _smallBodies.Find(b => b.Id == body.Id && b.Kind == body.Kind);

    private void Register(CelestialBody body)
    {
        _byName.TryAdd(body.Name, body);
        if (body is not (Asteroid or Comet) || !IsPassed(body)) return;
        _passedSmallBodies = [.. _passedSmallBodies, body];
        PlaceComets();
    }

    /// <summary>
    /// Has a world that is in JPL's place only on its own mission (<see cref="SmallWorlds.SmallWorld.OnlyOnItsMission"/>, Halley's Comet) go there when a craft that flies to it is shown, and
    /// back to the app's own orbit when none is.
    /// </summary>
    private void PlaceComets()
    {
        foreach (var body in _passedSmallBodies)
        {
            if (body.Orbit is not FlybyMoonOrbit orbit || MissionSmallBodies.Find(body.Id) is not { OnlyOnItsMission: true }) continue;
            bool used = _otherCraft.Prepend(_craft).Any(c => c is not null && c.Track.Stretches.Any(s => s.CenterId == body.Id));
            if (used == orbit.IsUsed) continue;
            orbit.IsUsed = used;
            if (!double.IsNaN(JulianDateTT)) body.UpdatePosition(JulianDateTT);
        }
    }

    private static bool IsPassed(CelestialBody body) => MissionSmallBodies.Find(body.Id) is not null;

    public CelestialBody? Find(string name) => _byName.TryGetValue(name, out var b) ? b : null;

    /// <summary>
    /// Where the Sun, a planet, a dwarf planet, a moon, or an asteroid or comet that a spacecraft passes is from the Sun at any date, by its Horizons id ("599" is Jupiter).
    /// The paths of the craft are counted from there, so Halley's Comet is always in JPL's place here, also while it is shown on the app's own orbit.
    /// </summary>
    public Vector3d PositionAt(string bodyId, double jdTT) => bodyId == Sun.Id ? Vector3d.Zero
        : Body(bodyId) is (Asteroid or Comet) and { Orbit: FlybyMoonOrbit orbit } ? orbit.InPlaceAt(jdTT) : Body(bodyId).PositionAt(jdTT);

    /// <summary>
    /// Any body that a path can be centered on, or that an event can look at, by its Horizons id: a <see cref="MajorBody"/> or one of the
    /// <see cref="PassedSmallBodies"/>. Throws <see cref="ArgumentException"/> if there is none.
    /// </summary>
    public CelestialBody Body(string bodyId) => Array.Find(_passedSmallBodies, a => a.Id == bodyId) ?? MajorBody(bodyId);

    /// <summary>The Sun, a planet, a dwarf planet or a moon, by its Horizons id. Throws <see cref="ArgumentException"/> if there is none.</summary>
    public CelestialBody MajorBody(string bodyId)
    {
        if (bodyId == Sun.Id) return Sun;
        foreach (var b in _majorBodies) // planets come first, and they are asked for most
            if (b.Id == bodyId) return b;
        throw new ArgumentException($"No body has the id {bodyId}.", nameof(bodyId));
    }

    /// <summary>Case-insensitive substring search, major bodies first.</summary>
    public IEnumerable<CelestialBody> Search(string text, int max = 50)
    {
        if (string.IsNullOrWhiteSpace(text)) return Enumerable.Empty<CelestialBody>();
        text = text.Trim();
        return AllBodies
            .Where(b => b.Name.Contains(text, StringComparison.OrdinalIgnoreCase) || b.Id == text)
            .OrderBy(b => Rank(b.Kind, b.Id, b.Name, text))
            .ThenBy(b => b.Kind)
            .Take(max);
    }

    /// <summary>How well a body that <see cref="Search"/> found fits the text: 0 is the best and 4 the least.</summary>
    public static int Fit(CelestialBody found, string text) => Rank(found.Kind, found.Id, found.Name, text.Trim());

    /// <summary>How well a body that has the text fits it; the lowest is the best. An asteroid's own number comes first, then a whole name, a beginning, and any other part.</summary>
    internal static int Rank(BodyKind kind, string id, string name, string text)
    {
        const StringComparison any = StringComparison.OrdinalIgnoreCase;
        int at = name.IndexOf(text, any);
        if (kind == BodyKind.Asteroid && at == 0 && name.Length > text.Length && name[text.Length] == ' ' && char.IsAsciiDigit(text[^1])) return 0;
        int whole = kind == BodyKind.Asteroid ? 2 : 1; // of an asteroid and a comet of the same name the comet is better known: Halley, Encke
        if (id == text) return whole;
        if (at == 0) return name.Length == text.Length ? whole : 3;
        if (at < 0 || name[at - 1] is not (' ' or '/' or '(')) return 4; // most of them; to take the name apart is slow
        string bare = NameAlone(name);
        return bare.Equals(text, any) ? whole : bare.StartsWith(text, any) ? 3 : 4;
    }

    /// <summary>A name without its numbers: Halley for 1P/Halley and for 2688 Halley (1982 HG1), Hale-Bopp for C/1995 O1 (Hale-Bopp).</summary>
    internal static string NameAlone(string name)
    {
        var match = BareName().Match(name);
        return match.Success ? match.Groups.Values.Skip(1).First(g => g.Success).Value : name;
    }

    [GeneratedRegex(@"^\d+[PDI](?:-\w+)?/(.+)$|^\d+ (.+?)(?: \(.+\))?$|^[A-Z]/.+ \((.+)\)$|^\((.+)\)$")]
    private static partial Regex BareName();

    /// <summary>Recomputes all positions for the given TT Julian date.</summary>
    public void Update(double jdTT)
    {
        JulianDateTT = jdTT;
        foreach (var b in _majorBodies) b.UpdatePosition(jdTT);
        UpdateSmallBodies(jdTT);
        foreach (var c in Crafts) c.UpdatePosition(jdTT);
    }

    /// <summary>
    /// The same without the asteroids and comets, except those that a spacecraft passes: for a picture in which the graphics card moves their dots. The others stay where they were last.
    /// </summary>
    public void UpdateMajorBodies(double jdTT)
    {
        JulianDateTT = jdTT;
        foreach (var b in _majorBodies) b.UpdatePosition(jdTT);
        foreach (var b in _passedSmallBodies) b.UpdatePosition(jdTT);
        foreach (var c in Crafts) c.UpdatePosition(jdTT);
    }

    private IEnumerable<Spacecraft> Crafts => _craft is null ? _otherCraft : _otherCraft.Prepend(_craft);

    private void UpdateSmallBodies(double jdTT)
    {
        // Small bodies are independent and all orbit the Sun, so compute them in parallel.
        if (_smallBodies.Count > 2000)
            Parallel.For(0, _smallBodies.Count, i => _smallBodies[i].UpdatePosition(jdTT));
        else
            foreach (var b in _smallBodies) b.UpdatePosition(jdTT);
    }
}
