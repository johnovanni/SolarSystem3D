using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;
using Xunit.Abstractions;
using static SolarSystem3D.Tests.SmallWorldReference;

namespace SolarSystem3D.Tests;

/// <summary>Mariner 4, the first craft to reach Mars, in July 1965. Its path is worked out from the numbers in JPL Technical Report 32-881 (tools/missions/build_early_paths.py).</summary>
public class MarinerFourTests(ITestOutputHelper output)
{
    private const double SunGm = 1.32712440041e11; // km3/s2

    private static Mission M => MissionCatalog.All.Single(m => m.Id == "mariner-4");
    private static Spacecraft Craft => Spacecraft.For(M.Main, Sky);
    private static MissionEvent Event(string name) => M.Events.Single(e => e.Name == name);
    private static double FromKm(string body, DateTime utc) => (Craft.PositionAt(AstroTime.ToJulianDayTT(utc)) - Sky.Body(body).PositionAt(AstroTime.ToJulianDayTT(utc))).Length * AuKm;

    [Fact]
    public void ThePathMatchesItsSource() => PathsMatch("mariner4", output);

    /// <summary>13,201 km from the center at 01:00:58 (Table 4, its closest distance); NASA has 6,118 miles, 9,846 km, above the ground.</summary>
    [Fact]
    public void MarsIsPassedAsMeasured()
    {
        output.WriteLine($"{ClosestApproach(M, "Mars", 9_846, true, 3_389.5):F1} km");
        Assert.InRange(FromKm("499", Event("Mars").Utc), 13_201 * 0.99, 13_201 * 1.01);
        Assert.InRange((Event("Mars").Utc - Utc("1965-07-15 01:00:58")).TotalSeconds, -60, 60);
    }

    /// <summary>The orbits around the Sun before and after Mars, against the report's Table 3, which was not used to make the path: size, shape and tilt.</summary>
    [Theory]
    [InlineData("1965-03-01", 190_929_830, 0.22750, 0.1257)]
    [InlineData("1966-01-01", 200_588_100, 0.17322, 2.5437)]
    public void TheCruiseMatchesTableThree(string date, double aKm, double e, double tilt)
    {
        double jd = Jd(date);
        const double half = 0.05;
        var r = Craft.PositionAt(jd) * AuKm;
        var v = (Craft.PositionAt(jd + half) - Craft.PositionAt(jd - half)) * (AuKm / (2 * half * 86_400));
        var h = Vector3d.Cross(r, v);
        double a = 1 / (2 / r.Length - v.Length * v.Length / SunGm), shape = (Vector3d.Cross(v, h) * (1 / SunGm) - r.Normalized()).Length, lean = Math.Acos(h.Z / h.Length) * 180 / Math.PI;
        output.WriteLine($"a {a:N0} km, e {shape:F5}, tilt {lean:F4}");
        Assert.InRange(a / aKm, 0.998, 1.002);
        Assert.InRange(shape - e, -0.0015, 0.0015);
        Assert.InRange(lean - tilt, -0.015, 0.015);
    }

    /// <summary>JPL's record at the end of the mission, October 1, 1965: 307,415,414 km from Earth and 233,262,008 km from the Sun (TM 33-265). It was not used to make the path.</summary>
    [Fact]
    public void ElevenWeeksAfterMarsItIsWhereJplHeardIt()
    {
        var utc = Utc("1965-10-01 21:30:17");
        double sun = Craft.PositionAt(AstroTime.ToJulianDayTT(utc)).Length * AuKm;
        output.WriteLine($"{FromKm("399", utc):N0} km from Earth, {sun:N0} km from the Sun");
        Assert.InRange(FromKm("399", utc) / 307_415_414, 0.998, 1.002);
        Assert.InRange(sun / 233_262_008, 0.998, 1.002);
    }

    [Fact]
    public void ItStartsAtEarthOnLaunchDay()
    {
        Assert.Equal(new DateTime(1964, 11, 28, 14, 22, 1, DateTimeKind.Utc), M.LaunchUtc);
        Assert.Equal(M.LaunchUtc.Date, M.Events[0].Utc.Date);
        double up = FromKm("399", M.Events[0].Utc) - 6_371;
        output.WriteLine($"{up:F0} km up at {M.Events[0].Utc:HH:mm}");
        Assert.InRange(up, 150, 400); // the Agena stopped in its low orbit, seconds before
        Assert.InRange(FromKm("399", M.Events[0].Utc.AddDays(1)), 250_000, 600_000);
    }

    /// <summary>July 11 to 19, 1965: "10 July 1965 when the mass of Mars caused the first detectable perturbation" (the report, page 8).</summary>
    [Fact]
    public void OnlyTheDaysAtMarsAreSolid()
    {
        Assert.Equal(PathLabel.Calculated, Craft.Track.LabelAt(Jd("1964-11-29")));
        Assert.Equal(PathLabel.Calculated, Craft.Track.LabelAt(Jd("1965-07-10")));
        Assert.Equal(PathLabel.Tracked, Craft.Track.LabelAt(Jd("1965-07-11 12:00")));
        Assert.Equal(PathLabel.Tracked, Craft.Track.LabelAt(Jd("1965-07-18 12:00")));
        Assert.Equal(PathLabel.Calculated, Craft.Track.LabelAt(Jd("1965-07-20")));
        Assert.Equal(PathLabel.Calculated, Craft.Track.LabelAt(Jd("1967-12-01")));
    }

    /// <summary>The owner's reason for this mission: what the pictures did has a message of its own, days after the pass. The quote is from "NOVA: The Red Planet", at 14 min 8 s.</summary>
    [Fact]
    public void ThePicturesHaveTheirOwnMessage()
    {
        Assert.Equal("Mariner 4 passes about 9,800 km above Mars and takes 21 pictures and part of a 22nd, the first ever taken close to another planet.", Event("Mars").Message);
        Assert.Equal("“Three centuries of observations, overturned by a handful of fuzzy pictures” (NOVA, 1977): craters like the Moon's, and no canals.", Event("The pictures are in").Message);
        Assert.Equal(new DateTime(1965, 7, 24, 19, 26, 33, DateTimeKind.Utc), Event("The pictures are in").Utc); // the end of the first whole transmission (JPL TR 32-882)
    }

    /// <summary>Nothing crowds it: it is on screen for at least 25 seconds at the automatic speed before the next message takes its place.</summary>
    [Fact]
    public void ThePicturesMessageHasRoom()
    {
        var from = Event("The pictures are in").Utc;
        var next = M.Events.First(e => e.Utc > from).Utc;
        double seconds = 0;
        for (var t = from; t < next && seconds < 60; seconds += 0.05) t = t.AddSeconds(MissionPace.At(M, M.Main, t).Rate * 0.05);
        output.WriteLine($"{seconds:F1} s");
        Assert.InRange(seconds, 25, 60);
    }

    [Fact]
    public void ItsEventsAreInOrder()
    {
        Assert.Equal(["Launch", "Course correction", "Mars", "The pictures are in", "Last contact"], M.Events.Select(e => e.Name));
        Assert.Equal(new DateTime(1964, 12, 5, 16, 9, 25, DateTimeKind.Utc), Event("Course correction").Utc);
        Assert.Equal(new DateTime(1967, 12, 21), Event("Last contact").Utc.Date);
        Assert.All(M.Events, e => Assert.InRange(e.Message.Length, 20, 138));
        Assert.All(M.Events, e => Assert.InRange(e.Message.Split(". ").Length, 1, 2));
    }

    /// <summary>The report has 253,800 km without the correction.</summary>
    [Fact]
    public void TheCorrectionSaysByHowMuchItWouldHaveMissed() => Assert.Contains("about 250,000 km", Event("Course correction").Message);

    [Fact]
    public void ItIsTheFirstOfTheMarsMissions()
    {
        Assert.Equal("Mars", M.Group);
        Assert.Equal("mariner-4", MissionCatalog.All.First(m => m.Group == "Mars").Id);
        foreach (string text in new[] { "mariner", "mars", "1965", "canals", "craters", "pictures" }) Assert.Contains(M, MissionCatalog.Search(text));
    }
}
