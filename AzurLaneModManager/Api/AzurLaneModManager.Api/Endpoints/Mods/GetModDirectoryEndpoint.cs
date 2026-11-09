using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.ApiContract.Mods;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;

namespace AzurLaneModManager.Api.Endpoints.Mods;

/// <summary>
/// Where one mod's directory is: its path in the library and the name of the machine the Api runs on.
/// </summary>
public sealed class GetModDirectoryEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapGet(GetModDirectoryRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, ModCatalogStore modCatalogStore, ModLibraryStorage modLibraryStorage, CancellationToken cancellationToken)
    {
        Mod? mod = await modCatalogStore.GetModAsync(modId, cancellationToken);
        if (mod is null)
            return TypedResults.NotFound();

        ModDirectoryInfo info = new ModDirectoryInfo
        {
            MachineName = Environment.MachineName,
            Path = modLibraryStorage.GetModDirectory(mod),
        };

        return TypedResults.Ok(info);
    }
}
