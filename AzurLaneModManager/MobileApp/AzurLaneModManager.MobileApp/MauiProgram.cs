using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiSearch;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Events;
using AzurLaneModManager.FetchableResources;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.MobileApp.ApiIntegration;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModSync;
using AzurLaneModManager.MobileApp.Pages;
using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.ViewModels;
using AzurLaneModManager.MobileApp.Views;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.MobileApp.ShizukuAccess.Files;
using AzurLaneModManager.MobileApp.ShizukuAccess.Processes;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Progress.Ui;
using AzurLaneModManager.Settings;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Ships.Data;
using AzurLaneModManager.Ui.Credits;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;
using AzurLaneModManager.Updates;
using Microsoft.Maui.Handlers;

namespace AzurLaneModManager.MobileApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.ConfigureFonts(AppIcons.Register);

        builder.Services.AddSingleton<ShizukuService>();
        builder.Services.AddSingleton(new AzurLaneFilePathGuard(AzurLaneGamePaths.GameFilesPath));
        builder.Services.AddSingleton<IAzurLaneFileReader, ShizukuAzurLaneFileReader>();
        builder.Services.AddSingleton<IAzurLaneFileWriter, ShizukuAzurLaneFileWriter>();
        builder.Services.AddSingleton<AndroidProcessDumpReader>();
        builder.Services.AddSingleton<IAzurLaneGameProcessChecker, ShizukuAzurLaneGameProcessChecker>();

        builder.Services.AddModCatalog(Path.Combine(FileSystem.AppDataDirectory, "mod-catalog.db"));
        builder.Services.AddShipCatalog(Path.Combine(FileSystem.AppDataDirectory, "ships.db"));
        AndroidErrorReporter errorReporter = new();
        builder.Services.AddSingleton<IErrorReporter>(errorReporter);
        builder.Services.AddSingleton<ICommandFailureHandler, GameFileAccessFailureHandler>();
        builder.Services.AddSingleton<IEventBus>(new EventBus(
            MainThread.BeginInvokeOnMainThread,
            exception => errorReporter.Report(exception, "An event handler")));
        builder.Services.AddSingleton<ISettingsStore, PreferencesSettingsStore>();
        builder.Services.AddSingleton<IProgressService, ProgressService>();
        builder.Services.AddSingleton<IProgressTexts, ProgressTexts>();
        builder.Services.AddSingleton<ProgressWindowViewModel>();

        // View models ask for pages and dialogs through these, and never touch a page themselves.
        PageRegistry pageRegistry = new();
        builder.Services.AddSingleton(pageRegistry);
        builder.Services.AddSingleton<INavigationService, NavigationService>();
        builder.Services.AddSingleton<IDialogService, DialogService>();
        builder.Services.AddSingleton<IGameLauncher, GameLauncher>();
        builder.Services.AddSingleton(Launcher.Default);
        builder.Services.AddSingleton<ApiAddressParser>();
        builder.Services.AddSingleton<ApiIdentityChecker>();
        builder.Services.AddSingleton<ApiConnectionCheck>();
        builder.Services.AddSingleton<AppBuild>();
        builder.Services.AddSingleton<ApiBuildChecker>();
        builder.Services.AddSingleton<UpdateCheckService>();
        builder.Services.AddSingleton<UpdateCardViewModel>();
        builder.Services.AddSingleton<SavedApiAddress>();
        builder.Services.AddSingleton<ApiSearchState>();
        builder.Services.AddSingleton<MobileApiDiscovery>();
        builder.Services.AddSingleton<IApiDiscovery>(services => services.GetRequiredService<MobileApiDiscovery>());
        builder.Services.AddSingleton<ModDirectoryLayout>();
        builder.Services.AddSingleton(services =>
            new LocalModStorage(Path.Combine(FileSystem.AppDataDirectory, "ModLibrary"), services.GetRequiredService<ModDirectoryLayout>()));
        // The managed handler, as the identity and build checks use, so a request that cannot connect says so (HttpRequestError) and loses the found Api, which starts a
        //  new search (ApiConnectionLossHandler); Android's own handler reports it as an exception without that detail.
        builder.Services.AddSingleton(services => new HttpClient(new ApiConnectionLossHandler(
                services.GetRequiredService<ApiSearchState>(),
                services.GetRequiredService<IEventBus>(),
                new SocketsHttpHandler { UseProxy = false }))
            { Timeout = TimeSpan.FromSeconds(60) });
        builder.Services.AddSingleton<ModSyncService>();
        builder.Services.AddSingleton<ShipService>();
        builder.Services.AddSingleton<ShipSyncService>();
        builder.Services.AddSingleton<FetchableResourceVersionService>();
        builder.Services.AddSingleton<ModInstaller>();
        builder.Services.AddSingleton<ModInstallActions>();
        builder.Services.AddSingleton<ThemeService>();
        builder.Services.AddSingleton<ModCardSizeService>();
        builder.Services.AddSingleton<PreviewImageLoader>();
        builder.Services.AddSingleton<ModSearch>();
        builder.Services.AddSingleton<ShipNameFormatter>();
        builder.Services.AddSingleton<ModCategoryNamer>();
        builder.Services.AddSingleton(new CreditedWorks(ThirdPartyCredits.MobileApp));

        AddPage<ModListPage, ModListViewModel>();
        AddPage<ModDetailsPage, ModDetailsViewModel>();
        AddPage<SettingsPage, SettingsViewModel>();
        AddPage<CreditsPage, CreditsViewModel>();
        AddPage<ShizukuPage, ShizukuViewModel>();
        builder.Services.AddSingleton<ShizukuFormLauncher>();
        AddPage<MainPage, MainViewModel>();

        // The app avoids borders and lines, and Android draws an underline under every text field.
        EntryHandler.Mapper.AppendToMapping(nameof(RemoveEntryUnderline), RemoveEntryUnderline);
        LabelHandler.Mapper.AppendToMapping(nameof(AllowTextSelection), AllowTextSelection);

        MauiApp app = builder.Build();
        WarmUpModCatalog(app.Services.GetRequiredService<ModCatalogStore>());
        LoadShips(app.Services.GetRequiredService<ShipSyncService>());

        return app;

        // A page with its view model: the page shows the view model, and view models ask for the page by view model.
        void AddPage<TPage, TViewModel>() where TPage : Page where TViewModel : ViewModelBase
        {
            builder.Services.AddSingleton<TViewModel>();
            builder.Services.AddSingleton<TPage>();
            pageRegistry.Add<TViewModel, TPage>();
        }

        // The first use of the database costs over a second on a phone (opening it, building the model, compiling the query), so it happens now, in the background, and
        //  not when the user opens the mod library.
        // The library reads the catalog again itself, but a failure here means something is wrong with the database, so it is reported.
        void WarmUpModCatalog(ModCatalogStore modCatalogStore)
        {
            Task.Run(ReadCatalogAsync);

            async Task ReadCatalogAsync()
            {
                try
                {
                    await modCatalogStore.GetModsAsync();
                }
                catch (Exception exception)
                {
                    errorReporter.Report(exception, "Warming up the mod catalog");
                }
            }
        }

        // The ships the phone kept are shown from the start, without the Api; created now, the ship sync also hears the first check of the Api's ships, made when it is found.
        void LoadShips(ShipSyncService shipSyncService)
        {
            Task.Run(LoadAsync);

            async Task LoadAsync()
            {
                try
                {
                    await shipSyncService.LoadAsync();
                }
                catch (Exception exception)
                {
                    errorReporter.Report(exception, "Loading the ships");
                }
            }
        }

        static void RemoveEntryUnderline(IEntryHandler handler, IEntry entry) =>
            handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);

        // Android copies what the user selected; the app does not handle the copying.
        static void AllowTextSelection(ILabelHandler handler, ILabel label)
        {
            if (label is SelectableLabel)
                handler.PlatformView.SetTextIsSelectable(true);
        }
    }
}
