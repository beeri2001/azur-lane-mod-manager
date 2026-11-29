namespace AzurLaneModManager.ApiContract.Requests.Server;

/// <summary>
/// Asks the Api to stop.
/// It answers 202 (Accepted) at once, then stops once the requests in progress have finished; the program it runs in ends (the tray program, or the Api on its own).
/// Nothing on the network can start it again.
/// </summary>
public sealed class StopServerRequest : ApiRequest
{
    public const string Route = "/server/stop";

    public override HttpMethod Method => HttpMethod.Post;

    public override string Path => Route;
}
