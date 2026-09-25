using Microsoft.Maui.Controls;
using AzurLaneModManager.MobileApp.Pages;
using AzurLaneModManager.MobileApp.Theme;

namespace AzurLaneModManager.MobileApp;

public class App : Application
{
    private readonly MainPage _mainPage;

    public App(MainPage mainPage)
    {
        _mainPage = mainPage;

        Resources.MergedDictionaries.Add(new Styles());
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new NavigationPage(_mainPage) { BarTextColor = AppColors.NavigationBarText });
    }
}
