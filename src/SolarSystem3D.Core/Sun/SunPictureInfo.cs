using System.Globalization;
using System.Text.Json;

namespace SolarSystem3D.Core.Sun;

/// <summary>What Helioviewer's getClosestImage says about one picture.</summary>
/// <param name="NativeScale">Arcseconds per pixel of the source image.</param>
/// <param name="NativeRsunPx">Solar radius in source pixels.</param>
public sealed record SunPictureInfo(long Id, DateTime TakenUtc, SunSource Source, double NativeScale, double NativeRsunPx)
{
    /// <summary>Parses a getClosestImage reply (fields id, date "yyyy-MM-dd HH:mm:ss" UTC, name, scale, rsun).</summary>
    public static SunPictureInfo Parse(string getClosestImageJson)
    {
        using var doc = JsonDocument.Parse(getClosestImageJson);
        var r = doc.RootElement;
        long id = r.GetProperty("id").ValueKind == JsonValueKind.String
            ? long.Parse(r.GetProperty("id").GetString()!, CultureInfo.InvariantCulture)
            : r.GetProperty("id").GetInt64();
        var taken = DateTime.ParseExact(r.GetProperty("date").GetString()!, "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        string name = r.GetProperty("name").GetString() ?? "";
        var source = name.StartsWith("MDI", StringComparison.OrdinalIgnoreCase) ? SunSource.SohoMdi
            : name.StartsWith("HMI", StringComparison.OrdinalIgnoreCase) ? SunSource.SdoHmi : SunSource.None;
        return new SunPictureInfo(id, taken, source, Num(r, "scale"), Num(r, "rsun"));
    }

    private static double Num(JsonElement r, string name)
    {
        var e = r.GetProperty(name);
        return e.ValueKind == JsonValueKind.String ? double.Parse(e.GetString()!, CultureInfo.InvariantCulture) : e.GetDouble();
    }

    /// <summary>Solar radius in pixels of an image requested at <paramref name="imageScale"/> arcsec per pixel.</summary>
    public double RadiusPx(double imageScale) => NativeRsunPx * NativeScale / imageScale;
}
