using System.Globalization;
using System.Text.Json;
using System.Windows.Input;
using AzurLaneModManager.ApiContract.LibraryStorage;
using AzurLaneModManager.ApiContract.StaleDirectories;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.Storage;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui;
using AzurLaneModManager.Ui.Services;

namespace AzurLaneModManager.DesktopApp.ViewModels.Maintenance;

/// <summary>
/// The library's maintenance: the library's size and the space on its disk (<see cref="ModServerStorage"/>), the ship and character lists
///  (<see cref="FetchableResourcesViewModel"/>), and the leftover directories in the mod server's library (its stale directories, see
///  <see cref="StaleDirectoryClient"/>), listed on a page of their own and deleted all at once after the user agrees.
/// The settings' row shows how many leftover directories there are.
/// The list is read whenever the settings or the page show, and when the mod server is found (again); the storage is read when the page shows (the settings' row
///  does not show it), and is shown whenever it was read.
/// </summary>
public sealed class LibraryMaintenanceViewModel : ViewModelBase
{
    private readonly StaleDirectoryClient _staleDirectoryClient;
    private readonly DesktopApiDiscovery _discovery;
    private readonly ModServerStorage _storage;
    private readonly IDialogService _dialogService;
    private readonly SemaphoreSlim _loadLock = new SemaphoreSlim(1, 1);
    private IReadOnlyList<LeftoverDirectoryItem> _directories = [];
    private string _summary = DisplayableText.Desktop.LeftoverDirectoriesLoading;
    private string _deleteText = string.Empty;
    private int _count;
    private long _totalBytes;
    private bool _isDeleting;
    private string _libraryStorageText = DisplayableText.Desktop.LibraryStorageLoading;
    private string _diskSpaceText = string.Empty;
    private bool _isDiskAlmostFull;
    private string _diskAlmostFullText = string.Empty;

    /// <summary>
    /// The storage's first line: the library's size, or why it is not known.
    /// </summary>
    public string LibraryStorageText
    {
        get => _libraryStorageText;
        private set => SetProperty(ref _libraryStorageText, value);
    }

    /// <summary>
    /// The storage's second line: the free and the total space on the disk; empty when the library's size is not known either.
    /// </summary>
    public string DiskSpaceText
    {
        get => _diskSpaceText;
        private set
        {
            if (SetProperty(ref _diskSpaceText, value))
                OnPropertyChanged(nameof(HasDiskSpaceText));
        }
    }

    public bool HasDiskSpaceText => _diskSpaceText.Length > 0;

    public bool IsDiskAlmostFull
    {
        get => _isDiskAlmostFull;
        private set => SetProperty(ref _isDiskAlmostFull, value);
    }

    /// <summary>
    /// Below how much free space the disk is almost full, or that it never is: "Below 5 GB free".
    /// </summary>
    public string DiskAlmostFullText
    {
        get => _diskAlmostFullText;
        private set => SetProperty(ref _diskAlmostFullText, value);
    }

    /// <summary>
    /// The section on the mod server's ship and character lists.
    /// </summary>
    public FetchableResourcesViewModel FetchableResources { get; }

    public IReadOnlyList<LeftoverDirectoryItem> Directories
    {
        get => _directories;
        private set
        {
            if (!SetProperty(ref _directories, value))
                return;

            OnPropertyChanged(nameof(HasDirectories));
            OnPropertyChanged(nameof(CanDelete));
        }
    }

    public bool HasDirectories => _directories.Count > 0;

    /// <summary>
    /// Whether the delete button can be used: there is something to delete, and no delete runs.
    /// </summary>
    public bool CanDelete => HasDirectories && !_isDeleting;

    /// <summary>
    /// How many leftover directories there are and their size, or that there are none, or why that is not known.
    /// </summary>
    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    /// <summary>
    /// The delete button's text: "Delete all 3 · 412 MB".
    /// </summary>
    public string DeleteText
    {
        get => _deleteText;
        private set => SetProperty(ref _deleteText, value);
    }

    public bool IsDeleting
    {
        get => _isDeleting;
        private set
        {
            if (SetProperty(ref _isDeleting, value))
                OnPropertyChanged(nameof(CanDelete));
        }
    }

    /// <summary>
    /// Read the leftover directories again, for when the settings or the page show.
    /// </summary>
    public ICommand LoadCommand { get; }

    /// <summary>
    /// Read the library's storage again, for when the page shows.
    /// </summary>
    public ICommand ReadStorageCommand { get; }

    /// <summary>
    /// Ask below how many gigabytes free the disk is almost full, and save it.
    /// </summary>
    public ICommand ChangeDiskAlmostFullCommand { get; }

    /// <summary>
    /// Show the leftover directories on a page of their own.
    /// </summary>
    public ICommand OpenCommand { get; }

    /// <summary>
    /// Ask, then delete all the leftover directories.
    /// </summary>
    public ICommand DeleteAllCommand { get; }

    public ICommand BackCommand { get; }

    public LibraryMaintenanceViewModel(
        StaleDirectoryClient staleDirectoryClient,
        DesktopApiDiscovery discovery,
        ModServerStorage storage,
        FetchableResourcesViewModel fetchableResources,
        IDialogService dialogService,
        INavigationService navigationService,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _staleDirectoryClient = staleDirectoryClient;
        _discovery = discovery;
        _storage = storage;
        FetchableResources = fetchableResources;
        _dialogService = dialogService;

        LoadCommand = CreateAsyncCommand(DisplayableText.Actions.LibraryMaintenance.ReadLeftovers, LoadAsync);
        ReadStorageCommand = CreateAsyncCommand(DisplayableText.Actions.LibraryMaintenance.ReadStorage, storage.ReadAsync);
        ChangeDiskAlmostFullCommand = CreateAsyncCommand(DisplayableText.Actions.LibraryMaintenance.ChangeDiskAlmostFull, ChangeDiskAlmostFullAsync);
        OpenCommand = CreateAsyncCommand(DisplayableText.Actions.Navigation.OpenLibraryMaintenance, navigationService.PushAsync<LibraryMaintenanceViewModel>);
        DeleteAllCommand = CreateAsyncCommand(DisplayableText.Actions.LibraryMaintenance.DeleteLeftovers, DeleteAllAsync);
        BackCommand = CreateAsyncCommand(DisplayableText.Actions.LibraryMaintenance.GoBack, navigationService.PopAsync);

        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModServerStorageChanged>(_ => ShowStorage(), EventDelivery.OnMainThread);
        ShowStorage();
    }

    /// <summary>
    /// Read the leftover directories from the mod server and show them.
    /// </summary>
    public async Task LoadAsync()
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        // The settings and the page can ask close after each other; one read after the other, the last wins.
        await _loadLock.WaitAsync();
        try
        {
            await ReadAndShowAsync();
        }
        finally
        {
            _loadLock.Release();
        }
    }

    // A mod server found again (for example after a search for one that moved) is read, so the list does not keep the failure or "not connected" of before.
    private Task OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange) =>
        discoveryChange.State == ApiDiscoveryState.Found ? LoadAsync() : Task.CompletedTask;

    private async Task ReadAndShowAsync()
    {
        DiscoveredApi? api = _discovery.Api;
        if (api is null)
        {
            Show([], DisplayableText.Desktop.LeftoverDirectoriesNotConnected);
            return;
        }

        IReadOnlyList<StaleDirectoryInfo> staleDirectories;
        try
        {
            staleDirectories = await _staleDirectoryClient.GetAsync(api, CancellationToken.None);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or ModServerRefusedException)
        {
            Show([], DisplayableText.Desktop.LeftoverDirectoriesReadFailed);
            return;
        }

        int count = staleDirectories.Count;
        long totalBytes = staleDirectories.Sum(directory => directory.TotalBytes);
        string summary = count == 0
            ? DisplayableText.Desktop.LeftoverDirectoriesNone
            : DisplayableText.Desktop.LeftoverDirectoriesSummary(count, totalBytes);

        _count = count;
        _totalBytes = totalBytes;
        DeleteText = DisplayableText.Desktop.DeleteLeftovers(count, totalBytes);
        Show(staleDirectories, summary);
    }

    private void ShowStorage()
    {
        (LibraryStorageText, DiskSpaceText) = _storage switch
        {
            { Storage: { } storage } => (DisplayableText.Desktop.LibrarySize(storage.LibraryBytes), DescribeDiskSpace(storage.DiskSpace)),
            { ReadFailed: true } => (DisplayableText.Desktop.LibraryStorageReadFailed, string.Empty),
            _ when _discovery.Api is null => (DisplayableText.Desktop.LibraryStorageNotConnected, string.Empty),
            _ => (DisplayableText.Desktop.LibraryStorageLoading, string.Empty)
        };
        IsDiskAlmostFull = _storage.IsDiskAlmostFull;
        int almostFullGigabytes = _storage.AlmostFullGigabytes;
        DiskAlmostFullText = almostFullGigabytes == 0 ? DisplayableText.Desktop.DiskAlmostFullNever : DisplayableText.Desktop.DiskAlmostFullBelow(almostFullGigabytes);
    }

    // Saving publishes ModServerStorageChanged, which shows the new threshold here and the disk's state here and on the mod server's card.
    private async Task ChangeDiskAlmostFullAsync()
    {
        string? entered = await _dialogService.PromptAsync(
            DisplayableText.Desktop.DiskAlmostFullTitle,
            DisplayableText.Desktop.DiskAlmostFullMessage,
            DisplayableText.Desktop.DiskAlmostFullSave,
            DisplayableText.Common.Cancel,
            _storage.AlmostFullGigabytes.ToString(CultureInfo.CurrentCulture),
            Keyboard.Numeric);

        if (entered is null)
            return;

        if (!int.TryParse(entered.Trim(), NumberStyles.None, CultureInfo.CurrentCulture, out int gigabytes))
        {
            await _dialogService.AlertAsync(DisplayableText.Desktop.DiskAlmostFullNotValidTitle, DisplayableText.Desktop.DiskAlmostFullNotValidMessage, DisplayableText.Common.Ok);
            return;
        }

        _storage.SetAlmostFullGigabytes(gigabytes);
    }

    private static string DescribeDiskSpace(DiskSpaceInfo diskSpace) =>
        diskSpace is { FreeBytes: long freeBytes, TotalBytes: long totalBytes }
            ? DisplayableText.Desktop.DiskSpace(freeBytes, totalBytes)
            : DisplayableText.Desktop.DiskSpaceUnknown;

    private void Show(IReadOnlyList<StaleDirectoryInfo> staleDirectories, string summary)
    {
        IEnumerable<LeftoverDirectoryItem> query =
            from staleDirectory in staleDirectories
            orderby staleDirectory.Name
            select new LeftoverDirectoryItem(staleDirectory);

        List<LeftoverDirectoryItem> directories = query.ToList();

        Directories = directories;
        Summary = summary;
    }

    // The mod server deletes what is stale when it is asked, which is what the list showed unless something changed meanwhile; the list is read again afterwards either way.
    private async Task DeleteAllAsync()
    {
        if (!CanDelete)
            return;

        bool agreed = await _dialogService.ConfirmAsync(
            DisplayableText.Desktop.DeleteLeftoversTitle,
            DisplayableText.Desktop.DeleteLeftoversMessage(_count, _totalBytes),
            DisplayableText.Desktop.DeleteLeftoversAccept,
            DisplayableText.Desktop.DeleteLeftoversCancel);

        if (!agreed)
            return;

        IsDeleting = true;
        try
        {
            await DeleteAndReportAsync();
        }
        finally
        {
            IsDeleting = false;
        }

        await LoadAsync();
        await _storage.ReadAsync();
    }

    private async Task DeleteAndReportAsync()
    {
        DiscoveredApi? api = _discovery.Api;
        if (api is null)
        {
            await _dialogService.AlertAsync(DisplayableText.Desktop.LeftoversNotDeletedTitle, DisplayableText.Desktop.LeftoverDirectoriesNotConnected, DisplayableText.Common.Ok);
            return;
        }

        DeleteStaleDirectoriesResult result;
        try
        {
            result = await _staleDirectoryClient.DeleteAsync(api, CancellationToken.None);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or ModServerRefusedException)
        {
            await _dialogService.AlertAsync(DisplayableText.Desktop.LeftoversNotDeletedTitle, DisplayableText.Desktop.LeftoversDeleteFailed, DisplayableText.Common.Ok);
            return;
        }

        if (result.Failures.Count > 0)
            await _dialogService.AlertAsync(DisplayableText.Desktop.LeftoversNotDeletedTitle, DisplayableText.Desktop.LeftoversPartlyDeleted(result.Failures.Count), DisplayableText.Common.Ok);
    }
}
