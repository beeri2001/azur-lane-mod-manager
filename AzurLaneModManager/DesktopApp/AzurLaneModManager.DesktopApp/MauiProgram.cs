using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.ApiSearch;
using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DesktopApp.Pages;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DesktopApp.ViewModels;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Settings;
using AzurLaneModManager.Ui.Credits;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;
using AzurLaneModManager.WindowsStartup;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Hosting;

namespace AzurLaneModManager.DesktopApp;

public static class MauiProgram
{
    // As wide as the sidebar of the design.
    private const double SidebarWidth = 240;

    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.ConfigureFonts(AppIcons.Register);

        DebugErrorReporter errorReporter = new DebugErrorReporter();
        builder.Services.AddSingleton<IErrorReporter>(errorReporter);
        builder.Services.AddSingleton<ICommandFailureHandler, NoCommandFailureHandler>();
        builder.Services.AddSingleton<IEventBus>(new EventBus(
            MainThread.BeginInvokeOnMainThread,
            exception => errorReporter.Report(exception, "An event handler")));
        builder.Services.AddSingleton<ISettingsStore, PreferencesSettingsStore>();
        builder.Services.AddSingleton<ThemeService>();

        // The mod server: found like the phone finds it, or started from the "Api" directory next to the app.
        builder.Services.AddSingleton<ApiAddressParser>();
        builder.Services.AddSingleton<ApiIdentityChecker>();
        builder.Services.AddSingleton<SavedApiAddress>();
        builder.Services.AddSingleton<ApiSearchState>();
        builder.Services.AddSingleton<IApiNetworkBrowser, MulticastApiBrowser>();
        ShippedApiLauncher shippedApiLauncher = new ShippedApiLauncher(AppContext.BaseDirectory);
        builder.Services.AddSingleton(shippedApiLauncher);
        builder.Services.AddSingleton<IShippedApiLauncher>(shippedApiLauncher);
        // The same entry the tray program's menu switches.
        builder.Services.AddSingleton(new WindowsStartupEntry(WindowsStartupEntry.RunKeyPath, WindowsStartupEntry.TrayProgramValueName, shippedApiLauncher.ProgramPath));
        builder.Services.AddSingleton(ApiSearchSettings.Factory.ForThisPc());
        builder.Services.AddSingleton<DesktopApiDiscovery>();
        builder.Services.AddSingleton<IApiDiscovery>(services => services.GetRequiredService<DesktopApiDiscovery>());
        builder.Services.AddSingleton<ModServerCardViewModel>();

        // View models ask for pages and dialogs through these, and never touch a page themselves.
        PageRegistry pageRegistry = new PageRegistry();
        builder.Services.AddSingleton(pageRegistry);
        builder.Services.AddSingleton<INavigationService, NavigationService>();
        builder.Services.AddSingleton<IDialogService, DialogService>();
        builder.Services.AddSingleton<SectionNavigator>();
        builder.Services.AddSingleton(Launcher.Default);
        builder.Services.AddSingleton(new CreditedWorks(ThirdPartyCredits.DesktopApp));

        AddPage<SidebarPage, SidebarViewModel>();
        AddPage<HomePage, HomeViewModel>();
        AddPage<SettingsPage, SettingsViewModel>();
        AddPage<CreditsPage, CreditsViewModel>();
        builder.Services.AddSingleton<ShellPage>();

        FlyoutViewHandler.Mapper.AppendToMapping(nameof(ShowSidebarAsFixedPane), ShowSidebarAsFixedPane);

        return builder.Build();

        // A page with its view model: the page shows the view model, and view models ask for the page by view model.
        void AddPage<TPage, TViewModel>() where TPage : Page where TViewModel : ViewModelBase
        {
            builder.Services.AddSingleton<TViewModel>();
            builder.Services.AddSingleton<TPage>();
            pageRegistry.Add<TViewModel, TPage>();
        }

        // Windows shows a flyout page's flyout as a navigation pane with a button to fold it away; the sidebar is a fixed
        // strip of the design's width instead.
        static void ShowSidebarAsFixedPane(IFlyoutViewHandler handler, IFlyoutView view)
        {
            handler.PlatformView.IsPaneToggleButtonVisible = false;
            handler.PlatformView.IsBackButtonVisible = Microsoft.UI.Xaml.Controls.NavigationViewBackButtonVisible.Collapsed;
            handler.PlatformView.OpenPaneLength = SidebarWidth;
        }
    }
}
