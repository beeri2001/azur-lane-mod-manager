using Microsoft.Maui.Controls;
using AzurLaneModManager.MobileApp.Pages;

namespace AzurLaneModManager.MobileApp;

public class App : Application
{
    private readonly MainPage _mainPage;

    public App(MainPage mainPage)
    {
        _mainPage = mainPage;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(_mainPage);
    }
}
