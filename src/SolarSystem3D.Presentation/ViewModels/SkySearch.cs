using System.Globalization;
using System.Text;
using AstroCore.Stars;

namespace SolarSystem3D.App.ViewModels;

/// <summary>Finds stars, constellations and the way the Sun goes by their names.</summary>
internal static class SkySearch
{
    private const StringComparison Any = StringComparison.OrdinalIgnoreCase;
    private static readonly string[] Greek =
        ["alpha", "beta", "gamma", "delta", "epsilon", "zeta", "eta", "theta", "iota", "kappa", "lambda", "mu", "nu", "xi", "omicron", "pi", "rho", "sigma", "tau", "upsilon", "phi", "chi", "psi", "omega"];
    private const string Letters = "αβγδεζηθικλμνξοπρστυφχψω";

    /// <summary>What has the text in its name, with how well it fits: 1 the whole name, 3 the beginning of a word of it, 4 any other part. So are bodies ranked too.</summary>
    /// <remarks>A star without a name is found by the beginning of its designation only: "Her" would bring up every star of Hercules.</remarks>
    public static IEnumerable<(SkyPlace Place, int Rank)> Find(StarSet? set, string text)
    {
        string plain = Plain(text.Trim());
        if (plain == "") yield break;
        foreach (var way in new[] { SunsWayPlace.Apex, SunsWayPlace.Antapex })
            if (Rank(way.Name, plain) is { } rank) yield return (way, rank);
        if (set is null) yield break;
        foreach (var figure in set.Figures)
            if ((figure.Code.Equals(plain, Any) ? 1 : Rank(Plain(figure.Name), plain)) is { } rank) yield return (new FigurePlace(figure, set), rank);
        string designation = WithGreek(plain);
        foreach (var star in set.Stars)
        {
            int? rank = star.Name == "" ? null : Rank(Plain(star.Name), plain);
            if (Plain(star.Designation) is var full && full.StartsWith(designation, Any)) rank = Math.Min(rank ?? 9, full.Length == designation.Length ? 1 : 3);
            if (rank is { } fits) yield return (new StarPlace(star), fits);
        }
    }

    private static int? Rank(string name, string text)
    {
        int at = name.IndexOf(text, Any);
        return at < 0 ? null : name.Length == text.Length ? 1 : at == 0 || name.Contains(" " + text, Any) ? 3 : 4;
    }

    /// <summary>"alpha cen" is α Centauri.</summary>
    private static string WithGreek(string text)
    {
        int end = text.IndexOf(' '), k = end < 0 ? -1 : Array.FindIndex(Greek, g => text[..end].Equals(g, Any));
        return k < 0 ? text : Letters[k] + text[end..];
    }

    /// <summary>Without accents, which few keyboards have: Boötes is found as Bootes.</summary>
    private static string Plain(string text)
    {
        if (text.All(char.IsAscii)) return text;
        return string.Concat(text.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));
    }
}
