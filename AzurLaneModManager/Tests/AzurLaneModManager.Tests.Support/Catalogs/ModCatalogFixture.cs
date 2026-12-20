using AzurLaneModManager.Mods.Data;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Tests.Support.Catalogs;

/// <summary>
/// A catalog database in its own temporary directory, wired up the way the apps do it.
/// Dispose to clear its connection pool, release the provider and delete the temporary directory.
/// </summary>
public sealed class ModCatalogFixture : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory;
    private readonly ServiceProvider _serviceProvider;

    public ModCatalogFixture()
    {
        _directory = new TemporaryDirectory();
        DatabasePath = Path.Combine(_directory.Path, "catalog.db");

        ServiceCollection services = new ServiceCollection();
        services.AddModCatalog(DatabasePath);
        _serviceProvider = services.BuildServiceProvider();
        ModCatalogStore = new ModCatalogStoreSpy(Database);
    }

    public string DatabasePath { get; }

    public ModCatalogDatabase Database => _serviceProvider.GetRequiredService<ModCatalogDatabase>();

    /// <summary>
    /// A store on this fixture's database with the tests' own lookups; the store the provider gives the other services works on the same database.
    /// </summary>
    public ModCatalogStoreSpy ModCatalogStore { get; }

    public ModDraftStore ModDraftStore => _serviceProvider.GetRequiredService<ModDraftStore>();

    public SentGameFileStore SentGameFileStore => _serviceProvider.GetRequiredService<SentGameFileStore>();

    public ModGroupStore ModGroupStore => _serviceProvider.GetRequiredService<ModGroupStore>();

    public async ValueTask DisposeAsync()
    {
        CatalogConnectionPool.Clear(_serviceProvider);
        await _serviceProvider.DisposeAsync();
        _directory.Dispose();
    }
}
