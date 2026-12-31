using SolarSystem3D.Core.Diagnostics;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.Tests;

public class SnapshotOptionsTests
{
    private static SnapshotOptions Parse(params string[] args) => SnapshotOptions.Parse(args);

    [Fact]
    public void ValidArguments_AreParsed()
    {
        var o = Parse("--snapshot", "Earth", "2026-06-21T12:00:00Z", @"C:\snaps\earth.png", "--from-sun");
        Assert.Equal("Earth", o.Body);
        Assert.Equal(new DateTime(2026, 6, 21, 12, 0, 0, DateTimeKind.Utc), o.Utc);
        Assert.Equal(DateTimeKind.Utc, o.Utc.Kind);
        Assert.Equal(@"C:\snaps\earth.png", o.OutputPath);
        Assert.Equal(@"C:\snaps\earth.png.txt", o.ReportPath);
        Assert.Equal(SnapshotView.FromSun, o.View);
        Assert.False(o.Names);
        Assert.False(o.NoGlobes);
        Assert.False(o.Bench);
        Assert.False(o.Select);
    }

    [Fact]
    public void NoFlags_GiveTheDefaults()
    {
        var o = Parse("--snapshot", "Mars", "2026-12-08T00:00:00Z", "mars.png");
        Assert.Equal(SnapshotView.Default, o.View);
        Assert.False(o.Names || o.NoGlobes || o.Bench || o.Select);
    }

    [Fact]
    public void AllFlags_AreRecognised_InAnyOrder()
    {
        var o = Parse("--snapshot", "Moon", "2026-12-24T00:00:00Z", "moon.png", "--bench", "--names", "--from-earth", "--no-globes", "--select");
        Assert.Equal(SnapshotView.FromEarth, o.View);
        Assert.True(o.Names);
        Assert.True(o.NoGlobes);
        Assert.True(o.Bench);
        Assert.True(o.Select);
    }

    [Fact]
    public void AboutIsAskedForByName()
    {
        Assert.False(Parse("--snapshot", "Mars", "2026-12-08T00:00:00Z", "mars.png").About);
        Assert.True(Parse("--snapshot", "Mars", "2026-12-08T00:00:00Z", "mars.png", "--about").About);
    }

    [Fact]
    public void DistanceFieldOfViewAndCatalogAreRead()
    {
        var plain = Parse("--snapshot", "Mars", "2026-12-08T00:00:00Z", "mars.png");
        Assert.Equal((null, null, null), (plain.DistanceKm, plain.FieldOfView, plain.CatalogFolder));
        string folder = Path.Combine(Path.GetTempPath(), "SolarSystem3D-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            string[] args = ["--snapshot", "Mars", "2026-12-08T00:00:00Z", "mars.png", "--distance", "1.5e6", "--field-of-view", "45", "--catalog", folder];
            Assert.Contains("asteroids.tsv", Assert.Throws<FormatException>(() => Parse(args)).Message); // an empty folder would quietly give the built-in catalog
            File.WriteAllText(Path.Combine(folder, "asteroids.tsv"), "");
            var o = Parse(args);
            Assert.Equal((1.5e6, 45.0, folder), (o.DistanceKm, o.FieldOfView, o.CatalogFolder));
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Theory]
    [InlineData("--distance", "0"), InlineData("--distance", "-5"), InlineData("--distance", "far"), InlineData("--distance", "NaN"), InlineData("--distance", "1e13"), InlineData("--distance")]
    [InlineData("--field-of-view", "0"), InlineData("--field-of-view", "121"), InlineData("--field-of-view", "wide"), InlineData("--field-of-view", "NaN")]
    [InlineData("--catalog", "Z:/no such folder")]
    [InlineData("--telescope", "0.5"), InlineData("--telescope", "2501"), InlineData("--show")]
    public void WhatCannotBeUsedIsSaidWithItsName(params string[] wrong)
    {
        var x = Assert.Throws<FormatException>(() => Parse(["--snapshot", "Mars", "2026-12-08T00:00:00Z", "mars.png", .. wrong]));
        Assert.Contains(wrong[^1], x.Message);
    }

    [Fact]
    public void TheViewsOfEclipsesAndTheTelescopeCanBeDrawn()
    {
        var o = Parse("--snapshot", "Mars", "2030-08-19T23:52:00Z", "mars.png", "--show", "Venus", "--telescope", "40");
        Assert.Equal(("Venus", 40.0), (o.Show, o.Telescope));
        Assert.Contains("--show", Assert.Throws<FormatException>(() => Parse("--snapshot", "Mars", "2030-08-19T23:52:00Z", "mars.png", "--show", "Venus", "--from-sun")).Message);
    }

    [Fact]
    public void TheStarsCanBeAskedFor()
    {
        (bool, bool) Of(params string[] asked) => Parse(["--snapshot", "Mars", "2026-12-08T00:00:00Z", "mars.png", .. asked]) is var o ? (o.Stars, o.Constellations) : default;
        Assert.Equal(((false, false), (true, false), (true, true)), (Of(), Of("--stars"), Of("--constellations")));
    }

    [Theory]
    [InlineData("--distance", "1000"), InlineData("--field-of-view", "20")]
    public void AMissionHasItsOwnView(params string[] own) =>
        Assert.Contains(own[0], Assert.Throws<FormatException>(() => Parse(["--snapshot", "Jupiter", "1979-03-05T12:00:00Z", "v1.png", "--mission", "voyager-1", .. own])).Message);

    [Theory]
    [InlineData("2026-06-21T12:00Z")]
    [InlineData("2026-06-21T12:00:00")]      // no zone: taken as UTC
    [InlineData("2026-06-21T14:00:00+02:00")] // an offset is converted to UTC
    public void Dates_AreReadAsUtc(string text)
    {
        var o = Parse("--snapshot", "Earth", text, "e.png");
        Assert.Equal(new DateTime(2026, 6, 21, 12, 0, 0, DateTimeKind.Utc), o.Utc);
        Assert.Equal(DateTimeKind.Utc, o.Utc.Kind);
    }

    [Theory]
    [InlineData("--snapshot")]
    [InlineData("--snapshot", "Earth")]
    [InlineData("--snapshot", "Earth", "2026-06-21T12:00:00Z")]
    [InlineData("--snapshot", "Earth", "2026-06-21T12:00:00Z", "--names")] // a flag where the output path should be
    public void MissingArgument_IsAnError(params string[] args)
    {
        var ex = Assert.Throws<FormatException>(() => SnapshotOptions.Parse(args));
        Assert.Contains("Usage", ex.Message);
    }

    [Theory]
    [InlineData("2026-13-01T00:00:00Z")]
    [InlineData("tomorrow")]
    [InlineData("21/06/2026 noon")]
    public void UnparseableDate_IsAnError(string text)
    {
        var ex = Assert.Throws<FormatException>(() => Parse("--snapshot", "Earth", text, "e.png"));
        Assert.Contains(text, ex.Message);
    }

    [Fact]
    public void UnknownFlag_IsAnError()
    {
        var ex = Assert.Throws<FormatException>(() => Parse("--snapshot", "Earth", "2026-06-21T12:00:00Z", "e.png", "--fast"));
        Assert.Contains("--fast", ex.Message);
    }

    [Fact]
    public void BothViewFlags_AreAnError()
    {
        Assert.Throws<FormatException>(() => Parse("--snapshot", "Moon", "2026-12-24T00:00:00Z", "m.png", "--from-earth", "--from-sun"));
    }

    [Fact]
    public void OutputMustBeAPng()
    {
        var ex = Assert.Throws<FormatException>(() => Parse("--snapshot", "Earth", "2026-06-21T12:00:00Z", "earth.jpg"));
        Assert.Contains(".png", ex.Message);
    }

    [Fact]
    public void IsRequested_OnlyWhenTheFirstArgumentIsTheSwitch()
    {
        Assert.True(SnapshotOptions.IsRequested(new[] { "--snapshot", "Earth" }));
        Assert.True(SnapshotOptions.IsRequested(new[] { "--snapshot" }));
        Assert.False(SnapshotOptions.IsRequested(Array.Empty<string>()));
        Assert.False(SnapshotOptions.IsRequested(new[] { "Earth", "--snapshot" }));
    }

    [Fact]
    public void ReportPathOf_UsesTheOutputArgumentEvenWhenParsingFails()
    {
        Assert.Equal("x.png.txt", SnapshotOptions.ReportPathOf(new[] { "--snapshot", "Earth", "bad date", "x.png" }));
        Assert.Null(SnapshotOptions.ReportPathOf(new[] { "--snapshot", "Earth" }));
        Assert.Null(SnapshotOptions.ReportPathOf(new[] { "--snapshot", "Earth", "2026-06-21T12:00:00Z", "--names" }));
    }

    // ------------------------------------------------------------------ missions and the window's size

    private static SnapshotOptions ParseFlags(params string[] flags) =>
        SnapshotOptions.Parse(["--snapshot", "Jupiter", "1979-03-05T12:04:00Z", "v1.png", .. flags]);

    [Fact]
    public void WithoutMissionOrSize_ThereIsNone()
    {
        var o = ParseFlags();
        Assert.Null(o.MissionId);
        Assert.False(o.WholePath);
        Assert.Null(o.Size);
    }

    [Fact]
    public void AMission_IsReadByItsId()
    {
        var o = ParseFlags("--mission", "Voyager-1", "--bench");
        Assert.Equal("voyager-1", o.MissionId);
        Assert.False(o.WholePath);
        Assert.True(o.Bench);
        Assert.True(ParseFlags("--whole-path", "--mission", "voyager-2").WholePath);
    }

    [Theory]
    [InlineData("voyager-9", "--mission", "voyager-9")]
    [InlineData("voyager-1", "--mission", "voyager-9")] // the message lists the ones there are
    [InlineData("--mission", "--mission")]
    [InlineData("--mission", "--mission", "--bench")]
    [InlineData("--mission", "--whole-path")]
    [InlineData("--mission", "--mission", "voyager-1", "--from-sun")] // the mission has its own views
    public void AMissionThatIsNotRight_IsAnError(string inMessage, params string[] flags)
    {
        var ex = Assert.Throws<FormatException>(() => ParseFlags(flags));
        Assert.Contains(inMessage, ex.Message);
        Assert.Contains("Usage", ex.Message);
    }

    [Theory]
    [InlineData("1536x816", 1536, 816)]
    [InlineData("1000X640", 1000, 640)]
    public void TheSize_IsRead(string text, int width, int height) => Assert.Equal((width, height), ParseFlags("--size", text).Size);

    [Theory]
    [InlineData("1536")]
    [InlineData("1536x")]
    [InlineData("1536x816x2")]
    [InlineData("-1536x816")]
    [InlineData("1536.5x816")]
    [InlineData("999x640")] // the window does not get smaller than 1000 x 640
    [InlineData("1000x639")]
    [InlineData("1000x99999")]
    public void ASizeThatIsNotRight_IsAnError(string text) =>
        Assert.Contains(text, Assert.Throws<FormatException>(() => ParseFlags("--size", text)).Message);

    [Fact]
    public void ASizeWithoutAValue_IsAnError() => Assert.Contains("--size", Assert.Throws<FormatException>(() => ParseFlags("--size")).Message);

    // ------------------------------------------------------------------ the craft followed, and "Body size"

    [Fact]
    public void ACraftOfTheMission_IsReadByItsId()
    {
        var o = ParseFlags("--craft", "Huygens", "--mission", "cassini-huygens");
        Assert.Equal("huygens", o.CraftId);
        Assert.Equal("cassini", ParseFlags("--mission", "cassini-huygens", "--craft", "cassini").CraftId);
        Assert.Null(ParseFlags("--mission", "cassini-huygens").CraftId); // the main one, as when the mission starts
    }

    [Theory]
    [InlineData("--mission", "--craft", "huygens")] // a craft needs its mission
    [InlineData("cassini, huygens", "--mission", "cassini-huygens", "--craft", "titan")] // the message lists the craft there are
    [InlineData("--craft", "--mission", "cassini-huygens", "--craft")]
    public void ACraftThatIsNotRight_IsAnError(string inMessage, params string[] flags)
    {
        var ex = Assert.Throws<FormatException>(() => ParseFlags(flags));
        Assert.Contains(inMessage, ex.Message);
        Assert.Contains("Usage", ex.Message);
    }

    [Theory]
    [InlineData("50", 50)]
    [InlineData("1", 1)]
    [InlineData("2.5", 2.5)]
    [InlineData("1000", 1000)]
    public void TheBodySize_IsRead(string text, double size) => Assert.Equal(size, ParseFlags("--body-size", text).BodySize);

    [Fact]
    public void WithoutABodySize_ThereIsNone() => Assert.Null(ParseFlags().BodySize);

    [Theory]
    [InlineData("0.5")] // the slider goes from 1 to 1000
    [InlineData("1001")]
    [InlineData("big")]
    [InlineData("NaN")]
    public void ABodySizeThatIsNotRight_IsAnError(string text) =>
        Assert.Contains(text, Assert.Throws<FormatException>(() => ParseFlags("--body-size", text)).Message);

    /// <summary>The snapshot's window is drawn where no screen is, also with several screens, and with one to the left of or above the main one.</summary>
    [Theory]
    [InlineData(0, 0, 1536, 864)]
    [InlineData(-1920, -300, 3456, 1380)]
    public void TheSnapshotWindowIsOffEveryScreen(double left, double top, double width, double height)
    {
        var (x, y) = WindowFit.OffScreen(left, top, width, height);
        Assert.True(x > left + width && y > top + height);
    }
}
