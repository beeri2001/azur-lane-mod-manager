using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.MobileApp.ApiIntegration;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModSync;
using AzurLaneModManager.MobileApp.Pages;
using AzurLaneModManager.MobileApp.Prototyping;
using AzurLaneModManager.MobileApp.Prototyping.FileScanning;
using AzurLaneModManager.MobileApp.Services;
using AzurLaneModManager.MobileApp.ViewModels;
using AzurLaneModManager.MobileApp.Views;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.MobileApp.ShizukuAccess.Files;
using AzurLaneModManager.MobileApp.ShizukuAccess.Processes;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Progress.Ui;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Hosting;

namespace AzurLaneModManager.MobileApp;

public static class MauiProgram
{
    // The mod library lives outside the game's own files, so debug tools that read from it use a second reader
    // rooted here, rather than the single IAzurLaneFileReader registration below (which only reaches the game's files).
    private const string ModLibraryPath = "/storage/emulated/0/AL Mods";

    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.ConfigureFonts(AppIcons.Register);

        builder.Services.AddSingleton<ShizukuService>();
        builder.Services.AddSingleton(new AzurLaneFilePathGuard(AzurLaneGamePaths.GameFilesPath));
        builder.Services.AddSingleton<IAzurLaneFileReader, AzurLaneFileReader_Shizuku>();
        builder.Services.AddSingleton<IAzurLaneFileWriter, AzurLaneFileWriter_Shizuku>();
        builder.Services.AddSingleton<IAzurLaneGameProcessChecker, AzurLaneGameProcessChecker_Shizuku>();
        builder.Services.AddSingleton<FileScanner>();
        builder.Services.AddSingleton<FileScanDebugService>();
        builder.Services.AddSingleton<FileWriteDebugService>(CreateFileWriteDebugService);
        // Swap the source/target paths inside CreateModInstallDebugService to point at a different mod bundle for the next test.
        builder.Services.AddSingleton<ModInstallDebugService>(CreateModInstallDebugService);
        builder.Services.AddSingleton<ShizukuKillMidReadDebugService>(CreateShizukuKillMidReadDebugService);
        builder.Services.AddSingleton<ConcurrencyDebugService>(CreateConcurrencyDebugService);

        // The phone's catalog is a copy that gets filled again from the Api, so a database made by another version of
        // the schema is simply recreated.
        builder.Services.AddModCatalog(Path.Combine(FileSystem.AppDataDirectory, "mod-catalog.db"), recreateWhenSchemaChanges: true);
        AndroidErrorReporter errorReporter = new();
        builder.Services.AddSingleton<IErrorReporter>(errorReporter);
        builder.Services.AddSingleton<IEventBus>(new EventBus(
            MainThread.BeginInvokeOnMainThread,
            exception => errorReporter.Report(exception, "An event handler")));
        builder.Services.AddSingleton<IProgressService, ProgressService>();
        builder.Services.AddSingleton<IProgressTexts, ProgressTexts>();
        builder.Services.AddSingleton<ProgressWindowViewModel>();
        // Temporary, removed with the test-job button before the redesign is merged.
        builder.Services.AddSingleton<FakeProgressJobService>();

        // View models ask for pages and dialogs through these, and never touch a page themselves.
        PageRegistry pageRegistry = new();
        builder.Services.AddSingleton(pageRegistry);
        builder.Services.AddSingleton<INavigationService, NavigationService>();
        builder.Services.AddSingleton<IDialogService, DialogService>();
        builder.Services.AddSingleton<IGameLauncher, GameLauncher>();
        builder.Services.AddSingleton<ApiDiscoveryService>();
        builder.Services.AddSingleton<IApiDiscovery>(services => services.GetRequiredService<ApiDiscoveryService>());
        builder.Services.AddSingleton(new LocalModStorageService(Path.Combine(FileSystem.AppDataDirectory, "ModLibrary")));
        builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(60) });
        builder.Services.AddSingleton<ModSyncService>();
        builder.Services.AddSingleton<ModInstaller>();
        builder.Services.AddSingleton<ModInstallActions>();
        builder.Services.AddSingleton<SampleModSeeder>();
        builder.Services.AddSingleton<ThemeService>();
        builder.Services.AddSingleton<ModCardSizeService>();

        AddPage<ModListPage, ModListViewModel>();
        AddPage<ModDetailsPage, ModDetailsViewModel>();
        AddPage<SettingsPage, SettingsViewModel>();
        AddPage<ShizukuPage, ShizukuViewModel>();
        builder.Services.AddSingleton<IShizukuFormLauncher, ShizukuFormLauncher>();
        builder.Services.AddSingleton<DebugPage>();
        AddPage<MainPage, MainViewModel>();

        // The app avoids borders and lines, and Android draws an underline under every text field.
        EntryHandler.Mapper.AppendToMapping(nameof(RemoveEntryUnderline), RemoveEntryUnderline);
        LabelHandler.Mapper.AppendToMapping(nameof(AllowTextSelection), AllowTextSelection);

        MauiApp app = builder.Build();
        WarmUpModCatalog(app.Services.GetRequiredService<ModCatalogStore>());

        return app;

        // A page with its view model: the page shows the view model, and view models ask for the page by view model.
        void AddPage<TPage, TViewModel>() where TPage : Page where TViewModel : ViewModelBase
        {
            builder.Services.AddSingleton<TViewModel>();
            builder.Services.AddSingleton<TPage>();
            pageRegistry.Add<TViewModel, TPage>();
        }

        // The first use of the database costs over a second on a phone (opening it, building the model, compiling the
        // query), so it happens now, in the background, and not when the user opens the mod library. The library reads
        // the catalog again itself, but a failure here means something is wrong with the database, so it is reported.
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

        static void RemoveEntryUnderline(IEntryHandler handler, IEntry entry) =>
            handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);

        // Android copies what the user selected; the app does not handle the copying.
        static void AllowTextSelection(ILabelHandler handler, ILabel label)
        {
            if (label is SelectableLabel)
                handler.PlatformView.SetTextIsSelectable(true);
        }

        static FileWriteDebugService CreateFileWriteDebugService(IServiceProvider services) =>
            new(
                services.GetRequiredService<IAzurLaneFileReader>(),
                services.GetRequiredService<IAzurLaneFileWriter>(),
                AzurLaneGamePaths.GameFilesPath);

        static ModInstallDebugService CreateModInstallDebugService(IServiceProvider services)
        {
            const string sourcePath = $"{ModLibraryPath}/Discord/live2d_and_dynamic/Separated/Amagi(CV) - Throne of Fallen Petals Mod [live2d]/live2d/tiancheng_cv_2";
            const string targetPath = $"{AzurLaneGamePaths.AssetBundlesPath}/live2d/tiancheng_cv_2";

            return new ModInstallDebugService(
                new AzurLaneFileReader_Shizuku(services.GetRequiredService<ShizukuService>(), new AzurLaneFilePathGuard(ModLibraryPath)),
                services.GetRequiredService<IAzurLaneFileReader>(),
                services.GetRequiredService<IAzurLaneFileWriter>(),
                sourcePath,
                targetPath);
        }

        // Reads a large file slowly, to give a wide window to kill Shizuku from outside the app while a command
        // is actually in flight (every other test kills it between commands). Points at a real, large mod file
        // so nothing in the game's own files is touched.
        static ShizukuKillMidReadDebugService CreateShizukuKillMidReadDebugService(IServiceProvider services)
        {
            const string path = $"{ModLibraryPath}/Discord/live2d_and_dynamic/Separated/Unzen-swimsuit [live2d]/live2d/yunxian_2";

            return new ShizukuKillMidReadDebugService(
                new AzurLaneFileReader_Shizuku(services.GetRequiredService<ShizukuService>(), new AzurLaneFilePathGuard(ModLibraryPath)),
                path,
                TimeSpan.FromMilliseconds(10));
        }

        // Uses the SAME shared IAzurLaneFileWriter as the rest of the app, because the write-in-progress guard
        // this tests lives on that one instance; a fresh writer would have its own, empty guard.
        static ConcurrencyDebugService CreateConcurrencyDebugService(IServiceProvider services) =>
            new(
                services.GetRequiredService<IAzurLaneFileReader>(),
                services.GetRequiredService<IAzurLaneFileWriter>(),
                $"{AzurLaneGamePaths.AssetBundlesPath}/shipyardicon",
                AzurLaneGamePaths.GameFilesPath);
    }
}
