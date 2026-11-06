using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.ApiContract.Requests.StaleDirectories;
using AzurLaneModManager.ApiContract.StaleDirectories;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.Api.Endpoints.StaleDirectories;

/// <summary>
/// Deletes the stale directories in the mod library.
/// The caller does not say what to delete: this decides itself, and deletes exactly what <see cref="GetStaleDirectoriesEndpoint"/> lists, so calling it can only
///  ever do what it is meant to.
/// A directory that cannot be deleted (a file in use) is reported and does not stop the others.
/// </summary>
public sealed class DeleteStaleDirectoriesEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapDelete(DeleteStaleDirectoriesRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(
        ModCatalogStore modCatalogStore,
        ModDraftStore modDraftStore,
        ModLibraryStorage modLibraryStorage,
        ILogger<DeleteStaleDirectoriesEndpoint> logger,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<Mod> mods = await modCatalogStore.GetModsAsync(cancellationToken);
        IReadOnlyList<ModDraft> drafts = await modDraftStore.GetDraftsAsync(cancellationToken);
        DeleteStaleDirectoriesResult result = new();

        foreach (StaleDirectory staleDirectory in modLibraryStorage.FindStaleDirectories([.. mods, .. drafts]))
        {
            string name = Path.GetFileName(staleDirectory.FullPath);

            try
            {
                modLibraryStorage.DeleteStaleDirectory(staleDirectory);
                result.DeletedNames.Add(name);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(exception, "A stale directory could not be deleted.");
                result.Failures.Add(new StaleDirectoryFailure { Name = name });
            }
        }

        return TypedResults.Ok(result);
    }
}
