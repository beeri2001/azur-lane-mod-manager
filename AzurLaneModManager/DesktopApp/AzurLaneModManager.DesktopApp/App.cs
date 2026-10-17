using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.DesktopApp.Pages;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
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
    private readonly DesktopApiDiscovery _apiDiscovery;
    private readonly IErrorReporter _errorReporter;

    public App(ShellPage shellPage, ThemeService themeService, DesktopApiDiscovery apiDiscovery, IErrorReporter errorReporter)
    {
        _shellPage = shellPage;
        _themeService = themeService;
        _apiDiscovery = apiDiscovery;
        _errorReporter = errorReporter;

        Resources.MergedDictionaries.Add(new Styles());
    }

    // The mod server is looked for (and started) as soon as the app runs, while the window shows that it searches.
    protected override void OnStart() =>
        Task.Run(SearchForModServerAsync);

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

    private async Task SearchForModServerAsync()
    {
        try
        {
            await _apiDiscovery.SearchAsync();
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, "Searching for the mod server");
        }
    }
}
