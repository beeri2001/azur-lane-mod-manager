namespace AzurLaneModManager.MobileApp;

internal static class MainThreadGuard
{
    public static void ThrowIfNotOnMainThread()
    {
        if (!MainThread.IsMainThread)
            throw new InvalidOperationException("This operation requires the main thread.");
    }
}
