using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DesktopApp.Pages;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DesktopApp.Startup;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Progress.Ui.Views;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Updates;

namespace AzurLaneModManager.DesktopApp;

public class App : Application
{
    // The size at the first start; later the window opens as the user left it (WindowPlacementService).
    private const double StartWidth = 1280;
    private const double StartHeight = 800;

    // The smallest size at which a mod's details still read well: the sidebar, the preview with the name, and the fields at their smallest width (ModDetailsPage) side
    //  by side.
    private const double MinimumWidth = 1100;
    private const double MinimumHeight = 640;

    private readonly IServiceProvider _services;
    private readonly ThemeService _themeService;
    private readonly IErrorReporter _errorReporter;
    private readonly IEventBus _eventBus;

    public App(IServiceProvider services, ThemeService themeService, IErrorReporter errorReporter, IEventBus eventBus)
    {
        _services = services;
        _themeService = themeService;
        _errorReporter = errorReporter;
        _eventBus = eventBus;

        Resources.MergedDictionaries.Add(new Styles());
        // The page template with the floating progress window, which the shared page style lays over every page.
        Resources.MergedDictionaries.Add(new ProgressWindowResources());
    }

    /// <summary>
    /// Runs the jobs registered to start with the app in the background, each on its own, while the window shows.
    /// </summary>
    protected override void OnStart()
    {
        foreach (IStartupJob job in _services.GetServices<IStartupJob>())
            Task.Run(() => RunAsync(job));
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // The theme the user chose last time, before anything is shown.
        _themeService.Apply();

        // Created only now, after the styles were added: a page created before them gets its page template afterwards, around content that then no longer receives the
        //  page's view model (the home page's tiles did nothing).
        ShellPage shellPage = _services.GetRequiredService<ShellPage>();

        Window window = new Window(shellPage)
        {
            Title = DisplayableText.Common.AppName,
            Width = StartWidth,
            Height = StartHeight,
            MinimumWidth = MinimumWidth,
            MinimumHeight = MinimumHeight
        };
        // The window lives as long as the app, so the handler is never removed.
        window.Activated += OnWindowActivated;
        _services.GetRequiredService<CloseConfirmation>().Attach(window);
        _services.GetRequiredService<WindowPlacementService>().Attach(window);
        _services.GetRequiredService<TaskbarPinService>().Attach(window);

        return window;
    }

    private void OnWindowActivated(object? sender, EventArgs eventArgs)
    {
        _eventBus.Publish(new AppWindowActivated());
        _services.GetRequiredService<ModGroupRefreshService>().Start();
        _services.GetRequiredService<VersionRecheckService>().Start();
    }

    private async Task RunAsync(IStartupJob job)
    {
        try
        {
            await job.RunAsync();
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, job.Description);
        }
    }
}
