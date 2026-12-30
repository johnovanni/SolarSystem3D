namespace SolarSystem3D.Drawing.Tests;

public class MapPictureTests
{
    private static byte[] Squares(int width, int height) =>
        [.. Enumerable.Range(0, width * height).SelectMany(k => Enumerable.Repeat((byte)((k % width + k / width) % 2 * 255), 3).Append((byte)255))];

    [Fact]
    public void HalfTheDotsWhiteIsHalfTheLight()
    {
        var map = MapPicture.FromBgra(Squares(8, 4), 8, 4);
        Assert.Equal([8 * 4, 4 * 2, 2 * 1, 1], map.Levels.Select(l => l.Length / 4));
        Assert.All(map.Levels[1].Where((_, k) => k % 4 != 3), v => Assert.Equal(188, v)); // 128 would be a fifth of the light
        Assert.All(map.Levels.Skip(1).SelectMany(l => l.Where((_, k) => k % 4 == 3)), v => Assert.Equal(255, v));
    }

    [Fact]
    public void ColorsStayWhatTheyAre()
    {
        byte[] one = [10, 100, 200, 255];
        var map = MapPicture.FromBgra([.. Enumerable.Repeat(one, 64 * 32).SelectMany(p => p)], 64, 32);
        Assert.Equal(7, map.Levels.Count);
        Assert.All(map.Levels, l => Assert.Equal(one, l[..4]));
    }

    [Fact]
    public void AWrongLengthIsRefused() => Assert.Throws<ArgumentException>(() => MapPicture.FromBgra(new byte[12], 2, 2));
}
