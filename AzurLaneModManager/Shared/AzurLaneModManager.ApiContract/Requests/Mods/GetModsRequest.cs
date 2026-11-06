namespace AzurLaneModManager.ApiContract.Requests.Mods;

/// <summary>
/// The whole catalog: every mod's metadata, without file bytes.
/// </summary>
public sealed class GetModsRequest : ApiRequest
{
    public const string Route = "/mods";

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => Route;
}
