using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;

namespace AzurLaneModManager.Api.Endpoints.Mods;

/// <summary>
/// The bytes of one of a mod's files, streamed (range requests are supported).
/// </summary>
public sealed class GetModFileEndpoint : ApiEndpoint
{
    private const string BinaryContentType = "application/octet-stream";

    public override void Map(WebApplication app) =>
        app.MapGet(GetModFileRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, Guid fileId, ModCatalogStore modCatalogStore, ModLibraryStorage modLibraryStorage, CancellationToken cancellationToken)
    {
        Mod? mod = await modCatalogStore.GetModAsync(modId, cancellationToken);
        ModFile? file = mod?.Files.FirstOrDefault(candidate => candidate.Id == fileId);
        string? path = mod is null || file is null ? null : modLibraryStorage.FindFile(mod, file);

        return path is null ? TypedResults.NotFound() : TypedResults.PhysicalFile(path, BinaryContentType, enableRangeProcessing: true);
    }
}
