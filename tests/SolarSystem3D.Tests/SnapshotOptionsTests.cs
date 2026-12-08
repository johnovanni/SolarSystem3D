using SolarSystem3D.Core.Diagnostics;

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
}
