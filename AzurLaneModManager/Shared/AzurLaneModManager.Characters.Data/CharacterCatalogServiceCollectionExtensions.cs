using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Characters.Data;

public static class CharacterCatalogServiceCollectionExtensions
{
    /// <summary>
    /// Register the character catalog, stored in the SQLite file at <paramref name="databasePath"/>.
    /// </summary>
    public static IServiceCollection AddCharacterCatalog(this IServiceCollection services, string databasePath)
    {
        services.AddDbContextFactory<CharacterCatalogDbContext>(ConfigureDatabase);
        services.AddSingleton<CharacterCatalogDatabase>();
        services.AddSingleton<CharacterCatalogStore>();

        return services;

        void ConfigureDatabase(DbContextOptionsBuilder options) =>
            options.UseSqlite($"Data Source={databasePath}");
    }
}
