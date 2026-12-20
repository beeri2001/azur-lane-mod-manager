namespace AzurLaneModManager.DesktopApp.Windowing;

/// <summary>
/// Fits a window's size and position on the PC's screens: since they were saved, a screen may be disconnected, or have another resolution or scaling.
/// </summary>
public sealed class WindowPlacementFitter
{
    // Windows gives a window an invisible edge to resize it by, which lies off the screen when the window is against the screen's side.
    // It is 7 pixels at a scaling of 100% and grows with the scaling.
    private const int InvisibleEdge = 16;

    /// <summary>
    /// Where to open a window that was at <paramref name="placement"/>: there, when it lies on the screens as a whole; otherwise moved onto the screen that shows most of it,
    ///  and made smaller when it is larger than that screen.
    /// It looks as large as it was, also when that screen has another scaling.
    /// </summary>
    /// <param name="placement">The window's saved placement.</param>
    /// <param name="screens">The screens there are now, the main screen first: the window goes there when it is on no screen at all.</param>
    public WindowPlacement Fit(WindowPlacement placement, IReadOnlyList<Screen> screens)
    {
        if (screens.Count == 0)
            return placement;

        Screen screen = FindScreen(placement.Bounds, screens);
        ScreenRectangle bounds = Scale(placement.Bounds, screen.Scaling / placement.Scaling);
        if (!IsWhollyOn(bounds, screens))
            bounds = MoveInto(bounds, screen.WorkArea);

        return new WindowPlacement(bounds, screen.Scaling, placement.IsMaximised);
    }

    /// <summary>
    /// The placement of a window that was at <paramref name="placement"/> and is now maximised on <paramref name="screen"/>.
    /// It keeps the size and position it returns to; when those are on another screen, they move to the same place on this one, so the window opens on this screen next time.
    /// </summary>
    /// <param name="placement">The window's placement before this change.</param>
    /// <param name="screen">The screen the window is maximised on, one of <paramref name="screens"/>.</param>
    /// <param name="screens">The screens there are now.</param>
    public WindowPlacement Maximise(WindowPlacement placement, Screen screen, IReadOnlyList<Screen> screens)
    {
        ScreenRectangle bounds = placement.Bounds;
        Screen previousScreen = FindScreen(bounds, screens);
        if (previousScreen == screen)
            return new WindowPlacement(bounds, placement.Scaling, isMaximised: true);

        ScreenRectangle movedBounds = new ScreenRectangle(
            bounds.X - previousScreen.WorkArea.X + screen.WorkArea.X,
            bounds.Y - previousScreen.WorkArea.Y + screen.WorkArea.Y,
            bounds.Width,
            bounds.Height);

        return Fit(new WindowPlacement(movedBounds, placement.Scaling, isMaximised: true), [screen]);
    }

    // The first of the largest, so the main screen when no screen shows any of the window.
    private static Screen FindScreen(ScreenRectangle window, IReadOnlyList<Screen> screens) =>
        screens.MaxBy(screen => SharedArea(window, screen.WorkArea))!;

    private static ScreenRectangle Scale(ScreenRectangle window, double factor) =>
        new ScreenRectangle(window.X, window.Y, (int)Math.Round(window.Width * factor), (int)Math.Round(window.Height * factor));

    private static ScreenRectangle MoveInto(ScreenRectangle window, ScreenRectangle workArea)
    {
        int width = Math.Min(window.Width, workArea.Width);
        int height = Math.Min(window.Height, workArea.Height);

        return new ScreenRectangle(
            Math.Clamp(window.X, workArea.X, workArea.X + workArea.Width - width),
            Math.Clamp(window.Y, workArea.Y, workArea.Y + workArea.Height - height),
            width,
            height);
    }

    // Screens never overlap, so the parts of the window on each of them add up to the whole window.
    private static bool IsWhollyOn(ScreenRectangle window, IReadOnlyList<Screen> screens)
    {
        ScreenRectangle visiblePart = new ScreenRectangle(
            window.X + InvisibleEdge,
            window.Y + InvisibleEdge,
            window.Width - (2 * InvisibleEdge),
            window.Height - (2 * InvisibleEdge));

        return screens.Sum(screen => SharedArea(visiblePart, screen.WorkArea)) == (long)visiblePart.Width * visiblePart.Height;
    }

    private static long SharedArea(ScreenRectangle first, ScreenRectangle second)
    {
        long width = Math.Min((long)first.X + first.Width, (long)second.X + second.Width) - Math.Max(first.X, second.X);
        long height = Math.Min((long)first.Y + first.Height, (long)second.Y + second.Height) - Math.Max(first.Y, second.Y);

        return width > 0 && height > 0 ? width * height : 0;
    }
}
