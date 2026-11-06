namespace AzurLaneModManager.DesktopApp.Gestures;

/// <summary>
/// How far a pressed pointer moved over a view since the last move it reported, as fractions of the view's width and height, so a view model can move something in
///  the view without knowing its size in pixels.
/// Right and down are positive.
/// </summary>
public sealed class PointerDrag
{
    public double DeltaX { get; }

    public double DeltaY { get; }

    public PointerDrag(double deltaX, double deltaY)
    {
        DeltaX = deltaX;
        DeltaY = deltaY;
    }
}
