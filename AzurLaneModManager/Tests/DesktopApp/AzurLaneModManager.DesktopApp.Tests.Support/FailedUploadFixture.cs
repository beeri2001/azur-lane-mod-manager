using AzurLaneModManager.DesktopApp.Uploads.Data;
using AzurLaneModManager.Tests.Support.Catalogs;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.DesktopApp.Tests.Support;

/// <summary>
/// A failed uploads' database in its own temporary directory, wired up the way the desktop app does it.
/// Each store it hands out is a new one on the same file, as the app has after a restart.
/// Dispose to clear the connection pools, release the providers and delete the temporary directory.
/// </summary>
public sealed class FailedUploadFixture : IAsyncDisposable
{
    private readonly TemporaryDirectory _directory;
    private readonly List<ServiceProvider> _serviceProviders = [];

    public string DatabasePath { get; }

    public FailedUploadFixture()
    {
        _directory = new TemporaryDirectory();
        DatabasePath = Path.Combine(_directory.Path, "failed-uploads.db");
    }

    /// <summary>
    /// A new store on the database, as the app has after a restart.
    /// </summary>
    public FailedUploadStore CreateStore()
    {
        ServiceCollection services = new ServiceCollection();
        services.AddFailedUploadStore(DatabasePath);
        ServiceProvider serviceProvider = services.BuildServiceProvider();

        _serviceProviders.Add(serviceProvider);
        return serviceProvider.GetRequiredService<FailedUploadStore>();
    }

    public async ValueTask DisposeAsync()
    {
        foreach (ServiceProvider serviceProvider in _serviceProviders)
        {
            CatalogConnectionPool.Clear<FailedUploadDbContext>(serviceProvider);
            await serviceProvider.DisposeAsync();
        }

        _directory.Dispose();
    }
}
