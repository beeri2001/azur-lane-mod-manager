using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.DesktopApp.Uploads.Data;

public static class FailedUploadStoreServiceCollectionExtensions
{
    /// <summary>
    /// Register the failed uploads' store, with its database in the SQLite file at <paramref name="databasePath"/>.
    /// </summary>
    public static IServiceCollection AddFailedUploadStore(this IServiceCollection services, string databasePath)
    {
        // WAL mode (turned on once, see SqliteDatabase) lets a writer and a reader work without blocking each other.
        services.AddDbContextFactory<FailedUploadDbContext>(options => options.UseSqlite($"Data Source={databasePath}"));
        services.AddSingleton<FailedUploadDatabase>();
        services.AddSingleton<FailedUploadStore>();

        return services;
    }
}
