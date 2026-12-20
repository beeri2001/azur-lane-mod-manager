using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.LibraryStorage;
using AzurLaneModManager.ApiSearch;
using AzurLaneModManager.ApiSearch.Addresses;
using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.AzurLaneFiles.Files;
using AzurLaneModManager.AzurLaneFiles.HashLists;
using AzurLaneModManager.AzurLaneFiles.Processes;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Characters;
using AzurLaneModManager.Characters.Data;
using AzurLaneModManager.Events;
using AzurLaneModManager.FetchableResources;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.MobileApp.ApiIntegration;
using AzurLaneModManager.MobileApp.GameFileImport;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModSync;
using AzurLaneModManager.MobileApp.Pages;
using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.ViewModels;
using AzurLaneModManager.MobileApp.Views;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.MobileApp.ShizukuAccess.Files;
using AzurLaneModManager.MobileApp.ShizukuAccess.Processes;
using AzurLaneModManager.MobileApp.Updating;
using AzurLaneModManager.ModGroups;
using AzurLaneModManager.Mods.Groups;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Progress.Ui.ViewModels;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Progress.Ui;
using AzurLaneModManager.Settings;
using AzurLaneModManager.Ships;
using AzurLaneModManager.Ships.Data;
using AzurLaneModManager.ShipsAndCharacters;
using AzurLaneModManager.Ui.Credits;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;
using AzurLaneModManager.Updates;
using Microsoft.Maui.Handlers;

namespace AzurLaneModManager.MobileApp;

public static class MauiProgram
{
    // The clients that talk to the mod server that was found; a request that cannot connect loses it, which starts a new search.
    private static readonly string[] FoundApiHttpClientNames =
    [
        ModSyncService.HttpClientName,
        ModGroupClient.HttpClientName,
        ShipSyncService.HttpClientName,
        CharacterSyncService.HttpClientName,
        MobileUpdateService.HttpClientName,
        ApkDownloader.HttpClientName
    ];
    private static readonly TimeSpan FoundApiRequestTimeout = TimeSpan.FromSeconds(60);

    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.ConfigureFonts(AppIcons.Register);

        builder.Services.AddSingleton<ShizukuService>();
        builder.Services.AddSingleton(new AzurLaneFilePathGuard(AzurLaneGamePaths.GameFilesPath));
        builder.Services.AddSingleton<IAzurLaneFileReader, ShizukuAzurLaneFileReader>();
        builder.Services.AddSingleton<IAzurLaneFileWriter, ShizukuAzurLaneFileWriter>();
        builder.Services.AddSingleton<GameHashListParser>();
        builder.Services.AddSingleton<GameHashListReader>();
        builder.Services.AddSingleton<AndroidProcessDumpReader>();
        builder.Services.AddSingleton<IAzurLaneGameProcessChecker, ShizukuAzurLaneGameProcessChecker>();

        builder.Services.AddModCatalog(Path.Combine(FileSystem.AppDataDirectory, "mod-catalog.db"));
        builder.Services.AddShipCatalog(Path.Combine(FileSystem.AppDataDirectory, "ships.db"));
        builder.Services.AddCharacterCatalog(Path.Combine(FileSystem.AppDataDirectory, "characters.db"));
        AndroidErrorReporter errorReporter = new();
        builder.Services.AddSingleton<IErrorReporter>(errorReporter);
        builder.Services.AddSingleton<ICommandFailureHandler, GameFileAccessFailureHandler>();
        builder.Services.AddSingleton<IEventBus>(new EventBus(
            MainThread.BeginInvokeOnMainThread,
            exception => errorReporter.Report(exception, "An event handler")));
        builder.Services.AddSingleton<ISettingsStore, PreferencesSettingsStore>();
        builder.Services.AddSingleton(TimeProvider.System);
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
        builder.Services.AddApiChecks();
        builder.Services.AddSingleton<ApiConnectionCheck>();
        builder.Services.AddSingleton<ApiBuildRecheck>();
        builder.Services.AddSingleton<AppBuild>();
        builder.Services.AddUpdateCheck();
        builder.Services.AddSingleton<UpdateCardViewModel>();
        builder.Services.AddSingleton<SavedApiAddress>();
        builder.Services.AddSingleton<ApiSearchState>();
        builder.Services.AddSingleton<LocalNetworkPermission>();
        builder.Services.AddSingleton<LocalNetworkPermissionRequester>();
        builder.Services.AddSingleton<MobileApiDiscovery>();
        builder.Services.AddSingleton<IApiDiscovery>(services => services.GetRequiredService<MobileApiDiscovery>());
        builder.Services.AddSingleton<ModDirectoryLayout>();
        builder.Services.AddSingleton(services =>
            new LocalModStorage(Path.Combine(FileSystem.AppDataDirectory, "ModLibrary"), services.GetRequiredService<ModDirectoryLayout>()));
        foreach (string httpClientName in FoundApiHttpClientNames)
            builder.Services.AddFoundApiHttpClient(httpClientName, FoundApiRequestTimeout);
        // A game file can be large and the network slow: sending one must not time out.
        builder.Services.AddFoundApiHttpClient(GameFileSender.HttpClientName, Timeout.InfiniteTimeSpan);
        builder.Services.AddSingleton<AndroidApkInstaller>();
        builder.Services.AddSingleton<IApkInstaller>(services => services.GetRequiredService<AndroidApkInstaller>());
        builder.Services.AddSingleton<IApkSignatureChecker, AndroidApkSignatureChecker>();
        builder.Services.AddSingleton(services => new MobileUpdateService(
            services.GetRequiredService<IHttpClientFactory>(),
            services.GetRequiredService<AppBuild>(),
            services.GetRequiredService<IApkSignatureChecker>(),
            services.GetRequiredService<IApkInstaller>(),
            services.GetRequiredService<ISettingsStore>(),
            Path.Combine(FileSystem.CacheDirectory, "Update")));
        builder.Services.AddSingleton<MobileUpdateViewModel>();
        builder.Services.AddSingleton<ModGroupClient>();
        builder.Services.AddSingleton<IModGroupCache>(services => services.GetRequiredService<ModGroupStore>());
        builder.Services.AddSingleton<ModGroupService>();
        builder.Services.AddSingleton<ModSyncService>();
        builder.Services.AddSingleton<ShipService>();
        builder.Services.AddSingleton<ShipSyncService>();
        builder.Services.AddSingleton<CharacterService>();
        builder.Services.AddSingleton<CharacterSyncService>();
        builder.Services.AddSingleton<ShipAndCharacterService>();
        builder.Services.AddFetchableResourceVersions();
        builder.Services.AddSingleton<ModInstaller>();
        builder.Services.AddSingleton<ModGroupInstaller>();
        builder.Services.AddSingleton<ModInstallActions>();
        builder.Services.AddSingleton<InstalledModsCheckService>();
        builder.Services.AddSingleton<UploadSpaceRule>();
        builder.Services.AddSingleton<BundleNameParser>();
        builder.Services.AddSingleton<GameFileScanner>();
        builder.Services.AddSingleton<GameFileSender>();
        builder.Services.AddSingleton<GameFileImportService>();
        builder.Services.AddSingleton<GameFileImportViewModel>();
        builder.Services.AddSingleton<FavouritesViewModel>();
        builder.Services.AddSingleton<FavouritesInstallViewModel>();
        builder.Services.AddSingleton<ThemeService>();
        builder.Services.AddSingleton<ModCardSizeService>();
        builder.Services.AddSingleton<PreviewImageLoader>();
        builder.Services.AddSingleton<ModSearch>();
        builder.Services.AddSingleton<ShipOrCharacterNameFormatter>();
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
        // The favourites the phone kept, for the hearts and the home page's card before the mod server is found.
        Load(LoadModGroupsAsync, "Loading the mod groups");
        Load(app.Services.GetRequiredService<ShipSyncService>().LoadAsync, "Loading the ships");
        Load(app.Services.GetRequiredService<CharacterSyncService>().LoadAsync, "Loading the characters");

        return app;

        Task LoadModGroupsAsync() =>
            app.Services.GetRequiredService<ModGroupService>().LoadAsync();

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

        // The ships and characters the phone kept are shown from the start, without the Api; created now, each sync also hears the first check of the Api's copy,
        //  done when it is found.
        void Load(Func<Task> loadAsync, string description)
        {
            Task.Run(LoadAsync);

            async Task LoadAsync()
            {
                try
                {
                    await loadAsync();
                }
                catch (Exception exception)
                {
                    errorReporter.Report(exception, description);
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
