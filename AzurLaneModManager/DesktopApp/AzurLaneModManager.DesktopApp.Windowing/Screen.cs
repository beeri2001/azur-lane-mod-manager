namespace AzurLaneModManager.DesktopApp.Windowing;

/// <summary>
/// One of the PC's screens.
/// </summary>
public sealed record Screen
{
    /// <summary>
    /// The part of the screen that windows can use: without the taskbar.
    /// </summary>
    public ScreenRectangle WorkArea { get; }

    /// <summary>
    /// How much larger Windows shows everything on this screen: 1.5 at a scaling of 150%.
    /// </summary>
    public double Scaling { get; }

    public Screen(ScreenRectangle workArea, double scaling)
    {
        WorkArea = workArea;
        Scaling = scaling;
    }
}
