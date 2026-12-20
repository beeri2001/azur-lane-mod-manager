namespace AzurLaneModManager.DesktopApp.Windowing;

/// <summary>
/// A rectangle on the PC's screens, in pixels: a window's, or the part of a screen that windows can use.
/// The main screen starts at 0, 0, so a screen left of or above it has negative positions.
/// </summary>
public sealed record ScreenRectangle
{
    public int X { get; }

    public int Y { get; }

    public int Width { get; }

    public int Height { get; }

    public ScreenRectangle(int x, int y, int width, int height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }
}
