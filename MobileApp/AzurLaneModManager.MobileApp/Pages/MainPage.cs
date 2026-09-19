using AzurLaneModManager.MobileApp.ShizukuAccess;

namespace AzurLaneModManager.MobileApp.Pages;

public class MainPage : ContentPage
{
    private readonly ShizukuService _shizukuService;
    private readonly Label _statusLabel;
    private readonly Label _detailLabel;
    private readonly Button _actionButton;

    public MainPage(ShizukuService shizukuService)
    {
        _shizukuService = shizukuService;

        _statusLabel = new Label
        {
            FontAttributes = FontAttributes.Bold,
            FontSize = 20,
            HorizontalTextAlignment = TextAlignment.Center
        };
        _detailLabel = new Label { HorizontalTextAlignment = TextAlignment.Center };
        _actionButton = new Button();
        _actionButton.Clicked += OnActionButtonClicked;

        Title = "AzurLaneModManager.MobileApp";
        Content = new VerticalStackLayout
        {
            Padding = 24,
            Spacing = 16,
            Children =
            {
                new Label
                {
                    HorizontalOptions = LayoutOptions.Center,
                    Text = "Azur Lane Mod Manager Mobile App",
                    VerticalOptions = LayoutOptions.Center
                },
                _statusLabel,
                _detailLabel,
                _actionButton
            }
        };

        ShowState(_shizukuService.State);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _shizukuService.StateChanged += OnShizukuStateChanged;
        ShowState(_shizukuService.State);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _shizukuService.StateChanged -= OnShizukuStateChanged;
    }

    private void OnShizukuStateChanged(object? sender, EventArgs eventArgs)
    {
        ShowState(_shizukuService.State);
    }

    private void ShowState(ShizukuState state)
    {
        MainThreadGuard.ThrowIfNotOnMainThread();

        (string status, string detail, string? actionText) = state switch
        {
            ShizukuState.NotInstalled => (
                "Shizuku is not installed",
                "This app needs Shizuku to read the game's files.",
                "Get Shizuku"),
            ShizukuState.NotRunning => (
                "Shizuku is not running",
                "Open Shizuku and tap Start, then come back here.",
                "Open Shizuku"),
            ShizukuState.PermissionRequired => (
                "Permission needed",
                "Allow this app in Shizuku so it can read the game's files.",
                "Grant permission"),
            ShizukuState.PermissionDenied => (
                "Permission denied",
                "Allow this app in Shizuku's list of authorized apps, then come back here.",
                "Open Shizuku"),
            ShizukuState.Ready => (
                "Shizuku is ready",
                "This app can access the game's files.",
                null),
            _ => (state.ToString(), string.Empty, null)
        };

        _statusLabel.Text = status;
        _detailLabel.Text = detail;
        _actionButton.Text = actionText;
        _actionButton.IsVisible = actionText is not null;
    }

    private async void OnActionButtonClicked(object? sender, EventArgs eventArgs)
    {
        try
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
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"[MainPage] Shizuku action failed: {exception}");
        }
    }
}
