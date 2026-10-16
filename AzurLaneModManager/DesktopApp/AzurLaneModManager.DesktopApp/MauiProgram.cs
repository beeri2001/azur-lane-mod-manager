using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DesktopApp.Pages;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DesktopApp.ViewModels;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Settings;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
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

        builder.Services.AddSingleton<IErrorReporter, DebugErrorReporter>();
        builder.Services.AddSingleton<ICommandFailureHandler, NoCommandFailureHandler>();
        builder.Services.AddSingleton<ISettingsStore, PreferencesSettingsStore>();
        builder.Services.AddSingleton<ThemeService>();

        // View models ask for pages and dialogs through these, and never touch a page themselves.
        PageRegistry pageRegistry = new PageRegistry();
        builder.Services.AddSingleton(pageRegistry);
        builder.Services.AddSingleton<INavigationService, NavigationService>();
        builder.Services.AddSingleton<IDialogService, DialogService>();
        builder.Services.AddSingleton<SectionNavigator>();

        AddPage<SidebarPage, SidebarViewModel>();
        AddPage<HomePage, HomeViewModel>();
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
