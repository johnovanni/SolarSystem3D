using System.Globalization;
using AstroCore.Astronomy;

namespace SolarSystem3D.Core.Sky;

/// <summary>
/// The 88 constellations as parts of the sky, with the borders of the International Astronomical Union (Delporte, 1930). They run along lines of right ascension and declination of the year 1875.
/// </summary>
public static class Constellations
{
    private const double Date = 2405889.25855; // B1875.0
    private const double Day = 1440; // minutes of time all round

    /// <summary>A line along a declination, in minutes of time and of arc. All that matters for a place is how many of them lie north of it.</summary>
    private readonly record struct Edge(double FromRa, double Length, double Dec);
    private sealed record Area(string Code, string Name, IReadOnlyList<Edge> Edges, bool HasThePole);

    private static readonly Lazy<IReadOnlyList<Area>> Areas = new(Load);
    private static readonly Matrix3d To1875 = Precession.FromJ2000(Date);

    /// <summary>The constellation in which a direction is.</summary>
    /// <param name="equatorial">Along the axes of the equator of J2000, of any length.</param>
    public static (string Code, string Name) At(Vector3d equatorial)
    {
        var (ra, dec) = In1875(equatorial);
        var area = Areas.Value.First(a => IsIn(a, ra, dec));
        return (area.Code, area.Name);
    }

    internal static int CountAt(Vector3d equatorial)
    {
        var (ra, dec) = In1875(equatorial);
        return Areas.Value.Count(a => IsIn(a, ra, dec));
    }

    private static (double Ra, double Dec) In1875(Vector3d equatorial)
    {
        var v = To1875 * equatorial;
        return (Round(Math.Atan2(v.Y, v.X) * 720 / Math.PI), Math.Atan2(v.Z, Math.Sqrt(v.X * v.X + v.Y * v.Y)) * 10_800 / Math.PI);
    }

    private static double Round(double ra) => (ra % Day + Day) % Day;

    /// <summary>Going north from the place, each line changes between inside and outside. At the pole only Ursa Minor is left.</summary>
    private static bool IsIn(Area area, double ra, double dec)
    {
        bool inside = area.HasThePole;
        foreach (var e in area.Edges) if (e.Dec > dec && Round(ra - e.FromRa) < e.Length) inside = !inside;
        return inside;
    }

    private static List<Area> Load()
    {
        using var stream = typeof(Constellations).Assembly.GetManifestResourceStream("SolarSystem3D.Core.Sky.constellation-borders.tsv")!;
        using var reader = new StreamReader(stream);
        reader.ReadLine();
        var areas = new List<Area>();
        while (reader.ReadLine() is { Length: > 0 } line)
        {
            var cells = line.Split('\t');
            var corners = cells[2].Split(' ').Select(c => c.Split(',')).Select(c => (Ra: double.Parse(c[0], CultureInfo.InvariantCulture), Dec: double.Parse(c[1], CultureInfo.InvariantCulture))).ToArray();
            var edges = new List<Edge>();
            for (int k = 0; k < corners.Length; k++)
            {
                var (a, b) = (corners[k], corners[(k + 1) % corners.Length]);
                if (a.Ra == b.Ra) continue;
                double way = Round(b.Ra - a.Ra);
                edges.Add(way <= Day / 2 ? new(a.Ra, way, a.Dec) : new(b.Ra, Day - way, a.Dec)); // the short way round
            }
            areas.Add(new(cells[0], cells[1], edges, cells[0] == "UMi"));
        }
        return areas;
    }
}
