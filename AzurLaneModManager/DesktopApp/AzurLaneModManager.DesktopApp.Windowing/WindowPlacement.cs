namespace AzurLaneModManager.DesktopApp.Windowing;

/// <summary>
/// Where a window is and whether it is maximised.
/// </summary>
public sealed record WindowPlacement
{
    /// <summary>
    /// The window's size and position while it is not maximised, which it returns to when the user restores it.
    /// </summary>
    public ScreenRectangle Bounds { get; }

    /// <summary>
    /// The scaling of the screen that <see cref="Bounds"/> are on: the same size in pixels looks smaller on a screen with a larger scaling.
    /// </summary>
    public double Scaling { get; }

    public bool IsMaximised { get; }

    public WindowPlacement(ScreenRectangle bounds, double scaling, bool isMaximised)
    {
        Bounds = bounds;
        Scaling = scaling;
        IsMaximised = isMaximised;
    }
}
