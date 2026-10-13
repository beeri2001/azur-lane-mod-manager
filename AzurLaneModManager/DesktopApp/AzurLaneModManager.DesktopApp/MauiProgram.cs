using AzurLaneModManager.DesktopApp.Pages;
using AzurLaneModManager.Ui.Theme;
using Microsoft.Maui.Hosting;

namespace AzurLaneModManager.DesktopApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.ConfigureFonts(AppIcons.Register);

        builder.Services.AddSingleton<ThemeService>();
        builder.Services.AddSingleton<MainPage>();

        return builder.Build();
    }
}
