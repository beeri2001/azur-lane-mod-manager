using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DesktopApp.Storage;
using AzurLaneModManager.DesktopApp.ViewModels.Maintenance;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;
using AzurLaneModManager.Updates;

namespace AzurLaneModManager.DesktopApp.ViewModels.Home;

/// <summary>
/// The mod server's status, shown both in the sidebar and on the home page, with a disk that is almost full (<see cref="ModServerStorage"/>) and what the update
///  check found (<see cref="UpdateCardViewModel.ModServerNotice"/>).
/// A click searches again when it was not found or was of another version (once the app is updated, it is used), opens the library's maintenance when the disk is
///  almost full, and otherwise opens the settings.
/// </summary>
public sealed class ModServerCardViewModel : ViewModelBase
{
    private readonly DesktopApiDiscovery _discovery;
    private readonly SectionNavigator _sectionNavigator;
    private readonly UpdateCardViewModel _updateCard;
    private readonly ModServerStorage _storage;
    private readonly INavigationService _navigationService;

    // A check of the found mod server that takes a while (ApiConnectionCheckChanged): shown instead of "Connected" until it ends.
    private bool _isChecking;
    // The address of the mod server that restarts (ApiRestartChanged): shown instead of what the search says until the search after the restart ends.
    private Uri? _restartingBaseUri;

    public StatusCard Card { get; }

    public ModServerCardViewModel(
        DesktopApiDiscovery discovery,
        SectionNavigator sectionNavigator,
        UpdateCardViewModel updateCard,
        ModServerStorage storage,
        INavigationService navigationService,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _discovery = discovery;
        _sectionNavigator = sectionNavigator;
        _updateCard = updateCard;
        _storage = storage;
        _navigationService = navigationService;

        Card = new StatusCard(DisplayableText.Desktop.ModServer, CreateAsyncCommand(DisplayableText.Actions.Home.ClickModServerStatus, OpenAsync));

        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<UpdateStatusChanged>(_ => Show(_discovery.State, _discovery.Api), EventDelivery.OnMainThread);
        eventBus.Subscribe<ApiConnectionCheckChanged>(OnApiConnectionCheckChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<ModServerStorageChanged>(_ => Show(_discovery.State, _discovery.Api), EventDelivery.OnMainThread);
        eventBus.Subscribe<ApiRestartChanged>(OnApiRestartChanged, EventDelivery.OnMainThread);
        Show(_discovery.State, _discovery.Api);
    }

    // The card's hint says what a click opens: maintenance for a disk that is almost full, the settings scrolled to the update row for a notice of the update check or a
    //  mod server of another version.
    private async Task OpenAsync()
    {
        if (_discovery.State == ApiDiscoveryState.NotFound)
        {
            await _discovery.SearchAsync();
            return;
        }

        if (_discovery.State == ApiDiscoveryState.Found && _storage.IsDiskAlmostFull)
        {
            await _sectionNavigator.ShowFirstPageAsync(DesktopSection.Settings);
            await _navigationService.PushAsync<LibraryMaintenanceViewModel>();
            return;
        }

        bool hasNotice = _discovery.State == ApiDiscoveryState.Found && _updateCard.ModServerNotice is not null;
        if (hasNotice || _discovery.State == ApiDiscoveryState.OtherVersion)
            _updateCard.RequestShow();

        await _sectionNavigator.ShowAsync(DesktopSection.Settings);
    }

    private void OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange) =>
        Show(discoveryChange.State, discoveryChange.Api);

    private void OnApiConnectionCheckChanged(ApiConnectionCheckChanged checkChange)
    {
        _isChecking = checkChange.IsChecking;
        Show(_discovery.State, _discovery.Api);
    }

    private void OnApiRestartChanged(ApiRestartChanged restartChange)
    {
        _restartingBaseUri = restartChange.RestartingBaseUri;
        Show(_discovery.State, _discovery.Api);
    }

    private void Show(ApiDiscoveryState state, DiscoveredApi? api)
    {
        if (_restartingBaseUri is Uri restartingBaseUri)
        {
            Card.Show(DisplayableText.Desktop.ModServerRestarting, restartingBaseUri.Authority, AppColors.StatusPending, needsAttention: false);
            return;
        }

        switch (state)
        {
            case ApiDiscoveryState.Found when api is not null && _isChecking:
                Card.Show(DisplayableText.Desktop.ModServerChecking, api.BaseUri.Authority, AppColors.StatusPending, needsAttention: false);
                break;
            // Maintenance shows the library's size and the disk's space.
            case ApiDiscoveryState.Found when api is not null && _storage.IsDiskAlmostFull && _storage.Storage?.DiskSpace.FreeBytes is long freeBytes:
                Card.Show(DisplayableText.Desktop.ModServerConnected, DisplayableText.Desktop.ModServerDiskAlmostFull(freeBytes), AppColors.StatusWarning, needsAttention: true);
                break;
            // The settings say which version, or what the ship list means.
            case ApiDiscoveryState.Found when api is not null && _updateCard.ModServerNotice is string notice:
                Card.Show(DisplayableText.Desktop.ModServerConnected, notice, AppColors.StatusWarning, needsAttention: true);
                break;
            case ApiDiscoveryState.Found when api is not null:
                Card.Show(DisplayableText.Desktop.ModServerConnected, api.BaseUri.Authority, AppColors.StatusInstalled, needsAttention: false);
                break;
            case ApiDiscoveryState.Starting:
                Card.Show(DisplayableText.Desktop.ModServerStarting, DisplayableText.Desktop.ModServerStartingHint, AppColors.StatusPending, needsAttention: false);
                break;
            case ApiDiscoveryState.NotFound:
                Card.Show(DisplayableText.Desktop.ModServerNotFound, DisplayableText.Desktop.ModServerNotFoundHint, AppColors.StatusWarning, needsAttention: true);
                break;
            case ApiDiscoveryState.OtherVersion:
                Card.Show(DisplayableText.Desktop.ModServerVersionMismatch, DisplayableText.Desktop.ModServerVersionMismatchHint, AppColors.StatusProblem, needsAttention: true);
                break;
            default:
                Card.Show(DisplayableText.Desktop.ModServerSearching, DisplayableText.Desktop.ModServerSearchingHint, AppColors.StatusPending, needsAttention: false);
                break;
        }
    }
}
