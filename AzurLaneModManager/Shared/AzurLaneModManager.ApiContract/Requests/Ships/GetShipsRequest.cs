namespace AzurLaneModManager.ApiContract.Requests.Ships;

/// <summary>
/// The game's ships with their skins, and which version of the ship data they are.
/// </summary>
public sealed class GetShipsRequest : ApiRequest
{
    public const string Route = "/ships";

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => Route;
}
