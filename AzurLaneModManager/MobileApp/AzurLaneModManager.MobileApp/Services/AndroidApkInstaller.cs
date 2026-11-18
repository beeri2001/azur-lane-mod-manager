using Android.App;
using Android.Content;
using Android.Content.PM;
using AzurLaneModManager.MobileApp.Updating;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Installs an APK through Android's <see cref="PackageInstaller"/>, where the user confirms the install.
/// </summary>
public sealed class AndroidApkInstaller : IApkInstaller
{
    private const string SessionFileName = "update.apk";
    private const int UnknownStatus = int.MinValue;

    // Android's request to confirm, until this app's activity is in front to show it.
    private Intent? _pendingConfirmation;
    private bool _isActivityInFront;

    /// <inheritdoc/>
    public bool HasOpenInstall =>
        Android.App.Application.Context.PackageManager!.PackageInstaller.MySessions.Count > 0;

    /// <inheritdoc/>
    public async Task<bool> TryStartInstallAsync(string apkPath, CancellationToken cancellationToken)
    {
        Context context = Android.App.Application.Context;
        PackageInstaller installer = context.PackageManager!.PackageInstaller;
        int? sessionId = null;
        try
        {
            AbandonOpenInstalls(installer);

            long length = new FileInfo(apkPath).Length;
            PackageInstaller.SessionParams parameters = new PackageInstaller.SessionParams(PackageInstallMode.FullInstall);
            parameters.SetAppPackageName(context.PackageName);
            parameters.SetSize(length);
            sessionId = installer.CreateSession(parameters);

            using PackageInstaller.Session session = installer.OpenSession(sessionId.Value);
            await WriteApkAsync(session, apkPath, length, cancellationToken);
            session.Commit(CreateStatusReceiver(context).IntentSender);

            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or Java.IO.IOException or Java.Lang.SecurityException or Java.Lang.IllegalStateException)
        {
            Abandon(installer, sessionId);

            return false;
        }
        catch (OperationCanceledException)
        {
            Abandon(installer, sessionId);

            throw;
        }
    }

    /// <summary>
    /// Follows what Android's installer reports: it asks for the user's confirmation, or says the install ended.
    /// </summary>
    /// <returns>Whether the install ended without installing the update.</returns>
    public bool HandleStatus(Intent intent)
    {
        int status = intent.GetIntExtra(PackageInstaller.ExtraStatus, UnknownStatus);
        if (status == (int)PackageInstallStatus.PendingUserAction)
        {
            _pendingConfirmation = ReadConfirmation(intent);
            ShowPendingConfirmation();

            return false;
        }

        _pendingConfirmation = null;

        return status != (int)PackageInstallStatus.Success;
    }

    /// <summary>
    /// This app's activity came to the front, so it can show Android's request to confirm: Android does not let an app in the background open it.
    /// </summary>
    public void OnActivityResumed()
    {
        _isActivityInFront = true;
        ShowPendingConfirmation();
    }

    /// <summary>
    /// This app's activity left the front.
    /// </summary>
    public void OnActivityPaused() =>
        _isActivityInFront = false;

    private void ShowPendingConfirmation()
    {
        if (_pendingConfirmation is null || !_isActivityInFront || Platform.CurrentActivity is not Activity activity)
            return;

        Intent confirmation = _pendingConfirmation;
        _pendingConfirmation = null;
        activity.StartActivity(confirmation);
    }

    // An install the user never answered would otherwise stay open next to the new one.
    private static void AbandonOpenInstalls(PackageInstaller installer)
    {
        foreach (PackageInstaller.SessionInfo session in installer.MySessions)
            installer.AbandonSession(session.SessionId);
    }

    private static async Task WriteApkAsync(PackageInstaller.Session session, string apkPath, long length, CancellationToken cancellationToken)
    {
        await using FileStream source = File.OpenRead(apkPath);
        await using Stream target = session.OpenWrite(SessionFileName, 0, length);
        await source.CopyToAsync(target, cancellationToken);
        await target.FlushAsync(cancellationToken);
        session.Fsync(target);
    }

    // Android fills in the status, so the intent is mutable; naming the receiver keeps it from reaching anything else.
    private static PendingIntent CreateStatusReceiver(Context context)
    {
        Intent intent = new Intent(context, typeof(ApkInstallStatusReceiver));

        return PendingIntent.GetBroadcast(context, 0, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Mutable)!;
    }

    private static Intent? ReadConfirmation(Intent intent)
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(34))
            return (Intent?)intent.GetParcelableExtra(Intent.ExtraIntent, Java.Lang.Class.FromType(typeof(Intent)));

#pragma warning disable CA1422 // The typed call is unreliable on Android 13, and does not exist before it.
        return (Intent?)intent.GetParcelableExtra(Intent.ExtraIntent);
#pragma warning restore CA1422
    }

    private static void Abandon(PackageInstaller installer, int? sessionId)
    {
        if (sessionId is int id)
            installer.AbandonSession(id);
    }
}
