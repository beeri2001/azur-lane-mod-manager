using AzurLaneModManager.DesktopApp.Storage;
using AzurLaneModManager.DesktopApp.Uploads;
using AzurLaneModManager.DesktopApp.Uploads.Data;

namespace AzurLaneModManager.DesktopApp.Startup;

/// <summary>
/// The previews created from mods' bundles that earlier runs left behind (a review closed with the app, a mod left out) go at the start; those the kept failed
///  uploads use stay.
/// Only files from before this start are looked at, so a review opened meanwhile keeps the previews it creates.
/// </summary>
public sealed class CleanUpCreatedPreviews : IStartupJob
{
    private readonly FailedUploadStore _failedUploadStore;
    private readonly CreatedPreviewStorage _createdPreviewStorage;
    private readonly DateTime _startedAtUtc;

    public string Description => "Deleting the previews created in earlier runs that are no longer needed";

    public CleanUpCreatedPreviews(FailedUploadStore failedUploadStore, CreatedPreviewStorage createdPreviewStorage)
    {
        _failedUploadStore = failedUploadStore;
        _createdPreviewStorage = createdPreviewStorage;

        _startedAtUtc = DateTime.UtcNow;
    }

    public async Task RunAsync()
    {
        IReadOnlyList<FailedUpload> failedUploads = await _failedUploadStore.GetFailedUploadsAsync();

        IEnumerable<string> query =
            from failedUpload in failedUploads
            where failedUpload.ProposedMod.IsPreviewCreated
            select failedUpload.ProposedMod.PreviewImagePath!;

        List<string> keptPaths = query.ToList();
        _createdPreviewStorage.DeleteUnused(keptPaths, _startedAtUtc);
    }
}
