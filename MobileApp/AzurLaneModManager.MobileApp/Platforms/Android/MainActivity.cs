using Android.App;
using Android.Content.PM;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;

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
    }

    // The user may have just come back from Shizuku (started it, or changed this app's permission).
    // Devices differ in whether this activity is paused while Shizuku is in front, so both resume and focus call this.
    private static void RefreshShizukuState()
    {
        IPlatformApplication.Current?.Services.GetService<ShizukuService>()?.RefreshState();
    }
}
