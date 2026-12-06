using System.Text.Json;
using AzurLaneModManager.ApiContract.GameFileImport;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.GameFileImport;
using AzurLaneModManager.DesktopApp.ModUpload;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.DesktopApp.ViewModels.Import;

/// <summary>
/// The files from Android waiting on the mod server to be imported, as the home page's import tile and the import's start page show them: the tile takes another
///  colour and its hint says so, and the start page says how many and how large.
/// The list is read again when the mod server is found, when the window becomes active, and when the home page or the import's start shows, so files the phone sends
///  while the app is open show without a restart.
/// The downloaded copies no longer needed are deleted at start and when the failed uploads change.
/// </summary>
public sealed class WaitingGameFilesViewModel : ObservableObject
{
    private readonly GameFileImportService _gameFileImportService;
    private readonly DesktopApiDiscovery _discovery;
    private readonly IErrorReporter _errorReporter;
    private bool _hasWaitingFiles;
    private string _waitingText = string.Empty;

    public bool HasWaitingFiles
    {
        get => _hasWaitingFiles;
        private set
        {
            if (SetProperty(ref _hasWaitingFiles, value))
            {
                OnPropertyChanged(nameof(ImportTileColor));
                OnPropertyChanged(nameof(ImportHint));
            }
        }
    }

    /// <summary>
    /// What the import's start page says while files wait; empty while none do.
    /// </summary>
    public string WaitingText
    {
        get => _waitingText;
        private set
        {
            if (SetProperty(ref _waitingText, value))
                OnPropertyChanged(nameof(ImportHint));
        }
    }

    public Color ImportTileColor => _hasWaitingFiles ? AppColors.StatusInstalled : AppColors.AccentAction;

    public string ImportHint => _hasWaitingFiles ? DisplayableText.Desktop.ImportGameFilesHint(_gameFileImportService.ImportableFiles.Count) : DisplayableText.Desktop.ImportModsHint;

    public WaitingGameFilesViewModel(GameFileImportService gameFileImportService, DesktopApiDiscovery discovery, IEventBus eventBus, IErrorReporter errorReporter)
    {
        _gameFileImportService = gameFileImportService;
        _discovery = discovery;
        _errorReporter = errorReporter;

        // The view model lives as long as the app, so the subscriptions are never removed.
        eventBus.Subscribe<WaitingGameFilesChanged>(_ => Show(), EventDelivery.OnMainThread);
        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<AppWindowActivated>(_ => LoadAsync(), EventDelivery.OnMainThread);
        eventBus.Subscribe<DesktopSectionShown>(OnSectionShown, EventDelivery.OnMainThread);
        eventBus.Subscribe<FailedUploadsChanged>(_ => DeleteUnusedCopies(), EventDelivery.OnMainThread);
        DeleteUnusedCopies();
    }

    /// <summary>
    /// Read again which files wait on the mod server; none are shown while no mod server is found or it cannot be read.
    /// </summary>
    public async Task LoadAsync()
    {
        if (_discovery.Api is not DiscoveredApi api)
        {
            HasWaitingFiles = false;
            WaitingText = string.Empty;
            return;
        }

        try
        {
            // Publishes WaitingGameFilesChanged, which shows the list.
            await _gameFileImportService.RefreshAsync(api, CancellationToken.None);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or ModServerRefusedException)
        {
            HasWaitingFiles = false;
            WaitingText = string.Empty;
        }
    }

    private void Show()
    {
        IReadOnlyList<GameFileImportFile> files = _gameFileImportService.ImportableFiles;
        int count = files.Count;
        string size = DisplayableText.ModEditing.Size(files.Sum(file => file.Length));

        WaitingText = count == 0 ? string.Empty : DisplayableText.Desktop.GameFilesWaiting(count, size);
        HasWaitingFiles = count > 0;
    }

    private async Task OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange)
    {
        if (discoveryChange.State is ApiDiscoveryState.Found or ApiDiscoveryState.NotFound or ApiDiscoveryState.OtherVersion)
            await LoadAsync();
    }

    private Task OnSectionShown(DesktopSectionShown sectionShown) =>
        sectionShown.Section == DesktopSection.Home ? LoadAsync() : Task.CompletedTask;

    private void DeleteUnusedCopies()
    {
        Task.Run(DeleteInBackgroundAsync);

        async Task DeleteInBackgroundAsync()
        {
            try
            {
                await _gameFileImportService.DeleteUnusedCopiesAsync();
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Deleting the copies of the files from Android");
            }
        }
    }
}
