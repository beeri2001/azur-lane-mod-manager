using AzurLaneModManager.Data;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Tests.Support;

/// <summary>
/// A catalog database in its own temporary directory, wired up the way the apps do it. Dispose to release the
/// provider, clear the SQLite pools and delete the temporary directory.
/// </summary>
internal sealed class ModCatalogFixture : IAsyncDisposable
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

    public ModCatalogStore ModCatalogStore => _serviceProvider.GetRequiredService<ModCatalogStore>();

    public ModDraftStore ModDraftStore => _serviceProvider.GetRequiredService<ModDraftStore>();

    public async ValueTask DisposeAsync()
    {
        await _serviceProvider.DisposeAsync();
        SqliteConnection.ClearAllPools();
        _directory.Dispose();
    }
}
