using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Core.Requests;
using AzurLaneModManager.Data;

namespace AzurLaneModManager.Api.Endpoints;

/// <summary>
/// Deletes the stale directories in the mod library. The caller does not say what to delete: this decides itself, and
/// deletes exactly what <see cref="GetStaleDirectoriesEndpoint"/> lists, so calling it can only ever do what it is meant to.
/// A directory that cannot be deleted (a file in use) is reported and does not stop the others.
/// </summary>
public sealed class DeleteStaleDirectoriesEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app)
    {
        app.MapDelete(DeleteStaleDirectoriesRequest.Route, HandleAsync);
    }

    private static async Task<IResult> HandleAsync(ModCatalogStore modCatalogStore, ModLibraryStorage modLibraryStorage, CancellationToken cancellationToken)
    {
        IReadOnlyList<Mod> mods = await modCatalogStore.GetModsAsync(cancellationToken);
        DeleteStaleDirectoriesResult result = new();

        foreach (StaleDirectory staleDirectory in modLibraryStorage.FindStaleDirectories(mods))
        {
            string name = Path.GetFileName(staleDirectory.FullPath);

            try
            {
                modLibraryStorage.DeleteStaleDirectory(staleDirectory);
                result.DeletedNames.Add(name);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                result.Failures.Add(new StaleDirectoryFailure { Name = name, Reason = exception.Message });
            }
        }

        return TypedResults.Ok(result);
    }
}
