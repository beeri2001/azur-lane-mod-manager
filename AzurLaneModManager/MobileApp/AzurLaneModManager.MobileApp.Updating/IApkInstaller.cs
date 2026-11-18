namespace AzurLaneModManager.MobileApp.Updating;

/// <summary>
/// Hands an APK to Android's installer, where the user confirms the install.
/// </summary>
public interface IApkInstaller
{
    /// <summary>
    /// Whether Android still holds an install this app started, for example one waiting for the user's confirmation.
    /// </summary>
    bool HasOpenInstall { get; }

    /// <summary>
    /// Starts installing the APK at <paramref name="apkPath"/>.
    /// </summary>
    /// <returns>Whether Android took the APK; the install's own result arrives later, or never when Android stops this app for it.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    Task<bool> TryStartInstallAsync(string apkPath, CancellationToken cancellationToken);
}
