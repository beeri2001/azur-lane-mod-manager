using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.MobileApp.FileScanning;
using AzurLaneModManager.MobileApp.Pages;
using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.MobileApp.ShizukuAccess.Files;
using Microsoft.Maui.Hosting;

namespace AzurLaneModManager.MobileApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        builder.Services.AddSingleton<ShizukuService>();
        builder.Services.AddSingleton(new AzurLaneFilePathGuard(FileScanningConstants.GameFilesPath));
        builder.Services.AddSingleton<IAzurLaneFileReader, AzurLaneFileReader_Shizuku>();
        builder.Services.AddSingleton<FileScanner>();
        builder.Services.AddSingleton<FileScanDebugService>();
        builder.Services.AddSingleton<MainPage>();

        return builder.Build();
    }
}
