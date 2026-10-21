using AzurLaneModManager.ApiContract.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The mod server's status, shown both in the sidebar and on the home page. A click searches again when it was not
/// found or was of another version (once the app is updated, it is used), otherwise opens the settings.
/// </summary>
public sealed class ModServerCardViewModel : ViewModelBase
{
    private readonly DesktopApiDiscovery _discovery;
    private readonly SectionNavigator _sectionNavigator;

    public StatusCard Card { get; }

    public ModServerCardViewModel(
        DesktopApiDiscovery discovery,
        SectionNavigator sectionNavigator,
        IEventBus eventBus,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _discovery = discovery;
        _sectionNavigator = sectionNavigator;

        Card = new StatusCard(DisplayableText.Desktop.ModServer, CreateAsyncCommand("Clicking the mod server's status", OpenAsync));

        eventBus.Subscribe<ApiDiscoveryStateChanged>(OnApiDiscoveryStateChanged, EventDelivery.OnMainThread);
        Show(_discovery.State, _discovery.Api);
    }

    private Task OpenAsync() =>
        _discovery.State is ApiDiscoveryState.NotFound or ApiDiscoveryState.OtherVersion
            ? _discovery.SearchAsync()
            : _sectionNavigator.ShowAsync(DesktopSection.Settings);

    private void OnApiDiscoveryStateChanged(ApiDiscoveryStateChanged discoveryChange) =>
        Show(discoveryChange.State, discoveryChange.Api);

    private void Show(ApiDiscoveryState state, DiscoveredApi? api)
    {
        switch (state)
        {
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
                Card.Show(DisplayableText.Desktop.ModServerOtherVersion, DisplayableText.Desktop.ModServerOtherVersionHint, AppColors.StatusProblem, needsAttention: true);
                break;
            default:
                Card.Show(DisplayableText.Desktop.ModServerSearching, DisplayableText.Desktop.ModServerSearchingHint, AppColors.StatusPending, needsAttention: false);
                break;
        }
    }
}
