using AzurLaneModManager.ApiSearch.Connection;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.ApiSearch.Identity;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.Updates;

/// <summary>
/// Asks again, while the app runs, what it asked when it found the mod server: whether it is of the app's own build, and whether there is a newer release.
/// For the moments the user looks at the app again (a page that shows it opens, the app comes to the front): the mod server may have been updated meanwhile, or a release
///  may have come out.
/// A mod server that does not answer is not lost by it: that would be too strict for these moments, as a phone's Wi-Fi may not be back yet.
/// </summary>
public sealed class VersionRecheckService
{
    private readonly ApiSearchState _searchState;
    private readonly ApiBuildRecheck _buildRecheck;
    private readonly UpdateCheckService _updateCheckService;
    private readonly IErrorReporter _errorReporter;
    private bool _isRunning;

    public VersionRecheckService(ApiSearchState searchState, ApiBuildRecheck buildRecheck, UpdateCheckService updateCheckService, IErrorReporter errorReporter)
    {
        _searchState = searchState;
        _buildRecheck = buildRecheck;
        _updateCheckService = updateCheckService;
        _errorReporter = errorReporter;
    }

    /// <summary>
    /// Start <see cref="RecheckAsync"/> in the background.
    /// </summary>
    public void Start() =>
        Task.Run(RecheckOrReportAsync);

    /// <summary>
    /// Ask the mod server again; nothing happens while none answered, or while this already runs.
    /// </summary>
    public async Task RecheckAsync()
    {
        if (!TryEnter())
            return;

        try
        {
            await _buildRecheck.CheckAsync(ApiIdentityChecker.DefaultTimeout);

            if (_searchState.AnsweringApi is DiscoveredApi api)
                await _updateCheckService.RecheckAsync(api);
        }
        finally
        {
            Exit();
        }
    }

    private async Task RecheckOrReportAsync()
    {
        try
        {
            await RecheckAsync();
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, "Asking the mod server for its version and the latest release again");
        }
    }

    private bool TryEnter() =>
        !Interlocked.Exchange(ref _isRunning, true);

    private void Exit() =>
        Volatile.Write(ref _isRunning, false);
}
