using Microsoft.Maui.Controls;
using AzurLaneModManager.MobileApp.Pages;
using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.FileScanning;

namespace AzurLaneModManager.MobileApp;

public class App : Application
{
    private readonly MainPage _mainPage;

    public App(MainPage mainPage)
    {
        _mainPage = mainPage;

        // Trigger file scan in background when app starts
        // Disabled until the scan goes through Shizuku.
        //InitializeFileScan();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(_mainPage);
    }

    /// <summary>
    /// Initiates the file scan asynchronously without blocking the UI.
    /// </summary>
    private void InitializeFileScan()
    {
        Task.Run(PerformFileScanning);
    }

    /// <summary>
    /// Performs the actual file scanning operation.
    /// </summary>
    private async Task PerformFileScanning()
    {
        try
        {
            await Task.Delay(5000);

            // Request storage permission before attempting to scan
            //bool permissionGranted = await StoragePermissionHelper.RequestManageExternalStoragePermissionAsync();

            //if (!permissionGranted)
            //{
            //    System.Diagnostics.Debug.WriteLine("[App] MANAGE_EXTERNAL_STORAGE permission not granted, skipping file scan");
            //    return;
            //}

            await FileScanDebugService.ScanGameAsync();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[App] File scanning failed: {exception}");
        }
    }
}
