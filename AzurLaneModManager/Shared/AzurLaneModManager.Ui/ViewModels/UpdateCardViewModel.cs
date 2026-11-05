using System.Windows.Input;
using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Updates;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// Whether a newer version of the suite is available (<see cref="UpdateCheckService"/>), as a status card: the desktop
/// app shows it on its home page and in its settings, the phone in its settings. A tap opens the release's page when
/// there is one, and otherwise asks the mod server again. The settings also skip a newer version.
/// </summary>
public sealed class UpdateCardViewModel : ViewModelBase
{
    private readonly UpdateCheckService _updateCheckService;
    private readonly IApiDiscovery _discovery;
    private readonly ILauncher _launcher;
    private bool _isShowRequested;
    private bool _canSkipVersion;
    private bool _isVersionSkipped;
    private string _skipVersionDetail = string.Empty;

    public StatusCard Card { get; }

    /// <summary>
    /// Whether a newer version was found, which the user can skip (<see cref="ToggleSkipVersionCommand"/>).
    /// </summary>
    public bool CanSkipVersion
    {
        get => _canSkipVersion;
        private set => SetProperty(ref _canSkipVersion, value);
    }

    public bool IsVersionSkipped
    {
        get => _isVersionSkipped;
        private set => SetProperty(ref _isVersionSkipped, value);
    }

    public string SkipVersionDetail
    {
        get => _skipVersionDetail;
        private set => SetProperty(ref _skipVersionDetail, value);
    }

    public ICommand ToggleSkipVersionCommand { get; }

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
        ToggleSkipVersionCommand = CreateCommand(DisplayableText.Actions.Updates.SkipVersion, ToggleSkipVersion);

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
    /// Ask the settings page to bring the update row into view, for a tap on the mod server card's "Newer version
    /// available" just before the settings open: the page takes the request when it appears (<see cref="TryTakeShowRequest"/>),
    /// or at once when it shows already (<see cref="ShowRequested"/>).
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

    private void ToggleSkipVersion() =>
        _updateCheckService.SetVersionSkipped(!IsVersionSkipped);

    private DiscoveredApi? FindApi() =>
        _discovery.State == ApiDiscoveryState.Found ? _discovery.Api : null;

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
        CanSkipVersion = releaseName is not null && status.State is UpdateState.NewerVersion or UpdateState.SkippedVersion;
        IsVersionSkipped = status.State == UpdateState.SkippedVersion;
        SkipVersionDetail = releaseName is null ? string.Empty : DisplayableText.Updates.SkipVersionHint(releaseName);
        switch (status.State)
        {
            case UpdateState.NewerVersion when releaseName is not null:
                // Whether to update is the user's choice, so not a warning.
                Card.Show(DisplayableText.Updates.NewerVersion(releaseName), OpenReleaseHint, AppColors.StatusAvailable, needsAttention: true);
                break;
            case UpdateState.SkippedVersion when releaseName is not null:
                Card.Show(DisplayableText.Updates.Skipped(releaseName), OpenReleaseHint, AppColors.StatusNotInstalled, needsAttention: false);
                break;
            case UpdateState.UpToDate when releaseName is not null:
                Card.Show(DisplayableText.Updates.UpToDate, DescribeUpToDate(status, releaseName), AppColors.StatusInstalled, needsAttention: status.IsModServerOutdated);
                break;
            case UpdateState.Checking:
                Card.Show(DisplayableText.Updates.Checking, DisplayableText.Updates.CheckingHint, AppColors.StatusPending, needsAttention: false);
                break;
            case UpdateState.NoRelease:
                Card.Show(DisplayableText.Updates.NoRelease, DisplayableText.Updates.NoReleaseHint, AppColors.StatusNotInstalled, needsAttention: false);
                break;
            case UpdateState.CouldNotCheck:
                Card.Show(DisplayableText.Updates.CouldNotCheck, DisplayableText.Updates.CouldNotCheckHint, AppColors.StatusNotInstalled, needsAttention: false);
                break;
            case UpdateState.NotComparable:
                Card.Show(DisplayableText.Updates.NotComparable, DisplayableText.Updates.NotComparableHint, AppColors.StatusNotInstalled, needsAttention: false);
                break;
            default:
                Card.Show(DisplayableText.Updates.NotChecked, DisplayableText.Updates.NotCheckedHint, AppColors.StatusNotInstalled, needsAttention: false);
                break;
        }
    }

    // The app and the mod server are of one build, but a mod server of an older build says so all the same.
    private static string DescribeUpToDate(UpdateStatus status, string releaseName) =>
        status.IsModServerOutdated ? DisplayableText.Updates.ModServerOutdated : DisplayableText.Updates.Latest(releaseName);
}
