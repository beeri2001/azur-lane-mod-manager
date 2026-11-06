using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;

namespace AzurLaneModManager.Api.Endpoints.Mods;

/// <summary>
/// Deletes a mod: its stored files first, then its catalog entry.
/// When a file cannot be deleted (in use, for example while a phone is downloading it) the mod stays in the catalog, so no directory is left behind without an
///  entry, and the request can simply be sent again.
/// </summary>
public sealed class DeleteModEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapDelete(DeleteModRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(
        Guid modId,
        ModCatalogStore modCatalogStore,
        ModLibraryStorage modLibraryStorage,
        ILogger<DeleteModEndpoint> logger,
        CancellationToken cancellationToken)
    {
        Mod? mod = await modCatalogStore.GetModAsync(modId, cancellationToken);
        if (mod is null)
            return TypedResults.NotFound();

        try
        {
            modLibraryStorage.DeleteMod(mod);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "The files of a mod could not be deleted, so it stays in the catalog.");

            return TypedResults.Problem(statusCode: StatusCodes.Status409Conflict);
        }

        await modCatalogStore.RemoveModAsync(mod.Id, cancellationToken);

        return TypedResults.NoContent();
    }
}
