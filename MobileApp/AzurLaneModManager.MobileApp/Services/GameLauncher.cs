using Android.Content;
using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;

namespace AzurLaneModManager.MobileApp.Services;

public sealed class GameLauncher : IGameLauncher
{
    public bool IsInstalled => GetLaunchIntent() is not null;

    public void Launch()
    {
        Intent launchIntent = GetLaunchIntent()
            ?? throw new RequiresAzurLaneInstalledException();

        // Started from the app's context, which is not an activity, so the game gets its own task.
        launchIntent.AddFlags(ActivityFlags.NewTask);
        Android.App.Application.Context.StartActivity(launchIntent);
    }

    // Null when the game is not installed (or the manifest's <queries> does not let this app see it).
    private static Intent? GetLaunchIntent() =>
        Android.App.Application.Context.PackageManager?.GetLaunchIntentForPackage(AzurLaneGame.PackageName);
}
