using AzurLaneModManager.DesktopApp.Pages;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Ui.Theme;
using Microsoft.Maui.Controls;

namespace AzurLaneModManager.DesktopApp;

public class App : Application
{
    private const double StartWidth = 1280;
    private const double StartHeight = 800;

    // The smallest size at which the sidebar, the home page's three status cards and two columns of the library's cards
    // still fit side by side.
    private const double MinimumWidth = 960;
    private const double MinimumHeight = 600;

    private readonly ShellPage _shellPage;
    private readonly ThemeService _themeService;

    public App(ShellPage shellPage, ThemeService themeService)
    {
        _shellPage = shellPage;
        _themeService = themeService;

        Resources.MergedDictionaries.Add(new Styles());
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // The theme the user chose last time, before anything is shown.
        _themeService.Apply();

        return new Window(_shellPage)
        {
            Title = DisplayableText.Common.AppName,
            Width = StartWidth,
            Height = StartHeight,
            MinimumWidth = MinimumWidth,
            MinimumHeight = MinimumHeight
        };
    }
}
