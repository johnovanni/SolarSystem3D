using System.Globalization;
using AstroCore.Astronomy;
using SolarSystem3D.Core.Missions;

namespace SolarSystem3D.Tests;

/// <summary>How a mission's file is read (Data/Embedded/Missions/Descriptions; its README.md says what may be in one), and that each of the files keeps the rules.</summary>
public class MissionFileTests
{
    private const string Full = """
        {
          "id": "test-1",
          "name": "Test 1",
          "group": "The Moon",
          "operator": "Nobody",
          "launch": "2001-02-03 04:05",
          "end": "2001-03-01 00:00:00.25",
          "searchWords": "lander rover",
          "note": "Where the facts are from.",
          "craft": [
            {
              "id": "orbiter", "name": "Orbiter", "path": -901, "source": "A file", "accuracyNote": "A note.",
              "accuracy": { "tracked": "Well known.", "oldArchive": "Less so." },
              "accuracyWhere": { "trackedNearJupiter": "By Jupiter.", "calculatedDescent": "On the way down." },
              "pathNames": { "approximate": "Approximate (somebody's)" },
              "end": "2001-02-20 12:00", "endNote": "It fell.", "gapNote": "Not drawn."
            },
            {
              "id": "lander", "name": "Lander", "inSentence": "The lander", "inTimeline": "L", "path": -902, "source": "Another", "carriedBy": "orbiter", "docksWith": "orbiter",
              "landing": {
                "body": "301", "latitude": -3.0128, "eastLongitude": -23.4219, "touchdown": "2001-02-10 01:02:03.769", "place": "a plain", "decimals": 3,
                "isPublished": false, "isPlaceKnown": false, "hasGround": false, "isAtSea": true, "placeWord": "uncertain", "placeNote": "It is a guess.", "bodyFixedKm": [1.5, -2.25, 3],
                "note": "From a page."
              }
            }
          ],
          "events": [
            { "name": "Launch", "utc": "2001-02-03 04:06", "message": "It goes.", "slowEitherSide": "6 hours", "slowedFor": "launch", "body": "399" },
            { "name": "Orbit", "utc": "2001-02-08 00:00:00", "message": "It goes round." },
            { "name": "Landing", "utc": "2001-02-10 01:02:03.769", "message": "It is down.", "slowEitherSide": "1.5 days", "slowedFor": "the landing", "craft": "lander", "note": "By its own clock." }
          ]
        }
        """;

    private static DateTime Utc(string date) => DateTime.Parse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

    [Fact]
    public void EverythingInAFileIsRead()
    {
        var m = MissionFile.Read(Full, "test-1");
        Assert.Equal(("test-1", "Test 1", "The Moon", "Nobody", "lander rover", -901), (m.Id, m.Name, m.Group, m.Operator, m.SearchWords, m.NaifId));
        Assert.Equal((Utc("2001-02-03 04:05"), DateTimeKind.Utc), (m.LaunchUtc, m.LaunchUtc.Kind));
        Assert.Equal(Utc("2001-03-01 00:00:00.25"), m.EndUtc);
        Assert.Equal(["orbiter", "lander"], m.Craft.Select(c => c.Id));

        var orbiter = m.Main;
        Assert.Equal(("Orbiter", "Orbiter", "Orbiter", "A file", "A note.", "It fell.", "Not drawn."),
            (orbiter.Name, orbiter.InSentence, orbiter.InTimeline, orbiter.Source, orbiter.AccuracyNote, orbiter.EndNote, orbiter.GapNote));
        Assert.Equal(new Dictionary<PathLabel, string> { [PathLabel.Tracked] = "Well known.", [PathLabel.OldArchive] = "Less so." }, orbiter.AccuracyOf);
        Assert.Equal(new AccuracyWhere("By Jupiter.", "On the way down."), orbiter.AccuracyWhere);
        Assert.Equal(new Dictionary<PathLabel, string> { [PathLabel.Approximate] = "Approximate (somebody's)" }, orbiter.NameOf);
        Assert.Equal(Utc("2001-02-20 12:00"), orbiter.EndUtc);
        Assert.Null(orbiter.Landing);

        var lander = m.Craft[1];
        Assert.Equal(("The lander", "L", -902, "orbiter", "orbiter"), (lander.InSentence, lander.InTimeline, lander.NaifId, lander.CarriedById, lander.DocksWithId));
        Assert.Equal(MissionPace.PathEnd, lander.EndUtc);
        Assert.Equal(new LandingSite("301", -3.0128, -23.4219, Utc("2001-02-10 01:02:03.769"), "a plain")
        {
            ShownDecimals = 3, IsPublished = false, IsPlaceKnown = false, HasGround = false, IsAtSea = true, PlaceWord = "uncertain", PlaceNote = "It is a guess.", BodyFixedKm = new(1.5, -2.25, 3),
        }, lander.Landing);

        Assert.Equal(
        [
            new("Launch", "February 3, 2001 UTC", Utc("2001-02-03 04:06"), "It goes.", TimeSpan.FromHours(6), "launch", "399"),
            new("Orbit", "February 8, 2001 UTC", Utc("2001-02-08"), "It goes round.", TimeSpan.Zero, null, null),
            new("Landing", "February 10, 2001 UTC", Utc("2001-02-10 01:02:03.769"), "It is down.", TimeSpan.FromDays(1.5), "the landing", null) { CraftId = "lander" },
        ], m.Events);
    }

    /// <summary>What is not in a file has the usual value, and the mission ends with its main craft.</summary>
    [Fact]
    public void WhatIsLeftOutHasTheUsualValue()
    {
        var m = MissionFile.Read("""
            {
              "id": "a", "name": "A", "group": "G", "operator": "O", "launch": "2001-02-03 04:05",
              "craft": [ { "id": "a", "name": "A", "path": -1, "source": "S", "end": "2002-01-01 00:00",
                           "landing": { "body": "499", "latitude": 1, "eastLongitude": 2, "touchdown": "2001-09-01 00:00", "place": "P" } } ],
              "events": [ { "name": "Launch", "utc": "2001-02-03 04:06", "message": "M." } ]
            }
            """, "a");
        Assert.Equal(("", "S", Utc("2002-01-01")), (m.SearchWords, m.Source, m.EndUtc));
        Assert.Equal(new LandingSite("499", 1, 2, Utc("2001-09-01"), "P"), m.Main.Landing);
        Assert.Equal((m.Main.Landing, null, null, null), (m.Landing, m.Main.AccuracyOf, m.Main.NameOf, m.Main.AccuracyWhere));
    }

    /// <summary>A slip in a file is found when it is read, and the message says in which file and what.</summary>
    [Theory]
    [InlineData("\"operator\": \"Nobody\",", "", "operator")]
    [InlineData("\"searchWords\"", "\"serchWords\"", "serchWords")]
    [InlineData("\"placeWord\"", "\"placeword\"", "placeword")]
    [InlineData("\"name\": \"Test 1\",", "\"name\": \"Test 1\", \"name\": \"Test 2\",", "name")]
    [InlineData("2001-02-03 04:05", "2001-02-30 04:05", "2001-02-30 04:05")]
    [InlineData("2001-02-03 04:05", "3 February 2001", "3 February 2001")]
    [InlineData("6 hours", "6 h", "6 h")]
    [InlineData("6 hours", "-6 hours", "-6 hours")]
    [InlineData("\"tracked\": \"Well", "\"trakced\": \"Well", "trakced")]
    [InlineData("\"craft\": \"lander\"", "\"craft\": \"rover\"", "rover")]
    [InlineData("\"carriedBy\": \"orbiter\"", "\"carriedBy\": \"nobody\"", "nobody")]
    [InlineData("\"docksWith\": \"orbiter\"", "\"docksWith\": \"nobody\"", "nobody")]
    [InlineData("\"id\": \"lander\"", "\"id\": \"orbiter\"", "orbiter")]
    [InlineData("\"utc\": \"2001-02-08 00:00:00\"", "\"utc\": \"2001-02-11 00:00:00\"", "Landing")]
    [InlineData("\"id\": \"test-1\"", "\"id\": \"test-2\"", "test-2")]
    [InlineData("-3.0128", "-93.0128", "-93.0128")]
    [InlineData("\"latitude\"", "\"mapLatitude\"", "mapLatitude")]                                   // a map's latitude is for Earth alone
    [InlineData("\"body\": \"301\", \"latitude\"", "\"body\": \"399\", \"latitude\"", "mapLatitude")]   // and there it must be a map's
    [InlineData("-23.4219", "523.4219", "523.4219")]
    [InlineData("[1.5, -2.25, 3]", "[1.5, -2.25]", "bodyFixedKm")]
    public void ASlipIsFoundAndNamed(string old, string with, string named)
    {
        Assert.Contains(old, Full);
        var e = Assert.Throws<InvalidDataException>(() => MissionFile.Read(Full.Replace(old, with), "test-1"));
        Assert.StartsWith("test-1.json: ", e.Message);
        Assert.Contains(named, e.Message);
    }

    [Theory]
    [InlineData("\"craft\": [")]
    [InlineData("\"events\": [")]
    public void AMissionHasCraftAndEvents(string list)
    {
        int start = Full.IndexOf(list, StringComparison.Ordinal), end = Full.IndexOf("\n  ]", start, StringComparison.Ordinal);
        Assert.Throws<InvalidDataException>(() => MissionFile.Read(Full[..(start + list.Length)] + Full[(end + 3)..], "test-1"));
    }

    public static TheoryData<string> Ids { get { var ids = new TheoryData<string>(); foreach (var m in MissionCatalog.All) ids.Add(m.Id); return ids; } }

    /// <summary>
    /// The rules of every file that the reader cannot see: each craft has a path, its end and its events are on it or after it, a predicted path has its own sentence, and the texts are as the app
    /// needs them. That each landing and each event is where the path is, the tests of the missions check.
    /// </summary>
    [Theory, MemberData(nameof(Ids))]
    public void AMissionsFileKeepsTheRules(string id)
    {
        var m = MissionCatalog.All.Single(m => m.Id == id);
        Assert.All(new[] { m.Name, m.Group, m.Operator }, t => Assert.False(string.IsNullOrWhiteSpace(t)));
        Assert.All(m.Craft, c =>
        {
            var track = PathData.Default.Track(c.NaifId); // throws if there is none
            Assert.True(c.EndUtc == MissionPace.PathEnd || AstroTime.ToJulianDayTT(c.EndUtc) >= track.StartJd, $"{c.Id} ends before its path starts.");
            Assert.False(string.IsNullOrWhiteSpace(c.Source), $"{c.Id} has no source.");
            if (track.Pieces.Any(p => p.Label == PathLabel.Predicted) && c.AccuracyWhere?.TrackedNearJupiter is null)
                Assert.True(c.AccuracyOf?.ContainsKey(PathLabel.Predicted), $"{c.Id} needs its own sentence for its predicted path: the usual one is the Voyagers'.");
            if (c.Landing is { } site)
            {
                Assert.NotNull(GroundFacts.For(site));
                Assert.Equal(site.PlaceWord is null, site.PlaceNote is null);
            }
        });
        Assert.Equal("Launch", m.Events[0].Name);
        Assert.All(m.Events, e =>
        {
            Assert.InRange(e.Message.Length, 20, 159);
            Assert.True(e.SlowHalfWidth == TimeSpan.Zero || e.SlowedFor is not null, $"\"{e.Name}\" does not say what the speed is slowed for.");
            Assert.InRange(e.Utc, m.LaunchUtc, MissionPace.PathEnd);
        });
    }

    /// <summary>A mission's id is the name of its file, and is used in commands such as --mission: small letters, digits and hyphens.</summary>
    [Fact]
    public void TheIdsArePlain() => Assert.All(MissionCatalog.All, m => Assert.Matches("^[a-z0-9-]+$", m.Id));
}
