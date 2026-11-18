using System.Windows.Input;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Updates;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// Whether a newer version of the suite is available (<see cref="UpdateCheckService"/>), as a status card: the desktop app shows it on its home page and in its
///  settings, the phone in its settings.
/// A newer version is recommended, as only an up-to-date mod server can read the newest fetched files; when it can no longer read the ship list, the card and
///  the settings say so.
/// A tap opens the release's page when there is one, and otherwise asks the mod server again.
/// </summary>
public sealed class UpdateCardViewModel : ViewModelBase
{
    private readonly UpdateCheckService _updateCheckService;
    private readonly IApiDiscovery _discovery;
    private readonly ILauncher _launcher;
    private bool _isShowRequested;
    private string? _shipOrCharacterListNote;
    private StatusCard? _overviewCard;

    public StatusCard Card { get; }

    /// <summary>
    /// What it means that the mod server can no longer read the ship list, for the settings; null while it can.
    /// </summary>
    public string? ShipOrCharacterListNote
    {
        get => _shipOrCharacterListNote;
        private set
        {
            if (SetProperty(ref _shipOrCharacterListNote, value))
                OnPropertyChanged(nameof(HasShipOrCharacterListNote));
        }
    }

    public bool HasShipOrCharacterListNote => _shipOrCharacterListNote is not null;

    /// <summary>
    /// What the mod server cards add to "Connected" for the update check (a newer version, or a ship list the mod server can no longer read), or null.
    /// Read from the update check's status each time, so it holds also for a card that hears of a change before this view model does.
    /// </summary>
    public string? ModServerNotice
    {
        get
        {
            UpdateStatus status = _updateCheckService.Status;
            if (status.State == UpdateState.NewerVersion)
                return DisplayableText.Updates.ApiCardUpdateRecommended;

            return status.IsShipOrCharacterListTooNew ? DisplayableText.Updates.ShipOrCharacterListTooNew : null;
        }
    }

    /// <summary>
    /// The settings were asked to bring the update row into view (<see cref="RequestShow"/>).
    /// </summary>
    public event EventHandler? ShowRequested;

    // A click on the desktop, a tap on the phone.
    private static string OpenReleaseHint =>
        DeviceInfo.Current.Platform == DevicePlatform.WinUI ? DisplayableText.Updates.OpenRelease : DisplayableText.Updates.TapToOpenRelease;

    public UpdateCardViewModel(
        UpdateCheckService updateCheckService,
        IApiDiscovery discovery,
        ILauncher launcher,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _updateCheckService = updateCheckService;
        _discovery = discovery;
        _launcher = launcher;

        Card = new StatusCard(DisplayableText.Updates.Title, CreateAsyncCommand(DisplayableText.Actions.Updates.OpenPage, OpenAsync));

        // The view model lives as long as the app, so the subscription is never removed.
        eventBus.Subscribe<UpdateStatusChanged>(change => Show(change.Status), EventDelivery.OnMainThread);
        Show(_updateCheckService.Status);

        // The mod server may have been found before the update check listened; it is asked now then.
        if (_updateCheckService.Status.State == UpdateState.NotChecked && FindApi() is DiscoveredApi api)
            Task.Run(CheckInBackgroundAsync);

        async Task CheckInBackgroundAsync()
        {
            try
            {
                await _updateCheckService.CheckAsync(api);
            }
            catch (Exception exception)
            {
                errorReporter.Report(exception, "Checking for a newer version");
            }
        }
    }

    /// <summary>
    /// Creates the card of a page outside the settings: it shows the same status as <see cref="Card"/>, and a tap on it leads to the update row.
    /// </summary>
    /// <param name="tapCommand">Opens the settings at the update row.</param>
    public StatusCard CreateOverviewCard(ICommand tapCommand)
    {
        _overviewCard = new StatusCard(DisplayableText.Updates.Title, tapCommand);
        Show(_updateCheckService.Status);

        return _overviewCard;
    }

    /// <summary>
    /// Ask the settings page to bring the update row into view, for a tap on the overview card (<see cref="CreateOverviewCard"/>), or on the mod server card's notice
    ///  (<see cref="ModServerNotice"/>) or its version mismatch, just before the settings open.
    /// The page takes the request when it appears (<see cref="TryTakeShowRequest"/>), or at once when it shows already (<see cref="ShowRequested"/>).
    /// </summary>
    public void RequestShow()
    {
        _isShowRequested = true;
        ShowRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Whether the update row was asked to come into view; a request is taken once.
    /// </summary>
    public bool TryTakeShowRequest()
    {
        bool isShowRequested = _isShowRequested;
        _isShowRequested = false;

        return isShowRequested;
    }

    // Also one of another version: the update check's route stays the same in every version.
    private DiscoveredApi? FindApi() =>
        _discovery.AnsweringApi;

    private async Task OpenAsync()
    {
        UpdateStatus status = _updateCheckService.Status;
        // Only a web page: the address comes from the mod server.
        if (status.Release is not null && Uri.TryCreate(status.Release.PageUrl, UriKind.Absolute, out Uri? pageUri) && pageUri.Scheme == Uri.UriSchemeHttps)
        {
            await _launcher.OpenAsync(pageUri);
            return;
        }

        if (FindApi() is DiscoveredApi api)
            await _updateCheckService.CheckAsync(api);
    }

    private void Show(UpdateStatus status)
    {
        string? releaseName = status.Release?.Name;
        bool isNewerVersion = status.State == UpdateState.NewerVersion && releaseName is not null;
        ShipOrCharacterListNote = !status.IsShipOrCharacterListTooNew ? null
            : isNewerVersion ? DisplayableText.Updates.ShipOrCharacterListTooNewWithUpdate
            : DisplayableText.Updates.ShipOrCharacterListTooNewWithoutUpdate;
        switch (status.State)
        {
            case UpdateState.NewerVersion when releaseName is not null:
                // Only an up-to-date mod server can read the newest fetched files, so a warning.
                string state = DisplayableText.Updates.UpdateRecommended(releaseName);
                if (status.IsShipOrCharacterListTooNew)
                    ShowOnCards(state, DisplayableText.Updates.ShipOrCharacterListTooNew, AppColors.StatusWarning, needsAttention: true);
                else
                    ShowOnCards(state, OpenReleaseHint, AppColors.StatusWarning, needsAttention: true, overviewHint: DisplayableText.Updates.OpenSettings);
                break;
            case UpdateState.UpToDate when releaseName is not null:
                ShowChecked(status, DisplayableText.Updates.UpToDate, DescribeUpToDate(status, releaseName), AppColors.StatusInstalled, needsAttention: status.IsModServerOutdated);
                break;
            case UpdateState.Checking:
                ShowOnCards(DisplayableText.Updates.Checking, DisplayableText.Updates.CheckingHint, AppColors.StatusPending, needsAttention: false);
                break;
            case UpdateState.NoRelease:
                ShowChecked(status, DisplayableText.Updates.NoRelease, DisplayableText.Updates.NoReleaseHint, AppColors.StatusNotInstalled, needsAttention: false);
                break;
            case UpdateState.CouldNotCheck:
                ShowChecked(status, DisplayableText.Updates.CouldNotCheck, DisplayableText.Updates.CouldNotCheckHint, AppColors.StatusNotInstalled, needsAttention: false);
                break;
            case UpdateState.NotComparable:
                ShowChecked(status, DisplayableText.Updates.NotComparable, DisplayableText.Updates.NotComparableHint, AppColors.StatusNotInstalled, needsAttention: false);
                break;
            default:
                ShowOnCards(DisplayableText.Updates.NotChecked, DisplayableText.Updates.NotCheckedHint, AppColors.StatusNotInstalled, needsAttention: false);
                break;
        }
    }

    // The overview card's tap does not open the release, so a hint that says it does is replaced there.
    private void ShowOnCards(string state, string hint, Color color, bool needsAttention, string? overviewHint = null)
    {
        Card.Show(state, hint, color, needsAttention);
        _overviewCard?.Show(state, overviewHint ?? hint, color, needsAttention);
    }

    // Without a newer version to recommend, a ship list the mod server can no longer read is what the card says.
    private void ShowChecked(UpdateStatus status, string state, string hint, Color color, bool needsAttention)
    {
        if (status.IsShipOrCharacterListTooNew)
        {
            ShowOnCards(state, DisplayableText.Updates.ShipOrCharacterListTooNew, AppColors.StatusWarning, needsAttention: true);
            return;
        }

        ShowOnCards(state, hint, color, needsAttention);
    }

    // The app and the mod server are of one build, but a mod server of an older build says so all the same.
    private static string DescribeUpToDate(UpdateStatus status, string releaseName) =>
        status.IsModServerOutdated ? DisplayableText.Updates.ModServerOutdated : DisplayableText.Updates.Latest(releaseName);
}
