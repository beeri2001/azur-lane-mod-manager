namespace AzurLaneModManager.ApiContract.Requests.Mods;

/// <summary>
/// The bytes of one of a mod's files.
/// </summary>
public sealed class GetModFileRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/files/{fileId:guid}";

    public Guid ModId { get; }

    public Guid FileId { get; }

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => $"/mods/{ModId}/files/{FileId}";

    public GetModFileRequest(Guid modId, Guid fileId)
    {
        ModId = modId;
        FileId = fileId;
    }
}
