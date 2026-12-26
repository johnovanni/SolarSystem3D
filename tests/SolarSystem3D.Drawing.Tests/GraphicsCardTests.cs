using System.Diagnostics;
using SolarSystem3D.Core.Viewing;
using SolarSystem3D.Drawing.Dawn;
using Xunit.Abstractions;

namespace SolarSystem3D.Drawing.Tests;

public class GraphicsCardTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(1, 1), InlineData(333, 77), InlineData(2200, 1500)]
    public void AClearedPictureReadsBackSoInEveryDot(int width, int height)
    {
        using var card = GraphicsCard.Open();
        using var target = new PictureTarget(card, width, height);
        new Frame(card, target, new ViewCamera(), 0, new Rgb(10, 20, 30)).Dispose();
        var picture = target.Read();
        Assert.Equal(width * height * 4, picture.Length);
        for (int i = 0; i < picture.Length; i += 4) if (picture[i] != 10 || picture[i + 1] != 20 || picture[i + 2] != 30 || picture[i + 3] != 255) Assert.Fail($"dot {i / 4}: {picture[i]}, {picture[i + 1]}, {picture[i + 2]}, {picture[i + 3]}");
        Assert.NotEqual("", card.Name);
        Assert.True(card.LargestPicture >= 8192);
    }

    [Fact]
    public void AMistakeInAProgramIsSaidInWords()
    {
        using var card = GraphicsCard.Open();
        var refused = Assert.Throws<NoGraphicsException>(() => card.MakeShaderFrom("test", "@fragment fn f() -> @location(0) vec4f { return nonsense; }"));
        Assert.Contains("the drawing program test", refused.Message);
        Assert.Contains("nonsense", refused.Message); // Dawn's own words
        card.MakeShaderFrom("test", "@fragment fn f() -> @location(0) vec4f { return vec4f(1); }").Dispose(); // and it goes on
        card.ThrowIfRefused();
    }

    [Fact]
    public void AForbiddenCommandIsSaidInWords()
    {
        using var card = GraphicsCard.Open();
        using var buffer = card.MakeBuffer(16, BufferUsage.Uniform);
        card.Write<int>(buffer, new int[100]); // more than fits
        var refused = Assert.Throws<NoGraphicsException>(card.ThrowIfRefused);
        Assert.Contains("refused a command", refused.Message);
        card.ThrowIfRefused(); // said once
    }

    [Fact]
    public void ALostCardIsSaidOnce()
    {
        using var card = GraphicsCard.Open();
        int said = 0;
        card.Lost += (_, _) => said++;
        card.Tend();
        Assert.Equal(0, said);
        card.Lose();
        card.Tend();
        card.Tend();
        Assert.Equal(1, said);
        Assert.True(card.IsLost);
        Assert.Contains("lost", Assert.Throws<NoGraphicsException>(card.ThrowIfRefused).Message);
    }

    [Fact]
    public void AClosedCardIsNotLost()
    {
        var card = GraphicsCard.Open();
        bool said = false;
        card.Lost += (_, _) => said = true;
        card.Dispose();
        card.Dispose();
        Assert.False(said || card.IsLost);
    }

    [Fact]
    public void TheProcessorCanDrawToo()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var card = GraphicsCard.Open(CardChoice.Software);
        using (var best = GraphicsCard.Open()) Assert.NotEqual(card.Name, best.Name);
        using var target = new PictureTarget(card, 1920, 1009);
        var watch = Stopwatch.StartNew();
        new Frame(card, target, new ViewCamera(), 0, new Rgb(10, 20, 30)).Dispose();
        Assert.Equal([10, 20, 30, 255], target.Read()[..4]);
        output.WriteLine($"{card.Description}: {watch.ElapsedMilliseconds} ms for an empty picture");
    }
}
