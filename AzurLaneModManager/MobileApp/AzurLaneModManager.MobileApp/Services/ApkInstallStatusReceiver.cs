using Android.Content;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.Updating;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Receives what Android's installer reports about the update, for <see cref="AndroidApkInstaller"/>.
/// </summary>
[BroadcastReceiver(Exported = false)]
public sealed class ApkInstallStatusReceiver : BroadcastReceiver
{
    // Android can start the app just for this report, before any page exists, so the note is removed here and not by the update row.
    public override void OnReceive(Context? context, Intent? intent)
    {
        IServiceProvider? services = IPlatformApplication.Current?.Services;
        if (intent is null || services is null)
            return;

        if (!services.GetRequiredService<AndroidApkInstaller>().HandleStatus(intent))
            return;

        services.GetRequiredService<MobileUpdateService>().NoteInstallStopped();
        services.GetRequiredService<IEventBus>().Publish(new ApkInstallStopped());
    }
}
