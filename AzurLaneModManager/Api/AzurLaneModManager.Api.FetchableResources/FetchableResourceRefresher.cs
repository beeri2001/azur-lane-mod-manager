using Microsoft.Extensions.Hosting;

namespace AzurLaneModManager.Api.FetchableResources;

/// <summary>
/// Fetches every <see cref="IFetchableResource"/> through <see cref="FetchableResourceFetchService"/> when the Api starts, and again every
///  <see cref="FetchableResourceSettings.RefreshInterval"/> while it runs.
/// </summary>
public sealed class FetchableResourceRefresher : BackgroundService
{
    private readonly FetchableResourceFetchService _fetchService;
    private readonly FetchableResourceSettings _settings;
    private readonly TimeProvider _timeProvider;

    public FetchableResourceRefresher(FetchableResourceFetchService fetchService, FetchableResourceSettings settings, TimeProvider timeProvider)
    {
        _fetchService = fetchService;
        _settings = settings;
        _timeProvider = timeProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (true)
            {
                await _fetchService.FetchAllAsync(stoppingToken);
                await Task.Delay(_settings.RefreshInterval, _timeProvider, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The Api stops.
        }
    }
}
