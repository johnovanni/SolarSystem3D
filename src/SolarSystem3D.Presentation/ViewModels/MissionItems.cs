using CommunityToolkit.Mvvm.ComponentModel;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.App.ViewModels;

/// <summary>A mission in the list. There is one of these for each mission as long as the app runs, so that the keyboard focus stays on it.</summary>
public sealed partial class MissionItem(Mission mission) : ObservableObject
{
    public Mission Mission { get; } = mission;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SpokenName))]
    private bool _isOn;

    /// <summary>For a mission that the app cannot show yet, when it will: "Comes in part 2". Then it cannot be started. Otherwise empty.</summary>
    public string Comes { get; internal set; } = "";
    public bool IsReady => Comes == "";

    /// <summary>For a screen reader.</summary>
    public string SpokenName => $"{Mission.Name}, {Mission.FlownBy}{(IsOn ? ", showing now" : "")}{(IsReady ? "" : ", " + Comes)}";
}

/// <summary>The missions under one heading.</summary>
public sealed record MissionGroup(string Name, IReadOnlyList<MissionItem> Missions);

/// <summary>An event on the timeline.</summary>
/// <param name="craftName">For a mission with two craft, the name of the one the event belongs to, which the timeline shows in words; otherwise null.</param>
public sealed partial class MissionEventItem(MissionEvent e, bool isFirst, bool isLast, string? craftName = null) : ObservableObject
{
    public MissionEvent Event { get; } = e;

    /// <summary>"Saturn", or with two craft "Huygens: Landing".</summary>
    public string Name { get; } = craftName is null ? e.Name : $"{craftName}: {e.Name}";
    public string Year => $"{Event.Utc.Year}";
    public bool IsFirst { get; } = isFirst;
    public bool IsLast { get; } = isLast;

    /// <summary>The clock is at this event or past it.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SpokenName))]
    private bool _isReached;

    /// <summary>The latest event reached.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SpokenName))]
    private bool _isCurrent;

    /// <summary>For a screen reader, and for the note that shows under the pointer: what the mark on the line says by its shape.</summary>
    public string SpokenName => $"{Name}, {Event.DateText}, {(IsCurrent ? "the latest event reached" : IsReached ? "passed" : "still to come")}";
}

/// <summary>
/// A button for one craft of a mission that has two: "Cassini" or "Huygens". The followed one is pressed, with a check mark and not only a color. One that
/// cannot be followed, as Huygens while Cassini carries it, is greyed, and the panel says why beside it.
/// </summary>
/// <param name="carried">Why it cannot be followed while it is carried, or empty for a craft that is never carried.</param>
public sealed partial class CraftChoice(MissionCraft craft, string carried) : ObservableObject
{
    public MissionCraft Craft { get; } = craft;

    /// <summary>The craft the view follows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text), nameof(SpokenName))]
    private bool _isFollowed;

    /// <summary>Whether it can be followed now: not while it is carried by the other one or before the launch, when there is nothing of it to see.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SpokenName))]
    private bool _canFollow = true;

    /// <summary>Whether the other craft carries it now. Not before the launch: then neither is flying.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SpokenName), nameof(Reason))]
    private bool _isCarried;

    /// <summary>The sentence for <see cref="Reason"/> while it is carried: on which craft depends on the date for an Apollo ascent stage, carried by its lander and later docked.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SpokenName), nameof(Reason))]
    private string _carried = carried;

    /// <summary>Why it cannot be followed, as a sentence ("Huygens rides on Cassini until December 25, 2004."), or empty: also before the launch, when that would not be true yet.</summary>
    public string Reason => IsCarried ? Carried : "";

    /// <summary>On the button: "✓ Cassini" for the craft followed, "Huygens" for the other.</summary>
    public string Text => IsFollowed ? $"✓ {Craft.Name}" : Craft.Name;

    /// <summary>For a screen reader: "Cassini, followed", "Huygens", or "Huygens, rides on Cassini until December 25, 2004".</summary>
    public string SpokenName => IsFollowed ? $"{Craft.Name}, followed"
        : Reason.StartsWith(Craft.InSentence + " ", StringComparison.Ordinal) ? $"{Craft.Name},{Reason[Craft.InSentence.Length..].TrimEnd('.')}"
        : Craft.Name;
}
