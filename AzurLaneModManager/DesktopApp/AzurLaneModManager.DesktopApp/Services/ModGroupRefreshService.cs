using AzurLaneModManager.ModGroups;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// Reads the mod groups again when the user comes back to the app, as they may have changed a favourite in the Android app meanwhile.
/// </summary>
public sealed class ModGroupRefreshService
{
    // While Windows brings the window to the front the app draws nothing, so a heart that changed in that time would skip most of its fade.
    private static readonly TimeSpan WindowActivationTime = TimeSpan.FromMilliseconds(300);

    private readonly ModGroupService _modGroupService;
    private readonly IErrorReporter _errorReporter;

    public ModGroupRefreshService(ModGroupService modGroupService, IErrorReporter errorReporter)
    {
        _modGroupService = modGroupService;
        _errorReporter = errorReporter;
    }

    /// <summary>
    /// Start reading in the background; nothing happens while the mod server is not connected.
    /// </summary>
    public void Start() =>
        Task.Run(RefreshAsync);

    private async Task RefreshAsync()
    {
        try
        {
            await Task.Delay(WindowActivationTime);
            await _modGroupService.TryRefreshAsync();
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, "Reading the mod groups again");
        }
    }
}
