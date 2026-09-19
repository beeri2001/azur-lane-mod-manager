using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Provider;

namespace AzurLaneModManager.MobileApp;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize
        | ConfigChanges.Orientation
        | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout
        | ConfigChanges.SmallestScreenSize
        | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    private TaskCompletionSource<bool>? _permissionRequest;

    public async Task<bool> RequestManageExternalStorageAsync()
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.R)
            return true;

        if (Android.OS.Environment.IsExternalStorageManager)
            return true;

        _permissionRequest = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var intent = new Intent(
            Settings.ActionManageAppAllFilesAccessPermission,
            Android.Net.Uri.Parse($"package:{AppInfo.PackageName}"));

        StartActivity(intent);

        bool granted = await _permissionRequest.Task;
        return granted;
    }

    protected override void OnResume()
    {
        base.OnResume();

        if (_permissionRequest is null)
            return;

        bool granted = Android.OS.Environment.IsExternalStorageManager;

        _permissionRequest.TrySetResult(granted);
        _permissionRequest = null;
    }
}
