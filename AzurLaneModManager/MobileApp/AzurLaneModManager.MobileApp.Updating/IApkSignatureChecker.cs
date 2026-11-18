namespace AzurLaneModManager.MobileApp.Updating;

/// <summary>
/// Compares the key an APK was signed with to this app's own.
/// </summary>
public interface IApkSignatureChecker
{
    /// <summary>
    /// Whether the APK at <paramref name="apkPath"/> can install over this app: Android refuses an APK signed with another key.
    /// </summary>
    bool IsSignedLikeThisApp(string apkPath);
}
