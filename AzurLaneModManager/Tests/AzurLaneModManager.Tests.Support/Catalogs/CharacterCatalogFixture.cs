using AzurLaneModManager.Characters.Data;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Tests.Support.Catalogs;

/// <summary>
/// A character catalog database in its own temporary directory, wired up the way the Api and the phone do it.
/// Dispose to clear its connection pool, release the provider and delete the temporary directory.
/// </summary>
public sealed class CharacterCatalogFixture : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory;
    private readonly ServiceProvider _serviceProvider;

    public CharacterCatalogFixture()
    {
        _directory = new TemporaryDirectory();
        DatabasePath = Path.Combine(_directory.Path, "characters.db");

        ServiceCollection services = new ServiceCollection();
        services.AddCharacterCatalog(DatabasePath);
        _serviceProvider = services.BuildServiceProvider();
    }

    public string DatabasePath { get; }

    public CharacterCatalogStore CharacterCatalogStore => _serviceProvider.GetRequiredService<CharacterCatalogStore>();

    public async ValueTask DisposeAsync()
    {
        CatalogConnectionPool.Clear<CharacterCatalogDbContext>(_serviceProvider);
        await _serviceProvider.DisposeAsync();
        _directory.Dispose();
    }
}
