using System.Globalization;
using AstroCore.Astronomy;
using AstroCore.Stars;
using SolarSystem3D.Core.Sky;

namespace SolarSystem3D.App.ViewModels;

/// <summary>What the Facts panel says about a star.</summary>
internal static class StarFacts
{
    public static List<(string Label, string Value)> Of(Star star)
    {
        var rows = new List<(string, string)>();
        if (star.Name != "" && star.Designation != "") rows.Add(("Also called", star.Designation));
        rows.Add(("Seen from Earth", new SeenFromEarth(Frames.EclipticFromEquatorial * star.Direction()).InWords));
        rows.Add(("Magnitude", string.Create(CultureInfo.InvariantCulture, $"{star.Magnitude:0.0} (the lower, the brighter)")));
        rows.Add(("Distance", star.DistanceLy is { } ly ? InWords(ly) : "Not known well enough to say"));
        return rows;
    }

    /// <summary>No more digits than are known: far stars are measured to some percent.</summary>
    private static string InWords(double ly) => ly switch
    {
        < 100 => string.Create(CultureInfo.InvariantCulture, $"{ly:0.0} light-years"),
        < 1000 => string.Create(CultureInfo.InvariantCulture, $"About {Math.Round(ly / 10) * 10:N0} light-years"),
        _ => string.Create(CultureInfo.InvariantCulture, $"About {Math.Round(ly / 100) * 100:N0} light-years"),
    };
}
