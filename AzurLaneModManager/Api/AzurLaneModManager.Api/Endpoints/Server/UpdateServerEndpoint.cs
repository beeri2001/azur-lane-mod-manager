using AzurLaneModManager.Api.Server;
using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.ApiContract.Requests.Server;

namespace AzurLaneModManager.Api.Endpoints.Server;

/// <summary>
/// Asks the program the server runs in to update it from the newer release's file (<see cref="UpdateServerRequest"/>).
/// </summary>
public sealed class UpdateServerEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPost(UpdateServerRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(ServerHost host, ServerUpdateFinder updateFinder, ServerUpdateService updates, CancellationToken cancellationToken)
    {
        if (!host.CanUpdateItself)
            return TypedResults.StatusCode(StatusCodes.Status501NotImplemented);

        ReadyReleaseFile? updateFile = await updateFinder.FindAsync(cancellationToken);
        if (updateFile is null)
        {
            // Not every app asks for this file itself, so a mod server that does not download by itself would otherwise never have it ready.
            await updateFinder.StartDownloadAsync(cancellationToken);

            return TypedResults.Conflict();
        }

        updates.Request(updateFile);

        return TypedResults.StatusCode(StatusCodes.Status202Accepted);
    }
}
