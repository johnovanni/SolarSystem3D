namespace SolarSystem3D.Core.Viewing;

/// <summary>Sizes the main window to the screen it opens on.</summary>
public static class WindowFit
{
    /// <summary>The largest share of the work area the restored window may take, leaving its edges easy to reach.</summary>
    public const double MaxFraction = 0.92;

    /// <summary>
    /// The preferred size, shrunk if needed to <see cref="MaxFraction"/> of the work area, centred in it.
    /// All values are in the same units (WPF device-independent pixels).
    /// </summary>
    public static (double Left, double Top, double Width, double Height) Fit(
        double workLeft, double workTop, double workWidth, double workHeight, double preferredWidth, double preferredHeight)
    {
        double w = Math.Min(preferredWidth, workWidth * MaxFraction);
        double h = Math.Min(preferredHeight, workHeight * MaxFraction);
        return (workLeft + (workWidth - w) / 2, workTop + (workHeight - h) / 2, w, h);
    }

    /// <summary>A place for a window that nobody should see: to the right of and below all the screens, given as the rectangle around them.</summary>
    public static (double Left, double Top) OffScreen(double screensLeft, double screensTop, double screensWidth, double screensHeight) =>
        (screensLeft + screensWidth + 200, screensTop + screensHeight + 200);
}
