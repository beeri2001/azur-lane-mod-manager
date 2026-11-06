using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.MobileApp.Theme;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The single place for everything Shizuku: shows where the connection stands and offers the action for it.
/// The form closes by itself when Shizuku becomes ready, and can always be dismissed.
/// </summary>
public sealed class ShizukuViewModel : ViewModelBase
{
    private readonly ShizukuService _shizukuService;
    private readonly INavigationService _navigationService;
    private string _statusText = string.Empty;
    private Color _statusColor = AppColors.StatusNotInstalled;
    private string _detailText = string.Empty;
    private string? _actionText;

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    /// <summary>
    /// The colour of the state's chip.
    /// </summary>
    public Color StatusColor
    {
        get => _statusColor;
        private set => SetProperty(ref _statusColor, value);
    }

    public string DetailText
    {
        get => _detailText;
        private set => SetProperty(ref _detailText, value);
    }

    /// <summary>
    /// What the action button says, or null when there is nothing to do (the button is hidden then).
    /// </summary>
    public string? ActionText
    {
        get => _actionText;
        private set
        {
            if (SetProperty(ref _actionText, value))
                OnPropertyChanged(nameof(HasAction));
        }
    }

    public bool HasAction => _actionText is not null;

    /// <summary>
    /// The action for the current state: ask for permission, or open Shizuku.
    /// </summary>
    public ICommand ActionCommand { get; }

    /// <summary>
    /// Dismiss the form.
    /// </summary>
    public ICommand CloseCommand { get; }

    public ShizukuViewModel(ShizukuService shizukuService, INavigationService navigationService, IErrorReporter errorReporter, ICommandFailureHandler commandFailureHandler) : base(errorReporter, commandFailureHandler)
    {
        _shizukuService = shizukuService;
        _navigationService = navigationService;

        ActionCommand = CreateAsyncCommand(DisplayableText.Actions.Shizuku.DoAction, DoActionAsync);
        CloseCommand = CreateAsyncCommand(DisplayableText.Actions.Shizuku.Close, CloseAsync);

        ShowState(_shizukuService.State);
        _shizukuService.StateChanged += OnShizukuStateChanged;
    }

    private void OnShizukuStateChanged(object? sender, EventArgs eventArgs)
    {
        ShowState(_shizukuService.State);

        if (_shizukuService.State == ShizukuState.Ready)
            CloseCommand.Execute(null);
    }

    private void ShowState(ShizukuState state)
    {
        (string status, string detail, string? actionText) = state switch
        {
            ShizukuState.NotInstalled => (
                DisplayableText.Shizuku.NotInstalledStatus,
                DisplayableText.Shizuku.NotInstalledDetail,
                DisplayableText.Shizuku.GetShizuku),
            ShizukuState.NotRunning => (
                DisplayableText.Shizuku.NotRunningStatus,
                DisplayableText.Shizuku.NotRunningDetail,
                DisplayableText.Shizuku.OpenShizuku),
            ShizukuState.PermissionRequired => (
                DisplayableText.Shizuku.PermissionRequiredStatus,
                DisplayableText.Shizuku.PermissionRequiredDetail,
                DisplayableText.Shizuku.GrantPermission),
            ShizukuState.PermissionDenied => (
                DisplayableText.Shizuku.PermissionDeniedStatus,
                DisplayableText.Shizuku.PermissionDeniedDetail,
                DisplayableText.Shizuku.OpenShizuku),
            ShizukuState.Ready => (
                DisplayableText.Shizuku.ReadyStatus,
                DisplayableText.Shizuku.ReadyDetail,
                null),
            _ => (state.ToString(), string.Empty, null)
        };

        StatusText = status;
        StatusColor = state.ToColor();
        DetailText = detail;
        ActionText = actionText;
    }

    private async Task DoActionAsync()
    {
        switch (_shizukuService.State)
        {
            case ShizukuState.PermissionRequired:
                await _shizukuService.RequestPermissionAsync();
                break;
            case ShizukuState.Ready:
                break;
            default:
                _shizukuService.OpenShizuku();
                break;
        }
    }

    private Task CloseAsync() =>
        _navigationService.CloseModalAsync<ShizukuViewModel>();
}
