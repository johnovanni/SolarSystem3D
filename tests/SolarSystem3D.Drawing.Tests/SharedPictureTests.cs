using SolarSystem3D.Core.Viewing;

namespace SolarSystem3D.Drawing.Tests;

/// <summary>Pictures that the window takes without a copy, on Windows. The way of the Mac can be tried on a Mac only.</summary>
public class SharedPictureTests
{
    [Fact]
    public void AnotherProgramOnTheCardSeesWhatIsDrawn()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var ours = GraphicsCard.Open();
        using var theirs = GraphicsCard.Open(); // stands for the window
        using var picture = SharedPicture.Make(ours, 321, 123);
        using var seen = WindowsPicture.Open(theirs, picture.Handle, 321, 123);
        for (byte k = 1; k < 20; k++)
        {
            picture.Begin();
            new Frame(ours, picture, new ViewCamera(), 0, new Rgb(k, 99, 7)).Dispose();
            picture.End();
            seen.Begin();
            byte[] read = seen.Read();
            seen.End();
            Assert.Equal([k, 99, 7, 255], read[..4]);
            Assert.Equal([k, 99, 7, 255], read[^4..]);
        }
        ours.ThrowIfRefused();
        theirs.ThrowIfRefused();
    }

    [Fact]
    public void TheCardIsTheOneThatTheWindowNames()
    {
        if (!OperatingSystem.IsWindows()) return;
        var (low, high) = WindowsCards.SoftwareNumber();
        using var card = GraphicsCard.Open([.. BitConverter.GetBytes(low), .. BitConverter.GetBytes(high)]);
        using var software = GraphicsCard.Open(CardChoice.Software);
        Assert.Equal(software.Description, card.Description);
        using var picture = SharedPicture.Make(card, 50, 50); // made on the same card, or it could not be taken
        picture.Begin();
        new Frame(card, picture, new ViewCamera(), 0, new Rgb(1, 2, 3)).Dispose();
        Assert.Equal([1, 2, 3, 255], picture.Read()[..4]);
        picture.End();
    }

    [Fact]
    public void PicturesOutliveTheirCard()
    {
        if (!OperatingSystem.IsWindows()) return;
        var card = GraphicsCard.Open();
        var picture = SharedPicture.Make(card, 50, 50);
        card.Lose();
        picture.LeaveCard();
        card.Dispose();
        picture.Dispose();
        picture.Dispose();
    }
}
