using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Data;

namespace SolarSystem3D.Core.Globes;

/// <summary>Loads embedded feature-name tables and picks the labels worth drawing for a view.</summary>
public static class FeatureNames
{
    private const double DegToRad = Math.PI / 180.0;

    /// <summary>Reads an embedded TSV (header <c>name lat lon_east diameter_km type key</c>); empty if null or missing.</summary>
    public static IReadOnlyList<FeatureName> Load(string? featureFile)
    {
        if (string.IsNullOrWhiteSpace(featureFile)) return Array.Empty<FeatureName>();

        TextReader reader;
        try { reader = CatalogStore.OpenEmbedded(featureFile); }
        catch (InvalidOperationException) { return Array.Empty<FeatureName>(); }

        var list = new List<FeatureName>();
        using (reader)
        {
            string? line = reader.ReadLine(); // header
            while ((line = reader.ReadLine()) != null)
            {
                line = line.TrimEnd('\r', '\n');
                if (line.Length == 0) continue;
                var c = line.Split('\t');
                if (c.Length < 6) continue;
                var inv = CultureInfo.InvariantCulture;
                if (!double.TryParse(c[1], NumberStyles.Float, inv, out double lat)) continue;
                if (!double.TryParse(c[2], NumberStyles.Float, inv, out double lon)) continue;
                if (!double.TryParse(c[3], NumberStyles.Float, inv, out double dia)) continue;
                list.Add(new FeatureName(c[0], lat, lon, dia, c[4], c[5].Trim() == "1"));
            }
        }
        return list;
    }

    /// <summary>How far inside the horizon names stop, so none sits on the foreshortened edge of the visible cap.</summary>
    public const double HorizonMarginDeg = 12;

    /// <summary>
    /// The <c>minCos</c> for <see cref="Facing"/> with the camera <paramref name="cameraDistanceRadii"/> radii from the
    /// body's centre. The camera sees the cap within acos(1/d) of the point below it (a hemisphere only from far away);
    /// names stop <see cref="HorizonMarginDeg"/> inside that, which far away is the original 0.2 (about 78°).
    /// Returns 1 (no names) when the camera is too close for any cap to remain.
    /// </summary>
    public static double MinCosForCamera(double cameraDistanceRadii)
    {
        if (!(cameraDistanceRadii > 1)) return 1;
        double capDeg = Math.Acos(1 / cameraDistanceRadii) / DegToRad - HorizonMarginDeg;
        return capDeg <= 0 ? 1 : Math.Cos(capDeg * DegToRad);
    }

    /// <summary>
    /// Features whose direction from the body centre makes cos &gt; <paramref name="minCos"/> with the camera
    /// direction, key features first, then larger diameter first, at most <paramref name="max"/>.
    /// </summary>
    public static IReadOnlyList<FeatureName> Facing(IReadOnlyList<FeatureName> all, Vector3d cameraDirBodyFixed, int max = 40, double minCos = 0.2)
    {
        double len = Math.Sqrt(cameraDirBodyFixed.X * cameraDirBodyFixed.X + cameraDirBodyFixed.Y * cameraDirBodyFixed.Y + cameraDirBodyFixed.Z * cameraDirBodyFixed.Z);
        if (len == 0 || max <= 0) return Array.Empty<FeatureName>();
        double cx = cameraDirBodyFixed.X / len, cy = cameraDirBodyFixed.Y / len, cz = cameraDirBodyFixed.Z / len;

        return all
            .Where(f =>
            {
                double phi = f.LatDeg * DegToRad, lam = f.LonEastDeg * DegToRad;
                double cosPhi = Math.Cos(phi);
                double dot = cosPhi * Math.Cos(lam) * cx + cosPhi * Math.Sin(lam) * cy + Math.Sin(phi) * cz;
                return dot > minCos;
            })
            .OrderByDescending(f => f.Key)
            .ThenByDescending(f => f.DiameterKm)
            .Take(max)
            .ToList();
    }
}
