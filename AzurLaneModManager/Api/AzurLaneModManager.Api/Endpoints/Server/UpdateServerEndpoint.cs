using AzurLaneModManager.Api.Server;
using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.ApiContract.Requests.Server;

namespace AzurLaneModManager.Api.Endpoints.Server;

/// <summary>
/// Asks the program the server runs in to update it from the newer release's zip (<see cref="UpdateServerRequest"/>).
/// </summary>
public sealed class UpdateServerEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPost(UpdateServerRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(ServerHost host, ServerUpdateFinder updateFinder, ServerUpdateService updates, CancellationToken cancellationToken)
    {
        if (!host.CanUpdateItself)
            return TypedResults.StatusCode(StatusCodes.Status501NotImplemented);

        ReadyReleaseFile? zip = await updateFinder.FindAsync(cancellationToken);
        if (zip is null)
            return TypedResults.Conflict();

        updates.Request(zip);

        return TypedResults.StatusCode(StatusCodes.Status202Accepted);
    }
}
