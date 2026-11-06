using AzurLaneModManager.DesktopApp.Uploads.Data;

namespace AzurLaneModManager.DesktopApp.Startup;

/// <summary>
/// The app's own database is prepared while the window shows, so the first page that reads it (the import's) does not wait for EF Core to start
///  (<see cref="FailedUploadStore.PrepareAsync"/>).
/// A database that cannot be opened is reported again by the page that reads it.
/// </summary>
public sealed class FailedUploadDatabasePreparation : IStartupWork
{
    private readonly FailedUploadStore _failedUploadStore;

    public string Description => "Preparing the failed uploads' database";

    public FailedUploadDatabasePreparation(FailedUploadStore failedUploadStore)
    {
        _failedUploadStore = failedUploadStore;
    }

    public Task RunAsync() =>
        _failedUploadStore.PrepareAsync();
}
