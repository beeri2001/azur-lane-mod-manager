using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.DesktopApp.Pages;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Progress.Ui;
using AzurLaneModManager.Ui.Theme;
using Microsoft.Maui.Controls;

namespace AzurLaneModManager.DesktopApp;

public class App : Application
{
    private const double StartWidth = 1280;
    private const double StartHeight = 800;

    // The smallest size at which a mod's details still read well: the sidebar, the preview with the name, and the fields
    // at their smallest width (ModDetailsPage) side by side.
    private const double MinimumWidth = 1100;
    private const double MinimumHeight = 640;

    private readonly IServiceProvider _services;
    private readonly ThemeService _themeService;
    private readonly DesktopApiDiscovery _apiDiscovery;
    private readonly IErrorReporter _errorReporter;

    public App(IServiceProvider services, ThemeService themeService, DesktopApiDiscovery apiDiscovery, IErrorReporter errorReporter)
    {
        _services = services;
        _themeService = themeService;
        _apiDiscovery = apiDiscovery;
        _errorReporter = errorReporter;

        Resources.MergedDictionaries.Add(new Styles());
        // The page template with the floating progress window, which the shared page style lays over every page.
        Resources.MergedDictionaries.Add(new ProgressWindowResources());
    }

    // The mod server is looked for (and started) as soon as the app runs, while the window shows that it searches.
    protected override void OnStart() =>
        Task.Run(SearchForModServerAsync);

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // The theme the user chose last time, before anything is shown.
        _themeService.Apply();

        // Made only now, after the styles were added: a page made before them gets its page template afterwards, around
        // content that then no longer receives the page's view model (the home page's tiles did nothing).
        ShellPage shellPage = _services.GetRequiredService<ShellPage>();

        return new Window(shellPage)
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
