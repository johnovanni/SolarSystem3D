using CommunityToolkit.Mvvm.ComponentModel;

namespace SolarSystem3D.App.Rendering;

/// <summary>User-selectable display settings. Any change raises <see cref="ObservableObject.PropertyChanged"/>,
/// which the renderer listens to.</summary>
public sealed partial class DisplayOptions : ObservableObject
{
    // Objects
    [ObservableProperty] private bool _showDwarfPlanets = true;
    [ObservableProperty] private bool _showMoons = true;
    [ObservableProperty] private bool _showAsteroids = true;
    [ObservableProperty] private bool _showComets = true;

    // Orbits
    [ObservableProperty] private bool _showPlanetOrbits = true;
    [ObservableProperty] private bool _showDwarfPlanetOrbits = true;
    [ObservableProperty] private bool _showMoonOrbits = true;
    [ObservableProperty] private bool _showIrregularMoonOrbits;
    [ObservableProperty] private bool _showAsteroidOrbits;
    [ObservableProperty] private bool _showCometOrbits = true;          // comets within a year of perihelion
    [ObservableProperty] private bool _showPeriodicCometOrbits;         // all numbered periodic comets
    [ObservableProperty] private bool _showSelectedOrbit = true;

    // Labels
    [ObservableProperty] private bool _labelPlanets = true;
    [ObservableProperty] private bool _labelDwarfPlanets = true;
    [ObservableProperty] private bool _labelMoons = true;
    [ObservableProperty] private bool _labelIrregularMoons;
    [ObservableProperty] private bool _labelAsteroids;
    [ObservableProperty] private bool _labelComets;
    [ObservableProperty] private bool _labelFeatures;                    // names on globes (large or key features)

    // Scene
    /// <summary>The air of the Earth. Only the app for Windows and the Mac draws it.</summary>
    [ObservableProperty] private bool _showEarthAir = true;
    [ObservableProperty] private bool _showEclipticGrid = true;

    // The sky behind the bodies
    /// <summary>The stars, the Milky Way and the ecliptic as a line round the sky.</summary>
    [ObservableProperty] private bool _showStars;
    /// <summary>The lines and names of the constellations. Only together with the stars, as the next one.</summary>
    [ObservableProperty] private bool _showConstellations;
    [ObservableProperty] private bool _labelStars;
    /// <summary>Multiplies the strength of the stars and of the Milky Way.</summary>
    [ObservableProperty] private double _starBrightness = 1;

    /// <summary>Exaggeration of planet and moon radii (1 = true scale).</summary>
    [ObservableProperty] private double _bodyScale = 1;

    /// <summary>How many times the view is enlarged while one stays where one is, as through a telescope: from 1 to <see cref="StrongestTelescope"/>, which shows the Sun large from Neptune.</summary>
    [ObservableProperty] private double _telescope = 1;
    public const double StrongestTelescope = 2500;

    /// <summary>Screen size of the position markers in pixels.</summary>
    [ObservableProperty] private double _markerSize = 1;

    /// <summary>How many of the brightest asteroids get orbit lines when asteroid orbits are on.</summary>
    [ObservableProperty] private int _asteroidOrbitCount = 100;
}
