using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.ApiContract.Requests.StaleDirectories;
using AzurLaneModManager.ApiContract.StaleDirectories;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.Api.Endpoints.StaleDirectories;

/// <summary>
/// The stale directories in the mod library: exactly the ones <see cref="DeleteStaleDirectoriesEndpoint"/> deletes.
/// </summary>
public sealed class GetStaleDirectoriesEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapGet(GetStaleDirectoriesRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(ModCatalogStore modCatalogStore, ModDraftStore modDraftStore, ModLibraryStorage modLibraryStorage, CancellationToken cancellationToken)
    {
        IReadOnlyList<Mod> mods = await modCatalogStore.GetModsAsync(cancellationToken);
        IReadOnlyList<ModDraft> drafts = await modDraftStore.GetDraftsAsync(cancellationToken);

        IEnumerable<StaleDirectoryInfo> query =
            from staleDirectory in modLibraryStorage.FindStaleDirectories([.. mods, .. drafts])
            select staleDirectory.ToInfo();

        List<StaleDirectoryInfo> staleDirectories = query.ToList();

        return TypedResults.Ok(staleDirectories);
    }
}
