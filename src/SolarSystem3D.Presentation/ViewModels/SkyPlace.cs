using System.Globalization;
using AstroCore.Astronomy;
using AstroCore.Stars;
using SolarSystem3D.Core.Sky;

namespace SolarSystem3D.App.ViewModels;

/// <summary>Something in the sky that can be found, chosen and looked at, and that is no body of the Solar System: a star, a constellation, or the way the Sun goes.</summary>
public abstract class SkyPlace
{
    private List<(string Label, string Value)>? _facts;

    public abstract string Name { get; }
    /// <summary>What it is, in a word, for the list of the search.</summary>
    public abstract string Kind { get; }
    /// <summary>What it is, for the Facts panel.</summary>
    public abstract string TypeDescription { get; }
    /// <summary>What the Facts panel says about it. The same for every date.</summary>
    internal IReadOnlyList<(string Label, string Value)> Facts => _facts ??= MakeFacts();
    private protected abstract List<(string Label, string Value)> MakeFacts();
}

/// <summary>A star of a star set.</summary>
public sealed class StarPlace(Star star) : SkyPlace
{
    public Star Star { get; } = star;
    public override string Name => Star.Label;
    public override string Kind => "star";
    public override string TypeDescription => "Star, not in the Solar System";
    private protected override List<(string, string)> MakeFacts() => StarFacts.Of(Star);
}

/// <summary>A constellation of a star set.</summary>
public sealed class FigurePlace(StarFigure figure, StarSet set) : SkyPlace
{
    public StarFigure Figure { get; } = figure;
    public override string Name => Figure.Name;
    public override string Kind => "constellation";
    public override string TypeDescription => "Constellation, a part of the sky and not of the Solar System";

    private protected override List<(string, string)> MakeFacts()
    {
        // The brightest in all of its part of the sky, which need not be on one of the lines.
        var brightest = set.Stars.OrderBy(s => s.Magnitude).FirstOrDefault(s => Constellations.At(s.Direction()).Name == Figure.Name);
        List<(string, string)> rows = [];
        if (brightest is not null) rows.Add(("Brightest star", string.Create(CultureInfo.InvariantCulture, $"{brightest.Label}, magnitude {brightest.Magnitude:0.0}")));
        rows.Add(("What it is", "One of the 88 parts into which astronomers divide the sky. Its stars are at very different distances and only look close together."));
        return rows;
    }
}

/// <summary>The way in which the Sun moves among the stars near it, or the way it comes from.</summary>
public sealed class SunsWayPlace : SkyPlace
{
    public static SunsWayPlace Apex { get; } = new(true);
    public static SunsWayPlace Antapex { get; } = new(false);

    private readonly bool _isAhead;
    private SunsWayPlace(bool isAhead) => _isAhead = isAhead;

    /// <summary>Along the axes of the ecliptic.</summary>
    public Vector3d Way => _isAhead ? SolarApex.Way : -SolarApex.Way;
    public override string Name => _isAhead ? "Solar apex" : "Solar antapex";
    public override string Kind => "direction";
    public override string TypeDescription => "Direction, not a star and not a body";

    private protected override List<(string, string)> MakeFacts() =>
    [
        ("What it is", _isAhead ? "The point in the sky toward which the Sun and all its planets move, measured against the stars near them." : "The point in the sky that the Sun and all its planets move away from, measured against the stars near them. It is opposite the solar apex."),
        ("Speed", string.Create(CultureInfo.InvariantCulture, $"About {SolarApex.KmPerSecond:0} km/s. Besides, the Sun and those stars go round the middle of the Milky Way together, much faster.")),
        ("Seen from Earth", new SeenFromEarth(Way).InWords),
        ("How well known", "Other measurements differ from this one by up to 20°, because it matters which stars one compares with."),
        ("Source", "Schönrich, Binney and Dehnen, 2010"),
    ];
}

/// <summary>What the search found: a body, or a place in the sky.</summary>
public sealed record SearchResult(Core.Bodies.CelestialBody? Body, SkyPlace? Place)
{
    public string Name => Body?.Name ?? Place!.Name;
    /// <summary>"  (dwarf planet)", to go after the name.</summary>
    public string KindInWords => $"  ({Body?.Kind switch { null => Place!.Kind, Core.Bodies.BodyKind.DwarfPlanet => "dwarf planet", { } kind => kind.ToString().ToLowerInvariant() }})";
}
