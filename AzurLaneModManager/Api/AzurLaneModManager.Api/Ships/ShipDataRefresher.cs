namespace AzurLaneModManager.Api.Ships;

/// <summary>
/// Fetches the ship data when the Api starts, and again every <see cref="ShipDataSettings.RefreshInterval"/> while it runs.
/// </summary>
public sealed class ShipDataRefresher : BackgroundService
{
    private readonly ShipCatalogService _shipCatalogService;
    private readonly ShipDataSettings _settings;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ShipDataRefresher> _logger;

    public ShipDataRefresher(ShipCatalogService shipCatalogService, ShipDataSettings settings, TimeProvider timeProvider, ILogger<ShipDataRefresher> logger)
    {
        _shipCatalogService = shipCatalogService;
        _settings = settings;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (true)
            {
                await RefreshAsync(stoppingToken);
                await Task.Delay(_settings.RefreshInterval, _timeProvider, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The Api stops.
        }
    }

    // A failure (such as the database being unusable) is logged and tried again next time; it must not stop the Api.
    private async Task RefreshAsync(CancellationToken stoppingToken)
    {
        try
        {
            ShipDataRefreshOutcome outcome = await _shipCatalogService.RefreshAsync(stoppingToken);
            _logger.LogInformation("Ship data from {Address}: {Outcome}.", _settings.Address, outcome);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Refreshing the ship data from {Address} failed.", _settings.Address);
        }
    }
}
