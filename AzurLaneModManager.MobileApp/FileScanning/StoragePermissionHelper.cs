using Android.Content;
using Microsoft.Maui.Controls;

namespace AzurLaneModManager.MobileApp.FileScanning;

/// <summary>
/// Helper for requesting and managing storage permissions on Android.
/// </summary>
public static class StoragePermissionHelper
{
    /// <summary>
    /// Request MANAGE_EXTERNAL_STORAGE permission from the user via system settings.
    /// Returns true if permission is granted after request, false otherwise.
    /// </summary>
    public static async Task<bool> RequestManageExternalStoragePermissionAsync()
    {
#if ANDROID
        try
        {
            // First check if permission is already granted
            if (await HasManageExternalStoragePermissionAsync())
            {
                System.Diagnostics.Debug.WriteLine("[StoragePermissionHelper] MANAGE_EXTERNAL_STORAGE permission already granted");
                return true;
            }

            System.Diagnostics.Debug.WriteLine("[StoragePermissionHelper] Requesting MANAGE_EXTERNAL_STORAGE permission");

            if (string.IsNullOrEmpty(AppInfo.PackageName))
            {
                System.Diagnostics.Debug.WriteLine("[StoragePermissionHelper] Failed to get application package name");
                return false;
            }

            MainActivity activity = Platform.CurrentActivity as MainActivity
                ?? throw new InvalidOperationException($"{nameof(Platform)}.{nameof(Platform.CurrentActivity)} is not the Android '{nameof(MainActivity)}'");
            bool granted = await activity.RequestManageExternalStorageAsync();

            System.Diagnostics.Debug.WriteLine($"[StoragePermissionHelper] Permission after request: {granted}");
            return granted;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[StoragePermissionHelper] Error requesting permission: {exception.Message}");
            return false;
        }
#else
        return false;
#endif
    }

    /// <summary>
    /// Check if MANAGE_EXTERNAL_STORAGE permission is currently granted.
    /// </summary>
    public static async Task<bool> HasManageExternalStoragePermissionAsync()
    {
#if ANDROID
        try
        {
            // Check if MANAGE_EXTERNAL_STORAGE permission is granted
            bool hasPermission = Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.R &&
                                 Android.OS.Environment.IsExternalStorageManager;

            System.Diagnostics.Debug.WriteLine($"[StoragePermissionHelper] MANAGE_EXTERNAL_STORAGE permission status: {hasPermission}");
            return hasPermission;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[StoragePermissionHelper] Error checking permission: {exception.Message}");
            return false;
        }
#else
        return false;
#endif
    }
}
