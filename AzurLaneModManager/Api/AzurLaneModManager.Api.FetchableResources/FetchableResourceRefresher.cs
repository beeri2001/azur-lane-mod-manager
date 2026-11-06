using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AzurLaneModManager.Api.FetchableResources;

/// <summary>
/// Fetches every <see cref="IFetchableResource"/> when the Api starts, and again every
/// <see cref="FetchableResourceSettings.RefreshInterval"/> while it runs, and records which were too new in <see cref="TooNewResourceService"/>.
/// </summary>
public sealed class FetchableResourceRefresher : BackgroundService
{
    private readonly IReadOnlyList<IFetchableResource> _resources;
    private readonly FetchableResourceClient _client;
    private readonly TooNewResourceService _tooNewResourceService;
    private readonly FetchableResourceSettings _settings;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<FetchableResourceRefresher> _logger;

    public FetchableResourceRefresher(IEnumerable<IFetchableResource> resources, FetchableResourceClient client, TooNewResourceService tooNewResourceService, FetchableResourceSettings settings, TimeProvider timeProvider, ILogger<FetchableResourceRefresher> logger)
    {
        _client = client;
        _tooNewResourceService = tooNewResourceService;
        _settings = settings;
        _timeProvider = timeProvider;
        _logger = logger;

        _resources = resources.ToList();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (true)
            {
                foreach (IFetchableResource resource in _resources)
                    await FetchAsync(resource, stoppingToken);

                await Task.Delay(_settings.RefreshInterval, _timeProvider, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The Api stops.
        }
    }

    // A failure (such as a resource's database being unusable) is logged and tried again next time; it must neither stop the Api nor keep the other resources from
    //  being fetched.
    private async Task FetchAsync(IFetchableResource resource, CancellationToken stoppingToken)
    {
        try
        {
            FetchableResourceOutcome outcome = await _client.FetchAsync(resource, stoppingToken);
            _tooNewResourceService.Record(resource.FileName, outcome);
            _logger.LogInformation("Fetchable resource {FileName}: {Outcome}.", resource.FileName, outcome);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Fetching the resource {FileName} failed.", resource.FileName);
        }
    }
}
