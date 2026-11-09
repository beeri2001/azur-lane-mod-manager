using AzurLaneModManager.ApiContract.Mods;

namespace AzurLaneModManager.ApiContract.Requests.Mods;

/// <summary>
/// Where one mod's directory is: a <see cref="ModDirectoryInfo"/>.
/// </summary>
public sealed class GetModDirectoryRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/directory";

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => $"/mods/{ModId}/directory";

    public GetModDirectoryRequest(Guid modId)
    {
        ModId = modId;
    }
}
