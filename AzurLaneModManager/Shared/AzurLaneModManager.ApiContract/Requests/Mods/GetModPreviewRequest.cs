namespace AzurLaneModManager.ApiContract.Requests.Mods;

/// <summary>
/// A mod's preview image.
/// </summary>
public sealed class GetModPreviewRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/preview";

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => $"/mods/{ModId}/preview";

    public GetModPreviewRequest(Guid modId)
    {
        ModId = modId;
    }
}
