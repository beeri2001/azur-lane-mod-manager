using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.LibraryStorage;
using AzurLaneModManager.ApiSearch;
using AzurLaneModManager.ApiSearch.Addresses;
using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Bundles.Paintings;
using AzurLaneModManager.Bundles.Pictures;
using AzurLaneModManager.Bundles.Screens;
using AzurLaneModManager.Characters;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.FetchableResources;
using AzurLaneModManager.DesktopApp.ApiIntegration.Images;
using AzurLaneModManager.DesktopApp.GameFileImport;
using AzurLaneModManager.DesktopApp.ApiIntegration.Launching;
using AzurLaneModManager.DesktopApp.ApiIntegration.Storage;
using AzurLaneModManager.DesktopApp.ApiIntegration.Updating;
using AzurLaneModManager.DesktopApp.Gestures;
using AzurLaneModManager.DesktopApp.ModEditing;
using AzurLaneModManager.DesktopApp.ModEditing.Details;
using AzurLaneModManager.DesktopApp.ModExport;
using AzurLaneModManager.DesktopApp.ModUpload;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DesktopApp.Pages;
using AzurLaneModManager.DesktopApp.Pages.Home;
using AzurLaneModManager.DesktopApp.Pages.Import;
using AzurLaneModManager.DesktopApp.Pages.Library;
using AzurLaneModManager.DesktopApp.Pages.Maintenance;
using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DesktopApp.Startup;
using AzurLaneModManager.DesktopApp.Storage;
using AzurLaneModManager.DesktopApp.Uploads.Data;
using AzurLaneModManager.DesktopApp.ViewModels;
using AzurLaneModManager.DesktopApp.ViewModels.Home;
using AzurLaneModManager.DesktopApp.ViewModels.Import;
using AzurLaneModManager.DesktopApp.ViewModels.Library;
using AzurLaneModManager.DesktopApp.ViewModels.Maintenance;
using AzurLaneModManager.DesktopApp.Windowing;
using AzurLaneModManager.ErrorLog;
using AzurLaneModManager.Events;
using AzurLaneModManager.FetchableResources;
using AzurLaneModManager.Importing;
using AzurLaneModManager.Importing.Previews;
using AzurLaneModManager.Importing.Reviewing;
using AzurLaneModManager.ModGroups;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Classification;
using AzurLaneModManager.Mods.Groups;
using AzurLaneModManager.Mods.MetadataFiles;
using AzurLaneModManager.Mods.Previews;
using AzurLaneModManager.Mods.Validation;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Progress.Ui.ViewModels;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Progress.Ui;
using AzurLaneModManager.Releases;
using AzurLaneModManager.Settings;
using AzurLaneModManager.Ships;
using AzurLaneModManager.ShipsAndCharacters;
using AzurLaneModManager.Ui.Credits;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;
using AzurLaneModManager.Updates;
using AzurLaneModManager.WindowsStartup;
using Microsoft.Extensions.Configuration;
using Microsoft.Maui.Controls.Handlers.Items2;
using Microsoft.Maui.Handlers;

namespace AzurLaneModManager.DesktopApp;

public static class MauiProgram
{
    private const string SettingsFileName = "appsettings.json";
    private const string LocalSettingsFileName = "appsettings.Local.json";
    private const string PastedImagesDirectoryName = "PastedImages";

    // As wide as the sidebar of the design.
    private const double SidebarWidth = 240;

    // The theme resources of a Windows text field's background and border, in each of its states.
    private static readonly string[] TextFieldFrameBrushKeys =
    [
        "TextControlBackground",
        "TextControlBackgroundPointerOver",
        "TextControlBackgroundFocused",
        "TextControlBorderBrush",
        "TextControlBorderBrushPointerOver",
        "TextControlBorderBrushFocused"
    ];

    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.ConfigureFonts(AppIcons.Register);

        // The settings, read as the Api reads its own: appsettings.json and the local settings file (not committed) next to the program, environment variables and
        //  "--key=value" arguments, each overriding the ones before it.
        string[] commandLineArguments = Environment.GetCommandLineArgs();
        builder.Configuration.AddJsonFile(Path.Combine(AppContext.BaseDirectory, SettingsFileName), optional: true, reloadOnChange: false);
        builder.Configuration.AddJsonFile(Path.Combine(AppContext.BaseDirectory, LocalSettingsFileName), optional: true, reloadOnChange: false);
        builder.Configuration.AddEnvironmentVariables();
        builder.Configuration.AddCommandLine(commandLineArguments[1..]);

        StorageLocations storageLocations = StorageLocations.Factory.FromConfiguration(builder.Configuration);
        storageLocations.CreateDirectories();

        ErrorLogStorage errorLogStorage = new ErrorLogStorage(storageLocations.LogDirectory);
        FileErrorReporter errorReporter = new FileErrorReporter(errorLogStorage, TimeProvider.System);
        builder.Services.AddSingleton(errorLogStorage);
        builder.Services.AddSingleton<IErrorReporter>(errorReporter);
        builder.Services.AddSingleton<ICommandFailureHandler, FailureDialogHandler>();
        builder.Services.AddSingleton<IEventBus>(new EventBus(
            MainThread.BeginInvokeOnMainThread,
            exception => errorReporter.Report(exception, "An event handler")));
        builder.Services.AddSingleton<ISettingsStore, PreferencesSettingsStore>();
        builder.Services.AddSingleton<ThemeService>();

        // The mod server: found like the phone finds it, or started from the "Api" directory that ships with the app.
        builder.Services.AddSingleton<ApiAddressParser>();
        builder.Services.AddApiChecks();
        builder.Services.AddSingleton<ApiConnectionCheck>();
        builder.Services.AddSingleton<ApiBuildRecheck>();
        builder.Services.AddSingleton<AppBuild>();
        builder.Services.AddSingleton<SavedApiAddress>();
        builder.Services.AddSingleton<ApiSearchState>();
        builder.Services.AddSingleton<IApiNetworkBrowser, MulticastApiBrowser>();
        ShippedApiLauncher shippedApiLauncher = new ShippedApiLauncher(AppContext.BaseDirectory);
        builder.Services.AddSingleton(shippedApiLauncher);
        builder.Services.AddSingleton<IShippedApiLauncher>(shippedApiLauncher);
        // The same entry the tray program's menu switches.
        builder.Services.AddSingleton(new WindowsStartupEntry(WindowsStartupEntry.RunKeyPath, WindowsStartupEntry.TrayProgramValueName, shippedApiLauncher.StartPath));
        builder.Services.AddSingleton(ApiSearchSettings.Factory.ForThisPc());
        builder.Services.AddSingleton<DesktopApiDiscovery>();
        builder.Services.AddSingleton<OtherBuildApiRecheck>();
        builder.Services.AddSingleton<IApiDiscovery>(services => services.GetRequiredService<DesktopApiDiscovery>());
        builder.Services.AddSingleton<ModServerCardViewModel>();
        builder.Services.AddUpdateCheck();
        builder.Services.AddSingleton<UpdateCardViewModel>();
        builder.Services.AddSingleton(new ReleaseZipUnpacker(ReleaseZipUnpacker.MaximumReleaseSize));
        builder.Services.AddSingleton<IFreeSpaceReader, DriveFreeSpaceReader>();
        builder.Services.AddSingleton<IDesktopUpdateLauncher, DesktopUpdateLauncher>();
        builder.Services.AddSingleton<ReleaseZipDownloader>();
        builder.Services.AddSingleton(services => new DesktopUpdateService(
            services.GetRequiredService<ApiRequestSender>(),
            services.GetRequiredService<ReleaseZipDownloader>(),
            services.GetRequiredService<AppBuild>(),
            services.GetRequiredService<ReleaseZipUnpacker>(),
            services.GetRequiredService<IFreeSpaceReader>(),
            services.GetRequiredService<IDesktopUpdateLauncher>(),
            services.GetRequiredService<ISettingsStore>(),
            new ReleaseDirectoryLocator().Find(AppContext.BaseDirectory, LaunchedProgram.DesktopApp)));
        builder.Services.AddSingleton<DesktopUpdateViewModel>();
        builder.Services.AddSingleton<UnfinishedUploadsViewModel>();
        builder.Services.AddSingleton<WaitingGameFilesViewModel>();
        builder.Services.AddSingleton<FetchableResourcesViewModel>();
        builder.Services.AddFoundApiHttpClient(ModCatalogClient.HttpClientName, ModCatalogClient.RequestTimeout);
        builder.Services.AddSingleton<ModCatalogClient>();
        builder.Services.AddSingleton(services => new CardImageCache(storageLocations.CardImagesDirectory, services.GetRequiredService<ModCatalogClient>()));
        builder.Services.AddFoundApiHttpClient(ModGroupClient.HttpClientName, ModGroupClient.RequestTimeout);
        builder.Services.AddSingleton<ModGroupClient>();
        builder.Services.AddSingleton<IModGroupCache, InMemoryModGroupCache>();
        builder.Services.AddSingleton<ModGroupService>();
        builder.Services.AddSingleton<ModGroupRefreshService>();
        builder.Services.AddSingleton<FavouritesViewModel>();
        builder.Services.AddSingleton<ModSearch>();
        builder.Services.AddSingleton<ShipOrCharacterNameFormatter>();
        builder.Services.AddSingleton<ModCategoryNamer>();
        builder.Services.AddSingleton<ImageShapeReader>();
        builder.Services.AddFoundApiHttpClient(ApiRequestSender.HttpClientName, ApiRequestSender.RequestTimeout);
        builder.Services.AddSingleton<ApiRequestSender>();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<ApiRestarter>();
        builder.Services.AddSingleton<ModDraftClient>();
        builder.Services.AddSingleton<TakenNameReader>();
        builder.Services.AddSingleton<ModEditClient>();
        builder.Services.AddSingleton<ShipCatalogClient>();
        builder.Services.AddSingleton<CharacterCatalogClient>();
        builder.Services.AddSingleton<StaleDirectoryClient>();
        builder.Services.AddSingleton<LibraryStorageClient>();
        builder.Services.AddSingleton<GameFileImportClient>();
        builder.Services.AddSingleton<FetchableResourceClient>();
        builder.Services.AddSingleton<UploadSpaceRule>();
        builder.Services.AddSingleton<DiskSpaceRules>();
        builder.Services.AddSingleton<UploadSizeReader>();
        builder.Services.AddSingleton<ModServerStorage>();
        builder.Services.AddSingleton<ModDirectoryClient>();
        builder.Services.AddSingleton<ShipService>();
        builder.Services.AddSingleton<CharacterService>();
        builder.Services.AddSingleton<ShipAndCharacterService>();
        builder.Services.AddFetchableResourceVersions();
        builder.Services.AddSingleton<OutdatedResourceRefresher>();
        builder.Services.AddSingleton<ICardImageCreator, WindowsCardImageCreator>();
        builder.Services.AddSingleton<ModEditService>();
        builder.Services.AddSingleton<AddedFileFinder>();
        builder.Services.AddSingleton<EditedModFileAdder>();
        builder.Services.AddFailedUploadStore(storageLocations.FailedUploadsDatabasePath);

        builder.Services.AddSingleton<IStartupJob, FindModServer>();
        builder.Services.AddSingleton<IStartupJob, PrepareFailedUploadDatabase>();
        builder.Services.AddSingleton<IStartupJob, CleanUpCreatedPreviews>();
        builder.Services.AddSingleton<IStartupJob, FetchAndLoadShipCatalog>();
        builder.Services.AddSingleton<IStartupJob, FetchAndLoadCharacterCatalog>();
        builder.Services.AddSingleton<IStartupJob, CleanUpErrorLog>();

        builder.Services.AddSingleton<UnfinishedUploadService>();
        builder.Services.AddSingleton<FailedUploadService>();
        builder.Services.AddSingleton<ModUploadService>();
        builder.Services.AddSingleton(services => new GameFileImportService(
            services.GetRequiredService<GameFileImportClient>(),
            services.GetRequiredService<FailedUploadService>(),
            services.GetRequiredService<IProgressService>(),
            services.GetRequiredService<IEventBus>(),
            storageLocations.GameFileImportsDirectory));
        builder.Services.AddSingleton<ModDownloadClient>();
        builder.Services.AddSingleton<ModDirectoryLayout>();
        builder.Services.AddSingleton<ModMetadataFileWriter>();
        builder.Services.AddSingleton<ModExportService>();

        // The jobs' progress, shown by the floating progress window on every page (see App).
        builder.Services.AddSingleton<IProgressService, ProgressService>();
        builder.Services.AddSingleton<IProgressTexts, DesktopProgressTexts>();
        builder.Services.AddSingleton<ProgressWindowViewModel>();

        builder.Services.AddSingleton<ModMetadataValidator>();
        builder.Services.AddSingleton<ModShipOrCharacterChooser>();
        builder.Services.AddSingleton<BundleNameParser>();
        builder.Services.AddSingleton<ModCategoryClassifier>();
        builder.Services.AddSingleton<PaintingGroupFinder>();
        builder.Services.AddSingleton<ShipOrCharacterFinder>();
        builder.Services.AddSingleton<SkinAnimationClassifier>();
        builder.Services.AddSingleton<UnityBundleSignatureChecker>();
        builder.Services.AddSingleton<UnityBundleIdentityReader>();
        builder.Services.AddSingleton<UnityPaintingReader>();
        builder.Services.AddSingleton<UnityScreenReader>();
        builder.Services.AddSingleton<UnityPaintingComposer>();
        builder.Services.AddSingleton<UnityTextureReader>();
        builder.Services.AddSingleton<BundlePreviewCreator>();
        builder.Services.AddSingleton<PngWriter>();
        builder.Services.AddSingleton(services => new CreatedPreviewStorage(storageLocations.CreatedPreviewsDirectory, services.GetRequiredService<PngWriter>()));
        builder.Services.AddSingleton<ImportReviewValidator>();
        builder.Services.AddSingleton<ReviewedModFilter>();
        builder.Services.AddSingleton<ReimportScope>();
        builder.Services.AddSingleton<LeftOutFileFinder>();
        builder.Services.AddSingleton<CommonDirectoryFinder>();
        builder.Services.AddImporting();
        builder.Services.AddSingleton<PathPicker>();
        builder.Services.AddSingleton<DroppedPathReader>();
        // A pasted picture is a file until its edit is done with it, in MAUI's cache; what an earlier run left goes now.
        PastedImageStorage pastedImageStorage = new PastedImageStorage(Path.Combine(FileSystem.CacheDirectory, PastedImagesDirectoryName));
        pastedImageStorage.DeleteAll();
        builder.Services.AddSingleton(pastedImageStorage);
        builder.Services.AddSingleton<ClipboardImageReader>();
        builder.Services.AddSingleton<ThumbnailCreator>();
        builder.Services.AddSingleton<DirectoryOpener>();

        // View models ask for pages and dialogs through these, and never touch a page themselves.
        PageRegistry pageRegistry = new PageRegistry();
        builder.Services.AddSingleton(pageRegistry);
        builder.Services.AddSingleton<INavigationService, NavigationService>();
        builder.Services.AddSingleton<IDialogService, DialogService>();
        builder.Services.AddSingleton<SectionNavigator>();
        builder.Services.AddSingleton<CloseConfirmation>();
        builder.Services.AddSingleton<SavedWindowPlacement>();
        builder.Services.AddSingleton<WindowPlacementFitter>();
        builder.Services.AddSingleton<ScreenReader>();
        builder.Services.AddSingleton<WindowPlacementService>();
        builder.Services.AddSingleton<TaskbarPinService>();
        builder.Services.AddSingleton(Launcher.Default);
        builder.Services.AddSingleton(new CreditedWorks(ThirdPartyCredits.DesktopApp));

        AddPage<SidebarPage, SidebarViewModel>();
        AddPage<HomePage, HomeViewModel>();
        AddPage<ModLibraryPage, ModLibraryViewModel>();
        // The library's export dialog lies on the library's page.
        builder.Services.AddSingleton<ModExportDialogViewModel>();
        AddPage<ModDetailsPage, ModDetailsViewModel>();
        // The details page's preview lies on the details page.
        builder.Services.AddSingleton<ModDetailsPreview>();
        AddPage<PreviewEditorPage, PreviewEditorViewModel>();
        AddPage<ImportPage, ImportViewModel>();
        builder.Services.AddSingleton<ReviewPictureCreator>();
        AddPage<ImportReviewPage, ImportReviewViewModel>();
        AddPage<SettingsPage, SettingsViewModel>();
        AddPage<CreditsPage, CreditsViewModel>();
        AddPage<LibraryMaintenancePage, LibraryMaintenanceViewModel>();
        builder.Services.AddSingleton<ShellPage>();

        FlyoutViewHandler.Mapper.AppendToMapping(nameof(ShowSidebarAsFixedPane), ShowSidebarAsFixedPane);
        ToolbarHandler.Mapper.ModifyMapping(nameof(IToolbar.BackButtonVisible), HideTitleBarBackButton);
        EntryHandler.Mapper.AppendToMapping(nameof(ShowEntryWithoutFrame), ShowEntryWithoutFrame);
        EditorHandler.Mapper.AppendToMapping(nameof(ShowEditorWithoutFrame), ShowEditorWithoutFrame);
        WindowHandler.Mapper.AppendToMapping(nameof(RefuseDropsOutsideDropAreas), RefuseDropsOutsideDropAreas);
        EntryHandler.Mapper.AppendToMapping(nameof(RefuseDropsOnEntry), RefuseDropsOnEntry);
        EditorHandler.Mapper.AppendToMapping(nameof(RefuseDropsOnEditor), RefuseDropsOnEditor);
        CheckBoxHandler.Mapper.AppendToMapping(nameof(ShowCheckBoxAsWideAsItsBox), ShowCheckBoxAsWideAsItsBox);
        // Windows scrolls only with the wheel and the scroll bars; the mouse drags the pages and lists as well.
        MouseDragScroller mouseDragScroller = new MouseDragScroller();
        ScrollViewHandler.Mapper.AppendToMapping(nameof(MouseDragScroller), (handler, view) => mouseDragScroller.Enable(handler.PlatformView));
        CollectionViewHandler2.Mapper.AppendToMapping(nameof(MouseDragScroller), (handler, view) => mouseDragScroller.Enable(handler.PlatformView));
        // The app's own gestures (a click that knows Ctrl and Shift, a long press), for any view that has them.
        GestureListener gestureListener = new GestureListener();
        ViewHandler.ViewMapper.AppendToMapping(nameof(GestureListener), (handler, view) => gestureListener.Enable(view, handler.PlatformView));

        return builder.Build();

        // A page with its view model: the page shows the view model, and view models ask for the page by view model.
        void AddPage<TPage, TViewModel>() where TPage : Page where TViewModel : ViewModelBase
        {
            builder.Services.AddSingleton<TViewModel>();
            builder.Services.AddSingleton<TPage>();
            pageRegistry.Add<TViewModel, TPage>();
        }

        // Windows shows a flyout page's flyout as a navigation pane with a button to fold it away; the sidebar is a fixed strip of the design's width instead.
        static void ShowSidebarAsFixedPane(IFlyoutViewHandler handler, IFlyoutView view)
        {
            handler.PlatformView.IsPaneToggleButtonVisible = false;
            handler.PlatformView.IsBackButtonVisible = Microsoft.UI.Xaml.Controls.NavigationViewBackButtonVisible.Collapsed;
            handler.PlatformView.OpenPaneLength = SidebarWidth;
        }

        // Windows draws a text field as a box of its own, with a border and a line that lights up; the app's text fields sit in a rounded field of the design instead (the
        //  library's search), so only the text shows.
        static void ShowEntryWithoutFrame(IEntryHandler handler, IEntry view) =>
            RemoveTextFieldFrame(handler.PlatformView.Resources);

        // The same for a text field of several lines (a mod's description).
        static void ShowEditorWithoutFrame(IEditorHandler handler, IEditor view) =>
            RemoveTextFieldFrame(handler.PlatformView.Resources);

        // Something beneath the pages (MAUI's or Windows' own) took a file dragged anywhere over the window, as a "Copy" that did nothing.
        // The window's root refuses every drag that no drop area of the app took (a drop area marks the drags it takes as handled, DroppedPathReader); its content is
        //  there once the window first shows.
        static void RefuseDropsOutsideDropAreas(IWindowHandler handler, IWindow view)
        {
            Microsoft.UI.Xaml.Window window = handler.PlatformView;
            window.Activated += OnFirstActivated;

            void OnFirstActivated(object sender, Microsoft.UI.Xaml.WindowActivatedEventArgs eventArgs)
            {
                window.Activated -= OnFirstActivated;
                if (window.Content is not Microsoft.UI.Xaml.UIElement root)
                    return;

                root.AllowDrop = true;
                root.AddHandler(Microsoft.UI.Xaml.UIElement.DragOverEvent, new Microsoft.UI.Xaml.DragEventHandler(RefuseDrag), false);
            }
        }

        static void RefuseDrag(object sender, Microsoft.UI.Xaml.DragEventArgs eventArgs)
        {
            eventArgs.AcceptedOperation = Windows.ApplicationModel.DataTransfer.DataPackageOperation.None;
            eventArgs.Handled = true;
        }

        // Windows shows a back arrow of its own in the title bar while a page is pushed, not in the app's style; every pushed page brings its own way back, so the arrow
        //  never shows.
        static void HideTitleBarBackButton(IToolbarHandler handler, IToolbar toolbar, Action<IElementHandler, IElement>? mauiMapping) =>
            handler.PlatformView.IsBackButtonVisible = Microsoft.UI.Xaml.Controls.NavigationViewBackButtonVisible.Collapsed;

        // Windows' text fields take what is dragged onto them, a file from the Explorer too ("Copy"); the app's fields are typed in only, so only the app's own drop areas
        //  take a drop.
        static void RefuseDropsOnEntry(IEntryHandler handler, IEntry view) =>
            handler.PlatformView.AllowDrop = false;

        static void RefuseDropsOnEditor(IEditorHandler handler, IEditor view) =>
            handler.PlatformView.AllowDrop = false;

        static void RemoveTextFieldFrame(Microsoft.UI.Xaml.ResourceDictionary resources)
        {
            Microsoft.UI.Xaml.Media.SolidColorBrush transparent = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
            foreach (string brushKey in TextFieldFrameBrushKeys)
                resources[brushKey] = transparent;

            resources["TextControlBorderThemeThickness"] = new Microsoft.UI.Xaml.Thickness(0);
            resources["TextControlBorderThemeThicknessFocused"] = new Microsoft.UI.Xaml.Thickness(0);
        }

        // Windows keeps a check box at least 120 wide, for a text of its own; the app's check boxes have their label beside them, which then stood far off.
        static void ShowCheckBoxAsWideAsItsBox(ICheckBoxHandler handler, ICheckBox view) =>
            handler.PlatformView.MinWidth = 0;
    }
}
