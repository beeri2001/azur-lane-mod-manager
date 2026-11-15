using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Discovery;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;
using AzurLaneModManager.Updates;

namespace AzurLaneModManager.DesktopApp.ViewModels.Home;

/// <summary>
/// The mod server's status, shown both in the sidebar and on the home page, with what the update check found (<see cref="UpdateCardViewModel.ModServerNotice"/>).
/// A click searches again when it was not found or was of another version (once the app is updated, it is used), otherwise opens the settings.
/// </summary>
public sealed class ModServerCardViewModel : ViewModelBase
{
    private readonly DesktopApiDiscovery _discovery;
    private readonly SectionNavigator _sectionNavigator;
    private readonly UpdateCardViewModel _updateCard;

    // A check of the found mod server that takes a while (ApiConnectionCheckChanged): shown instead of "Connected" until it ends.
    private bool _isChecking;

    public StatusCard Card { get; }

    public ModServerCardViewModel(
        DesktopApiDiscovery discovery,
        SectionNavigator sectionNavigator,
        UpdateCardViewModel updateCard,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _discovery = discovery;
        _sectionNavigator = sectionNavigator;
        _updateCard = updateCard;

        Card = new StatusCard(DisplayableText.Desktop.ModServer, CreateAsyncCommand(DisplayableText.Actions.Home.ClickModServerStatus, OpenAsync));

        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
        eventBus.Subscribe<UpdateStatusChanged>(_ => Show(_discovery.State, _discovery.Api), EventDelivery.OnMainThread);
        eventBus.Subscribe<ApiConnectionCheckChanged>(OnApiConnectionCheckChanged, EventDelivery.OnMainThread);
        Show(_discovery.State, _discovery.Api);
    }

    // With a notice of the update check, the settings open scrolled to the update row.
    private Task OpenAsync()
    {
        if (_discovery.State is ApiDiscoveryState.NotFound or ApiDiscoveryState.OtherVersion)
            return _discovery.SearchAsync();

        if (_discovery.State == ApiDiscoveryState.Found && _updateCard.ModServerNotice is not null)
            _updateCard.RequestShow();

        return _sectionNavigator.ShowAsync(DesktopSection.Settings);
    }

    private void OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange) =>
        Show(discoveryChange.State, discoveryChange.Api);

    private void OnApiConnectionCheckChanged(ApiConnectionCheckChanged checkChange)
    {
        _isChecking = checkChange.IsChecking;
        Show(_discovery.State, _discovery.Api);
    }

    private void Show(ApiDiscoveryState state, DiscoveredApi? api)
    {
        switch (state)
        {
            case ApiDiscoveryState.Found when api is not null && _isChecking:
                Card.Show(DisplayableText.Desktop.ModServerChecking, api.BaseUri.Authority, AppColors.StatusPending, needsAttention: false);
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
