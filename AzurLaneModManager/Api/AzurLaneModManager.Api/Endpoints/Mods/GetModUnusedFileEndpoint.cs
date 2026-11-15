using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;

namespace AzurLaneModManager.Api.Endpoints.Mods;

/// <summary>
/// The bytes of one of a mod's unused files, streamed (range requests are supported).
/// </summary>
public sealed class GetModUnusedFileEndpoint : ApiEndpoint
{
    private const string BinaryContentType = "application/octet-stream";

    public override void Map(WebApplication app) =>
        app.MapGet(GetModUnusedFileRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, Guid fileId, ModCatalogStore modCatalogStore, ModLibraryStorage modLibraryStorage, CancellationToken cancellationToken)
    {
        Mod? mod = await modCatalogStore.GetModAsync(modId, cancellationToken);
        ModUnusedFile? file = mod?.UnusedFiles.FirstOrDefault(candidate => candidate.Id == fileId);
        string? path = mod is null || file is null ? null : modLibraryStorage.FindUnusedFile(mod, file);

        return path is null ? TypedResults.NotFound() : TypedResults.PhysicalFile(path, BinaryContentType, enableRangeProcessing: true);
    }
}
