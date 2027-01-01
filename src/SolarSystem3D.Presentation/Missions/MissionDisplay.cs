using SolarSystem3D.App.Rendering;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.App.Missions;

/// <summary>
/// The display switches during a mission: the planets with their orbits, the names, and the stars with the constellations; no other orbits, and no dots of asteroids and comets. What the mission
/// visits is drawn anyway, with its orbit. A switch that the user has changed, before the mission or during it, stays as the user has it. After the mission the others are as they were before it.
/// </summary>
internal sealed class MissionDisplay
{
    private static readonly (string Name, bool On)[] Clear =
    [
        (nameof(DisplayOptions.ShowPlanetOrbits), true), (nameof(DisplayOptions.LabelPlanets), true), (nameof(DisplayOptions.LabelDwarfPlanets), true), (nameof(DisplayOptions.LabelMoons), true),
        (nameof(DisplayOptions.LabelFeatures), true), (nameof(DisplayOptions.ShowStars), true), (nameof(DisplayOptions.ShowConstellations), true), (nameof(DisplayOptions.LabelStars), true),
        (nameof(DisplayOptions.ShowDwarfPlanetOrbits), false), (nameof(DisplayOptions.ShowMoonOrbits), false), (nameof(DisplayOptions.ShowIrregularMoonOrbits), false),
        (nameof(DisplayOptions.ShowAsteroidOrbits), false), (nameof(DisplayOptions.ShowCometOrbits), false), (nameof(DisplayOptions.ShowPeriodicCometOrbits), false),
        (nameof(DisplayOptions.ShowAsteroids), false), (nameof(DisplayOptions.ShowComets), false),
    ];

    private readonly DisplayOptions _display;
    private readonly HashSet<string> _users = [];
    private readonly Dictionary<string, bool> _before = []; // what the mission has switched, as it was
    private bool _isOurs;

    public MissionDisplay(DisplayOptions display)
    {
        _display = display;
        display.PropertyChanged += (_, e) => { if (!_isOurs && e.PropertyName is { } name) _users.Add(name); };
    }

    /// <summary>Whether the user has changed this switch since the app started.</summary>
    public bool IsUsers(string name) => _users.Contains(name);

    /// <summary>Sets the switches for a mission, or with null puts them back.</summary>
    public void Show(Mission? mission)
    {
        _isOurs = true;
        try
        {
            if (mission is not null) foreach (var (name, on) in Clear) if (!IsUsers(name)) Turn(name, on);
            // A mission to the Moon shows the Moon, also where the user has switched the moons off. The next mission, or none, puts that back.
            if (mission is { StaysNearEarth: true }) Turn(nameof(DisplayOptions.ShowMoons), true);
            else PutBack(nameof(DisplayOptions.ShowMoons));
            if (mission is null) foreach (string name in _before.Keys.ToList()) PutBack(name);
        }
        finally { _isOurs = false; }
    }

    private void Turn(string name, bool on)
    {
        if (Get(name) == on) return;
        _before.TryAdd(name, Get(name));
        Set(name, on);
    }

    /// <summary>Not if the user has switched it since: then it is no longer as the mission had it, or the mission's choice is the user's now.</summary>
    private void PutBack(string name)
    {
        if (_before.Remove(name, out bool before) && (name == nameof(DisplayOptions.ShowMoons) || !IsUsers(name))) Set(name, before);
    }

    private bool Get(string name) => Property(name).Get(_display);
    private void Set(string name, bool on) => Property(name).Set(_display, on);

    private static (Func<DisplayOptions, bool> Get, Action<DisplayOptions, bool> Set) Property(string name) => name switch
    {
        nameof(DisplayOptions.ShowMoons) => (d => d.ShowMoons, (d, on) => d.ShowMoons = on),
        nameof(DisplayOptions.ShowPlanetOrbits) => (d => d.ShowPlanetOrbits, (d, on) => d.ShowPlanetOrbits = on),
        nameof(DisplayOptions.LabelPlanets) => (d => d.LabelPlanets, (d, on) => d.LabelPlanets = on),
        nameof(DisplayOptions.LabelDwarfPlanets) => (d => d.LabelDwarfPlanets, (d, on) => d.LabelDwarfPlanets = on),
        nameof(DisplayOptions.LabelMoons) => (d => d.LabelMoons, (d, on) => d.LabelMoons = on),
        nameof(DisplayOptions.LabelFeatures) => (d => d.LabelFeatures, (d, on) => d.LabelFeatures = on),
        nameof(DisplayOptions.ShowStars) => (d => d.ShowStars, (d, on) => d.ShowStars = on),
        nameof(DisplayOptions.ShowConstellations) => (d => d.ShowConstellations, (d, on) => d.ShowConstellations = on),
        nameof(DisplayOptions.LabelStars) => (d => d.LabelStars, (d, on) => d.LabelStars = on),
        nameof(DisplayOptions.ShowDwarfPlanetOrbits) => (d => d.ShowDwarfPlanetOrbits, (d, on) => d.ShowDwarfPlanetOrbits = on),
        nameof(DisplayOptions.ShowMoonOrbits) => (d => d.ShowMoonOrbits, (d, on) => d.ShowMoonOrbits = on),
        nameof(DisplayOptions.ShowIrregularMoonOrbits) => (d => d.ShowIrregularMoonOrbits, (d, on) => d.ShowIrregularMoonOrbits = on),
        nameof(DisplayOptions.ShowAsteroidOrbits) => (d => d.ShowAsteroidOrbits, (d, on) => d.ShowAsteroidOrbits = on),
        nameof(DisplayOptions.ShowCometOrbits) => (d => d.ShowCometOrbits, (d, on) => d.ShowCometOrbits = on),
        nameof(DisplayOptions.ShowPeriodicCometOrbits) => (d => d.ShowPeriodicCometOrbits, (d, on) => d.ShowPeriodicCometOrbits = on),
        nameof(DisplayOptions.ShowAsteroids) => (d => d.ShowAsteroids, (d, on) => d.ShowAsteroids = on),
        nameof(DisplayOptions.ShowComets) => (d => d.ShowComets, (d, on) => d.ShowComets = on),
        _ => throw new ArgumentException(name),
    };
}
