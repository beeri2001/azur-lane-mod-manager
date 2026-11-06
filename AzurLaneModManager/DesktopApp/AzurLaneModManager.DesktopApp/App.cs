using AzurLaneModManager.DesktopApp.Pages;
using AzurLaneModManager.DesktopApp.Pages.Library;
using AzurLaneModManager.DesktopApp.Startup;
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

    // The smallest size at which a mod's details still read well: the sidebar, the preview with the name, and the fields at their smallest width (ModDetailsPage) side
    //  by side.
    private const double MinimumWidth = 1100;
    private const double MinimumHeight = 640;

    private readonly IServiceProvider _services;
    private readonly ThemeService _themeService;
    private readonly IErrorReporter _errorReporter;

    public App(IServiceProvider services, ThemeService themeService, IErrorReporter errorReporter)
    {
        _services = services;
        _themeService = themeService;
        _errorReporter = errorReporter;

        Resources.MergedDictionaries.Add(new Styles());
        // The page template with the floating progress window, which the shared page style lays over every page.
        Resources.MergedDictionaries.Add(new ProgressWindowResources());
    }

    // The work registered to start with the app runs in the background, each piece on its own, while the window shows.
    protected override void OnStart()
    {
        foreach (IStartupWork work in _services.GetServices<IStartupWork>())
            Task.Run(() => RunAsync(work));
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // The theme the user chose last time, before anything is shown.
        _themeService.Apply();

        // Created only now, after the styles were added: a page created before them gets its page template afterwards, around content that then no longer receives the
        //  page's view model (the home page's tiles did nothing).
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

    private async Task RunAsync(IStartupWork work)
    {
        try
        {
            await work.RunAsync();
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, work.Description);
        }
    }
}
