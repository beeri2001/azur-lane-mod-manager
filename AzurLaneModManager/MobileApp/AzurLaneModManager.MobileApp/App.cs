using Microsoft.Maui.Controls;
using AzurLaneModManager.MobileApp.Pages;
using AzurLaneModManager.Progress.Ui;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.MobileApp;

public class App : Application
{
    private readonly IServiceProvider _services;
    private readonly ThemeService _themeService;

    public App(IServiceProvider services, ThemeService themeService)
    {
        _services = services;
        _themeService = themeService;

        Resources.MergedDictionaries.Add(new Styles());
        Resources.MergedDictionaries.Add(new ProgressWindowResources());
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // The theme the user chose last time, before anything is shown.
        _themeService.Apply();

        // Made only now, after the styles were added: a page made before them gets its page template afterwards, around
        // content that then no longer receives the page's view model.
        MainPage mainPage = _services.GetRequiredService<MainPage>();

        return new Window(new NavigationPage(mainPage) { BarTextColor = AppColors.NavigationBarText });
    }
}
