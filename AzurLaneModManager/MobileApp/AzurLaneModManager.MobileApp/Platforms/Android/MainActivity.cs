using Android.App;
using Android.Content.PM;
using AzurLaneModManager.MobileApp.ApiIntegration;
using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.Updates;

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
    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);

        if (hasFocus)
            RefreshShizukuState();
    }

    protected override void OnResume()
    {
        base.OnResume();

        RefreshShizukuState();
        IPlatformApplication.Current?.Services.GetService<AndroidApkInstaller>()?.OnActivityResumed();

        // The user may have come back from Android's settings, where they allowed the local network.
        IPlatformApplication.Current?.Services.GetService<MobileApiDiscovery>()?.StartIfPermitted();

        // Once when the app starts, and each time it comes back from another app: the game's files change only while the user is elsewhere.
        // A page of the app closing (a mod's details) resumes nothing.
        IPlatformApplication.Current?.Services.GetService<InstalledModsCheckService>()?.Start();

        // The mod server may have been updated meanwhile, or a release may have come out.
        // When the app starts, no mod server is found yet, so nothing is asked.
        IPlatformApplication.Current?.Services.GetService<VersionRecheckService>()?.Start();
    }

    protected override void OnPause()
    {
        IPlatformApplication.Current?.Services.GetService<AndroidApkInstaller>()?.OnActivityPaused();

        base.OnPause();
    }

    // The user may have just come back from Shizuku (started it, or changed this app's permission).
    // Devices differ in whether this activity is paused while Shizuku is in front, so both resume and focus call this.
    private static void RefreshShizukuState() =>
        IPlatformApplication.Current?.Services.GetService<ShizukuService>()?.RefreshState();
}
