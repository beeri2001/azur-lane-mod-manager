namespace AzurLaneModManager.ApiContract.Requests.Server;

/// <summary>
/// Asks the Api to restart.
/// It answers 202 (Accepted) at once, then stops once the requests in progress have finished, and the program it runs in starts a new one, which reads its settings
///  again (and may then listen on another port).
/// </summary>
public sealed class RestartServerRequest : ApiRequest
{
    public const string Route = "/server/restart";

    public override HttpMethod Method => HttpMethod.Post;

    public override string Path => Route;
}
