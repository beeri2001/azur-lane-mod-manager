using AzurLaneModManager.Ships.Data;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Tests.Support.Catalogs;

/// <summary>
/// A ship catalog database in its own temporary directory, wired up the way the Api and the phone do it.
/// Dispose to clear its connection pool, release the provider and delete the temporary directory.
/// </summary>
public sealed class ShipCatalogFixture : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory;
    private readonly ServiceProvider _serviceProvider;

    public ShipCatalogFixture()
    {
        _directory = new TemporaryDirectory();
        DatabasePath = Path.Combine(_directory.Path, "ships.db");

        ServiceCollection services = new ServiceCollection();
        services.AddShipCatalog(DatabasePath);
        _serviceProvider = services.BuildServiceProvider();
    }

    public string DatabasePath { get; }

    public ShipCatalogStore ShipCatalogStore => _serviceProvider.GetRequiredService<ShipCatalogStore>();

    public async ValueTask DisposeAsync()
    {
        CatalogConnectionPool.Clear<ShipCatalogDbContext>(_serviceProvider);
        await _serviceProvider.DisposeAsync();
        _directory.Dispose();
    }
}
