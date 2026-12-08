using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Runs the check of the installed mods (<see cref="ModInstaller.VerifyInstalledAsync"/>) with the app, not with the library page: when the app starts and each time it
///  comes back from another app, as the game's files change outside the app only while the user is elsewhere (a file manager, the game).
/// While the game's files cannot be reached, the installed mods' state is not known (<see cref="InstallStateUnknownChanged"/>); the check runs again once Shizuku is
///  ready.
/// </summary>
public sealed class InstalledModsCheckService
{
    private readonly ModInstaller _modInstaller;
    private readonly ShizukuService _shizukuService;
    private readonly IEventBus _eventBus;
    private readonly IErrorReporter _errorReporter;
    private volatile bool _isInstallStateUnknown;

    /// <summary>
    /// The last check could not reach the game's files, or Shizuku is not ready: the installed mods' state is not known until a check succeeds.
    /// </summary>
    public bool IsInstallStateUnknown => _isInstallStateUnknown;

    public InstalledModsCheckService(ModInstaller modInstaller, ShizukuService shizukuService, IEventBus eventBus, IErrorReporter errorReporter)
    {
        _modInstaller = modInstaller;
        _shizukuService = shizukuService;
        _eventBus = eventBus;
        _errorReporter = errorReporter;

        // The service lives as long as the app, so the subscription is never removed.
        _shizukuService.StateChanged += OnShizukuStateChanged;
    }

    /// <summary>
    /// Start the check in the background; a check that runs already is not started again (see <see cref="ModInstaller.VerifyInstalledAsync"/>).
    /// </summary>
    public void Start() =>
        Task.Run(CheckAsync);

    private async Task CheckAsync()
    {
        try
        {
            InstalledModsCheckResult result = await _modInstaller.VerifyInstalledAsync();

            SetInstallStateUnknown(result == InstalledModsCheckResult.GameFilesUnreachable);
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, "Checking the installed mods");
        }
    }

    // Without Shizuku the game's files cannot be reached, so the state is not known at once, without a check.
    private void OnShizukuStateChanged(object? sender, EventArgs eventArgs)
    {
        if (_shizukuService.State != ShizukuState.Ready)
            SetInstallStateUnknown(true);
        else if (_isInstallStateUnknown)
            Start();
    }

    private void SetInstallStateUnknown(bool isInstallStateUnknown)
    {
        if (_isInstallStateUnknown == isInstallStateUnknown)
            return;

        _isInstallStateUnknown = isInstallStateUnknown;
        _eventBus.Publish(new InstallStateUnknownChanged(isInstallStateUnknown));
    }
}
