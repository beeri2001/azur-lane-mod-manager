namespace AzurLaneModManager.Ui;

public static class MainThreadGuard
{
    /// <exception cref="InvalidOperationException">The current thread is not the main thread.</exception>
    public static void ThrowIfNotOnMainThread()
    {
        if (!MainThread.IsMainThread)
            throw new InvalidOperationException("This operation requires the main thread.");
    }
}
