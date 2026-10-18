using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.DesktopApp.Data;

public static class DesktopAppDatabaseServiceCollectionExtensions
{
    /// <summary>
    /// Register the desktop app's database, stored in the SQLite file at <paramref name="databasePath"/>, and its stores.
    /// </summary>
    public static IServiceCollection AddDesktopAppDatabase(this IServiceCollection services, string databasePath)
    {
        services.AddDbContextFactory<DesktopAppDbContext>(options => options.UseSqlite($"Data Source={databasePath}"));
        services.AddSingleton<DesktopAppDatabase>();
        services.AddSingleton<FailedUploadStore>();

        return services;
    }
}
