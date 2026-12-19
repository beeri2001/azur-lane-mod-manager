using AzurLaneModManager.Api.Endpoints.Drafts;
using AzurLaneModManager.Api.Endpoints.Edits;
using AzurLaneModManager.Api.Endpoints.GameFileImport;
using AzurLaneModManager.Api.Endpoints.LibraryStorage;
using AzurLaneModManager.Api.Endpoints.ModGroups;
using AzurLaneModManager.Api.Endpoints.Mods;
using AzurLaneModManager.Api.Endpoints.StaleDirectories;

namespace AzurLaneModManager.Api.Endpoints;

/// <summary>
/// The catalog's endpoints: the read side used by the phone and the desktop app, the draft (upload), edit, duplicate and delete side used by the desktop app, the
///  mod groups, the stale-directory cleanup, the library's storage, and the pending import of the game files the phone sent.
/// Each endpoint is a class of its own; this is the one place that lists them and maps them, by hand for now.
/// </summary>
public static class ModEndpoints
{
    public static void MapModEndpoints(this WebApplication app)
    {
        ApiEndpoint[] endpoints =
        [
            new GetModsEndpoint(),
            new GetModEndpoint(),
            new GetModDirectoryEndpoint(),
            new GetModFileEndpoint(),
            new GetModUnusedFileEndpoint(),
            new GetModPreviewEndpoint(),
            new GetModCardImageEndpoint(),
            new GetModDraftsEndpoint(),
            new StartModDraftEndpoint(),
            new UpdateModDraftEndpoint(),
            new UploadModDraftFileEndpoint(),
            new UploadModDraftUnusedFileEndpoint(),
            new UploadModDraftPreviewEndpoint(),
            new UploadModDraftCardImageEndpoint(),
            new CommitModDraftEndpoint(),
            new CancelModDraftEndpoint(),
            new StartModEditEndpoint(),
            new UploadModEditFileEndpoint(),
            new UploadModEditUnusedFileEndpoint(),
            new UploadModEditPreviewEndpoint(),
            new UploadModEditCardImageEndpoint(),
            new CommitModEditEndpoint(),
            new CancelModEditEndpoint(),
            new DuplicateModEndpoint(),
            new DeleteModEndpoint(),
            new GetModGroupsEndpoint(),
            new AddModsToGroupEndpoint(),
            new RemoveModFromGroupEndpoint(),
            new GetStaleDirectoriesEndpoint(),
            new DeleteStaleDirectoriesEndpoint(),
            new GetLibraryStorageEndpoint(),
            new GetDiskSpaceEndpoint(),
            new UploadGameFileImportFileEndpoint(),
            new GetGameFileImportEndpoint(),
            new GetGameFileImportFileEndpoint(),
            new DeleteGameFileImportFilesEndpoint()
        ];

        foreach (ApiEndpoint endpoint in endpoints)
            endpoint.Map(app);
    }
}
