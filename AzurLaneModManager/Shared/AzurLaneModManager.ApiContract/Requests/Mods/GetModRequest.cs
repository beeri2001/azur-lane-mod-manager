namespace AzurLaneModManager.ApiContract.Requests.Mods;

/// <summary>
/// One mod's metadata.
/// </summary>
public sealed class GetModRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}";

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => $"/mods/{ModId}";

    public GetModRequest(Guid modId)
    {
        ModId = modId;
    }
}
