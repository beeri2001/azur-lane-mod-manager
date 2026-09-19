using AzurLaneModManager.MobileApp.Pages;
using AzurLaneModManager.MobileApp.ShizukuAccess;
using Microsoft.Maui.Hosting;

namespace AzurLaneModManager.MobileApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        builder.Services.AddSingleton<ShizukuService>();
        builder.Services.AddSingleton<MainPage>();

        return builder.Build();
    }
}
