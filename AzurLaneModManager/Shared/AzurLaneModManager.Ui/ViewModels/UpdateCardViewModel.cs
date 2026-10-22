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
/// there is one, and otherwise asks the mod server again.
/// </summary>
public sealed class UpdateCardViewModel : ViewModelBase
{
    private readonly UpdateCheckService _updateCheckService;
    private readonly IApiDiscovery _discovery;
    private readonly ILauncher _launcher;

    public StatusCard Card { get; }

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

        Card = new StatusCard(DisplayableText.Updates.Title, CreateAsyncCommand("Opening the update's page", OpenAsync));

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
        switch (status.State)
        {
            case UpdateState.NewerVersion when releaseName is not null:
                // Whether to update is the user's choice, so not a warning.
                Card.Show(DisplayableText.Updates.NewerVersion(releaseName), OpenReleaseHint, AppColors.StatusAvailable, needsAttention: true);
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
