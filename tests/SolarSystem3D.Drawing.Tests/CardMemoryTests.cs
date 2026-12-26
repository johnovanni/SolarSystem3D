using System.Diagnostics;

namespace SolarSystem3D.Drawing.Tests;

/// <summary>Takes about a minute and measures the memory of the whole process, so tools/Run-Tests.ps1 runs it as a part of its own.</summary>
public class CardMemoryTests
{
    [Fact]
    public void OpeningAndClosingDoesNotFillTheMemory()
    {
        long after20 = 0;
        for (int k = 1; k <= 200; k++)
        {
            using (var card = GraphicsCard.Open())
            using (var target = new PictureTarget(card, 200, 200))
            {
                new Frame(card, target, new ViewCamera(), 0).Dispose();
                target.Read();
            }
            if (k == 20) after20 = Memory();
        }
        long grown = (Memory() - after20) / (1 << 20);
        Assert.True(grown < 20, $"{grown} MB more");

        static long Memory()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            using var me = Process.GetCurrentProcess();
            return me.PrivateMemorySize64;
        }
    }
}
