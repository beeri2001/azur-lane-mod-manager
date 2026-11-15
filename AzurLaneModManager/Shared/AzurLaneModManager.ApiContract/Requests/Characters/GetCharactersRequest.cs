namespace AzurLaneModManager.ApiContract.Requests.Characters;

/// <summary>
/// The game's characters that are not ships, with their paintings and outfits, and which version of the character data they are.
/// </summary>
public sealed class GetCharactersRequest : ApiRequest
{
    public const string Route = "/characters";

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => Route;
}
