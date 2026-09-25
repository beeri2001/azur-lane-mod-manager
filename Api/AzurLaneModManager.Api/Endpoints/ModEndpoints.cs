using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Core.Requests;
using AzurLaneModManager.Data;

namespace AzurLaneModManager.Api.Endpoints;

/// <summary>
/// The read side of the catalog, used by the phone and the desktop app.
/// </summary>
public static class ModEndpoints
{
    private const string BinaryContentType = "application/octet-stream";

    public static void MapModEndpoints(this WebApplication app)
    {
        app.MapGet(GetModsRequest.Route, GetModsAsync);
        app.MapGet(GetModRequest.Route, GetModAsync);
        app.MapGet(GetModFileRequest.Route, GetFileAsync);
        app.MapGet(GetModPreviewRequest.Route, GetPreviewAsync);
    }

    private static async Task<IResult> GetModsAsync(ModCatalogStore modCatalogStore, CancellationToken cancellationToken)
    {
        return TypedResults.Ok(await modCatalogStore.GetModsAsync(cancellationToken));
    }

    private static async Task<IResult> GetModAsync(Guid modId, ModCatalogStore modCatalogStore, CancellationToken cancellationToken)
    {
        Mod? mod = await modCatalogStore.GetModAsync(modId, cancellationToken);

        return mod is null ? TypedResults.NotFound() : TypedResults.Ok(mod);
    }

    private static async Task<IResult> GetFileAsync(Guid modId, Guid fileId, ModCatalogStore modCatalogStore, ModLibraryStorage modLibraryStorage, CancellationToken cancellationToken)
    {
        Mod? mod = await modCatalogStore.GetModAsync(modId, cancellationToken);
        ModFile? file = mod?.Files.FirstOrDefault(candidate => candidate.Id == fileId);
        string? path = mod is null || file is null ? null : modLibraryStorage.FindFile(mod, file);

        return path is null ? TypedResults.NotFound() : TypedResults.PhysicalFile(path, BinaryContentType, enableRangeProcessing: true);
    }

    private static async Task<IResult> GetPreviewAsync(Guid modId, ModCatalogStore modCatalogStore, ModLibraryStorage modLibraryStorage, CancellationToken cancellationToken)
    {
        Mod? mod = await modCatalogStore.GetModAsync(modId, cancellationToken);
        string? path = mod is null || !mod.HasPreviewImage ? null : modLibraryStorage.FindPreview(mod);

        return path is null ? TypedResults.NotFound() : TypedResults.PhysicalFile(path, ModFolderLayout.GetPreviewContentType(path));
    }
}
