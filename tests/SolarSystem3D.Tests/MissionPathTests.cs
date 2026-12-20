using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using AstroCore.Astronomy;
using AstroCore.Bodies;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using SolarSystem3D.Core.Orbits;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>
/// The Voyager paths and the moons they passed, as the app reads them. The reference vectors come straight from NASA's files and JPL Horizons
/// (tools/missions/build_paths.py reference). The label dates and flyby values are stated here, from the plan's tables.
/// </summary>
public class MissionPathTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7, Second = 1 / 86400.0;
    private const int Voyager1 = -31, Voyager2 = -32;

    private static readonly Lazy<SolarSystem> LazySystem = new(() =>
        new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _));

    private static readonly Lazy<JsonElement> Reference = new(() =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Missions", "voyager-reference.json"))).RootElement);

    public static TheoryData<int> VisitedMoons => new()
    {
        501, 502, 503, 504, 505, 601, 602, 603, 604, 605, 606, 607, 608, 701, 702, 703, 704, 705, 801,
    };

    /// <summary>Julian date of a calendar date, in the same time scale.</summary>
    private static double Jd(string date) => AstroTime.ToJulianDayUtc(Utc(date));

    private static DateTime Utc(string date) =>
        DateTime.Parse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    private static CelestialBody Body(int id) => Body(id.ToString(CultureInfo.InvariantCulture));
    private static CelestialBody Body(string id) => LazySystem.Value.MajorBodies.Single(b => b.Id == id);

    /// <summary>Where the app puts a body at a date, from the Sun, in AU.</summary>
    private static Vector3d PositionOf(CelestialBody body, double jd) =>
        body.RelativePositionAt(jd) + (body.Parent is null ? Vector3d.Zero : PositionOf(body.Parent, jd));

    private static Vector3d CraftAt(int craft, double jd) =>
        PathData.Default.Track(craft).HeliocentricAt(jd, id => PositionOf(Body(id), jd));

    private static (int Id, double Jd, Vector3d Km) Row(JsonElement r) => (r.GetProperty("id").GetInt32(), r.GetProperty("jdTdb").GetDouble(),
        new Vector3d(r.GetProperty("xKm").GetDouble(), r.GetProperty("yKm").GetDouble(), r.GetProperty("zKm").GetDouble()));

    private static byte[] FileBytes()
    {
        var assembly = typeof(PathData).Assembly;
        using var stream = assembly.GetManifestResourceStream(assembly.GetManifestResourceNames().Single(n => n.EndsWith(".voyager.paths")))!;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    /// <summary>The start and end of every piece of a track, read here from the file itself.</summary>
    private static List<(double Start, double End)> Pieces(int id)
    {
        using var reader = new BinaryReader(new MemoryStream(FileBytes()));
        reader.ReadBytes(8);
        for (int tracks = reader.ReadInt32(); tracks > 0; tracks--)
        {
            int track = reader.ReadInt32(), count = reader.ReadInt32();
            var pieces = new List<(double, double)>();
            for (int k = 0; k < count; k++)
            {
                pieces.Add((reader.ReadDouble(), reader.ReadDouble()));
                reader.ReadBytes(8);
                reader.ReadBytes(3 * 8 * (reader.ReadInt32() + 1));
            }
            if (track == id) return pieces;
        }
        throw new ArgumentException($"No track {id}");
    }

    // ------------------------------------------------------------------ positions

    /// <summary>
    /// The promise is 100 km near planets and 10,000 km in cruise. Tracked and predicted pieces must do better, as the tool does:
    /// 2 km and 1,000 km. Approximate rows near a join include the recorded correction, so they get the promise itself.
    /// </summary>
    [Fact]
    public void TrackedPiecesMatchNasa()
    {
        var worst = new SortedDictionary<string, (int Count, double Km)>();
        foreach (var r in Reference.Value.GetProperty("rows").EnumerateArray())
        {
            var (id, jd, km) = Row(r);
            string center = r.GetProperty("center").GetInt32().ToString(CultureInfo.InvariantCulture), label = r.GetProperty("label").GetString()!;
            var track = PathData.Default.Track(id);
            Assert.Equal(center, track.CenterIdAt(jd));
            Assert.Equal(label, track.LabelAt(jd).Text());

            double off = (track.RelativeAt(jd) * AuKm - km).Length;
            bool near = center != "10";
            double limit = label.StartsWith("Approximate") ? near ? 100 : 10_000 : near ? 2 : 1_000;
            Assert.True(off < limit, $"{id} at {jd}: {off:N1} km off, limit {limit:N0}");
            string group = $"{id} {label}, {(near ? "near a planet" : "cruise")}";
            var (count, most) = worst.GetValueOrDefault(group);
            worst[group] = (count + 1, Math.Max(most, off));
        }
        foreach (var (group, (count, km)) in worst) output.WriteLine($"{group}: {count} dates, worst {km:N2} km");
        Assert.Equal(200, worst.Values.Sum(w => w.Count));
    }

    /// <summary>Inside a window the app's own moon is where JPL has it. (The day on each side of a window is for easing.)</summary>
    [Theory]
    [MemberData(nameof(VisitedMoons))]
    public void VisitedMoonsMatchHorizonsInsideTheWindow(int id)
    {
        var track = PathData.Default.Track(id);
        var moon = Body(id);
        double worst = 0, worstOutside = 0;
        int count = 0;
        foreach (var (_, jd, km) in Reference.Value.GetProperty("moons").EnumerateArray().Select(Row).Where(r => r.Id == id))
        {
            Assert.Equal(moon.Parent!.Id, track.CenterIdAt(jd));
            Assert.True((track.RelativeAt(jd) * AuKm - km).Length < 2);
            double off = (moon.RelativePositionAt(jd) * AuKm - km).Length;
            if (!track.Stretches.Any(s => s.Start + 1 <= jd && jd <= s.End - 1)) { worstOutside = Math.Max(worstOutside, off); continue; }
            worst = Math.Max(worst, off);
            count++;
        }
        output.WriteLine($"{moon.Name}: {count} dates in the window, worst {worst:N2} km; while easing {worstOutside:N0} km");
        Assert.True(count >= 10);
        Assert.True(worst < 2, $"{moon.Name} is {worst:N1} km off");
    }

    /// <summary>The plan's flyby table, from the UTC on the clock, with the planets and moons the app draws.</summary>
    [Theory]
    [InlineData(Voyager1, 599, "1979-03-05 12:04", 348_892)]
    [InlineData(Voyager1, 501, "1979-03-05 15:13", 20_570)]
    [InlineData(Voyager1, 606, "1980-11-12 05:40", 6_503)]
    [InlineData(Voyager1, 699, "1980-11-12 23:46", 184_141)]
    [InlineData(Voyager2, 599, "1979-07-09 22:29", 721_673)]
    [InlineData(Voyager2, 503, "1979-07-09 07:14", 62_127)]
    [InlineData(Voyager2, 699, "1981-08-26 03:24", 161_126)]
    [InlineData(Voyager2, 799, "1986-01-24 17:59", 107_153)]
    [InlineData(Voyager2, 705, "1986-01-24 17:03", 28_243)]
    [InlineData(Voyager2, 899, "1989-08-25 03:56", 29_246)]
    [InlineData(Voyager2, 801, "1989-08-25 09:10", 39_734)]
    public void FlybyDistancesAndTimesAreRight(int craft, int bodyId, string utc, double centerKm)
    {
        var body = Body(bodyId);
        Vector3d Craft(DateTime t) => CraftAt(craft, AstroTime.ToJulianDayTT(t));
        double Distance(DateTime t) => (Craft(t) - PositionOf(body, AstroTime.ToJulianDayTT(t))).Length * AuKm;

        var closest = Enumerable.Range(-2400, 4801).Select(s => Utc(utc).AddSeconds(s)).MinBy(Distance);
        double km = Distance(closest), height = SurfaceHeight.Km(body, Craft(closest), closest);
        output.WriteLine($"{craft} {body.Name} {closest:yyyy-MM-dd HH:mm:ss} UTC: {km:N0} km from center, {height:N0} km up");
        Assert.InRange(km, centerKm * 0.99, centerKm * 1.01);
        Assert.InRange((closest - Utc(utc)).TotalSeconds, -60, 60);
    }

    /// <summary>
    /// Across every joint between pieces, including those where the center changes, the craft goes on from where it was: its position a second
    /// before, carried on at the speed it had, meets its position a second after, carried back.
    /// </summary>
    [Theory]
    [InlineData(Voyager1)]
    [InlineData(Voyager2)]
    public void TheCraftNeverJumps(int craft)
    {
        var pieces = Pieces(craft);
        double worst = 0, worstJd = 0;
        for (int k = 1; k < pieces.Count; k++)
        {
            double jd = pieces[k].Start;
            Assert.Equal(pieces[k - 1].End, jd);
            double jump = JumpKm(t => CraftAt(craft, t), jd);
            if (jump > worst) (worst, worstJd) = (jump, jd);
        }
        output.WriteLine($"{craft}: {pieces.Count - 1} joints, worst {worst:N2} km at {AstroTime.FromJulianDayUtc(worstJd):yyyy-MM-dd HH:mm}");
        Assert.True(worst < 50, $"{craft} jumps {worst:N0} km at {worstJd}");
    }

    private static double JumpKm(Func<double, Vector3d> position, double jd)
    {
        Vector3d before = position(jd - Second), after = position(jd + Second);
        var carriedOn = before + (before - position(jd - 2 * Second));
        var carriedBack = after - (position(jd + 2 * Second) - after);
        return (carriedOn - carriedBack).Length * AuKm;
    }

    // ------------------------------------------------------------------ labels, centers and limits

    // The plan's table of sources: from when (TDB), and what that piece is.
    private static readonly (int Craft, string From, string Label)[] LabelTable =
    {
        (Voyager1, "1977-09-05 13:59:25", "Approximate (JPL design path)"),
        (Voyager1, "1979-02-01", "Tracked"),
        (Voyager1, "1979-03-19", "Approximate (JPL design path)"),
        (Voyager1, "1980-08-07", "Tracked"),
        (Voyager1, "1980-11-20", "Approximate (JPL design path)"),
        (Voyager1, "1981-01-01", "Tracked"),
        (Voyager1, "1992-04-24", "Predicted"),
        (Voyager2, "1977-08-20 15:32:33", "Approximate (JPL design path)"),
        (Voyager2, "1979-06-04 17:00", "Tracked"),
        (Voyager2, "1979-07-21", "Approximate (JPL design path)"),
        (Voyager2, "1981-06-08", "Tracked"),
        (Voyager2, "1981-09-22", "Approximate (JPL design path)"),
        (Voyager2, "1985-08-22", "Tracked"),
        (Voyager2, "1986-02-14", "Approximate (JPL design path)"),
        (Voyager2, "1988-11-13", "Tracked"),
        (Voyager2, "1989-10-01", "Tracked"),
        (Voyager2, "1992-10-30", "Predicted"),
    };

    [Fact]
    public void LabelsMatchTheTable()
    {
        Assert.Equal(17, LabelTable.Length);
        for (int k = 0; k < LabelTable.Length; k++)
        {
            var (craft, from, label) = LabelTable[k];
            bool last = k + 1 == LabelTable.Length || LabelTable[k + 1].Craft != craft;
            double start = Jd(from), end = Jd(last ? "2050-01-01" : LabelTable[k + 1].From);
            var track = PathData.Default.Track(craft);
            foreach (double jd in new[] { start, start + 60 * Second, (start + end) / 2, end - 60 * Second })
                Assert.True(track.LabelAt(jd).Text() == label, $"{craft} from {from}: {track.LabelAt(jd).Text()} at {jd}");
        }
    }

    [Fact]
    public void OnlyTrackedAndTrackedByVolunteersAreSolid()
    {
        Assert.True(PathLabel.Tracked.IsSolid());
        Assert.True(PathLabel.TrackedByVolunteers.IsSolid());
        Assert.False(PathLabel.Approximate.IsSolid());
        Assert.False(PathLabel.Predicted.IsSolid());
        Assert.False(PathLabel.Calculated.IsSolid());
        Assert.Equal(new[] { "Tracked", "Approximate (JPL design path)", "Predicted", "Calculated", "Tracked by volunteers, unofficial", "Approximate (old NASA files)" }, Enum.GetValues<PathLabel>().Select(l => l.Text()));
    }

    /// <summary>The label for the Pioneers' old files: its number in a path file is 5, it is dashed, and its words are the plan's.</summary>
    [Fact]
    public void OldArchiveIsDashedAndSaysSo()
    {
        double start = Jd("1973-12-01"), end = Jd("1973-12-08");
        var track = PathData.Load(new MemoryStream(PathFile((-23, [(start, end, 599, 5, new Vector3d(1, 2, 3))]))), "pioneer.paths").Track(-23);
        Assert.Equal(PathLabel.OldArchive, track.LabelAt(start + 1));
        Assert.False(PathLabel.OldArchive.IsSolid());
        Assert.Equal("Approximate (old NASA files)", PathLabel.OldArchive.Text());
        Assert.Equal("NASA rebuilt this path from old files for its archive, and says how they were made is not well known.", PathLabel.OldArchive.Accuracy());
    }

    [Theory]
    [InlineData(Voyager1, "399 10 599 10 10 699 10 10 10")]
    [InlineData(Voyager2, "399 10 599 10 10 699 10 10 799 10 10 899 10 10")]
    public void StretchesCoverTheCraftsPathWithoutGaps(int craft, string centers)
    {
        var track = PathData.Default.Track(craft);
        var stretches = track.Stretches;
        Assert.Equal(centers, string.Join(' ', stretches.Select(s => s.CenterId)));
        Assert.Equal(track.StartJd, stretches[0].Start);
        Assert.Equal(track.EndJd, stretches[^1].End);
        Assert.Equal(Jd("2050-01-01"), track.EndJd);
        Assert.All(stretches.Zip(stretches.Skip(1)), p => Assert.Equal(p.First.End, p.Second.Start));
        foreach (var (start, end, label, center) in stretches)
        {
            foreach (double jd in new[] { start, (start + end) / 2, end - Second })
            {
                Assert.Equal(label, track.LabelAt(jd));
                Assert.Equal(center, track.CenterIdAt(jd));
            }
        }
    }

    [Fact]
    public void AMoonsTrackHasAGapBetweenTheFlybys()
    {
        var io = PathData.Default.Track(501);
        Assert.Equal(5 + 12 + 16, io.Stretches.Count); // the Pioneers, the Voyagers and New Horizons, one each, twelve passes of Galileo and sixteen of Juno
        Assert.True(io.Covers(Jd("1979-03-05")));
        Assert.False(io.Covers(Jd("1979-05-01")));
        Assert.True(io.Covers(Jd("1979-07-09")));
        Assert.Throws<ArgumentOutOfRangeException>(() => io.RelativeAt(Jd("1979-05-01")));
    }

    [Fact]
    public void OutsideTheTrackThrows()
    {
        var track = PathData.Default.Track(Voyager1);
        Assert.True(track.Covers(track.StartJd));
        Assert.True(track.Covers(track.EndJd));
        _ = track.RelativeAt(track.StartJd);
        _ = track.RelativeAt(track.EndJd);
        foreach (double jd in new[] { track.StartJd - Second, track.EndJd + Second, Jd("1900-01-01"), double.NaN, double.PositiveInfinity })
        {
            Assert.False(track.Covers(jd));
            Assert.Throws<ArgumentOutOfRangeException>(() => track.RelativeAt(jd));
            Assert.Throws<ArgumentOutOfRangeException>(() => track.LabelAt(jd));
            Assert.Throws<ArgumentOutOfRangeException>(() => track.CenterIdAt(jd));
            Assert.Throws<ArgumentOutOfRangeException>(() => track.HeliocentricAt(jd, _ => Vector3d.Zero));
        }
        Assert.False(PathData.Default.Contains(999));
        Assert.Throws<ArgumentException>(() => PathData.Default.Track(999));
    }

    [Fact]
    public void DamagedFileIsRefusedByName()
    {
        byte[] good = FileBytes();
        _ = PathData.Load(new MemoryStream(good), "good.paths");

        byte[] oneBit = (byte[])good.Clone();
        oneBit[good.Length / 2] ^= 1;
        // Wrong contents under a checksum that matches them.
        byte[] Signed(byte[] content) => content.Concat(SHA256.HashData(content)).ToArray();
        byte[] cutShort = Signed(good[..^1000]), tooLong = Signed(good[..^32].Concat(new byte[4]).ToArray()), badLabel = good[..^32];
        badLabel[12 + 8 + 16 + 4] = 9;
        badLabel = Signed(badLabel);
        byte[] other = "not a path file, but long enough to hold a checksum"u8.ToArray();

        foreach (byte[] bad in new[] { oneBit, good[..^1], cutShort, tooLong, badLabel, other, Array.Empty<byte>() })
        {
            var error = Assert.Throws<InvalidDataException>(() => PathData.Load(new MemoryStream(bad), "bad.paths"));
            Assert.Contains("bad.paths", error.Message);
        }
    }

    /// <summary>
    /// A moon's track may come from several files, when their dates do not overlap: Titan from Voyager's file in 1980 and from Cassini's in
    /// 2005. The pieces join in date order, and the years between are a gap, where the moon's own model counts. A craft's track in two files
    /// is still refused, naming both, and so is a moon's on the same dates.
    /// </summary>
    [Fact]
    public void TitanTracksFromTwoFilesJoin()
    {
        double v1 = Jd("1980-11-11"), v2 = Jd("1980-11-14"), c1 = Jd("2005-01-13"), c2 = Jd("2005-01-16");
        var voyager = PathData.Load(new MemoryStream(PathFile((606, [(v1, v2, 699, 3, new Vector3d(1_000_000, 0, 0))]),
            (Voyager1, [(v1, v2, 699, 0, new Vector3d(0, 0, 5_000_000))]))), "voyager.paths");
        var cassini = PathData.Load(new MemoryStream(PathFile((606, [(c1, c2, 699, 3, new Vector3d(0, 1_000_000, 0))]),
            (-82, [(c1, c2, 699, 0, new Vector3d(0, 0, 3_000_000))]))), "cassini.paths");

        foreach (var joined in new[] { PathData.Join(("voyager.paths", voyager), ("cassini.paths", cassini)), PathData.Join(("cassini.paths", cassini), ("voyager.paths", voyager)) })
        {
            var titan = joined.Track(606);
            Assert.Equal(v1, titan.StartJd);
            Assert.Equal(c2, titan.EndJd);
            Assert.Equal(2, titan.Stretches.Count);
            Assert.Equal(new Vector3d(1_000_000, 0, 0) / AuKm, titan.RelativeAt(Jd("1980-11-12")));
            Assert.Equal(new Vector3d(0, 1_000_000, 0) / AuKm, titan.RelativeAt(Jd("2005-01-14")));
            Assert.False(titan.Covers(Jd("1995-01-01")));
            Assert.Throws<ArgumentOutOfRangeException>(() => titan.RelativeAt(Jd("1995-01-01")));
            Assert.True(joined.Contains(Voyager1) && joined.Contains(-82));

            var own = KeplerOrbit.ForSatellite(1_221_900, 0.029, 78.3, 11.7, 0.3, 78.6, 15.945448, 0, 0, AstroTime.J2000, Matrix3d.Identity, "plane");
            var orbit = new FlybyMoonOrbit(titan, own);
            Assert.Equal(own.PositionAt(Jd("1995-01-01")), orbit.PositionAt(Jd("1995-01-01")));
            Assert.Equal(titan.RelativeAt(Jd("1980-11-12 12:00")), orbit.PositionAt(Jd("1980-11-12 12:00")));
            Assert.Equal(titan.RelativeAt(Jd("2005-01-14 12:00")), orbit.PositionAt(Jd("2005-01-14 12:00")));
        }

        var again = PathData.Load(new MemoryStream(PathFile((-82, [(v1, v2, 10, 0, new Vector3d(1, 2, 3))]))), "again.paths");
        var craft = Assert.Throws<InvalidDataException>(() => PathData.Join(("cassini.paths", cassini), ("again.paths", again)));
        Assert.Contains("cassini.paths", craft.Message);
        Assert.Contains("again.paths", craft.Message);

        var sameDates = PathData.Load(new MemoryStream(PathFile((606, [(Jd("2005-01-15"), Jd("2005-01-20"), 699, 3, new Vector3d(1, 2, 3))]))), "overlap.paths");
        var moon = Assert.Throws<InvalidDataException>(() => PathData.Join(("cassini.paths", cassini), ("overlap.paths", sameDates)));
        Assert.Contains("cassini.paths", moon.Message);
        Assert.Contains("overlap.paths", moon.Message);

        // The files built into the app: Titan during Voyager 1's flyby and during Huygens' descent, and nothing in between.
        var real = PathData.Default.Track(606);
        Assert.True(real.Covers(Jd("1980-11-12 05:40")));
        Assert.True(real.Covers(Jd("2005-01-14 11:38")));
        Assert.False(real.Covers(Jd("1995-01-01")));
    }

    /// <summary>A path file in the format of tools/missions/build_paths.py, with pieces of degree 0: each holds one position.</summary>
    private static byte[] PathFile(params (int Id, (double Start, double End, int Center, int Label, Vector3d Km)[] Pieces)[] tracks)
    {
        using var memory = new MemoryStream();
        using (var writer = new BinaryWriter(memory, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            writer.Write("SS3DPTH1"u8);
            writer.Write(tracks.Length);
            foreach (var (id, pieces) in tracks)
            {
                writer.Write(id);
                writer.Write(pieces.Length);
                foreach (var (start, end, center, label, km) in pieces)
                {
                    writer.Write(start);
                    writer.Write(end);
                    writer.Write(center);
                    writer.Write(label);
                    writer.Write(0);
                    writer.Write(km.X);
                    writer.Write(km.Y);
                    writer.Write(km.Z);
                }
            }
        }
        byte[] content = memory.ToArray();
        return content.Concat(SHA256.HashData(content)).ToArray();
    }

    /// <summary>
    /// Cassini's and Huygens' paths, and the moons they passed, against their sources (tools/missions/build_cassini_paths.py reference): 100 km
    /// near a planet or moon, 10,000 km in cruise, and 0.1 km for Huygens' descent, beyond the recorded move onto the landing place.
    /// </summary>
    [Fact]
    public void CassiniPathsMatchTheirSources()
    {
        var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Missions", "cassini-reference.json"))).RootElement;
        var worst = new SortedDictionary<string, (int Count, double Km)>();
        foreach (string kind in new[] { "rows", "descents" })
        {
            foreach (var r in doc.GetProperty(kind).EnumerateArray())
            {
                var (id, jd, km) = Row(r);
                string center = r.GetProperty("center").GetInt32().ToString(CultureInfo.InvariantCulture), label = r.GetProperty("label").GetString()!;
                var track = PathData.Default.Track(id);
                Assert.Equal(center, track.CenterIdAt(jd));
                Assert.Equal(label, track.LabelAt(jd).Text());
                double off = (track.RelativeAt(jd) * AuKm - km).Length, moved = r.GetProperty("movedKm").GetDouble();
                bool near = center != "10";
                if (kind == "descents") Assert.True(Math.Abs(off - moved) <= 0.1, $"{id} at {jd}: {off:N3} km off, moved {moved:N3} km");
                else Assert.True(off < (near ? 100 : 10_000), $"{id} at {jd}: {off:N1} km off");
                string group = $"{id} {kind} {r.GetProperty("source").GetString()}, {(near ? "near a planet or moon" : "cruise")}";
                var (count, most) = worst.GetValueOrDefault(group);
                worst[group] = (count + 1, Math.Max(most, off));
            }
        }
        foreach (var (id, jd, km) in doc.GetProperty("moons").EnumerateArray().Select(Row))
        {
            double off = (PathData.Default.Track(id).RelativeAt(jd) * AuKm - km).Length;
            Assert.True(off < 2, $"{id} at {jd}: {off:N3} km off");
            var (count, most) = worst.GetValueOrDefault($"{id} moon");
            worst[$"{id} moon"] = (count + 1, Math.Max(most, off));
        }
        foreach (var (group, (count, km)) in worst) output.WriteLine($"{group}: {count} dates, worst {km:N3} km");
        Assert.True(doc.GetProperty("descents").GetArrayLength() > 150);
    }

    /// <summary>
    /// The Pioneers' paths, and the moons they passed, against their sources (tools/missions/build_pioneer_paths.py reference): 100 km near a planet and
    /// 10,000 km in cruise, beyond the recorded moves that join the old files' pieces. The solid part is not moved at all.
    /// </summary>
    [Fact]
    public void PioneerPathsMatchTheirSources()
    {
        var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Missions", "pioneer-reference.json"))).RootElement;
        var worst = new SortedDictionary<string, (int Count, double Km)>();
        void Note(string group, double km) => worst[group] = (worst.GetValueOrDefault(group).Count + 1, Math.Max(worst.GetValueOrDefault(group).Km, km));
        foreach (var r in doc.GetProperty("rows").EnumerateArray())
        {
            var (id, jd, km) = Row(r);
            string center = r.GetProperty("center").GetInt32().ToString(CultureInfo.InvariantCulture), label = r.GetProperty("label").GetString()!;
            var track = PathData.Default.Track(id);
            Assert.Equal((center, label), (track.CenterIdAt(jd), track.LabelAt(jd).Text()));
            double off = (track.RelativeAt(jd) * AuKm - km).Length, moved = r.GetProperty("movedKm").GetDouble();
            Assert.True(Math.Abs(off - moved) < (center != "10" ? 2 : 15), $"{id} at {jd}: {off:N1} km off, moved {moved:N1} km");
            if (label == "Tracked") Assert.Equal(0, moved);
            Note($"{id} {label}, {(center != "10" ? "near a planet" : "cruise")}{(moved > 0 ? ", where moved" : "")}", off);
        }
        foreach (var (id, jd, km) in doc.GetProperty("moons").EnumerateArray().Select(Row))
        {
            double off = (PathData.Default.Track(id).RelativeAt(jd) * AuKm - km).Length;
            Assert.True(off < 2, $"{id} at {jd}: {off:N3} km off");
            Note($"{id} moon", off);
        }
        foreach (var (group, (count, km)) in worst) output.WriteLine($"{group}: {count} dates, worst {km:N2} km");
        Assert.Equal((140, 280), (doc.GetProperty("rows").GetArrayLength(), doc.GetProperty("moons").GetArrayLength()));
        // No move reaches within a million km of a planet, and a move never changes the speed by more than 50 m/s.
        foreach (var c in doc.GetProperty("corrections").EnumerateArray())
        {
            double join = c.GetProperty("jdTdb").GetDouble(), days = c.GetProperty("days").GetDouble(), far = join + (c.GetProperty("after").GetBoolean() ? days : -days);
            Assert.True(1.5 * c.GetProperty("km").GetDouble() / (days * 86_400) <= 0.0501, $"{c}");
            foreach (var e in doc.GetProperty("events").EnumerateArray().Where(e => e.GetProperty("craft").GetInt32() == c.GetProperty("craft").GetInt32()))
            {
                double pass = e.GetProperty("jdTdb").GetDouble();
                Assert.True(pass < Math.Min(join, far) - 1.49 || pass > Math.Max(join, far) + 1.49, $"{c} reaches the pass at {pass}");
            }
        }
        foreach (var e in doc.GetProperty("events").EnumerateArray())
            foreach (double days in new[] { -1.5, 1.5 })
                Assert.True(PathData.Default.Track(e.GetProperty("craft").GetInt32()).RelativeAt(e.GetProperty("jdTdb").GetDouble() + days).Length * AuKm > 1_000_000);
    }

    /// <summary>Only Pioneer 11's pass of Saturn was fitted to tracking. The dates are those of NASA's files, in TDB.</summary>
    [Fact]
    public void OnlySaturnIsSolid()
    {
        static (double, double, PathLabel)[] Labels(int id)
        {
            var runs = new List<(double Start, double End, PathLabel Label)>();
            foreach (var (start, end, label, _) in PathData.Default.Track(id).Stretches)
                if (runs.Count > 0 && runs[^1].Label == label && runs[^1].End == start) runs[^1] = runs[^1] with { End = end };
                else runs.Add((start, end, label));
            return runs.Select(r => (Math.Round(r.Start, 4), Math.Round(r.End, 4), r.Label)).ToArray();
        }
        static double Day(string date) => Math.Round(Jd(date), 4);
        double end = Day("2050-01-01"), carriedOn = Day("1990-01-02 00:00:57.183");
        Assert.Equal([(Day("1972-03-03 02:04:42.185"), carriedOn, PathLabel.OldArchive), (carriedOn, end, PathLabel.Predicted)], Labels(-23));
        Assert.Equal([(Day("1973-04-06 02:25:44.185"), Day("1979-08-20 12:00"), PathLabel.OldArchive), (Day("1979-08-20 12:00"), Day("1979-09-05"), PathLabel.Tracked),
            (Day("1979-09-05"), carriedOn, PathLabel.OldArchive), (carriedOn, end, PathLabel.Predicted)], Labels(-24));
        Assert.All(new[] { -23, -24 }, id => Assert.Equal(id == -24, PathData.Default.Track(id).Stretches.Any(s => s.Label.IsSolid())));
    }

    private static readonly Lazy<JsonElement> NewHorizonsReference = new(() =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Missions", "newhorizons-reference.json"))).RootElement);

    /// <summary>
    /// New Horizons' path, the moons it passed and Arrokoth against their sources (tools/missions/build_newhorizons_paths.py reference): as NASA's files have it
    /// near Earth, Jupiter, Pluto and Arrokoth, and in cruise beyond the recorded moves that join the files.
    /// </summary>
    [Fact]
    public void NewHorizonsPathMatchesItsSources()
    {
        var doc = NewHorizonsReference.Value;
        var worst = new SortedDictionary<string, (int Count, double Km)>();
        void Note(string group, double km) => worst[group] = (worst.GetValueOrDefault(group).Count + 1, Math.Max(worst.GetValueOrDefault(group).Km, km));
        var track = PathData.Default.Track(-98);
        foreach (var r in doc.GetProperty("rows").EnumerateArray())
        {
            var (_, jd, km) = Row(r);
            string center = r.GetProperty("center").GetInt32().ToString(CultureInfo.InvariantCulture), label = r.GetProperty("label").GetString()!;
            Assert.Equal((center, label), (track.CenterIdAt(jd), track.LabelAt(jd).Text()));
            double off = (track.RelativeAt(jd) * AuKm - km).Length, moved = r.GetProperty("movedKm").GetDouble();
            Assert.True(Math.Abs(off - moved) < (center != "10" ? 2 : 15), $"{jd}: {off:N1} km off, moved {moved:N1} km");
            if (center != "10") Assert.Equal(0, moved);
            Note($"{label}, from {center}{(moved > 0 ? ", where moved" : "")}", off);
        }
        foreach (var (id, jd, km) in doc.GetProperty("moons").EnumerateArray().Select(Row))
        {
            double off = (PathData.Default.Track(id).RelativeAt(jd) * AuKm - km).Length;
            Assert.True(off < (id == 20486958 ? 15 : 2), $"{id} at {jd}: {off:N3} km off");
            Note($"{id}", off);
        }
        foreach (var (group, (count, km)) in worst) output.WriteLine($"{group}: {count} dates, worst {km:N2} km");
        Assert.Equal(["10", "20486958", "399", "599", "999"], track.Stretches.Select(s => s.CenterId).Distinct().Order(StringComparer.Ordinal));
        Assert.Equal((136, 200), (doc.GetProperty("rows").GetArrayLength(), doc.GetProperty("moons").GetArrayLength()));
        Assert.All(doc.GetProperty("corrections").EnumerateArray(), c => Assert.InRange(c.GetProperty("km").GetDouble(), 0, 1_000));
    }

    /// <summary>
    /// The months after Jupiter come from the file whose notes say they are fitted to tracking (solution 77), as do the years after them. It takes over on March 19, 2007, and
    /// the piece before it moves by 11 km to meet it. Nothing comes from the "preliminary" file, whose notes do not say so.
    /// </summary>
    [Fact]
    public void TheMonthsAfterJupiterAreFromATrackedFile()
    {
        var doc = NewHorizonsReference.Value;
        double start = Jd("2007-03-19"), end = Jd("2007-09-07 05:00");
        var sources = doc.GetProperty("rows").EnumerateArray().Where(r => r.GetProperty("jdTdb").GetDouble() is var jd && jd > start && jd < end).Select(r => r.GetProperty("source").GetString()).ToList();
        Assert.NotEmpty(sources);
        Assert.All(sources, s => Assert.Equal("nh_pred_od077.bsp", s));
        var join = doc.GetProperty("corrections").EnumerateArray().Single(c => Math.Abs(c.GetProperty("jdTdb").GetDouble() - start) < Second);
        Assert.Equal(11, join.GetProperty("km").GetDouble(), 0.5);
        Assert.DoesNotContain("prelim", doc.GetRawText());
    }

    /// <summary>Solid from launch to the end of the tracking that JPL used, July 20, 2026 at 19:11:55 TDB, and a forecast from there.</summary>
    [Fact]
    public void NewHorizonsIsSolidUntilItsTrackingEnds()
    {
        var track = PathData.Default.Track(-98);
        double start = Jd("2006-01-19 19:51:18.330"), cut = Jd("2026-07-20 19:11:55"), end = Jd("2050-01-01");
        Assert.Equal((Math.Round(start, 6), end), (Math.Round(track.StartJd, 6), track.EndJd));
        Assert.All(track.Stretches, s => Assert.Equal(s.Start < cut - Second ? PathLabel.Tracked : PathLabel.Predicted, s.Label));
        Assert.Equal((PathLabel.Tracked, PathLabel.Predicted), (track.LabelAt(cut - 2 * Second), track.LabelAt(cut + 2 * Second)));
        Assert.All(track.Stretches.Zip(track.Stretches.Skip(1)), p => Assert.Equal(p.First.End, p.Second.Start));
        // It starts as the tracking ends: the forecast comes from the same solution.
        Assert.True((track.RelativeAt(cut + Second) - track.RelativeAt(cut - Second)).Length * AuKm < 40);
    }

    /// <summary>Each step from one center to another is small with the planets and Arrokoth where the app has them.</summary>
    [Fact]
    public void NewHorizonsDoesNotJumpWhereTheCenterChanges()
    {
        var track = PathData.Default.Track(-98);
        foreach (var (a, b) in track.Stretches.Zip(track.Stretches.Skip(1)).Where(p => p.First.CenterId != p.Second.CenterId))
        {
            double jump = JumpKm(jd => track.HeliocentricAt(jd, id => LazySystem.Value.PositionAt(id, jd)), a.End);
            output.WriteLine($"{a.CenterId} to {b.CenterId}: {jump:N2} km");
            Assert.True(jump < 50, $"{a.CenterId} to {b.CenterId}: {jump:N1} km");
        }
    }

    /// <summary>
    /// Pluto, from the app's own planets, and Charon are where Horizons has them during the flyby, within 100 km: the craft's path is stored from Pluto itself, not
    /// from the center of mass of Pluto and Charon, which is 2,100 km away.
    /// </summary>
    [Fact]
    public void PlutoAndCharonAreInPlaceIn2015()
    {
        var doc = NewHorizonsReference.Value;
        double worst = 0;
        foreach (var r in doc.GetProperty("pluto").EnumerateArray())
        {
            double jd = r.GetProperty("jdTdb").GetDouble();
            var km = new Vector3d(r.GetProperty("xKm").GetDouble(), r.GetProperty("yKm").GetDouble(), r.GetProperty("zKm").GetDouble());
            worst = Math.Max(worst, (PositionOf(Body(999), jd) * AuKm - km).Length);
        }
        output.WriteLine($"Pluto: worst {worst:N2} km");
        Assert.True(worst < 100, $"Pluto is {worst:N0} km off");
        (double start, double end) = (Jd("2015-07-02"), Jd("2015-07-27")); // a day inside the track
        foreach (int moon in new[] { 901, 902, 903, 904, 905 })
            foreach (var (_, jd, km) in doc.GetProperty("moons").EnumerateArray().Select(Row).Where(r => r.Id == moon && r.Jd > start && r.Jd < end))
            {
                double off = ((PositionOf(Body(moon), jd) - PositionOf(Body(999), jd)) * AuKm - km).Length;
                Assert.True(off < 100, $"{Body(moon).Name} at {jd} is {off:N0} km off");
            }
        Assert.Equal(19_600, (PositionOf(Body(901), Jd("2015-07-14")) - PositionOf(Body(999), Jd("2015-07-14"))).Length * AuKm, 50.0);
    }

    // ------------------------------------------------------------------ moons

    /// <summary>Positions (AU, from the planet) the app gave before it had this data, on 1990-01-01 and 2026-11-10.</summary>
    [Theory]
    [InlineData(501, 2447892.5, -0.002797435449538873, 0.0002909843282993376, -2.9551428131473025E-05)]
    [InlineData(501, 2461354.5, 0.001564475270031796, -0.002357351249370939, -6.196977125985778E-05)]
    [InlineData(606, 2447892.5, -0.0036592495986763605, 0.006845754004807546, -0.003191894281128254)]
    [InlineData(606, 2461354.5, -0.007396236023550441, -0.002755189148876607, 0.0021166268644184495)]
    [InlineData(608, 2447892.5, -0.02208429596639703, -0.008084200170381984, 0.0065511242856000265)]
    [InlineData(608, 2461354.5, -0.002988030215131076, 0.023046146642456723, -0.0053566513299494155)]
    [InlineData(705, 2447892.5, -0.0005006990557046747, 1.8906110017933184E-05, -0.000709024183684352)]
    [InlineData(705, 2461354.5, -0.000576315329159426, 8.081873507727478E-05, -0.0006444914108938509)]
    [InlineData(801, 2447892.5, 0.0014681417748540078, -0.0007856799476817912, -0.0016888420210303462)]
    [InlineData(801, 2461354.5, 0.0007865743337855928, 0.0019495326203941444, 0.0010979726784886292)]
    public void VisitedMoonsAreWhereTheyWereBeforeOutsideTheWindow(int id, double jd, double x, double y, double z) =>
        Assert.True((Body(id).RelativePositionAt(jd) - new Vector3d(x, y, z)).Length * AuKm < 0.001);

    [Fact]
    public void VisitedMoonsReturnToTheirOwnModelOutsideTheWindow()
    {
        var own = KeplerOrbit.ForSatellite(421_800, 0.004, 49.1, 330.9, 0.1, 10, 1.762732, 1.333, 0, AstroTime.J2000, Matrix3d.Identity, "plane");
        var track = PathData.Default.Track(501);
        var orbit = new FlybyMoonOrbit(track, own);
        Assert.Equal(own.PeriodDays, orbit.PeriodDays);

        var edges = track.Stretches.SelectMany(s => new[] { s.Start, s.Start - Second, s.End, s.End + Second });
        foreach (double jd in edges.Concat(new[] { Jd("1600-01-01"), Jd("1979-05-01"), Jd("2026-12-15"), Jd("3000-01-01") }))
        {
            Assert.Equal(own.PositionAt(jd), orbit.PositionAt(jd));
            Assert.Equal(own.SamplePath(jd, 50, 100), orbit.SamplePath(jd, 50, 100));
            Assert.Equal(own.Describe(jd), orbit.Describe(jd));
        }

        // Inside: JPL's position, the moon on its own line, and a source that says so.
        double inside = Jd("1979-03-05");
        Assert.Equal(track.RelativeAt(inside), orbit.PositionAt(inside));
        Assert.Equal(orbit.PositionAt(inside), orbit.SamplePath(inside, 50, 100)[25]);
        Assert.StartsWith("Position: JPL Horizons. ", orbit.Describe(inside).Source);
        Assert.StartsWith("Position: changing between JPL Horizons", orbit.Describe(track.Stretches[0].Start + 0.5).Source);
        Assert.Equal(own.Describe(inside).SemiMajorAxisAu, orbit.Describe(inside).SemiMajorAxisAu);
    }

    [Theory]
    [MemberData(nameof(VisitedMoons))]
    public void MoonsDoNotJumpAtWindowEdges(int id)
    {
        var moon = Body(id);
        var stretches = PathData.Default.Track(id).Stretches;
        var dates = stretches.SelectMany(s => new[] { s.Start, s.Start + 1, s.End - 1, s.End }).Concat(Pieces(id).Select(p => p.Start));
        double worst = dates.Max(jd => JumpKm(moon.RelativePositionAt, jd));
        output.WriteLine($"{moon.Name}: worst {worst:N3} km");
        Assert.True(worst < 2, $"{moon.Name} jumps {worst:N1} km");
    }

    // ------------------------------------------------------------------ asteroids that a craft passes

    /// <summary>
    /// An asteroid glides between its track and the app's own orbit over the first and last year of the track, so every track in the app runs from 1949 to 2051
    /// without a gap. Then it is in JPL's place all the time from 1950 to 2050.
    /// </summary>
    [Fact]
    public void EveryAsteroidTrackCovers1949To2051()
    {
        var tracks = MissionSmallBodies.Asteroids.Where(b => PathData.Default.Contains(b.TrackId!.Value)).ToList();
        Assert.Contains(tracks, b => b.Id == "20486958");
        foreach (var body in tracks)
        {
            var track = PathData.Default.Track(body.TrackId!.Value);
            Assert.True(track.StartJd <= Jd("1949-01-01") && track.EndJd >= Jd("2051-01-01"), $"{body.Id}: {track.StartJd} to {track.EndJd}");
            Assert.All(track.Stretches.Zip(track.Stretches.Skip(1)), p => Assert.Equal(p.First.End, p.Second.Start));
            Assert.All(track.Stretches, s => Assert.Equal("10", s.CenterId));
            var orbit = Assert.IsType<FlybyMoonOrbit>(AsteroidIn(PathData.Default, body.Id).Orbit);
            Assert.All(new[] { "1950-01-01", "2019-01-01", "2050-01-01" }, d => Assert.True(orbit.IsPreciseAt(Jd(d))));
        }
    }

    /// <summary>A path can be centered on an asteroid that a craft passes, so the app can say where that is, as for the planets. Not for any other asteroid.</summary>
    [Fact]
    public void ThePlaceOfAPassedAsteroidCanBeAskedFor()
    {
        var system = LazySystem.Value;
        double jd = Jd("2019-01-01 05:33");
        var arrokoth = system.PassedSmallBodies.Single(a => a.Id == "20486958");
        Assert.Same(arrokoth, system.Body("20486958"));
        Assert.Equal(arrokoth.PositionAt(jd), system.PositionAt("20486958", jd));
        Assert.Same(system.MajorBody("999"), system.Body("999"));
        Assert.Same(system.Sun, system.Body(system.Sun.Id));
        string other = system.Asteroids.First(a => MissionSmallBodies.Find(a.Id) is null).Id;
        Assert.Throws<ArgumentException>(() => system.Body(other));
        Assert.Throws<ArgumentException>(() => system.MajorBody("20486958"));
    }

    private const string CatalogHeader = "spkid\tname\ta\te\ti\tom\tw\tma\tepoch\tH\tdiameter\tclass\n";

    /// <summary>A track for an asteroid as Horizons would give it: here a circle around the Sun, from 1949 to 2051, as the planets' data.</summary>
    private static PathData AsteroidPaths(int id) => PathData.Load(new MemoryStream(PathFile((id,
        Enumerable.Range(0, 102).Select(k => (Jd($"{1949 + k}-01-01"), Jd($"{1950 + k}-01-01"), 10, 3, AsteroidKm(1949 + k))).ToArray()))), "asteroid.paths");

    /// <summary>One place for each year: the track's pieces are of degree 0.</summary>
    private static Vector3d AsteroidKm(int year) => new Vector3d(Math.Cos(year), Math.Sin(year), 0.1) * 3e8;

    /// <summary>Paths with no asteroid in them, whatever the app's own files hold.</summary>
    private static PathData NoAsteroidPaths() => PathData.Load(new MemoryStream(PathFile((-1, [(1, 2, 10, 0, Vector3d.Zero)]))), "none.paths");

    private static Asteroid AsteroidIn(PathData paths, string id)
    {
        using var catalog = CatalogStore.OpenEmbedded(CatalogStore.AsteroidsFile);
        return CatalogReader.ReadAsteroids(catalog, paths).Asteroids.Single(a => a.Id == id);
    }

    public static TheoryData<string, int, string> SmallBodies => new()
    {
        { "20000951", 20000951, "951 Gaspra" }, { "20000243", 20000243, "243 Ida" }, { "20486958", 20486958, "486958 Arrokoth" },
    };

    /// <summary>
    /// The asteroids that a craft passes are where their track has them from 1950 to 2050, with their orbit's figures as before. With no track, as before the
    /// missions are there, they are on the app's own orbit. Their size is that of a published shape.
    /// </summary>
    [Theory]
    [MemberData(nameof(SmallBodies))]
    public void ASmallBodyIsWhereItsTrackHasIt(string id, int trackId, string name)
    {
        var paths = AsteroidPaths(trackId);
        var (with, without) = (AsteroidIn(paths, id), AsteroidIn(NoAsteroidPaths(), id));
        Assert.Equal((name, trackId), (with.Name, MissionSmallBodies.All.Single(b => b.Id == id).TrackId!.Value));
        foreach (string date in new[] { "1950-01-01 00:00:01", "1991-10-29 22:37", "2019-01-01 05:33", "2049-12-31 12:00" })
            Assert.Equal(paths.Track(trackId).RelativeAt(Jd(date)), with.PositionAt(Jd(date)));
        Assert.StartsWith("Position: JPL Horizons. ", with.Orbit!.Describe(Jd("1991-10-29")).Source);
        Assert.IsType<KeplerOrbit>(without.Orbit);
        Assert.Equal(without.Orbit.PeriodDays, with.Orbit.PeriodDays);

        var body = MissionSmallBodies.All.Single(b => b.Id == id);
        Assert.Contains("https://", body.Source);
        Assert.All(new[] { with, without }, a => Assert.Equal((body.MeanRadiusKm, false), (a.RadiusKm, a.RadiusIsEstimate)));
    }

    /// <summary>During 1949 and 2050 an asteroid glides between the track and the app's own orbit, with the planets' own weights, and before and after it is on its own orbit.</summary>
    [Fact]
    public void ItGlidesToItsOwnOrbitOutside1950To2050()
    {
        var paths = AsteroidPaths(20000951);
        var track = paths.Track(20000951);
        var asteroid = AsteroidIn(paths, "20000951");
        var own = Assert.IsType<KeplerOrbit>(AsteroidIn(NoAsteroidPaths(), "20000951").Orbit);
        foreach (string date in new[] { "1900-01-01", "1948-12-31", "1949-01-01", "2051-01-01 00:01", "2100-01-01" })
            Assert.Equal(own.PositionAt(Jd(date)), asteroid.PositionAt(Jd(date)));
        foreach (string date in new[] { "1949-02-01", "1949-07-02 12:00", "1949-12-30", "2050-01-03", "2050-07-02 12:00", "2050-12-01" })
        {
            double jd = Jd(date), weight = AstroCore.Ephemeris.PlanetEphemeris.Weight(jd);
            var expected = own.PositionAt(jd) + (track.RelativeAt(jd) - own.PositionAt(jd)) * weight;
            Assert.InRange(weight, 0.00001, 0.99999);
            Assert.True((asteroid.PositionAt(jd) - expected).Length * AuKm < 1, $"{date}: {(asteroid.PositionAt(jd) - expected).Length * AuKm:N3} km");
        }
    }

    /// <summary>
    /// A downloaded catalog may leave out faint Arrokoth, and even all three. The built-in rows take their place wherever a catalog is read: at the start, in the
    /// factory's reload, and in the app's own after a download, which reads the file itself. One that has them is taken as it is.
    /// </summary>
    [Fact]
    public void ADownloadedCatalogWithoutItStillHasIt()
    {
        const string vesta = "20000004\t4 Vesta (A807 FA)\t2.36\t0.09\t7.1\t103.7\t151.2\t26.8\t2461200.5\t3.25\t522.77\tMBA\n";
        const string gaspra = "20000951\t951 Gaspra (A916 OJ)\t2.5\t0.1737\t4.10\t252.97\t130.00\t112.95\t2461200.5\t11.49\t12.2\tMBA\n"; // not its real orbit
        const string badIda = "20000243\t243 Ida (A884 SB)\t\t0.0461\t1.13\t323.54\t113.26\t49.65\t2461200.5\t10.06\t32\tMBA\n"; // no size of its orbit
        var paths = AsteroidPaths(20486958);
        var (read, _) = CatalogReader.ReadAsteroids(new StringReader(CatalogHeader + vesta + gaspra + badIda), paths);
        Assert.Equal(MissionSmallBodies.Asteroids.Select(a => a.Id).Order(), read.Select(a => a.Id).Order());
        Assert.Equal(paths.Track(20486958).RelativeAt(Jd("2019-01-01")), read.Single(a => a.Name == "486958 Arrokoth").PositionAt(Jd("2019-01-01")));
        Assert.Equal(2.5, read.Single(a => a.Id == "20000951").Orbit!.Describe(Jd("2019-01-01")).SemiMajorAxisAu!.Value, 6);

        string folder = Path.Combine(Path.GetTempPath(), "SolarSystem3D-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var store = new CatalogStore(folder);
            File.WriteAllText(store.CachePath(CatalogStore.AsteroidsFile), CatalogHeader + vesta);
            var system = new SolarSystemFactory(store).Create(out var report);
            Assert.True(report.AsteroidsFromCache);
            void HasAll() => Assert.All(MissionSmallBodies.Asteroids, b => Assert.Single(system.Asteroids, a => a.Id == b.Id));
            HasAll();
            new SolarSystemFactory(store).ReloadSmallBodies(system);
            HasAll();
            using var file = store.Open(CatalogStore.AsteroidsFile, out _);
            Assert.Equal(MissionSmallBodies.Asteroids.Count, CatalogReader.ReadAsteroids(file).Asteroids.Count);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>If the built-in row cannot be read either, the asteroid is missing, and reading still ends.</summary>
    [Fact]
    public void AnUnreadableBuiltInRowIsLeftOut()
    {
        const string bad = "20000951\t951 Gaspra (A916 OJ)\t\t0.1737\t4.10\t252.97\t130.00\t112.95\t2461200.5\t11.49\t12.2\tMBA\n"; // no size of its orbit
        const string ida = "20000243\t243 Ida (A884 SB)\t2.863\t0.0461\t1.13\t323.54\t113.26\t49.65\t2461200.5\t10.06\t32\tMBA\n";
        var (read, _) = CatalogReader.ReadAsteroids(new StringReader(CatalogHeader), NoAsteroidPaths(), builtIn: CatalogHeader + bad + ida);
        Assert.Equal(["20000243"], read.Select(a => a.Id));
    }

    // ------------------------------------------------------------------ heights

    [Fact]
    public void HeightsUseTheFlattenedShape()
    {
        var utc = Utc("1989-08-25 03:55:40");
        double neptune = SurfaceHeight.Km(Body(899), CraftAt(Voyager2, AstroTime.ToJulianDayTT(utc)), utc);
        output.WriteLine($"Voyager 2 above Neptune: {neptune:N0} km");
        Assert.InRange(neptune, 4_800, 5_000);

        utc = Utc("1980-11-12 23:46");
        var saturn = Body(699);
        var turn = ((IBodyRotation)BodyRotations.Saturn).BodyFixedToEcliptic(utc);
        double Height(Vector3d bodyFixedKm) =>
            SurfaceHeight.Km(saturn, PositionOf(saturn, AstroTime.ToJulianDayTT(utc)) + turn * bodyFixedKm / AuKm, utc);
        Assert.Equal(200_000 - 60_268, Height(new Vector3d(0, 200_000, 0)), 0.01);
        Assert.Equal(200_000 - 54_364, Height(new Vector3d(0, 0, 200_000)), 0.01);
        Assert.Equal(200_000 - 54_364, Height(new Vector3d(0, 0, -200_000)), 0.01);
    }

    /// <summary>A point made by going straight up from the surface by a known height, at latitudes from pole to pole.</summary>
    [Theory]
    [InlineData(399, 6378.1366, 6356.7519)]
    [InlineData(599, 71_492, 66_854)]
    [InlineData(699, 60_268, 54_364)]
    [InlineData(799, 25_559, 24_973)]
    [InlineData(899, 24_764, 24_341)]
    public void HeightIsMeasuredAlongTheNormal(int id, double equatorialKm, double polarKm)
    {
        var utc = Utc("1986-01-24 18:00");
        var body = Body(id);
        IBodyRotation rotation = id switch
        {
            399 => BodyRotations.Earth, 599 => BodyRotations.Jupiter, 699 => BodyRotations.Saturn, 799 => BodyRotations.Uranus, _ => BodyRotations.Neptune,
        };
        var turn = rotation.BodyFixedToEcliptic(utc);
        var center = PositionOf(body, AstroTime.ToJulianDayTT(utc));
        foreach (double heightKm in new[] { 0, 100.0, 1_000, 100_000, 10_000_000 })
        {
            for (int lat = -90; lat <= 90; lat += 5)
            {
                double phi = lat * Frames.Deg, lon = 40 * Frames.Deg;
                var up = new Vector3d(Math.Cos(phi) * Math.Cos(lon), Math.Cos(phi) * Math.Sin(lon), Math.Sin(phi));
                // The point of the ellipsoid whose normal is "up".
                double w = Math.Sqrt(Math.Pow(equatorialKm * Math.Cos(phi), 2) + Math.Pow(polarKm * Math.Sin(phi), 2));
                var ground = new Vector3d(up.X * equatorialKm * equatorialKm, up.Y * equatorialKm * equatorialKm, up.Z * polarKm * polarKm) / w;
                double got = SurfaceHeight.Km(body, center + turn * (ground + up * heightKm) / AuKm, utc);
                Assert.True(Math.Abs(got - heightKm) < 0.01, $"{body.Name}, latitude {lat}, {heightKm} km up: {got}");
            }
        }
    }

    [Fact]
    public void HeightAboveAMoonUsesItsMeanRadius()
    {
        var utc = Utc("1986-01-24 17:03");
        var miranda = Body(705);
        var point = PositionOf(miranda, AstroTime.ToJulianDayTT(utc)) + new Vector3d(0, 3_000, 4_000) / AuKm;
        Assert.Equal(5_000 - miranda.RadiusKm, SurfaceHeight.Km(miranda, point, utc), 0.01);
    }
}
