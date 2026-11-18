using AzurLaneModManager.Events;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Android's installer ended without installing the update, for example because the user said no, and the app kept running.
/// </summary>
public sealed class ApkInstallStopped : AppEvent
{
}
