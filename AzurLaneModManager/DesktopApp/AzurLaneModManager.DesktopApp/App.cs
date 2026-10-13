using AzurLaneModManager.DesktopApp.Pages;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Ui.Theme;
using Microsoft.Maui.Controls;

namespace AzurLaneModManager.DesktopApp;

public class App : Application
{
    private readonly MainPage _mainPage;
    private readonly ThemeService _themeService;

    public App(MainPage mainPage, ThemeService themeService)
    {
        _mainPage = mainPage;
        _themeService = themeService;

        Resources.MergedDictionaries.Add(new Styles());
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // The theme the user chose last time, before anything is shown.
        _themeService.Apply();

        return new Window(new NavigationPage(_mainPage)) { Title = DisplayableText.Common.AppName };
    }
}
