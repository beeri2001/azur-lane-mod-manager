using AzurLaneModManager.DesktopApp.Windowing;
using AzurLaneModManager.Mvvm;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Windows.Graphics;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// Opens the app's window with the size and position it had last time, maximised when it was, and remembers them when the user changes them.
/// </summary>
public sealed class WindowPlacementService
{
    // The window reports every step while the user drags it, and each save writes the settings file.
    private static readonly TimeSpan SaveDelay = TimeSpan.FromMilliseconds(500);

    private readonly SavedWindowPlacement _savedPlacement;
    private readonly WindowPlacementFitter _placementFitter;
    private readonly ScreenReader _screenReader;
    private readonly IErrorReporter _errorReporter;

    public WindowPlacementService(
        SavedWindowPlacement savedPlacement,
        WindowPlacementFitter placementFitter,
        ScreenReader screenReader,
        IErrorReporter errorReporter)
    {
        _savedPlacement = savedPlacement;
        _placementFitter = placementFitter;
        _screenReader = screenReader;
        _errorReporter = errorReporter;
    }

    /// <summary>
    /// Give <paramref name="window"/> the saved placement before it shows, and remember its changes from then on.
    /// Without a saved placement the window keeps the size it was given, made smaller and moved onto the main screen when that screen is too small for it.
    /// </summary>
    public void Attach(Window window)
    {
        // Not when its handler is set: MAUI gives the window its own width and height after that.
        window.Created += OnCreated;

        void OnCreated(object? sender, EventArgs eventArgs)
        {
            if (window.Handler?.PlatformView is not Microsoft.UI.Xaml.Window nativeWindow)
                return;

            // The app opens without this too, only not where the user left it.
            try
            {
                WindowPlacement placement = Restore(nativeWindow.AppWindow);
                Remember(nativeWindow, placement);
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Opening the window where it was last time");
            }
        }
    }

    // At the first start there is nothing saved: the window's first size and Windows' own position are fitted the same way, so they fit a small screen too.
    private WindowPlacement Restore(AppWindow appWindow)
    {
        WindowPlacement wantedPlacement = _savedPlacement.Read() ?? ReadRestoredPlacement(appWindow);
        WindowPlacement placement = _placementFitter.Fit(wantedPlacement, _screenReader.ReadAll());
        ScreenRectangle bounds = placement.Bounds;
        RectInt32 nativeBounds = new RectInt32(bounds.X, bounds.Y, bounds.Width, bounds.Height);

        appWindow.MoveAndResize(nativeBounds);
        // Windows scales a window that arrives on a screen with another scaling, so its size is set again once it is there.
        if (appWindow.Size.Width != bounds.Width || appWindow.Size.Height != bounds.Height)
            appWindow.MoveAndResize(nativeBounds);

        if (placement.IsMaximised && appWindow.Presenter is OverlappedPresenter presenter)
            presenter.Maximize();

        return placement;
    }

    // Saved shortly after a change and not only when the window closes: an update quits the app, and Windows may end it, without closing the window first.
    private void Remember(Microsoft.UI.Xaml.Window nativeWindow, WindowPlacement openedPlacement)
    {
        WindowPlacement placement = openedPlacement;
        WindowPlacement lastSaved = openedPlacement;

        DispatcherQueueTimer saveTimer = nativeWindow.DispatcherQueue.CreateTimer();
        saveTimer.Interval = SaveDelay;
        saveTimer.IsRepeating = false;
        saveTimer.Tick += (_, _) => Save();

        nativeWindow.AppWindow.Changed += OnChanged;
        nativeWindow.Closed += (_, _) => OnClosed();

        void OnChanged(AppWindow appWindow, AppWindowChangedEventArgs change)
        {
            if (!change.DidPositionChange && !change.DidSizeChange && !change.DidPresenterChange)
                return;

            try
            {
                placement = ReadPlacement(appWindow, placement);
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Reading the window's size and position");
                return;
            }

            // Starting it again while it runs starts the wait over.
            saveTimer.Start();
        }

        void OnClosed()
        {
            saveTimer.Stop();
            Save();
        }

        void Save()
        {
            if (placement == lastSaved)
                return;

            try
            {
                _savedPlacement.Save(placement);
                lastSaved = placement;
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Saving the window's size and position");
            }
        }
    }

    // A minimised window keeps its whole placement: Windows places it far outside the screens.
    private WindowPlacement ReadPlacement(AppWindow appWindow, WindowPlacement previous)
    {
        if (appWindow.Presenter is not OverlappedPresenter presenter)
            return previous;

        return presenter.State switch
        {
            OverlappedPresenterState.Restored => ReadRestoredPlacement(appWindow),
            OverlappedPresenterState.Maximized => _placementFitter.Maximise(previous, _screenReader.ReadScreenOf(appWindow), _screenReader.ReadAll()),
            _ => previous
        };
    }

    private WindowPlacement ReadRestoredPlacement(AppWindow appWindow)
    {
        ScreenRectangle bounds = new ScreenRectangle(appWindow.Position.X, appWindow.Position.Y, appWindow.Size.Width, appWindow.Size.Height);

        return new WindowPlacement(bounds, _screenReader.ReadScreenOf(appWindow).Scaling, isMaximised: false);
    }
}
