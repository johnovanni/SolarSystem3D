using System.Globalization;
using System.Text.Json;
using AstroCore.Astronomy;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>What the tests of the missions to small worlds share: the app's system, and the dates that the path tools took straight from the agencies' files.</summary>
internal static class SmallWorldReference
{
    public const double AuKm = 149_597_870.7;

    private static readonly Lazy<SolarSystem> Shared = new(() =>
        new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _));

    public static SolarSystem Sky => Shared.Value;

    public static JsonElement Load(string mission) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Missions", mission + "-reference.json"))).RootElement;

    public static DateTime Utc(string utc) => DateTime.Parse(utc, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
    public static double Jd(string utc) => AstroTime.ToJulianDayTT(Utc(utc));
    public static Vector3d Km(JsonElement list) => new(list[0].GetDouble(), list[1].GetDouble(), list[2].GetDouble());

    /// <summary>
    /// Every date of a reference file: the path has the same center and label, and is as far from the source as the tool says that its joins moved it. The rest is the fit: 1.5 times what the tool
    /// allows. That is 10 km from the Sun, 1 km from a planet, and beside a small world a ten-thousandth of the distance, or <paramref name="leastKm"/> where that is more.
    /// </summary>
    public static void PathsMatch(string mission, ITestOutputHelper output, double leastKm = 0.005)
    {
        var worst = new SortedDictionary<string, double>(StringComparer.Ordinal);
        foreach (var r in Load(mission).GetProperty("rows").EnumerateArray())
        {
            int id = r.GetProperty("id").GetInt32();
            var track = PathData.Default.Track(id);
            double jd = r.GetProperty("jdTdb").GetDouble(), moved = r.GetProperty("movedKm").GetDouble();
            var source = new Vector3d(r.GetProperty("xKm").GetDouble(), r.GetProperty("yKm").GetDouble(), r.GetProperty("zKm").GetDouble());
            string center = r.GetProperty("center").GetInt32().ToString(CultureInfo.InvariantCulture), label = r.GetProperty("label").GetString()!;
            Assert.Equal(center, track.CenterIdAt(jd));
            Assert.Equal(label, track.LabelAt(jd).Text());
            double off = Math.Abs((track.RelativeAt(jd) * AuKm - source).Length - moved);
            string key = $"{id}, {label}, from {center}";
            worst[key] = Math.Max(worst.GetValueOrDefault(key), off);
            Assert.InRange(off, 0, 1.5 * (center == "10" ? 10 : center.Length == 3 ? 1 : Math.Min(1, Math.Max(leastKm, 1e-4 * source.Length))));
        }
        foreach (var (key, km) in worst) output.WriteLine($"{key}: {1000 * km:F1} m");
        foreach (var r in Load(mission).GetProperty("worlds").EnumerateArray())
        {
            var there = new Vector3d(r.GetProperty("xKm").GetDouble(), r.GetProperty("yKm").GetDouble(), r.GetProperty("zKm").GetDouble());
            string body = r.GetProperty("id").GetInt32().ToString(CultureInfo.InvariantCulture);
            Assert.InRange((Sky.PositionAt(body, r.GetProperty("jdTdb").GetDouble()) * AuKm - there).Length, 0, 20);
        }
    }

    /// <summary>An event stands at the closest approach of the path, and its distance is the path's and, within 1%, the published one. Returns the distance in km.</summary>
    /// <param name="fromSurface">Whether the distance is from the surface, and not from the center.</param>
    /// <param name="aboveRadiusKm">For a published height above a planet's greatest radius: that radius. The app's own heights are above the ground below.</param>
    public static double ClosestApproach(Mission m, string name, double publishedKm, bool fromSurface, double? aboveRadiusKm = null)
    {
        var e = m.Events.Single(x => x.Name == name);
        var craft = Spacecraft.For(m.CraftFor(e.CraftId), Sky);
        var body = Sky.Body(e.LookAtBodyId!);
        double Away(DateTime utc) => (craft.PositionAt(AstroTime.ToJulianDayTT(utc)) - craft.BodyPositionAt(body.Id, AstroTime.ToJulianDayTT(utc))).Length * AuKm; // Halley's Comet too, which is where JPL has it only for a craft that flies to it
        double km = fromSurface ? SurfaceHeight.Km(body, craft.PositionAt(AstroTime.ToJulianDayTT(e.Utc)), e.Utc) : Away(e.Utc);
        Assert.InRange((aboveRadiusKm is { } radius ? Away(e.Utc) - radius : km) / publishedKm, 0.99, 1.01);
        Assert.True(Away(e.Utc) <= Away(e.Utc.AddMinutes(-1)) && Away(e.Utc) <= Away(e.Utc.AddMinutes(1)), $"{name} is not at the closest approach.");
        double step = km >= 1_000 ? 10 : 1;
        string Said(double x, double to) => string.Create(CultureInfo.InvariantCulture, $"{Math.Round(x / to) * to:N0} km");
        // The path's own, or the published one, which the path is within 1% of.
        Assert.True(new[] { Said(km, step), Said(km, 10 * step), Said(publishedKm, 1), Said(publishedKm, 10) }.Any(x => e.Message.Contains(x, StringComparison.Ordinal)), $"{name}: {km:F1} km, but it says: {e.Message}");
        return km;
    }
}
