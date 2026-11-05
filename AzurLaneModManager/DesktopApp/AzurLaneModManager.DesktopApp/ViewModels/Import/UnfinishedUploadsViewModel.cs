using System.Text.Json;
using System.Windows.Input;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.ModUpload;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels.Import;

/// <summary>
/// The uploads the mod server holds as drafts that were never committed (<see cref="UnfinishedUploadService"/>): listed
/// on the import's start, where each can be dropped, and counted on the home page's card, which opens the import.
/// Finishing one means importing its directory again. The list is read again when the mod server is found, after an
/// upload, when one is dropped, when the failed uploads kept on this PC change (their drafts are left out, as are those
/// of an upload that runs now), and when the import's start shows.
/// </summary>
public sealed class UnfinishedUploadsViewModel : ViewModelBase
{
    private readonly UnfinishedUploadService _unfinishedUploadService;
    private readonly DesktopApiDiscovery _discovery;
    private readonly SemaphoreSlim _loadLock = new SemaphoreSlim(1, 1);
    private IReadOnlyList<UnfinishedUploadItem> _uploads = [];

    /// <summary>
    /// The home page's card.
    /// </summary>
    public StatusCard Card { get; }

    public IReadOnlyList<UnfinishedUploadItem> Uploads
    {
        get => _uploads;
        private set
        {
            if (SetProperty(ref _uploads, value))
                OnPropertyChanged(nameof(HasUploads));
        }
    }

    public bool HasUploads => _uploads.Count > 0;

    /// <summary>
    /// Read the unfinished uploads again, for when the import's start shows.
    /// </summary>
    public ICommand LoadCommand { get; }

    /// <summary>
    /// Drop the unfinished upload it is given: the mod server deletes what had arrived, and its name is free again.
    /// </summary>
    public ICommand DropCommand { get; }

    public UnfinishedUploadsViewModel(
        UnfinishedUploadService unfinishedUploadService,
        DesktopApiDiscovery discovery,
        SectionNavigator sectionNavigator,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _unfinishedUploadService = unfinishedUploadService;
        _discovery = discovery;

        Card = new StatusCard(DisplayableText.Desktop.UnfinishedUploads, CreateAsyncCommand(DisplayableText.Actions.Navigation.OpenImport, () => sectionNavigator.ShowAsync(DesktopSection.Import)));
        LoadCommand = CreateAsyncCommand(DisplayableText.Actions.Import.ReadUnfinishedUploads, LoadAsync);
        DropCommand = CreateAsyncCommand<UnfinishedUploadItem>(DisplayableText.Actions.Import.DropUnfinishedUpload, DropAsync);
        ShowNotConnected();

        // The view model lives as long as the app, so the subscriptions are never removed.
        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModsUploaded>(_ => LoadAsync(), EventDelivery.OnMainThread);
        eventBus.Subscribe<UnfinishedUploadsChanged>(_ => LoadAsync(), EventDelivery.OnMainThread);
        eventBus.Subscribe<FailedUploadsChanged>(_ => LoadAsync(), EventDelivery.OnMainThread);
    }

    /// <summary>
    /// Read the unfinished uploads from the mod server and show them, on the card and in the list.
    /// </summary>
    public async Task LoadAsync()
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        // Reads can follow each other closely (the import shows as an upload ends); one after the other, the last wins.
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

    private async Task ReadAndShowAsync()
    {
        DiscoveredApi? api = _discovery.Api;
        if (_discovery.State != ApiDiscoveryState.Found || api is null)
        {
            ShowNotConnected();
            return;
        }

        IReadOnlyList<ModDraft> drafts;
        try
        {
            drafts = await _unfinishedUploadService.GetUnfinishedUploadsAsync(api);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            Uploads = [];
            Card.Show(DisplayableText.Desktop.Unknown, DisplayableText.Desktop.UnfinishedUploadsReadFailed, AppColors.StatusWarning, needsAttention: false);
            return;
        }

        IEnumerable<UnfinishedUploadItem> query =
            from draft in drafts
            select new UnfinishedUploadItem(draft);

        List<UnfinishedUploadItem> uploads = query.ToList();

        Uploads = uploads;
        if (uploads.Count == 0)
            Card.Show(DisplayableText.Desktop.UnfinishedUploadsNone, DisplayableText.Desktop.UnfinishedUploadsNoneHint, AppColors.StatusInstalled, needsAttention: false);
        else
            Card.Show(DisplayableText.Desktop.UnfinishedUploadsCount(uploads.Count), DisplayableText.Desktop.UnfinishedUploadsHint, AppColors.StatusWarning, needsAttention: true);
    }

    private void ShowNotConnected()
    {
        Uploads = [];
        Card.Show(DisplayableText.Desktop.Unknown, DisplayableText.Desktop.UnfinishedUploadsNotConnected, AppColors.StatusNotInstalled, needsAttention: false);
    }

    // A drop publishes UnfinishedUploadsChanged, which reads the list again; one the mod server did not drop (it could not
    // be reached, or the draft is being committed) stays in it, so the list is read again then too.
    private async Task DropAsync(UnfinishedUploadItem upload)
    {
        DiscoveredApi? api = _discovery.Api;
        if (_discovery.State == ApiDiscoveryState.Found && api is not null && await _unfinishedUploadService.TryDropAsync(api, upload.Draft.Id))
            return;

        await LoadAsync();
    }

    private async Task OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange)
    {
        if (discoveryChange.State is ApiDiscoveryState.Found or ApiDiscoveryState.NotFound or ApiDiscoveryState.OtherVersion)
            await LoadAsync();
    }
}
