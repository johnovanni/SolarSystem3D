using AstroCore.Astronomy;
using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.Drawing.Tests;

public class StageTests
{
    /// <summary>A ball, a line and a dot, as the app's own picture has them.</summary>
    private sealed class Scene : IScene
    {
        private DotPainter? _dots;
        private LinePainter? _lines;
        private BallPainter? _balls;
        public int Opened, Closed;
        public ViewCamera Camera { get; } = new() { RadiusKm = 1000, DistanceKm = 5000 };
        public double JdTT => 2451545;
        public Rgb Background => new(4, 6, 14);

        public void Open(GraphicsCard card)
        {
            Opened++;
            (_dots, _lines, _balls) = (new(card), new(card), new(card));
            _balls.Set([new Ball(Vector3d.Zero, 1000, new(200, 100, 50), true, 0)]);
            _lines.Set(1, [new(-9000, 2000, 100), new(9000, -3000, 900)], new(0, 255, 0), 1.5, 1);
            _dots.SetPlaces(1, [new(0, 1900, 700)], new(255, 255, 255), 6);
        }

        public void Close() { Closed++; _dots?.Dispose(); _lines?.Dispose(); _balls?.Dispose(); }
        public void Draw(Frame frame) { _balls!.Draw(frame); _lines!.Draw(frame); _dots!.Draw(frame); }
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);
        public override long GetTimestamp() => Now.UtcTicks;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
    }

    private static byte[] Picture(Stage stage, int width = 640, int height = 400)
    {
        Assert.True(stage.IsReady());
        using var target = new PictureTarget(stage.Card, width, height);
        stage.Draw(target);
        return target.Read();
    }

    [Fact]
    public void TheSamePictureIsTheSameAHundredTimes()
    {
        using var stage = new Stage(() => GraphicsCard.Open(), new Scene());
        var first = Picture(stage);
        Assert.True(first.Distinct().Count() > 20, "something is drawn");
        for (int k = 0; k < 100; k++) Assert.True(first.AsSpan().SequenceEqual(Picture(stage)), $"picture {k}");
    }

    [Fact]
    public void AfterALossThePictureIsRightAgain()
    {
        var scene = new Scene();
        using var stage = new Stage(() => GraphicsCard.Open(), scene);
        int closing = 0;
        stage.Closing += () => closing++;
        var before = Picture(stage);
        var card = stage.Card;
        card.Lose();
        Assert.True(before.AsSpan().SequenceEqual(Picture(stage)));
        Assert.NotSame(card, stage.Card);
        Assert.Equal((2, 1, 1), (scene.Opened, scene.Closed, closing));
    }

    [Fact]
    public void ACardThatIsNotThereForAWhileIsWaitedFor()
    {
        var clock = new Clock();
        int asked = 0;
        bool there = true;
        using var stage = new Stage(() => { asked++; return there ? GraphicsCard.Open() : throw new NoGraphicsException("no"); }, new Scene(), clock);
        Assert.True(stage.IsReady());
        stage.Card.Lose();
        there = false;
        for (int k = 0; k < 100; k++) { Assert.False(stage.IsReady()); clock.Now += TimeSpan.FromSeconds(0.1); }
        Assert.InRange(asked, 9, 13); // once a second, not at every picture
        there = true;
        clock.Now += TimeSpan.FromSeconds(1.1);
        Assert.True(stage.IsReady());
        stage.Card.Lose();
        there = false;
        Assert.False(stage.IsReady());
        clock.Now += TimeSpan.FromSeconds(31);
        Assert.Equal("no", Assert.Throws<NoGraphicsException>(() => stage.IsReady()).Message);
    }

    /// <summary>The first to notice a loss can be the picture itself, or the window that it is for.</summary>
    [Fact]
    public void ALossThatSomebodyElseNoticesIsWaitedForToo()
    {
        var clock = new Clock();
        bool there = true;
        var scene = new Scene();
        using var stage = new Stage(() => there ? GraphicsCard.Open() : throw new NoGraphicsException("no"), scene, clock);
        Assert.True(stage.IsReady());
        there = false;
        stage.Lost("the picture failed");
        Assert.False(stage.IsOpen);
        for (int k = 0; k < 20; k++) { Assert.False(stage.IsReady()); clock.Now += TimeSpan.FromSeconds(1); }
        stage.Lost("the window too"); // while there is no card: the patience does not begin anew
        clock.Now += TimeSpan.FromSeconds(11);
        Assert.Throws<NoGraphicsException>(() => stage.IsReady());
        there = true;
        clock.Now += TimeSpan.FromSeconds(2);
        Assert.True(stage.IsReady());
        Assert.Equal((2, 1), (scene.Opened, scene.Closed));
        for (int k = 0; k < 3; k++) { stage.Lost("again"); clock.Now += TimeSpan.FromSeconds(2); Assert.True(stage.IsReady()); }
        Assert.Contains("(again)", Assert.Throws<NoGraphicsException>(() => { for (int k = 0; k < 3; k++) { stage.Lost("again"); clock.Now += TimeSpan.FromSeconds(2); stage.IsReady(); } }).Message);
    }

    private sealed class Weak : IScene
    {
        public int Failures = 1, Closed;
        public ViewCamera Camera { get; } = new();
        public double JdTT => 0;
        public Rgb Background => default;
        public void Open(GraphicsCard card) { if (Failures-- > 0) throw new NoGraphicsException("lost while painters were made"); }
        public void Close() => Closed++;
        public void Draw(Frame frame) { }
    }

    [Fact]
    public void ACardThatIsLostWhileTheSceneOpensIsTriedAgain()
    {
        var clock = new Clock();
        var scene = new Weak { Failures = 0 };
        using var stage = new Stage(() => GraphicsCard.Open(), scene, clock);
        Assert.True(stage.IsReady());
        scene.Failures = 1;
        stage.Lost("the picture failed");
        clock.Now += TimeSpan.FromSeconds(2);
        Assert.False(stage.IsReady());
        Assert.Equal(2, scene.Closed); // what it had made is let go
        clock.Now += TimeSpan.FromSeconds(2);
        Assert.True(stage.IsReady());
    }

    [Fact]
    public void AComputerWithoutACardIsSaidAtOnce()
    {
        using var stage = new Stage(() => throw new NoGraphicsException("none here"), new Scene());
        Assert.Equal("none here", Assert.Throws<NoGraphicsException>(() => stage.IsReady()).Message);
    }

    [Fact]
    public void ACardThatIsLostAgainAndAgainIsGivenUp()
    {
        var clock = new Clock();
        using var stage = new Stage(() => GraphicsCard.Open(), new Scene(), clock);
        for (int k = 0; k < 5; k++) { Assert.True(stage.IsReady()); stage.Card.Lose(); }
        Assert.Contains("again and again", Assert.Throws<NoGraphicsException>(() => { stage.IsReady(); stage.Card.Lose(); stage.IsReady(); }).Message);
    }

    [Fact]
    public void LossesFarApartAreNoTrouble()
    {
        var clock = new Clock();
        using var stage = new Stage(() => GraphicsCard.Open(), new Scene(), clock);
        for (int k = 0; k < 12; k++) { Assert.True(stage.IsReady()); stage.Card.Lose(); clock.Now += TimeSpan.FromSeconds(30); }
        Assert.True(stage.IsReady());
    }

    [Theory]
    [InlineData(1, 1), InlineData(1, 700), InlineData(3000, 2)]
    public void AnySizeCanBeDrawn(int width, int height)
    {
        using var stage = new Stage(() => GraphicsCard.Open(), new Scene());
        Assert.Equal(width * height * 4, Picture(stage, width, height).Length);
        stage.Card.ThrowIfRefused();
    }
}
