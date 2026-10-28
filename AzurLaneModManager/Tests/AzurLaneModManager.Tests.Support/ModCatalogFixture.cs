using AzurLaneModManager.Mods.Data;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Tests.Support;

/// <summary>
/// A catalog database in its own temporary directory, wired up the way the apps do it. Dispose to clear its connection
/// pool, release the provider and delete the temporary directory.
/// </summary>
public sealed class ModCatalogFixture : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory;
    private readonly ServiceProvider _serviceProvider;

    public ModCatalogFixture(bool recreateWhenSchemaChanges = false)
    {
        _directory = new TemporaryDirectory();
        DatabasePath = Path.Combine(_directory.Path, "catalog.db");

        ServiceCollection services = new ServiceCollection();
        services.AddModCatalog(DatabasePath, recreateWhenSchemaChanges);
        _serviceProvider = services.BuildServiceProvider();
    }

    public string DatabasePath { get; }

    public ModCatalogDatabase Database => _serviceProvider.GetRequiredService<ModCatalogDatabase>();

    public ModCatalogStore ModCatalogStore => _serviceProvider.GetRequiredService<ModCatalogStore>();

    public ModDraftStore ModDraftStore => _serviceProvider.GetRequiredService<ModDraftStore>();

    public async ValueTask DisposeAsync()
    {
        CatalogConnectionPool.Clear(_serviceProvider);
        await _serviceProvider.DisposeAsync();
        _directory.Dispose();
    }
}
