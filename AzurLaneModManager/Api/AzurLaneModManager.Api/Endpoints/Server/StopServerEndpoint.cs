using AzurLaneModManager.Api.Server;
using AzurLaneModManager.ApiContract.Requests.Server;

namespace AzurLaneModManager.Api.Endpoints.Server;

/// <summary>
/// Asks the program the server runs in to stop it and end (<see cref="StopServerRequest"/>).
/// </summary>
public sealed class StopServerEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPost(StopServerRequest.Route, Handle);

    private static IResult Handle(ServerEndingService endings)
    {
        endings.Request(ServerEnding.Stop);

        return TypedResults.StatusCode(StatusCodes.Status202Accepted);
    }
}
