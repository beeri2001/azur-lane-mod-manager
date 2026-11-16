using System.Globalization;
using System.Text.Json;
using System.Windows.Input;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.FetchableResources;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui;
using AzurLaneModManager.Ui.Services;

namespace AzurLaneModManager.DesktopApp.ViewModels.Maintenance;

/// <summary>
/// The maintenance page's section on the mod server's fetchable resources (the ship and character lists; "online resources" to the user): the version it holds of each and how its last fetch
///  ended (<see cref="FetchableResourceClient"/>), and a button that has it fetch them now.
/// Read when the page shows, when the mod server is found (again), and after a fetch.
/// </summary>
public sealed class FetchableResourcesViewModel : ViewModelBase
{
    private static readonly IReadOnlyDictionary<string, string> NamesByFileName = new Dictionary<string, string>
    {
        [FetchableResourceNames.Ships] = DisplayableText.Desktop.FetchableResourceShips,
        [FetchableResourceNames.Characters] = DisplayableText.Desktop.FetchableResourceCharacters
    };

    private static readonly IReadOnlyDictionary<FetchableResourceFetchOutcome, string> OutcomeTexts = new Dictionary<FetchableResourceFetchOutcome, string>
    {
        [FetchableResourceFetchOutcome.Updated] = DisplayableText.Desktop.FetchOutcomeUpdated,
        [FetchableResourceFetchOutcome.AlreadyCurrent] = DisplayableText.Desktop.FetchOutcomeAlreadyCurrent,
        [FetchableResourceFetchOutcome.Unreachable] = DisplayableText.Desktop.FetchOutcomeUnreachable,
        [FetchableResourceFetchOutcome.NotValid] = DisplayableText.Desktop.FetchOutcomeNotValid,
        [FetchableResourceFetchOutcome.TooNew] = DisplayableText.Desktop.FetchOutcomeTooNew,
        [FetchableResourceFetchOutcome.Failed] = DisplayableText.Desktop.FetchOutcomeFailed
    };

    private static readonly IReadOnlySet<FetchableResourceFetchOutcome> TakenInOutcomes = new HashSet<FetchableResourceFetchOutcome>
    {
        FetchableResourceFetchOutcome.Updated,
        FetchableResourceFetchOutcome.AlreadyCurrent
    };

    private readonly FetchableResourceClient _client;
    private readonly DesktopApiDiscovery _discovery;
    private readonly FetchableResourceVersionService _versionService;
    private readonly IDialogService _dialogService;
    private readonly SemaphoreSlim _loadLock = new SemaphoreSlim(1, 1);
    private IReadOnlyList<FetchableResourceItem> _resources = [];
    private string _summary = DisplayableText.Desktop.FetchableResourcesLoading;
    private bool _isFetching;

    public IReadOnlyList<FetchableResourceItem> Resources
    {
        get => _resources;
        private set
        {
            if (SetProperty(ref _resources, value))
                OnPropertyChanged(nameof(HasResources));
        }
    }

    public bool HasResources => _resources.Count > 0;

    /// <summary>
    /// Why there are no lists to show: not read yet, not connected, or not readable.
    /// </summary>
    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    /// <summary>
    /// Whether the button can be used: no fetch runs.
    /// </summary>
    public bool CanFetch => !_isFetching;

    /// <summary>
    /// The button's text: "Fetch now", or "Fetching…" while a fetch runs.
    /// </summary>
    public string FetchText => _isFetching ? DisplayableText.Desktop.FetchingNow : DisplayableText.Desktop.FetchNow;

    /// <summary>
    /// Read the lists' state again, for when the page shows.
    /// </summary>
    public ICommand LoadCommand { get; }

    /// <summary>
    /// Have the mod server fetch the lists now, then show how that ended.
    /// </summary>
    public ICommand FetchNowCommand { get; }

    private bool IsFetching
    {
        get => _isFetching;
        set
        {
            if (!SetProperty(ref _isFetching, value))
                return;

            OnPropertyChanged(nameof(CanFetch));
            OnPropertyChanged(nameof(FetchText));
        }
    }

    public FetchableResourcesViewModel(
        FetchableResourceClient client,
        DesktopApiDiscovery discovery,
        FetchableResourceVersionService versionService,
        IDialogService dialogService,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _client = client;
        _discovery = discovery;
        _versionService = versionService;
        _dialogService = dialogService;

        LoadCommand = CreateAsyncCommand(DisplayableText.Actions.LibraryMaintenance.ReadFetchableResources, LoadAsync);
        FetchNowCommand = CreateAsyncCommand(DisplayableText.Actions.LibraryMaintenance.FetchNow, FetchNowAsync);

        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
    }

    /// <summary>
    /// Read the lists' state from the mod server and show it.
    /// </summary>
    public async Task LoadAsync()
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        // The page and a found mod server can ask close after each other; one read after the other, the last wins.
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

    private Task OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange) =>
        discoveryChange.State == ApiDiscoveryState.Found ? LoadAsync() : Task.CompletedTask;

    private async Task ReadAndShowAsync()
    {
        DiscoveredApi? api = _discovery.Api;
        if (api is null)
        {
            Show([], DisplayableText.Desktop.FetchableResourcesNotConnected);
            return;
        }

        FetchableResourceVersions versions;
        try
        {
            versions = await _client.GetVersionsAsync(api, CancellationToken.None);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or ModServerRefusedException)
        {
            Show([], DisplayableText.Desktop.FetchableResourcesReadFailed);
            return;
        }

        Show(versions);
    }

    // The fetch waits for one the mod server runs already; afterwards the app's own ship and character data follow what it holds now.
    private async Task FetchNowAsync()
    {
        if (!CanFetch)
            return;

        DiscoveredApi? api = _discovery.Api;
        if (api is null)
        {
            await _dialogService.AlertAsync(DisplayableText.Desktop.FetchNowFailedTitle, DisplayableText.Desktop.FetchNowNotConnected, DisplayableText.Common.Ok);
            return;
        }

        IsFetching = true;
        try
        {
            FetchableResourceVersions versions = await _client.RefreshAsync(api, CancellationToken.None);
            Show(versions);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or ModServerRefusedException)
        {
            await _dialogService.AlertAsync(DisplayableText.Desktop.FetchNowFailedTitle, DisplayableText.Desktop.FetchNowFailed, DisplayableText.Common.Ok);
            return;
        }
        finally
        {
            IsFetching = false;
        }

        await _versionService.CheckAsync();
    }

    private void Show(FetchableResourceVersions versions)
    {
        IEnumerable<FetchableResourceItem> query =
            from version in versions.Versions
            orderby version.Key
            select CreateItem(version.Key, version.Value, versions.LastFetches.GetValueOrDefault(version.Key));

        List<FetchableResourceItem> resources = query.ToList();

        Show(resources, string.Empty);
    }

    private void Show(IReadOnlyList<FetchableResourceItem> resources, string summary)
    {
        Resources = resources;
        Summary = summary;
    }

    // A version that is a date, or a date and time (the resources' own form), is shown in the same form as the last fetch; any other is shown as it is.
    private static string DescribeVersion(string version)
    {
        if (version.Length == 0)
            return DisplayableText.Desktop.FetchableResourceNoVersion;
        if (DateOnly.TryParseExact(version, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
            return DisplayableText.Desktop.FetchableResourceVersionDate(date);
        if (DateTime.TryParseExact(version, "yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime time))
            return DisplayableText.Desktop.FetchableResourceVersionTime(time);

        return DisplayableText.Desktop.FetchableResourceVersion(version);
    }

    private static FetchableResourceItem CreateItem(string fileName, string version, FetchableResourceFetch? lastFetch)
    {
        string name = NamesByFileName.GetValueOrDefault(fileName, fileName);
        string versionText = DescribeVersion(version);
        if (lastFetch is null)
            return new FetchableResourceItem(name, versionText, DisplayableText.Desktop.FetchableResourceNotFetched, false);

        string lastFetchText = DisplayableText.Desktop.FetchableResourceLastFetch(lastFetch.FetchedAt.LocalDateTime, OutcomeTexts[lastFetch.Outcome]);

        return new FetchableResourceItem(name, versionText, lastFetchText, !TakenInOutcomes.Contains(lastFetch.Outcome));
    }
}
