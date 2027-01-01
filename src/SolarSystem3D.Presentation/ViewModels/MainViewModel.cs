using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SolarSystem3D.App.Rendering;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.Core;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Globes;
using SolarSystem3D.Core.Sky;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Sun;
using SolarSystem3D.Core.Viewing;
using AstroCore.Orbits;

namespace SolarSystem3D.App.ViewModels;

/// <summary>A fact in the panel. Its value changes in place.</summary>
public sealed partial class InfoRow(string label, string value) : ObservableObject
{
    public string Label { get; } = label;
    [ObservableProperty] private string _value = value;
}

public sealed record LegendItem(string Name, Rgb Color);

public sealed record AsteroidCatalogOption(int Count, string Label)
{
    public override string ToString() => Label;
}

/// <summary>Main window state: clock, display options, selection, search and catalog management.</summary>
public sealed partial class MainViewModel : ObservableObject
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private const double AuKm = 149_597_870.7;
    private readonly CatalogStore _store;
    private SolarSystem? _system;

    /// <param name="store">The downloaded catalogs. The user's own, except in tests.</param>
    public MainViewModel(CatalogStore store)
    {
        _store = store;
        Clock.PropertyChanged += OnClockChanged;
        Missions = new MissionsViewModel(this);
        Sky = new SkyEventsViewModel(this);
        // Venus's map note depends on "Feature names" (GlobeSpec.CaptionFor).
        Display.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DisplayOptions.LabelFeatures)) RefreshInfo();
            if (e.PropertyName == nameof(DisplayOptions.BodyScale)) OnPropertyChanged(nameof(BodyScaleText));
            if (e.PropertyName == nameof(DisplayOptions.Telescope)) OnPropertyChanged(nameof(TelescopeText));
        };
    }

    public SimulationClock Clock { get; } = new();
    public DisplayOptions Display { get; } = new();

    /// <summary>The mission that is on, if any: its timeline, messages, automatic speed and view.</summary>
    public MissionsViewModel Missions { get; }

    /// <summary>The next eclipses and planets before the Sun, for the body selected.</summary>
    public SkyEventsViewModel Sky { get; }

    /// <summary>How many times the telescope enlarges the view, as the panel says it.</summary>
    public string TelescopeText => Times(Display.Telescope);

    /// <summary>How many times larger than it is a body is drawn, as the panel says it.</summary>
    public string BodyScaleText => Times(Display.BodyScale);

    /// <summary>A number of times: 1.5, 12.</summary>
    internal static string Times(double scale) => scale.ToString(scale < 10 ? "0.#" : "0", Inv);

    /// <summary>The bodies, once loaded.</summary>
    internal SolarSystem? System => _system;
    public CatalogStore Store => _store;

    /// <summary>Colour legend for asteroid groups and comets.</summary>
    public IReadOnlyList<LegendItem> Legend { get; } =
        Enum.GetValues<Palette.AsteroidGroup>()
            .Select(g => new LegendItem(Palette.Describe(g), Palette.ColorOf(g)))
            .Append(new LegendItem("Comet", Palette.CometMarker))
            .Append(new LegendItem("Dwarf planet", Palette.DwarfMarker))
            .ToList();

    // ------------------------------------------------------------------ events for the scene controller

    /// <summary>Raised when the user asks to centre the view on a body.</summary>
    public event EventHandler<CelestialBody>? FocusRequested;
    /// <summary>Raised when the user asks to turn the view to a place in the sky.</summary>
    public event EventHandler<SkyPlace>? LookRequested;
    public event EventHandler? ResetViewRequested;
    /// <summary>Raised after new asteroid/comet catalogs were downloaded.</summary>
    public event EventHandler? CatalogsReloadRequested;

    public void AttachSystem(SolarSystem system, CatalogLoadReport report)
    {
        _system = system;
        CatalogStatus = report.ToString();
        IsLoaded = true;
        SearchAgain(); // one can type before the catalogs are there
        RefreshInfo();
    }

    [ObservableProperty] private bool _isLoaded;
    [ObservableProperty] private string _statusText = "Loading catalogs…";
    [ObservableProperty] private string _frameRateText = "";
    [ObservableProperty] private string _focusName = "Sun";

    // ------------------------------------------------------------------ calendar & clock

    [ObservableProperty] private bool _useLocalTime;

    private DateTime DisplayTime => UseLocalTime ? Clock.Utc.ToLocalTime() : Clock.Utc;
    private string ZoneName => UseLocalTime ? TimeZoneInfo.Local.StandardName : "UTC";

    public string ClockText => DisplayTime.ToString("yyyy-MM-dd  HH:mm:ss", Inv) + "  " + (UseLocalTime ? "local" : "UTC");
    public string JulianDateText => $"JD (TT) {Clock.JulianDateTT:F5}";
    public string DateWarning => PlanetOrbit.IsWithinValidRange(Clock.JulianDateTT)
        ? ""
        : "Outside 1800–2050: planet positions use extrapolated elements and lose accuracy.";

    /// <summary>Calendar date shown in the date picker (in the selected time zone).</summary>
    public DateTime? SelectedDate
    {
        get => DisplayTime.Date;
        set
        {
            if (value is not DateTime d) return;
            var t = DisplayTime;
            SetDisplayTime(new DateTime(d.Year, d.Month, d.Day, t.Hour, t.Minute, t.Second, t.Millisecond));
        }
    }

    /// <summary>Time of day as HH:mm:ss (in the selected time zone).</summary>
    public string TimeText
    {
        get => DisplayTime.ToString("HH:mm:ss", Inv);
        set
        {
            if (TimeSpan.TryParseExact(value?.Trim(), new[] { @"hh\:mm\:ss", @"hh\:mm", @"h\:mm", @"h\:mm\:ss" }, Inv, out var ts) && ts < TimeSpan.FromDays(1))
                SetDisplayTime(DisplayTime.Date + ts);
            else
                OnPropertyChanged(nameof(TimeText)); // revert the text box
        }
    }

    private void SetDisplayTime(DateTime t)
    {
        try
        {
            Clock.Utc = UseLocalTime
                ? TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(t, DateTimeKind.Unspecified), TimeZoneInfo.Local)
                : DateTime.SpecifyKind(t, DateTimeKind.Utc);
        }
        catch (ArgumentException)
        {
            // Local time that does not exist (DST gap) — nudge forward an hour.
            Clock.Utc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(t.AddHours(1), DateTimeKind.Unspecified), TimeZoneInfo.Local);
        }
    }

    partial void OnUseLocalTimeChanged(bool value)
    {
        RaiseTimeProperties();
        Sky.Refresh();
    }

    private DateTime _lastInfoRefresh;

    private void OnClockChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SimulationClock.Utc))
        {
            RaiseTimeProperties();
            if (!Clock.IsRunning || (DateTime.UtcNow - _lastInfoRefresh).TotalMilliseconds > 250)
                RefreshInfo();
        }
        else if (e.PropertyName == nameof(SimulationClock.IsRunning) || e.PropertyName == nameof(SimulationClock.IsReversed))
        {
            OnPropertyChanged(nameof(PlayGlyph));
            OnPropertyChanged(nameof(PlayName));
            if (!Clock.IsRunning) RefreshInfo(); // while running, the facts are up to a quarter of a second old
        }
    }

    private void RaiseTimeProperties()
    {
        OnPropertyChanged(nameof(ClockText));
        OnPropertyChanged(nameof(JulianDateText));
        OnPropertyChanged(nameof(SelectedDate));
        OnPropertyChanged(nameof(TimeText));
        OnPropertyChanged(nameof(DateWarning));
    }

    public string PlayGlyph => Clock.IsRunning ? "⏸" : "▶";

    /// <summary>For a screen reader: what the button does when pressed.</summary>
    public string PlayName => Clock.IsRunning ? "Pause" : "Play";

    [RelayCommand] private void TogglePlay() => Clock.IsRunning = !Clock.IsRunning;

    [RelayCommand]
    private void PlayForward() { Clock.IsReversed = false; Clock.IsRunning = true; }

    [RelayCommand]
    private void PlayBackward() { Clock.IsReversed = true; Clock.IsRunning = true; }

    [RelayCommand] private void Now() => Clock.SetNow();

    /// <summary>Steps the calendar: parameter like "+1d", "-1h", "+1mo", "-1y".</summary>
    [RelayCommand]
    private void Step(string? spec)
    {
        if (string.IsNullOrEmpty(spec)) return;
        int sign = spec[0] == '-' ? -1 : 1;
        string unit = spec.TrimStart('+', '-').TrimStart('1');
        var t = Clock.Utc;
        try
        {
            Clock.Utc = unit switch
            {
                "h" => t.AddHours(sign),
                "d" => t.AddDays(sign),
                "w" => t.AddDays(7 * sign),
                "mo" => t.AddMonths(sign),
                "y" => t.AddYears(sign),
                _ => t,
            };
        }
        catch (ArgumentOutOfRangeException) { }
    }

    // ------------------------------------------------------------------ selection & search

    [ObservableProperty] private CelestialBody? _selectedBody;
    /// <summary>A star or another place in the sky that was chosen. There is never a body selected too.</summary>
    [ObservableProperty] private SkyPlace? _selectedPlace;
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private SearchResult? _selectedSearchResult;
    public ObservableCollection<SearchResult> SearchResults { get; } = new();
    public ObservableCollection<InfoRow> InfoRows { get; } = new();
    public string SelectedTitle => SelectedBody?.Name ?? SelectedPlace?.Name ?? "Nothing selected";
    public string SelectedType => SelectedPlace is { } place ? place.TypeDescription : (IsCraftSelected ? Missions.Current?.FlownBy : SelectedBody?.TypeDescription) ?? "Click an object in the view, or search for one.";

    /// <summary>Whether the panel is about the spacecraft of the mission that is on.</summary>
    public bool IsCraftSelected => SelectedBody is Spacecraft;

    /// <summary>What to say about the list, or "": an empty one looks like a fault, and so does one that ends in the middle.</summary>
    [ObservableProperty] private string _searchNote = "";

    partial void OnSearchTextChanged(string value)
    {
        SearchResults.Clear();
        if (_system is null) return;
        foreach (var result in Found(value)) SearchResults.Add(result);
        int found = SearchResults.Count;
        SearchNote = value.Trim() == "" ? "" : found == 0 ? $"Nothing has “{value.Trim()}” in its name." : found == MostSearchResults ? $"The first {found} are shown." : "";
    }

    public const int MostSearchResults = 60;

    /// <summary>Gives the stars that the search may find. They are read from a file when they are first asked for.</summary>
    internal Func<AstroCore.Stars.StarSet?> StarsToSearch { get; set; } = () => null;

    /// <summary>What fits best comes first. Of two that fit as well, a planet or a moon goes before a star, and a star before the many asteroids and comets.</summary>
    private IEnumerable<SearchResult> Found(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        var bodies = _system!.Search(text, MostSearchResults).Select(b => (Result: new SearchResult(b, null), Rank: SolarSystem.Fit(b, text), Order: b is Asteroid or Comet ? 2 : 0));
        var places = SkySearch.Find(StarsToSearch(), text).Select(p => (Result: new SearchResult(null, p.Place), p.Rank, Order: 1));
        return bodies.Concat(places).OrderBy(f => f.Rank).ThenBy(f => f.Order).Take(MostSearchResults).Select(f => f.Result);
    }

    /// <summary>Other catalogs are there: what was found in the old ones is no longer in the scene.</summary>
    internal void SearchAgain() => OnSearchTextChanged(SearchText);

    partial void OnSelectedSearchResultChanged(SearchResult? value)
    {
        if (value is not null) Select(value);
    }

    internal void Select(SearchResult result)
    {
        if (result.Body is { } body) SelectedBody = body;
        else SelectedPlace = result.Place;
    }

    partial void OnSelectedPlaceChanged(SkyPlace? value)
    {
        if (value is not null) SelectedBody = null;
        TellSelection();
    }

    partial void OnSelectedBodyChanged(CelestialBody? value)
    {
        if (value is not null) SelectedPlace = null;
        TellSelection();
    }

    private void TellSelection()
    {
        OnPropertyChanged(nameof(SelectedTitle));
        OnPropertyChanged(nameof(SelectedType));
        OnPropertyChanged(nameof(IsCraftSelected));
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(GoText));
        RefreshInfo();
    }

    public bool HasSelection => SelectedBody is not null || SelectedPlace is not null;
    /// <summary>What <see cref="CenterOnSelectedCommand"/> does, on its button: nothing can go to a star here.</summary>
    public string GoText => SelectedPlace is null ? "Center on it" : "Look at it";

    [RelayCommand]
    private void CenterOnSelected()
    {
        if (SelectedBody != null) FocusRequested?.Invoke(this, SelectedBody);
        else if (SelectedPlace is not null) LookRequested?.Invoke(this, SelectedPlace);
    }

    [RelayCommand]
    private void CenterOnSun()
    {
        if (_system != null) FocusRequested?.Invoke(this, _system.Sun);
    }

    [RelayCommand] private void ResetView() => ResetViewRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Selects a body by name (used by the quick-jump buttons).</summary>
    [RelayCommand]
    private void GoTo(string? name)
    {
        var body = name is null ? null : _system?.Find(name);
        if (body is null) return;
        SelectedBody = body;
        FocusRequested?.Invoke(this, body);
    }

    /// <summary>
    /// Fills in the facts for the clock's date. They are worked out for that date here, and not read from <see cref="CelestialBody.Position"/>,
    /// which is still that of the date before until the scene's next frame.
    /// </summary>
    public void RefreshInfo()
    {
        _lastInfoRefresh = DateTime.UtcNow;
        Sky.Refresh();
        var rows = Facts();
        // The same facts about another date change in place, so that a screen reader keeps its place.
        if (rows.Select(r => r.Label).SequenceEqual(InfoRows.Select(r => r.Label)))
        {
            foreach (var (shown, row) in InfoRows.Zip(rows)) shown.Value = row.Value;
            return;
        }
        InfoRows.Clear();
        foreach (var (label, value) in rows) InfoRows.Add(new(label, value));
    }

    private List<(string Label, string Value)> Facts()
    {
        var rows = new List<(string Label, string Value)>();
        if (SelectedPlace is { } place) return [.. place.Facts];
        var b = SelectedBody;
        if (b is null || _system is null) return rows;
        double jd = Clock.JulianDateTT;
        if (b is Spacecraft craft)
        {
            var known = MissionFacts.At(craft, _system, Clock.Utc);
            // Not our own Moon, which is only near because the craft has just left Earth, and no moon while Galileo's probe falls through Jupiter's air.
            bool falls = known is { Kind: MissionFactsKind.Descending, Site: { HasGround: false } site } && known.Nearest.HeightKm < GroundFacts.For(site).AtmosphereTopKm;
            Missions.CloseUpBody = !falls && known?.Moon is { HeightKm: < MissionsViewModel.CloseUpKm, Body.Id: not MissionFacts.MoonId } moon && GlobeCatalog.TryGet(moon.Body.Id, out _) ? moon.Body : null;
            return known is { } facts ? [.. facts.Rows] : [("Position", "None on this date")];
        }

        static string Au(double au) => au < 0.01
            ? $"{au * AuKm:N0} km"
            : $"{au.ToString("F4", Inv)} AU ({(au * AuKm / 1e6).ToString("N1", Inv)} million km)";

        var position = b.PositionAt(jd);
        if (b.Parent is { } parent)
            rows.Add(("Distance from " + parent.Name, Au((position - parent.PositionAt(jd)).Length)));
        if (b is not Star)
            rows.Add(("Distance from Sun", Au(position.Length)));
        var earth = _system.Find("Earth");
        if (earth != null && b != earth)
        {
            double d = (position - earth.PositionAt(jd)).Length;
            double lightMin = d * AuKm / 299_792.458 / 60;
            if (b.Parent != earth) rows.Add(("Distance from Earth", Au(d))); // for the Moon it is there already
            rows.Add(("Light time from Earth", lightMin < 1 ? $"{lightMin * 60:F1} s" : lightMin < 120 ? $"{lightMin:F1} min" : $"{lightMin / 60:F2} h"));
            if (SeenFromEarth.Of(b, _system, jd) is { } seen) rows.Add(("Seen from Earth", seen.InWords));
        }
        if (b is not Star)
        {
            double lon = Frames.NormalizeDegrees(Math.Atan2(position.Y, position.X) / Frames.Deg);
            double lat = Math.Asin(position.Z / Math.Max(position.Length, 1e-30)) / Frames.Deg;
            rows.Add(("Heliocentric ecl. lon / lat", $"{lon:F3}° / {lat:+0.000;-0.000;0.000}°"));
        }

        string radius = b.RadiusKm < 1 ? string.Create(Inv, $"{b.RadiusKm:0.00} km") : $"{b.RadiusKm:N1} km";
        if (b is Asteroid { RadiusIsEstimate: true } or NaturalSatellite { RadiusIsEstimate: true }) radius += " (estimate)";
        rows.Add(("Mean radius", radius));
        if (b is Star && GlobeCatalog.TryGet(b.Id, out _))
        {
            rows.Add(("Surface map", SunCaption.Note));
            if (_sunStatus != null) rows.Add(("Sun picture", _sunStatus)); // left out while a picture downloads
            if (_sunCredit != "") rows.Add(("Map credit", _sunCredit));   // only while a picture is shown
        }
        else if (GlobeCatalog.TryGet(b.Id, out var globe))
        {
            rows.Add(("Surface map", globe.CaptionFor(Display.LabelFeatures)));
            // No credit for a map that is not shown (Venus while feature names are off is a plain ball).
            if (GlobeLayers.ShowSurfaceMap(globe, Display.LabelFeatures)) rows.Add(("Map credit", globe.Credit));
        }

        if (Core.Rings.RingCatalog.For(b.Id) is { } rings)
        {
            rows.Add(("Rings", rings.Facts));
            rows.Add(("Ring credit", rings.Source));
        }

        if (Core.SmallWorlds.SmallWorldCatalog.TryGet(b.Id, out var world) && world is { Shape: not null })
        {
            if (world.Map is { } map)
            {
                rows.Add(("Surface map", map.Caption));
                rows.Add(("Map credit", map.Credit));
            }
            rows.Add(("Shape", ShapeWords.Of(world, b, jd)));
            rows.Add(("Shape credit", world.Source));
        }
        else if (world is not null && b.Orbit is not Core.Missions.FlybyMoonOrbit { IsUsed: false }) rows.Add(("Shape", "A plain ball of about the right size: the app has no measured shape of it."));

        rows.AddRange(b.GetDetails());

        if (b.Orbit != null)
        {
            var o = b.Orbit.Describe(jd);
            string unit(double au) => b is NaturalSatellite ? $"{au * AuKm:N0} km" : $"{au:F4} AU";
            if (o.SemiMajorAxisAu is double a) rows.Add(("Semi-major axis", unit(a)));
            rows.Add(("Eccentricity", o.Eccentricity.ToString("F5", Inv)));
            rows.Add(("Inclination", $"{o.InclinationDeg:F3}° to {o.ReferencePlane}"));
            rows.Add((b.Parent is null ? "Perihelion" : "Periapsis", unit(o.PeriapsisAu)));
            if (o.ApoapsisAu is double q) rows.Add((b.Parent is null ? "Aphelion" : "Apoapsis", unit(q)));
            if (o.PeriodDays is double per)
                rows.Add(("Orbital period", per < 1000 ? $"{per:F3} days" : $"{per / 365.25:F2} years"));
            else
                rows.Add(("Orbit", "Open (parabolic/hyperbolic) — will not return"));
            rows.Add(("Data source", o.Source));
        }
        rows.Add(("ID (JPL)", b.Id));
        return rows;
    }

    private string? _sunStatus;
    private string _sunCredit = "";

    /// <summary>The Sun's picture status line (null while downloading) and credit ("" when no picture is shown), from the scene.</summary>
    public void SetSunPicture(string? status, string credit)
    {
        if (status == _sunStatus && credit == _sunCredit) return;
        _sunStatus = status;
        _sunCredit = credit;
        if (SelectedBody is Star) RefreshInfo();
    }

    // ------------------------------------------------------------------ catalogs

    public IReadOnlyList<AsteroidCatalogOption> AsteroidCatalogOptions { get; } = new[]
    {
        new AsteroidCatalogOption(20_000, "20,000 brightest asteroids"),
        new AsteroidCatalogOption(50_000, "50,000 brightest asteroids"),
        new AsteroidCatalogOption(100_000, "100,000 brightest asteroids"),
        new AsteroidCatalogOption(200_000, "200,000 brightest (slow)"),
    };

    [ObservableProperty] private AsteroidCatalogOption? _selectedCatalogOption;
    [ObservableProperty] private string _catalogStatus = "";
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DownloadCatalogsCommand))]
    [NotifyCanExecuteChangedFor(nameof(UseBuiltInCatalogsCommand))]
    private bool _isDownloading;

    private bool CanDownload() => !IsDownloading && IsLoaded;

    [RelayCommand(CanExecute = nameof(CanDownload))]
    private async Task DownloadCatalogsAsync()
    {
        var option = SelectedCatalogOption ?? AsteroidCatalogOptions[0];
        IsDownloading = true;
        var progress = new Progress<string>(s => CatalogStatus = s);
        try
        {
            using var downloader = new CatalogDownloader(_store);
            var (a, c) = await downloader.DownloadAsync(option.Count, 2000, progress);
            CatalogStatus = $"Downloaded {a:N0} asteroids and {c:N0} comets from JPL. Loading…";
            CatalogsReloadRequested?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            CatalogStatus = "Download failed: " + ex.Message;
        }
        finally
        {
            IsDownloading = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanDownload))]
    private void UseBuiltInCatalogs()
    {
        _store.ClearCache();
        CatalogStatus = "Using the built-in catalog snapshot. Loading…";
        CatalogsReloadRequested?.Invoke(this, EventArgs.Empty);
    }

    partial void OnIsLoadedChanged(bool value)
    {
        DownloadCatalogsCommand.NotifyCanExecuteChanged();
        UseBuiltInCatalogsCommand.NotifyCanExecuteChanged();
        Missions.StartCommand.NotifyCanExecuteChanged();
    }
}
