using AstroCore.Astronomy;
using SolarSystem3D.Core.Globes;

namespace SolarSystem3D.Tests;

public class BlackAreasTests
{
    /// <summary>A gray map that is black where a test says so, by latitude and east longitude in degrees.</summary>
    private static BlackAreas Map(Func<double, double, bool> black)
    {
        const int wide = 720, high = 360;
        var pixels = new byte[4 * wide * high];
        for (int y = 0; y < high; y++)
            for (int x = 0; x < wide; x++)
                for (int k = 0; k < 3; k++)
                    pixels[4 * (y * wide + x) + k] = black(90 - (y + 0.5) / 2, (x + 0.5) / 2 - 180) ? (byte)5 : (byte)90;
        return new BlackAreas(pixels, wide, high);
    }

    private static Vector3d From(double latitude, double longitude, double radii)
    {
        double lat = latitude * Math.PI / 180, lon = longitude * Math.PI / 180;
        return new Vector3d(Math.Cos(lat) * Math.Cos(lon), Math.Cos(lat) * Math.Sin(lon), Math.Sin(lat)) * radii;
    }

    [Fact]
    public void TheWholeDiskOrNothing()
    {
        Assert.Equal(1, Map((_, _) => true).PartOfDisk(From(20, 30, 5), 0.9));
        Assert.Equal(0, Map((_, _) => false).PartOfDisk(From(20, 30, 5), 0.9));
        Assert.Equal(0, Map((_, _) => true).PartOfDisk(From(20, 30, 0.5), 0.9)); // inside the globe there is no disk
    }

    /// <summary>A black southern half: all of the disk from the south, none from the north, half from the equator.</summary>
    [Theory]
    [InlineData(-90, 1, 0.01)]
    [InlineData(90, 0, 0.01)]
    [InlineData(0, 0.5, 0.02)]
    [InlineData(-30, 0.75, 0.02)] // the equator is an ellipse half as high as wide, which leaves (1 - sin 30) / 2 on one side
    public void FarAwayItIsWhatGeometrySays(double latitude, double part, double within) =>
        Assert.Equal(part, Map((lat, _) => lat < 0).PartOfDisk(From(latitude, 77, 10_000), 1), within);

    /// <summary>The western half is black, so the side that shows tells east from west.</summary>
    [Theory]
    [InlineData(90, 0)]
    [InlineData(-90, 1)]
    [InlineData(0, 0.5)]
    [InlineData(180, 0.5)]
    public void EastAndWestAreNotMixedUp(double longitude, double part) =>
        Assert.Equal(part, Map((_, lon) => lon < 0).PartOfDisk(From(0, longitude, 10_000), 1), 0.02);

    /// <summary>Close by, less of the globe shows: from 2 radii the pole's cap north of 60 degrees fills the disk, from far away a quarter of it.</summary>
    [Fact]
    public void CloseByACapFillsMoreOfTheDisk()
    {
        var cap = Map((lat, _) => lat > 60);
        Assert.Equal(0.25, cap.PartOfDisk(From(90, 0, 10_000), 1), 0.02);
        double near = cap.PartOfDisk(From(90, 0, 1.5), 1);
        // The edge of the cap is seen at this angle from the middle, and the edge of the disk at asin(1 / 1.5).
        double edge = Math.Atan2(0.5, 1.5 - Math.Cos(Math.PI / 6)), disk = Math.Asin(1 / 1.5);
        Assert.Equal(Math.Pow(Math.Sin(edge) / Math.Sin(disk), 2), near, 0.02);
    }

    /// <summary>A filled-in color is no picture either, so it counts, although it is not black.</summary>
    [Fact]
    public void AFilledInNorthCounts()
    {
        var pixels = new byte[4 * 360 * 180];
        Array.Fill(pixels, (byte)90);
        var filled = new BlackAreas(pixels, 360, 180, filledNorthOf: 60);
        Assert.Equal(0.25, filled.PartOfDisk(From(90, 0, 10_000), 1), 0.02);
        Assert.Equal(0, filled.PartOfDisk(From(-90, 0, 10_000), 1));
    }

    /// <summary>A plain color filled in with an outline of its own counts too, also when the picture's compression has changed it a little.</summary>
    [Fact]
    public void APlainColorCounts()
    {
        var pixels = new byte[4 * 360 * 180];
        for (int at = 0; at < pixels.Length; at += 4)
            (pixels[at], pixels[at + 1], pixels[at + 2]) = at / 4 % 360 < 180 ? ((byte)107, (byte)113, (byte)114) : ((byte)107, (byte)118, (byte)115); // blue, green, red
        Assert.Equal(1, new BlackAreas(pixels, 360, 180, plainColor: 0x73706B).PartOfDisk(From(0, -90, 10_000), 1));
        Assert.Equal(0, new BlackAreas(pixels, 360, 180, plainColor: 0x73706B).PartOfDisk(From(0, 90, 10_000), 1));
    }

    /// <summary>What the note says: black for want of a picture, or filled in.</summary>
    [Fact]
    public void TheNoteSaysWhatIsMissing()
    {
        GlobeCatalog.TryGet("599", out var jupiter);
        GlobeCatalog.TryGet("899", out var neptune);
        Assert.Equal("Parts of Jupiter are missing from the map and show as black", jupiter.MissingNote);
        Assert.Equal("There is no good picture of Neptune's far north, so a plain color is shown there", neptune.MissingNote);
        GlobeCatalog.TryGet("801", out var triton);
        Assert.Equal("There is no good picture of much of Triton's north, so a plain color is shown there", triton.MissingNote);
    }

    [Fact]
    public void ASizeThatDoesNotFitIsRefused() => Assert.Throws<ArgumentException>(() => new BlackAreas(new byte[10], 2, 2));
}
