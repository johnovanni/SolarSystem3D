using System.Collections.ObjectModel;
using System.Globalization;
using AstroCore.Astronomy;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SolarSystem3D.App.Simulation;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Eclipses;

namespace SolarSystem3D.App.ViewModels;

/// <summary>An eclipse, or a planet before the Sun, to be shown: where the clock goes, and how fast it runs then.</summary>
/// <param name="Of">The <see cref="Eclipse"/> or the <see cref="Crossing"/>.</param>
public sealed record SkyView(object Of, DateTime StartUtc, TimeRate Rate);

/// <summary>One line: "Next", its date and what it is. It changes in place, so that a button is not taken away from under the mouse while the clock runs.</summary>
public sealed partial class SkyEventRow(string when, Action<object> show) : ObservableObject
{
    public string When { get; } = when;
    [ObservableProperty] private string _text = "";
    /// <summary>For a screen reader: what the button shows.</summary>
    [ObservableProperty] private string _buttonName = "";
    [ObservableProperty] private bool _isVisible = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanShow))]
    [NotifyCanExecuteChangedFor(nameof(ShowCommand))]
    private object? _event;

    public bool CanShow => Event is not null;

    [RelayCommand(CanExecute = nameof(CanShow))]
    private void Show() { if (Event is { } e) show(e); }
}

/// <summary>One sort of event: the eclipses of the Sun, or Venus before the Sun.</summary>
/// <param name="find">The next one after a time, or the last before it.</param>
public sealed class SkyEventGroup(string title, string called, Func<double, bool, object?> find, Action<object> show)
{
    public string Title { get; } = title;
    public SkyEventRow Now { get; } = new("Now", show);
    public SkyEventRow Next { get; } = new("Next", show);
    public SkyEventRow Previous { get; } = new("Previous", show);
    public IReadOnlyList<SkyEventRow> Rows => [Now, Next, Previous];

    private (double After, double Before, object? Last, object? Next)? _known; // what holds between two of them
    private (object On, object? Beyond)? _beyond; // the one after the next while that is on already, or the one before the last

    private object? Beyond(object on, bool forward)
    {
        if (_beyond is not { } b || !ReferenceEquals(b.On, on)) _beyond = b = (on, find(SkyEvents.Middle(on)!.Value, forward));
        return b.Beyond;
    }

    internal void Refresh(double jd, bool localTime)
    {
        if (_known is not { } k || jd < k.After || jd >= k.Before)
        {
            object? last = find(jd, false), next = find(jd, true);
            _known = k = (SkyEvents.Middle(last) ?? double.NegativeInfinity, SkyEvents.Middle(next) ?? double.PositiveInfinity, last, next);
        }
        var (before, after, now) = (k.Last, k.Next, (object?)null);
        if (after is not null && SkyEvents.IsOn(after, jd)) (now, after) = (after, Beyond(after, true));
        else if (before is not null && SkyEvents.IsOn(before, jd)) (now, before) = (before, Beyond(before, false));
        Now.IsVisible = now is not null;
        Say(Now, now, "");
        Say(Next, after, $"none until {TerrestrialTime.ToUtc(EclipseFinder.LastJd).Year}");
        Say(Previous, before, $"none since {TerrestrialTime.ToUtc(EclipseFinder.FirstJd).Year}");

        void Say(SkyEventRow row, object? e, string none)
        {
            row.Event = e;
            row.Text = e is null ? none : SkyEvents.InWords(e, localTime);
            row.ButtonName = e is null ? "" : $"Show {called}, {row.Text}";
        }
    }
}

/// <summary>What the words and times of eclipses and crossings are.</summary>
public static class SkyEvents
{
    private static readonly TimeSpan BeforeAnEclipse = TimeSpan.FromHours(1);
    /// <summary>A crossing is to last about this long on the screen.</summary>
    private const double CrossingSeconds = 40, Lead = 0.04;

    internal static double? Middle(object? e) => e switch { Eclipse x => x.Jd, Crossing c => c.Jd, _ => null };

    /// <summary>When it is shown from: an hour before the middle of an eclipse, or a little before a planet touches the Sun.</summary>
    internal static double StartJd(object e) => e switch { Eclipse x => x.Jd - BeforeAnEclipse.TotalDays, Crossing c => c.FromJd - Lead * (c.UntilJd - c.FromJd), _ => throw new ArgumentException(null, nameof(e)) };

    /// <summary>It goes on at a time, or has just been set to be shown.</summary>
    internal static bool IsOn(object e, double jd)
    {
        var (from, until) = e switch { Eclipse x => (x.FromJd, x.UntilJd), Crossing c => (c.FromJd, c.UntilJd), _ => (0, 0) };
        return jd >= Math.Min(from, StartJd(e)) - 1e-5 && jd <= until;
    }

    public static SkyView ViewOf(object e) => new(e, TerrestrialTime.ToUtc(StartJd(e)), e is Crossing c
        ? TimeRate.All.MinBy(r => Math.Abs(Math.Log(r.SecondsPerSecond * CrossingSeconds / ((c.UntilJd - c.FromJd) * 86_400))))!
        : TimeRate.All.Single(r => r.SecondsPerSecond == 600));

    /// <summary>Its middle and what it is: "February 6, 2027, 15:59 UTC, ring-shaped". Where the app's places are not exact, only about the day; and where the outer planets go so slowly that a small error is many days, the month.</summary>
    public static string InWords(object e, bool localTime)
    {
        double jd = Middle(e)!.Value;
        string kind = e is Eclipse x ? ", " + x.Kind switch { EclipseKind.Partial => "partial", EclipseKind.Ring => "ring-shaped", EclipseKind.RingAndTotal => "ring-shaped and total", _ => "total" } : "";
        var utc = TerrestrialTime.ToUtc(jd); // the minute that the clock shows then
        var shown = localTime ? utc.ToLocalTime() : utc;
        string Format(string how) => shown.ToString(how, CultureInfo.InvariantCulture);
        if (EclipseFinder.IsExact(jd)) return Format("MMMM d, yyyy, HH:mm") + (localTime ? " local time" : " UTC") + kind;
        return "about " + Format(e is Crossing { Body.Id: "599" or "699" or "799" } ? "MMMM yyyy" : "MMMM d, yyyy") + kind;
    }
}

/// <summary>The eclipses and the planets before the Sun that belong to the body selected: for the Earth and the Moon the eclipses of both, and for each planet those nearer to the Sun.</summary>
public sealed partial class SkyEventsViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private CelestialBody? _for;
    private bool _known;

    internal SkyEventsViewModel(MainViewModel main) => _main = main;

    public ObservableCollection<SkyEventGroup> Eclipses { get; } = [];
    public ObservableCollection<SkyEventGroup> Crossings { get; } = [];
    public string CrossingsTitle => _for is null ? "" : $"In front of the Sun, seen from {Core.Missions.MissionFacts.Called(_for)}";
    public bool HasEclipses => Eclipses.Count > 0;
    public bool HasCrossings => Crossings.Count > 0;

    /// <summary>An eclipse or a crossing is shown, in the place of the view from before.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LeaveCommand))]
    private bool _isShowing;

    /// <summary>Raised when an eclipse or a crossing is to be shown, and when the view from before is to come back.</summary>
    public event EventHandler<SkyView>? ShowRequested;
    public event EventHandler? LeaveRequested;

    [RelayCommand(CanExecute = nameof(IsShowing))]
    private void Leave() => LeaveRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>For the clock's date and the body selected.</summary>
    internal void Refresh()
    {
        if (_main.System is not { } system) return;
        if (!_known || _for != _main.SelectedBody) Fill(system, _main.SelectedBody);
        foreach (var group in Eclipses.Concat(Crossings)) group.Refresh(_main.Clock.JulianDateTT, _main.UseLocalTime);
    }

    /// <summary>Opens the view of an <see cref="Eclipse"/> or a <see cref="Crossing"/>.</summary>
    public void Show(object e) => ShowRequested?.Invoke(this, SkyEvents.ViewOf(e));

    private void Fill(SolarSystem system, CelestialBody? body)
    {
        (_for, _known) = (body, true);
        Eclipses.Clear();
        Crossings.Clear();
        if (body?.Id is ShadowCasters.EarthId or ShadowCasters.MoonId)
        {
            Eclipses.Add(new("Eclipses of the Sun", "the eclipse of the Sun", (jd, forward) => EclipseFinder.OfTheSun(system, jd, forward), Show));
            Eclipses.Add(new("Eclipses of the Moon", "the eclipse of the Moon", (jd, forward) => EclipseFinder.OfTheMoon(system, jd, forward), Show));
        }
        if (body is not null)
            foreach (var inner in EclipseFinder.InsideOf(system, body))
                Crossings.Add(new(inner.Name, $"{Core.Missions.MissionFacts.Called(inner)} in front of the Sun", (jd, forward) => EclipseFinder.Crossing(body, inner, jd, forward), Show));
        OnPropertyChanged(nameof(CrossingsTitle));
        OnPropertyChanged(nameof(HasEclipses));
        OnPropertyChanged(nameof(HasCrossings));
    }
}
