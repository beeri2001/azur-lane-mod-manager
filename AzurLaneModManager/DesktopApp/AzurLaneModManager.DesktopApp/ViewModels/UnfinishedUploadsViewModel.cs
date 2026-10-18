using System.Text.Json;
using System.Windows.Input;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.DesktopApp.ApiIntegration.Uploading;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The uploads the mod server holds as drafts that were never committed (an upload the app could not finish, or one that
/// was stopped): listed on the import's start, where each can be dropped, and counted on the home page's card, which
/// opens the import. Finishing one means importing its directory again. The list is read again when the mod server is
/// found, after an upload, after a drop, and when the import's start shows; an upload that runs now is left out.
/// </summary>
public sealed class UnfinishedUploadsViewModel : ViewModelBase
{
    private readonly ModDraftClient _modDraftClient;
    private readonly DesktopApiDiscovery _discovery;
    private readonly ModUploadService _modUploadService;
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
        ModDraftClient modDraftClient,
        DesktopApiDiscovery discovery,
        ModUploadService modUploadService,
        SectionNavigator sectionNavigator,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _modDraftClient = modDraftClient;
        _discovery = discovery;
        _modUploadService = modUploadService;

        Card = new StatusCard(DisplayableText.Desktop.UnfinishedUploads, CreateAsyncCommand("Opening the import", () => sectionNavigator.ShowAsync(DesktopSection.Import)));
        LoadCommand = CreateAsyncCommand("Reading the unfinished uploads", LoadAsync);
        DropCommand = CreateAsyncCommand<UnfinishedUploadItem>("Dropping an unfinished upload", DropAsync);
        ShowNotConnected();

        // The view model lives as long as the app, so the subscriptions are never removed.
        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModsUploaded>(OnModsUploaded, EventDelivery.OnMainThread);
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
            drafts = await _modDraftClient.GetDraftsAsync(api, CancellationToken.None);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            Uploads = [];
            Card.Show(DisplayableText.Desktop.Unknown, DisplayableText.Desktop.UnfinishedUploadsReadFailed, AppColors.StatusWarning, needsAttention: false);
            return;
        }

        IEnumerable<UnfinishedUploadItem> query =
            from draft in drafts
            where !_modUploadService.IsUploading(draft.Name)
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

    // Either way the list is read again: a draft that is gone (dropped elsewhere, or finished meanwhile) leaves it, and
    // one the mod server did not drop (it could not be reached, or the draft is being committed) stays in it.
    private async Task DropAsync(UnfinishedUploadItem upload)
    {
        DiscoveredApi? api = _discovery.Api;
        if (_discovery.State == ApiDiscoveryState.Found && api is not null)
        {
            try
            {
                await _modDraftClient.CancelAsync(api, upload.Draft.Id, CancellationToken.None);
            }
            catch (Exception exception) when (exception is ModDraftRefusedException or HttpRequestException or TaskCanceledException)
            {
            }
        }

        await LoadAsync();
    }

    private Task OnModsUploaded(ModsUploaded upload) =>
        LoadAsync();

    private async Task OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange)
    {
        if (discoveryChange.State is ApiDiscoveryState.Found or ApiDiscoveryState.NotFound)
            await LoadAsync();
    }
}
