using AzurLaneModManager.Api.Edits;
using AzurLaneModManager.ApiContract.Requests.Edits;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;

namespace AzurLaneModManager.Api.Endpoints.Edits;

/// <summary>
/// Starts editing a mod: takes the mod as it should be afterwards, and answers 201.
/// </summary>
public sealed class StartModEditEndpoint : ModEditEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPost(StartModEditRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(Guid modId, ModEditStart start, ModEditService edits, CancellationToken cancellationToken)
    {
        try
        {
            await edits.StartAsync(modId, start, cancellationToken);

            return TypedResults.Created($"/mods/{modId}/edit");
        }
        catch (ModEditException exception)
        {
            return Refuse(exception);
        }
    }
}
