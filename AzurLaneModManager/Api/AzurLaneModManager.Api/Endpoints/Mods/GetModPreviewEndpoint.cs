using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;

namespace AzurLaneModManager.Api.Endpoints.Mods;

/// <summary>
/// A mod's preview image.
/// </summary>
public sealed class GetModPreviewEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapGet(GetModPreviewRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(
        Guid modId,
        ModCatalogStore modCatalogStore,
        ModLibraryStorage modLibraryStorage,
        ModDirectoryLayout modDirectoryLayout,
        CancellationToken cancellationToken)
    {
        Mod? mod = await modCatalogStore.GetModAsync(modId, cancellationToken);
        string? path = mod is null || !mod.HasPreviewImage ? null : modLibraryStorage.FindPreview(mod);

        return path is null ? TypedResults.NotFound() : TypedResults.PhysicalFile(path, modDirectoryLayout.GetPreviewContentType(path));
    }
}
