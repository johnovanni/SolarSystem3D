using System.Globalization;
using AstroCore.Astronomy;
using AstroCore.Orbits;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Orbits;
using SolarSystem3D.Core.SmallWorlds;

namespace SolarSystem3D.Core.Data;

/// <summary>Turns the tab-separated catalog files into <see cref="CelestialBody"/> objects.</summary>
public static class CatalogReader
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static IEnumerable<Dictionary<string, string>> ReadTsv(TextReader reader)
    {
        string[]? header = null;
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            if (line.Length == 0 || line[0] == '#') continue;
            var cells = line.Split('\t');
            if (header is null) { header = cells; continue; }
            var row = new Dictionary<string, string>(header.Length);
            for (int k = 0; k < header.Length; k++)
                row[header[k]] = k < cells.Length ? cells[k].Trim() : "";
            yield return row;
        }
    }

    private static double Num(Dictionary<string, string> row, string key, double fallback = double.NaN) =>
        row.TryGetValue(key, out var s) && double.TryParse(s, NumberStyles.Float, Inv, out double v) ? v : fallback;

    // ---------------------------------------------------------------- satellites

    /// <summary>Reads JPL mean satellite elements and attaches each moon to its parent in <paramref name="system"/>.</summary>
    public static List<NaturalSatellite> ReadSatellites(TextReader reader, SolarSystem system)
    {
        var list = new List<NaturalSatellite>();
        // JPL's table has Puck twice, from two reckonings. The newer one of a moon counts.
        foreach (var row in ReadTsv(reader).GroupBy(r => r["id"]).Select(g => g.MaxBy(r => Num(r, "epoch_jd", 0))!))
        {
            string id = row["id"];
            if (id == "301") continue; // the Moon uses the built-in lunar theory
            var parent = system.Find(row["planet"]);
            if (parent is null) continue;

            string frameName = row["frame"];
            Matrix3d frame;
            string planeName;
            switch (frameName.ToLowerInvariant())
            {
                case "laplace":
                    double ra = Num(row, "pole_ra"), dec = Num(row, "pole_dec");
                    if (double.IsNaN(ra) || double.IsNaN(dec)) (ra, dec) = MajorBodyCatalog.Poles.GetValueOrDefault(parent.Name, (0, 90));
                    frame = Frames.EclipticFromPlaneWithPole(ra, dec);
                    planeName = $"Local Laplace plane of {parent.Name}";
                    break;
                case "equatorial":
                    var pole = MajorBodyCatalog.Poles.GetValueOrDefault(parent.Name, (0, 90));
                    frame = Frames.EclipticFromPlaneWithPole(pole.Item1, pole.Item2);
                    planeName = $"{parent.Name} equator";
                    break;
                default:
                    frame = Matrix3d.Identity;
                    planeName = "J2000 ecliptic";
                    break;
            }

            double period = Num(row, "P_days");
            double a = Num(row, "a_km");
            if (!(period > 0) || !(a > 0)) continue;

            // Prefer the phase and rate calibrated against JPL Horizons (see tools/calibrate_satellites.py).
            double mFit = Num(row, "M_fit_deg"), nFit = Num(row, "n_fit_deg_d");
            bool calibrated = !double.IsNaN(mFit) && !double.IsNaN(nFit);
            // The figures of the outer moons and of Pluto's small ones are those of tools/fit_outer_moons.py.
            bool isSmallPlutos = parent.Id == "999" && id != "901";
            (double, double, double)? swing = Num(row, "swing_deg") is var size && double.IsNaN(size) ? null : (size, Num(row, "swing_yr"), Num(row, "swing_phase_deg"));
            string? source = !calibrated || !(isSmallPlutos || Num(row, "i_deg", 0) > 90 || frameName.Equals("ecliptic", StringComparison.OrdinalIgnoreCase)) ? null
                : "Fitted to JPL Horizons, 1950 to 2050" + (isSmallPlutos ? ", about the common center of Pluto and Charon" : "");
            var own = KeplerOrbit.ForSatellite(a, Num(row, "e", 0), Num(row, "w_deg", 0), calibrated ? mFit : Num(row, "M_deg", 0),
                Num(row, "i_deg", 0), Num(row, "node_deg", 0), period, Num(row, "Papsis_yr", 0), Num(row, "Pnode_yr", 0),
                Num(row, "epoch_jd", AstroTime.J2000), frame, planeName, calibrated ? nFit : null, source, swing);
            // Pluto's small moons go round Pluto and Charon together (SS-061). Charon comes before them in the table.
            IOrbitModel orbit = isSmallPlutos ? new PairMoonOrbit(own, list.First(m => m.Id == "901").Orbit!) : own;
            // The moons the Voyagers passed are where JPL has them during the flybys.
            if (int.TryParse(id, NumberStyles.None, Inv, out int naifId) && PathData.Default.Contains(naifId))
                orbit = new FlybyMoonOrbit(PathData.Default.Track(naifId), orbit, MoonPull.On(parent.Name, naifId));

            // "~9" is a size reckoned from the moon's brightness.
            bool estimate = row.GetValueOrDefault("radius_km", "").StartsWith('~');
            if (estimate) row["radius_km"] = row["radius_km"][1..];
            double radius = Num(row, "radius_km");
            if (double.IsNaN(radius)) (radius, estimate) = (5, true);
            list.Add(new NaturalSatellite(id, FormatSatelliteName(row["name"]), radius, parent, orbit, estimate)
            {
                ColorArgb = id == "606" ? 0xFFD9A54E : 0xFFC8C8C8, // Titan is orange with haze; the others are gray until their maps show
                IsIrregular = frameName.Equals("ecliptic", StringComparison.OrdinalIgnoreCase),
            });
        }
        return list;
    }

    private static readonly System.Text.RegularExpressions.Regex ProvisionalMoon =
        new(@"^S(\d{4})_([A-Z])_(\d+)$", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>Turns JPL's "S2004_S_42" into the conventional provisional designation "S/2004 S 42".</summary>
    public static string FormatSatelliteName(string raw)
    {
        var m = ProvisionalMoon.Match(raw.Trim());
        return m.Success ? $"S/{m.Groups[1].Value} {m.Groups[2].Value} {m.Groups[3].Value}" : raw.Trim().Replace('_', ' ');
    }

    // ---------------------------------------------------------------- asteroids

    /// <summary>Converts an SBDB "full_name" such as "     4 Vesta (A807 FA)" into "4 Vesta".</summary>
    public static string CleanAsteroidName(string fullName)
    {
        string s = fullName.Trim();
        if (s.StartsWith('(') && s.EndsWith(')')) return s[1..^1];
        int p = s.IndexOf(" (", StringComparison.Ordinal);
        return p > 0 ? s[..p] : s;
    }

    /// <summary>Diameter from absolute magnitude assuming a geometric albedo of 0.14.</summary>
    public static double EstimateDiameterKm(double h) => 1329.0 / Math.Sqrt(0.14) * Math.Pow(10, -h / 5);

    /// <summary>
    /// Reads SBDB asteroid rows. Known dwarf planets are returned separately as <see cref="DwarfPlanet"/>s. The asteroids that a spacecraft passes
    /// (<see cref="MissionSmallBodies"/>) are where JPL has them. A downloaded catalog may leave out a faint one: then it is taken from the built-in catalog, so
    /// that it is always there.
    /// </summary>
    public static (List<Asteroid> Asteroids, List<DwarfPlanet> DwarfPlanets) ReadAsteroids(TextReader reader) => ReadAsteroids(reader, PathData.Default);

    /// <param name="paths">Where the tracks of the asteroids that a spacecraft passes are.</param>
    /// <param name="builtIn">A catalog to take from what the first one lacks of them: the built-in one, unless given.</param>
    internal static (List<Asteroid> Asteroids, List<DwarfPlanet> DwarfPlanets) ReadAsteroids(TextReader reader, PathData paths, string? builtIn = null)
    {
        var (asteroids, dwarfs) = ReadAsteroidRows(reader, paths);
        var missing = MissionSmallBodies.Asteroids.Where(b => asteroids.All(a => a.Id != b.Id)).Select(b => b.Id).ToHashSet();
        if (missing.Count > 0)
            asteroids.AddRange(ReadAsteroidRows(new StringReader(builtIn ?? BuiltInPassedRows.Value), paths).Asteroids.Where(a => missing.Contains(a.Id)));
        asteroids.AddRange(MissionSmallBodies.CompanionsOf(asteroids, paths).ToList());
        return (asteroids, dwarfs);
    }

    /// <summary>How many bodies the app can read in a catalog, with nothing added from the built-in one.</summary>
    internal static int CountAsteroids(TextReader reader)
    {
        var (asteroids, dwarfs) = ReadAsteroidRows(reader, PathData.Default);
        return asteroids.Count + dwarfs.Count;
    }

    internal static int CountComets(TextReader reader) => ReadCometRows(reader, PathData.Default).Count;

    /// <summary>The rows of one catalog, and nothing else.</summary>
    private static (List<Asteroid> Asteroids, List<DwarfPlanet> DwarfPlanets) ReadAsteroidRows(TextReader reader, PathData paths)
    {
        var asteroids = new List<Asteroid>();
        var dwarfs = new List<DwarfPlanet>();
        var seen = new HashSet<string>();
        foreach (var row in ReadTsv(reader))
        {
            string id = row["spkid"];
            if (id == MajorBodyCatalog.PlutoSpkId || !seen.Add(id)) continue;
            double a = Num(row, "a"), e = Num(row, "e");
            if (double.IsNaN(a) || double.IsNaN(e) || e >= 1 || a <= 0) continue; // skip open-orbit "asteroids"

            var orbit = KeplerOrbit.FromMeanAnomaly(a, e, Num(row, "i"), Num(row, "om"), Num(row, "w"), Num(row, "ma"), Num(row, "epoch"));
            string cls = row.GetValueOrDefault("class", "AST");

            if (MajorBodyCatalog.DwarfPlanets.TryGetValue(id, out var dp))
            {
                var place = MissionSmallBodies.Find(id) is { } visited ? MissionSmallBodies.Orbit(visited, orbit, paths) : orbit;
                dwarfs.Add(new DwarfPlanet(id, dp.Name, dp.RadiusKm, place, dp.Iau, cls) { ColorArgb = dp.Color });
                continue;
            }

            double h = Num(row, "H", 15);
            if (MissionSmallBodies.Find(id) is { } passed)
            {
                asteroids.Add(new Asteroid(id, CleanAsteroidName(row["name"]), passed.MeanRadiusKm, MissionSmallBodies.Orbit(passed, orbit, paths), h, cls, radiusIsEstimate: false));
                continue;
            }
            double d = Num(row, "diameter");
            bool estimate = double.IsNaN(d);
            if (estimate) d = EstimateDiameterKm(h);
            asteroids.Add(new Asteroid(id, CleanAsteroidName(row["name"]), d / 2, orbit, h, cls, estimate));
        }
        return (asteroids, dwarfs);
    }

    /// <summary>The header of the built-in asteroid catalog and its rows of the asteroids that a spacecraft passes.</summary>
    private static readonly Lazy<string> BuiltInPassedRows = new(() => RowsOf(CatalogStore.AsteroidsFile, MissionSmallBodies.Asteroids));

    private static readonly Lazy<string> BuiltInPassedComets = new(() => RowsOf(CatalogStore.CometsFile, MissionSmallBodies.Comets));

    private static string RowsOf(string file, IReadOnlyList<SmallWorld> worlds)
    {
        using var reader = CatalogStore.OpenEmbedded(file);
        var rows = new List<string> { reader.ReadLine()! };
        while (reader.ReadLine() is { } line)
            if (line.Split('\t', 2)[0] is var id && worlds.Any(w => w.Id == id)) rows.Add(line);
        return rows.Count == 1 + worlds.Count ? string.Join('\n', rows) : throw new InvalidDataException($"The built-in {file} lacks a world that a spacecraft passes.");
    }

    // ---------------------------------------------------------------- comets

    /// <summary>
    /// Reads SBDB comet rows. A comet that a spacecraft visits (<see cref="MissionSmallBodies"/>) is where JPL has it in the years of the mission. If the catalog
    /// leaves it out, it is taken from the built-in one.
    /// </summary>
    public static List<Comet> ReadComets(TextReader reader) => ReadComets(reader, PathData.Default);

    /// <param name="paths">Where the tracks of the comets that a spacecraft visits are.</param>
    internal static List<Comet> ReadComets(TextReader reader, PathData paths)
    {
        var comets = ReadCometRows(reader, paths);
        if (MissionSmallBodies.Comets.Any(w => comets.All(c => c.Id != w.Id)))
            comets.AddRange(ReadCometRows(new StringReader(BuiltInPassedComets.Value), paths).Where(c => comets.All(x => x.Id != c.Id)).ToList());
        return comets;
    }

    private static List<Comet> ReadCometRows(TextReader reader, PathData paths)
    {
        var list = new List<Comet>();
        var seen = new HashSet<string>();
        foreach (var row in ReadTsv(reader))
        {
            string id = row["spkid"];
            if (!seen.Add(id)) continue;
            double q = Num(row, "q"), e = Num(row, "e"), tp = Num(row, "tp");
            if (double.IsNaN(q) || double.IsNaN(e) || double.IsNaN(tp) || q <= 0) continue;
            var orbit = KeplerOrbit.FromPerihelion(q, e, Num(row, "i"), Num(row, "om"), Num(row, "w"), tp);
            double d = Num(row, "diameter");
            double radius = double.IsNaN(d) ? 2.0 : d / 2;
            IOrbitModel place = orbit;
            // JPL's catalog has Halley's Comet as it was in 1968. Should it bring newer figures one day, they count.
            if (id == MissionSmallBodies.HalleyId && Math.Abs(tp - 2446470) < 30)
            {
                var halley = ChangingOrbit.OfHalley(orbit);
                (place, orbit) = (halley, halley.Latest);
            }
            if (MissionSmallBodies.Find(id) is { } visited) (radius, place) = (visited.MeanRadiusKm, MissionSmallBodies.Orbit(visited, place, paths));
            list.Add(new Comet(id, row["name"].Trim(), radius, place, row.GetValueOrDefault("class", "COM"), orbit) { ColorArgb = 0xFF7FE8FF });
        }
        return list;
    }
}
