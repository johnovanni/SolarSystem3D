using System.Globalization;
using System.Text.Json;
using AstroCore.Astronomy;
using AstroCore.Bodies;
using AstroCore.Earth;
using SolarSystem3D.Core;
using SolarSystem3D.Core.Bodies;
using SolarSystem3D.Core.Data;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;

namespace SolarSystem3D.Tests;

/// <summary>
/// The eight Mars landers: their paths as stored, their landing places turning with Mars, and the states of a craft that lands or goes into orbit.
/// The reference numbers are in Data/Missions/mars-reference.json (tools/missions/build_mars_paths.py reference). Rows labeled Calculated come from
/// the tool's own calculation, so a test on them shows only that the path was stored and read back, not that it is true.
/// </summary>
public class LandingTests(ITestOutputHelper output)
{
    private const double AuKm = 149_597_870.7, Second = 1 / 86400.0;
    private const int Pathfinder = -530, Spirit = -254, Opportunity = -253, Phoenix = -84, Curiosity = -76, InSight = -189, Perseverance = -168, Tianwen = -9901491;
    private const double MarsEquatorKm = 3396.19, MarsPolarKm = 3376.20;

    /// <summary>Mars's sidereal day in seconds: 86,400 s × 360° over 350.89198226° a day. (The sol, 88,775.244 s, is longer.)</summary>
    private const double SiderealDaySeconds = 86_400 * 360 / 350.89198226;

    private static readonly int[] Craft = [Pathfinder, Spirit, Opportunity, Phoenix, Curiosity, InSight, Perseverance, Tianwen];

    private static readonly Lazy<SolarSystem> LazySystem = new(() =>
        new SolarSystemFactory(new CatalogStore(Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-empty-cache"))).Create(out _));

    private static readonly Lazy<JsonElement> Reference = new(() =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Missions", "mars-reference.json"))).RootElement);

    private static SolarSystem System => LazySystem.Value;
    private static CelestialBody Mars => System.MajorBodies.Single(b => b.Id == "499");
    private static IBodyRotation Rotation => BodyRotations.Mars;

    private static DateTime Utc(string date) =>
        DateTime.Parse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    private static double Tt(DateTime utc) => AstroTime.ToJulianDayTT(utc);

    /// <summary>The UTC of a TT Julian date. TT is ahead of UTC by the leap seconds and 32.184 s; which leap seconds depends on the date.</summary>
    private static DateTime UtcOf(double jdTT)
    {
        var utc = AstroTime.FromJulianDayUtc(jdTT);
        for (int round = 0; round < 3; round++) utc = AstroTime.FromJulianDayUtc(jdTT - AstroTime.TtMinusUtcSeconds(utc) * Second);
        return utc;
    }

    private static LandingSite SiteOf(int craft) => craft switch
    {
        Pathfinder => LandingSites.Pathfinder,
        Spirit => LandingSites.Spirit,
        Opportunity => LandingSites.Opportunity,
        Phoenix => LandingSites.Phoenix,
        Curiosity => LandingSites.Curiosity,
        InSight => LandingSites.InSight,
        Perseverance => LandingSites.Perseverance,
        Tianwen => LandingSites.Tianwen1,
        _ => throw new ArgumentOutOfRangeException(nameof(craft)),
    };

    /// <summary>A mission for the craft, as Task 3 will list it. Only what the states and positions need is filled in.</summary>
    private static Mission MissionOf(int craft)
    {
        var track = PathData.Default.Track(craft);
        var start = UtcOf(track.StartJd);
        return new Mission($"test{craft}", $"Craft {craft}", "Mars", "Test", start, craft,
            [new MissionEvent("Launch", "", start, "", TimeSpan.FromHours(6), "launch", "399")]) { Landing = SiteOf(craft) };
    }

    private static Spacecraft CraftOf(int craft) => Spacecraft.For(MissionOf(craft), System);

    private static MissionSession SessionOf(int craft)
    {
        var session = new MissionSession();
        session.Start(MissionOf(craft), () => new BeforeMission(Utc("2026-12-16"), false, false, "1 day/s", null, null));
        return session;
    }

    /// <summary>From Mars's center, km, in the axes that turn with Mars.</summary>
    private static Vector3d MarsFixedKm(Vector3d fromCenterAu, DateTime utc) =>
        Rotation.BodyFixedToEcliptic(utc).Transpose() * fromCenterAu * AuKm;

    /// <summary>The distance along the ground between two places, in km, taking Mars as a ball of mean radius (the places are close to the ground).</summary>
    private static double GroundKm(GeoPosition a, GeoPosition b) =>
        Math.Acos(Math.Clamp(Vector3d.Dot(a.ToUnitVector(), b.ToUnitVector()), -1, 1)) * 3389.5;

    private static double EllipsoidRadiusKm(double planetocentricLatitudeDeg)
    {
        double lat = planetocentricLatitudeDeg * Frames.Deg;
        return MarsEquatorKm * MarsPolarKm / Math.Sqrt(Math.Pow(MarsPolarKm * Math.Cos(lat), 2) + Math.Pow(MarsEquatorKm * Math.Sin(lat), 2));
    }

    [Fact]
    public void TheEightSitesAreTheOnesInTheReference()
    {
        var landings = Reference.Value.GetProperty("landings").EnumerateArray().ToList();
        Assert.Equal(8, landings.Count);
        Assert.Equal(8, LandingSites.All.Count);
        foreach (var l in landings)
        {
            var site = SiteOf(l.GetProperty("id").GetInt32());
            Assert.Contains(site, LandingSites.All);
            Assert.Equal("499", site.BodyId);
            Assert.Equal(l.GetProperty("latitudeDeg").GetDouble(), site.LatitudeDeg);
            Assert.Equal(l.GetProperty("longitudeEastDeg").GetDouble(), site.EastLongitudeDeg);
            Assert.Equal(l.GetProperty("place").GetString(), site.Place);
            Assert.Equal(DateTimeKind.Utc, site.TouchdownUtc.Kind);
            Assert.Equal(Utc(l.GetProperty("touchdownUtc").GetString()!), site.TouchdownUtc);
        }
    }

    /// <summary>
    /// The promise is 100 km near Mars and Earth and 10,000 km in cruise. Rows labeled Calculated were made by the tool itself, so for them this only
    /// shows that the path was stored and read back; the others come from NASA's files and JPL Horizons.
    /// </summary>
    [Fact]
    public void MarsPathsMatchTheirSources()
    {
        var worst = new SortedDictionary<string, (int Count, double Km)>();
        foreach (var r in Reference.Value.GetProperty("rows").EnumerateArray())
        {
            int id = r.GetProperty("id").GetInt32();
            double jd = r.GetProperty("jdTdb").GetDouble();
            var km = new Vector3d(r.GetProperty("xKm").GetDouble(), r.GetProperty("yKm").GetDouble(), r.GetProperty("zKm").GetDouble());
            string center = r.GetProperty("center").GetInt32().ToString(CultureInfo.InvariantCulture), label = r.GetProperty("label").GetString()!;
            var track = PathData.Default.Track(id);
            Assert.Equal(center, track.CenterIdAt(jd));
            Assert.Equal(label, track.LabelAt(jd).Text());

            double off = (track.RelativeAt(jd) * AuKm - km).Length;
            bool near = center != "10";
            double limit = near ? 100 : 10_000;
            Assert.True(off < limit, $"{id} at {jd}: {off:N1} km off, limit {limit:N0}");
            string group = $"{id} {label}{(label == "Calculated" ? " (the tool's own)" : "")}, {(near ? "near a planet" : "cruise")}";
            var (count, most) = worst.GetValueOrDefault(group);
            worst[group] = (count + 1, Math.Max(most, off));
        }
        foreach (var (group, (count, km)) in worst) output.WriteLine($"{group}: {count} dates, worst {km:N3} km");
        Assert.Equal(400, worst.Values.Sum(w => w.Count));
    }

    [Fact]
    public void EveryLandingIsAtThePublishedPlace()
    {
        foreach (int id in Craft)
        {
            var site = SiteOf(id);
            var craft = CraftOf(id);
            double worst = 0;
            foreach (var utc in new[] { site.TouchdownUtc, site.TouchdownUtc.AddHours(12), site.TouchdownUtc.AddYears(10) })
            {
                double jd = Tt(utc);
                craft.UpdatePosition(jd);
                Assert.True(craft.HasPosition, $"{id} at {utc:u}");
                var fromCenter = craft.Position - Mars.PositionAt(jd);
                var found = Rotation.ToBodyFixed(fromCenter, utc);
                double along = GroundKm(found, new GeoPosition(site.LatitudeDeg, site.EastLongitudeDeg));
                double height = SurfaceHeightKm(fromCenter, utc);
                worst = Math.Max(worst, along);
                Assert.True(along < 1, $"{site.Place} at {utc:u}: {along:N3} km from the published place");
                Assert.True(Math.Abs(height) < 0.05, $"{site.Place} at {utc:u}: {height * 1000:N1} m above the ground");
            }
            output.WriteLine($"{site.Place}: worst {worst * 1000:N2} m from the published place");
        }
    }

    /// <summary>The craft's height above Mars's ellipsoid, km, from the way the app measures it.</summary>
    private static double SurfaceHeightKm(Vector3d fromCenterAu, DateTime utc) =>
        SurfaceHeight.Km(Mars, Mars.PositionAt(Tt(utc)) + fromCenterAu, utc);

    [Fact]
    public void TouchdownIsWithinAMinuteOfThePublishedTime()
    {
        foreach (int id in Craft)
        {
            var site = SiteOf(id);
            double seconds = (PathData.Default.Track(id).EndJd - Tt(site.TouchdownUtc)) / Second;
            output.WriteLine($"{site.Place}: the track ends {seconds:N2} s after the published touchdown");
            Assert.True(Math.Abs(seconds) < 60, $"{site.Place}: {seconds:N1} s");
        }
    }

    [Fact]
    public void TheCraftDoesNotJumpAtTouchdown()
    {
        foreach (int id in Craft)
        {
            var site = SiteOf(id);
            var craft = CraftOf(id);
            double end = PathData.Default.Track(id).EndJd;
            double[] dates = [end - Second, end, end + Second];
            var forward = dates.Select(jd => FromMars(craft, jd)).ToArray();
            var backward = dates.Reverse().Select(jd => FromMars(craft, jd)).Reverse().ToArray(); // time running the other way
            for (int k = 0; k < 3; k++) Assert.Equal(forward[k], backward[k]);

            // In the axes that turn with Mars: before touchdown the craft comes down at 2.5 to 65 m/s (measured: Curiosity 2.5, Tianwen-1 65), so a second moves it by under 0.1 km.
            // After it, the craft is on the ground and does not move at all (a meter allows for the rounding of dates).
            double before = (Fixed(forward[1], dates[1]) - Fixed(forward[0], dates[0])).Length, after = (Fixed(forward[2], dates[2]) - Fixed(forward[1], dates[1])).Length;
            output.WriteLine($"{site.Place}: {before * 1000:N1} m in the second before touchdown, {after * 1000:N1} m in the second after");
            Assert.True(before < 0.1, $"{site.Place}: {before * 1000:N1} m in the second before touchdown");
            Assert.True(after < 0.001, $"{site.Place}: {after * 1000:N1} m in the second after touchdown");
        }
    }

    [Fact]
    public void AtExactlyThePublishedTouchdownAllEightAreLanded()
    {
        foreach (int id in Craft)
        {
            var site = SiteOf(id);
            var session = SessionOf(id);
            var craft = CraftOf(id);
            double jd = Tt(site.TouchdownUtc);
            Assert.True(MissionState.Landed == session.StateAt(site.TouchdownUtc), $"{site.Place}: {session.StateAt(site.TouchdownUtc)}");
            craft.UpdatePosition(jd);
            Assert.True(craft.IsLanded, site.Place);
            Assert.True(craft.HasPosition, site.Place);
            Near(Mars.PositionAt(jd) + site.FromCenterAt(jd), craft.Position);
            // A few seconds earlier it still flies.
            Assert.Equal(MissionState.Flying, session.StateAt(site.TouchdownUtc.AddSeconds(-5)));
        }
    }

    [Fact]
    public void SpeedsNearTheGapAndTouchdownAreNotMadeByTheJumpOverThem()
    {
        var craft = CraftOf(Tianwen);
        var track = craft.Track;
        var gap = track.Stretches.Zip(track.Stretches.Skip(1)).Single(p => p.First.End < p.Second.Start);
        double Speed(double jd) => MissionFacts.SpeedRelativeTo(craft, Mars, UtcOf(jd));
        void Near(double jd, double reference, string what)
        {
            double speed = Speed(jd);
            output.WriteLine($"{what}: {speed:N3} km/s against {reference:N3}");
            Assert.True(Math.Abs(speed / reference - 1) < 0.05, $"{what}: {speed:N3} km/s, expected about {reference:N3}");
        }
        double before = Speed(gap.First.End - 90 * Second), after = Speed(gap.Second.Start + 90 * Second);
        foreach (double inside in new[] { 1, 29 })
        {
            Near(gap.First.End - inside * Second, before, $"{inside} s before the gap");
            Near(gap.Second.Start + inside * Second, after, $"{inside} s after the gap");
        }

        // The minute does not reach past touchdown: the speed 1 s before it is about the speed over the last second.
        double end = track.EndJd, now = Speed(end - Second);
        Vector3d Offset(double jd) => craft.PositionAt(jd) - Mars.PositionAt(jd);
        double last = (Offset(end) - Offset(end - 2 * Second)).Length * AuKm / (2 * 86400 * Second);
        output.WriteLine($"1 s before touchdown: {now:N3} km/s against {last:N3} over the last 2 s");
        Assert.True(Math.Abs(now / last - 1) < 0.25, $"{now:N3} km/s against {last:N3}");
    }

    /// <summary>The same place to a millimeter (AU).</summary>
    private static void Near(Vector3d expected, Vector3d actual) =>
        Assert.True((expected - actual).Length * AuKm < 1e-6, $"{(expected - actual).Length * AuKm * 1000:N3} m apart");

    private static Vector3d FromMars(Spacecraft craft, double jd)
    {
        craft.UpdatePosition(jd);
        return craft.Position - Mars.PositionAt(jd);
    }

    private static Vector3d Fixed(Vector3d fromCenterAu, double jdTt) => MarsFixedKm(fromCenterAu, UtcOf(jdTt));

    [Fact]
    public void TheLandingSiteTurnsWithMars()
    {
        foreach (int id in Craft)
        {
            var site = SiteOf(id);
            var start = site.TouchdownUtc.AddDays(3);
            var first = site.FromCenterAt(Tt(start)) * AuKm;
            var after = site.FromCenterAt(Tt(start.AddSeconds(SiderealDaySeconds))) * AuKm;
            Assert.True((after - first).Length < 5, $"{site.Place}: {(after - first).Length:N2} km from where it was one Mars day later");

            // Half a day on, it is on the other side of the spin axis.
            var half = site.FromCenterAt(Tt(start.AddSeconds(SiderealDaySeconds / 2))) * AuKm;
            var axis = Rotation.BodyFixedToEcliptic(start) * new Vector3d(0, 0, 1);
            var expected = axis * (2 * Vector3d.Dot(first, axis)) - first;
            Assert.True((half - expected).Length < 5, $"{site.Place}: {(half - expected).Length:N2} km from the opposite side");
            if (Math.Abs(site.LatitudeDeg) < 60) Assert.True(Vector3d.Dot(half, first) < 0, site.Place);
        }
    }

    [Fact]
    public void OneSolLaterAPlaceHasTurnedAHairPastWhereItWas()
    {
        // One sol (88,775.244 s) is 132.6 s longer than one turn of Mars, so a place has gone 0.0094 radians past where it was.
        var site = LandingSites.Spirit;
        var start = site.TouchdownUtc.AddDays(3);
        double km = (site.FromCenterAt(Tt(start.AddSeconds(88_775.244))) - site.FromCenterAt(Tt(start))).Length * AuKm;
        double expected = 2 * Math.PI * (88_775.244 - SiderealDaySeconds) / SiderealDaySeconds * Math.Cos(site.LatitudeDeg * Frames.Deg) * EllipsoidRadiusKm(site.LatitudeDeg);
        Assert.InRange(km, expected * 0.99, expected * 1.01);
    }

    [Fact]
    public void ALandedCraftStaysOnAnEnlargedMars()
    {
        foreach (int id in Craft)
        {
            var site = SiteOf(id);
            foreach (double days in new[] { 0, 0.3, 1.7, 400 })
            {
                double jd = Tt(site.TouchdownUtc.AddDays(days));
                double plain = site.FromCenterAt(jd).Length * AuKm;
                Assert.Equal(EllipsoidRadiusKm(site.LatitudeDeg), plain, 1e-6);
                double big = site.FromCenterAt(jd, 50).Length * AuKm;
                Assert.Equal(50 * EllipsoidRadiusKm(site.LatitudeDeg), big, 1e-6);
                Assert.Equal(site.FromCenterAt(jd), site.FromCenterAt(jd, 1));
            }
        }
    }

    [Fact]
    public void NoDescentGoesBelowTheGround()
    {
        var entries = Reference.Value.GetProperty("landings").EnumerateArray().ToDictionary(l => l.GetProperty("id").GetInt32(), l => l.GetProperty("entryJdTdb").GetDouble());
        foreach (int id in Craft)
        {
            var track = PathData.Default.Track(id);
            double lowest = double.PositiveInfinity, entry = entries[id];
            int seconds = 0;
            for (double jd = entry; jd <= track.EndJd; jd += Second, seconds++)
            {
                var utc = UtcOf(jd);
                double height = SurfaceHeight.Km(Mars, Mars.PositionAt(jd) + track.RelativeAt(jd), utc);
                lowest = Math.Min(lowest, height);
                Assert.True(height >= -0.1, $"{SiteOf(id).Place} at {utc:u}: {height * 1000:N0} m, below the ground");
            }
            output.WriteLine($"{SiteOf(id).Place}: {seconds} seconds checked from 125 km, lowest height {lowest * 1000:N1} m");
        }
    }

    /// <summary>The first date of each row of MARS-CREDITS.md's table of labels, in UTC, and what is shown there. TDB runs about a minute ahead; the checks use the middle of a row.</summary>
    private static readonly (int Craft, string From, string Label)[] LabelTable =
    [
        (Pathfinder, "1996-12-04 06:59", "Calculated"), (Pathfinder, "1996-12-07 06:59", "Calculated"), (Pathfinder, "1997-02-04 02:31", "Tracked"),
        (Pathfinder, "1997-06-29 16:51", "Tracked"), (Pathfinder, "1997-07-04 16:51", "Calculated"), (Pathfinder, "1997-07-04 16:52", "Tracked"),
        (Pathfinder, "1997-07-04 16:55", "Calculated"),
        (Spirit, "2003-06-10 18:31", "Tracked"), (Spirit, "2003-06-13 18:31", "Tracked"), (Spirit, "2003-12-30 04:26", "Tracked"), (Spirit, "2004-01-04 04:20", "Tracked"),
        (Opportunity, "2003-07-08 04:37", "Tracked"), (Opportunity, "2003-07-11 04:37", "Tracked"), (Opportunity, "2004-01-20 04:55", "Tracked"),
        (Opportunity, "2004-01-25 04:49", "Tracked"),
        (Phoenix, "2007-08-04 10:47", "Tracked"), (Phoenix, "2007-08-04 15:05", "Tracked"), (Phoenix, "2007-08-07 10:47", "Tracked"),
        (Phoenix, "2008-05-20 23:39", "Tracked"), (Phoenix, "2008-05-25 23:32", "Tracked"),
        (Curiosity, "2011-11-26 15:52", "Tracked"), (Curiosity, "2011-11-29 15:52", "Tracked"), (Curiosity, "2012-08-01 05:19", "Tracked"),
        (Curiosity, "2012-08-06 05:02", "Tracked"),
        (InSight, "2018-05-05 12:39", "Tracked"), (InSight, "2018-05-05 21:00", "Tracked"), (InSight, "2018-05-08 12:39", "Tracked"),
        (InSight, "2018-11-21 19:46", "Tracked"), (InSight, "2018-11-26 19:40", "Tracked"),
        (Perseverance, "2020-07-30 12:52", "Tracked"), (Perseverance, "2020-08-02 12:52", "Tracked"), (Perseverance, "2021-02-13 20:44", "Tracked"),
        (Perseverance, "2021-02-18 20:28", "Tracked"),
        (Tianwen, "2020-07-23 06:00", "Tracked by volunteers, unofficial"), (Tianwen, "2020-07-26 06:00", "Tracked by volunteers, unofficial"),
        (Tianwen, "2020-08-01 23:01", "Tracked by volunteers, unofficial"), (Tianwen, "2020-09-20 15:00", "Tracked by volunteers, unofficial"),
        (Tianwen, "2020-10-09 15:03", "Tracked by volunteers, unofficial"), (Tianwen, "2020-10-28 13:58", "Tracked by volunteers, unofficial"),
        (Tianwen, "2020-11-05 00:00", "Predicted"), (Tianwen, "2021-02-05 00:00", "Calculated"), (Tianwen, "2021-05-14 22:19", "Calculated"),
        (Tianwen, "2021-05-14 23:10", "Calculated"),
    ];

    [Fact]
    public void OnlyTheRightPiecesAreSolid()
    {
        Assert.Equal(43, LabelTable.Length);
        for (int k = 0; k < LabelTable.Length; k++)
        {
            var (craft, from, label) = LabelTable[k];
            bool last = k + 1 == LabelTable.Length || LabelTable[k + 1].Craft != craft;
            var track = PathData.Default.Track(craft);
            // The table's times are UTC to the nearest minute. A date in the middle of the row is safe from that, even in Pathfinder's short ones.
            double start = Tt(Utc(from)), end = last ? track.EndJd : Tt(Utc(LabelTable[k + 1].From));
            double jd = (start + end) / 2;
            if (craft == Tianwen && from == "2021-02-05 00:00") jd = Tt(Utc("2021-02-08 00:00")); // the row ends where the orbit begins
            var found = track.LabelAt(jd);
            Assert.True(found.Text() == label, $"{craft} from {from}: {found.Text()} at {jd}");
            Assert.Equal(label is "Tracked" or "Tracked by volunteers, unofficial", found.IsSolid());
        }
    }

    [Fact]
    public void TianwenHasNoPositionInOrbit()
    {
        var session = SessionOf(Tianwen);
        var craft = CraftOf(Tianwen);

        var orbit = Utc("2021-03-15");
        Assert.Equal(MissionState.InOrbit, session.StateAt(orbit));
        craft.UpdatePosition(Tt(orbit));
        Assert.False(craft.HasPosition);
        Near(Mars.PositionAt(Tt(orbit)), craft.Position);

        var landed = Utc("2021-05-16");
        Assert.Equal(MissionState.Landed, session.StateAt(landed));
        craft.UpdatePosition(Tt(landed));
        Assert.True(craft.HasPosition);
        Assert.True(craft.IsLanded);
        Near(Mars.PositionAt(Tt(landed)) + LandingSites.Tianwen1.FromCenterAt(Tt(landed)), craft.Position);
    }

    [Fact]
    public void StatesOnBothSidesOfTheGapAndOfTouchdownAreRightInBothDirectionsOfTime()
    {
        var session = SessionOf(Tianwen);
        var track = PathData.Default.Track(Tianwen);
        var gap = track.Stretches.Zip(track.Stretches.Skip(1)).Single(p => p.First.End < p.Second.Start);
        var edges = new (double Jd, MissionState State, bool HasPosition)[]
        {
            (track.StartJd - 600 * Second, MissionState.BeforeLaunch, false),
            (track.StartJd + 600 * Second, MissionState.Flying, true),
            (gap.First.End - 2 * Second, MissionState.Flying, true),
            (gap.First.End + 2 * Second, MissionState.InOrbit, false),
            (gap.Second.Start - 2 * Second, MissionState.InOrbit, false),
            (gap.Second.Start + 2 * Second, MissionState.Flying, true),
            (track.EndJd - 2 * Second, MissionState.Flying, true),
            (track.EndJd + 2 * Second, MissionState.Landed, true),
            (Tt(Utc("2049-12-31")), MissionState.Landed, true),
            (Tt(Utc("2050-01-01").AddSeconds(100)), MissionState.AfterEnd, false),
        };
        foreach (var order in new[] { edges, edges.Reverse().ToArray() })
            foreach (var (jd, state, hasPosition) in order)
            {
                var craft = CraftOf(Tianwen);
                var utc = UtcOf(jd);
                Assert.True(state == session.StateAt(utc), $"{utc:u}: {session.StateAt(utc)}");
                craft.UpdatePosition(jd);
                Assert.Equal(hasPosition, craft.HasPosition);
                if (state == MissionState.InOrbit) Near(Mars.PositionAt(jd), craft.Position);
                if (state == MissionState.Landed) Near(Mars.PositionAt(jd) + LandingSites.Tianwen1.FromCenterAt(jd), craft.Position);
            }
    }

    [Fact]
    public void AllTheOtherSevenAreOnePieceAndLandAtTheEndOfTheirPath()
    {
        foreach (int id in Craft.Where(c => c != Tianwen))
        {
            var track = PathData.Default.Track(id);
            Assert.DoesNotContain(track.Stretches.Zip(track.Stretches.Skip(1)), p => p.First.End != p.Second.Start);
            var session = SessionOf(id);
            Assert.Equal(MissionState.Flying, session.StateAt(UtcOf(track.EndJd - 60 * Second)));
            Assert.Equal(MissionState.Landed, session.StateAt(SiteOf(id).TouchdownUtc.AddMinutes(2)));
            Assert.Equal(MissionState.Landed, session.StateAt(SiteOf(id).TouchdownUtc.AddYears(20)));
            Assert.Equal(MissionState.AfterEnd, session.StateAt(Utc("2050-01-01").AddSeconds(1)));
        }
    }

    [Fact]
    public void TheMarsFileAndTheVoyagerFileAreJoined()
    {
        foreach (int id in new[] { -31, -32, 501, 801 }.Concat(Craft)) Assert.True(PathData.Default.Contains(id), id.ToString());
    }

    [Fact]
    public void TheSameTrackInTwoFilesIsRefusedNamingBoth()
    {
        var voyager = PathData.Default;
        var error = Assert.Throws<InvalidDataException>(() => PathData.Join(("one.paths", voyager), ("two.paths", voyager)));
        Assert.Contains("one.paths", error.Message);
        Assert.Contains("two.paths", error.Message);
    }

    [Fact]
    public void ThePathLabelsHaveTheirTexts()
    {
        Assert.Equal(4, (int)PathLabel.TrackedByVolunteers);
        Assert.Equal("Tracked by volunteers, unofficial", PathLabel.TrackedByVolunteers.Text());
        Assert.True(PathLabel.TrackedByVolunteers.IsSolid());
        Assert.False(string.IsNullOrWhiteSpace(PathLabel.TrackedByVolunteers.Accuracy()));
    }

    private sealed record Baseline(int Naif, string Utc, double X, double Y, double Z, bool HasPosition, string Label, string State);

    /// <summary>
    /// Forty dates, twenty for each Voyager (before the path, inside it, at its last moments and after it). The numbers in
    /// Data/Missions/voyager-baseline.json were made by running this app's code before landings were added.
    /// </summary>
    [Fact]
    public void VoyagersAreUnchanged()
    {
        using var file = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Missions", "voyager-baseline.json")));
        var rows = file.RootElement.EnumerateArray().Select(e => new Baseline(e.GetProperty("naif").GetInt32(), e.GetProperty("utc").GetString()!,
            e.GetProperty("x").GetDouble(), e.GetProperty("y").GetDouble(), e.GetProperty("z").GetDouble(), e.GetProperty("hasPosition").GetBoolean(),
            e.GetProperty("label").GetString()!, e.GetProperty("state").GetString()!)).ToList();
        Assert.Equal(40, rows.Count);
        foreach (var group in rows.GroupBy(r => r.Naif))
        {
            var mission = MissionCatalog.All.Single(m => m.NaifId == group.Key);
            Assert.Null(mission.Landing);
            Assert.Equal(new DateTime(2050, 1, 1, 0, 0, 0, DateTimeKind.Utc), mission.EndUtc);
            var craft = Spacecraft.For(mission, System);
            var session = new MissionSession();
            session.Start(mission, () => new BeforeMission(Utc("2026-12-16"), false, false, "1 day/s", null, null));
            foreach (var r in group)
            {
                var utc = DateTime.Parse(r.Utc, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
                double jd = Tt(utc);
                craft.UpdatePosition(jd);
                Assert.True((craft.Position - new Vector3d(r.X, r.Y, r.Z)).Length < 1e-12, $"{r.Naif} at {r.Utc}");
                Assert.Equal(r.HasPosition, craft.HasPosition);
                Assert.False(craft.IsLanded);
                Assert.Equal(r.State, session.StateAt(utc).ToString());
                Assert.Equal(r.Label, craft.Track.Covers(jd) ? craft.Track.LabelAt(jd).ToString() : "");
            }
        }
    }
}
