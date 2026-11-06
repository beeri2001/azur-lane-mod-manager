using AzurLaneModManager.Mods;

namespace AzurLaneModManager.ApiContract.Requests.Mods;

/// <summary>
/// A mod's card image (see <see cref="Mod.HasCardImage"/>).
/// </summary>
public sealed class GetModCardImageRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/card-image";

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => $"/mods/{ModId}/card-image";

    public GetModCardImageRequest(Guid modId)
    {
        ModId = modId;
    }
}
