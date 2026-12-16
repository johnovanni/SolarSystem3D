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

    /// <summary>For a screen reader.</summary>
    public string SpokenName => $"{Mission.Name}, {Mission.FlownBy}{(IsOn ? ", showing now" : "")}";
}

/// <summary>The missions under one heading.</summary>
public sealed record MissionGroup(string Name, IReadOnlyList<MissionItem> Missions);

/// <summary>An event on the timeline.</summary>
public sealed partial class MissionEventItem(MissionEvent e, bool isFirst, bool isLast) : ObservableObject
{
    public MissionEvent Event { get; } = e;
    public string Name => Event.Name;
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
