using AzurLaneModManager.DesktopApp.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

/// <summary>
/// A test's own database of failed uploads, in its temporary directory. Disposing it closes the pooled connections to that
/// database only (never every pool: the other tests run at the same time), so the directory can be deleted after it.
/// </summary>
internal sealed class KeptFailedUploads : IDisposable
{
    private readonly string _databasePath;
    private readonly List<ServiceProvider> _services = [];

    public KeptFailedUploads(string directoryPath)
    {
        _databasePath = Path.Combine(directoryPath, "desktop-app.db");
    }

    /// <summary>
    /// A new store on the database, as the app has after a restart.
    /// </summary>
    public FailedUploadStore CreateStore()
    {
        ServiceProvider services = new ServiceCollection()
            .AddDesktopAppDatabase(_databasePath)
            .BuildServiceProvider();

        _services.Add(services);
        return services.GetRequiredService<FailedUploadStore>();
    }

    public void Dispose()
    {
        foreach (ServiceProvider services in _services)
        {
            // The pool belongs to the exact connection string, so it is taken from the app's own setup.
            IDbContextFactory<DesktopAppDbContext> factory = services.GetRequiredService<IDbContextFactory<DesktopAppDbContext>>();
            using (DesktopAppDbContext database = factory.CreateDbContext())
                SqliteConnection.ClearPool((SqliteConnection)database.Database.GetDbConnection());

            services.Dispose();
        }
    }
}
