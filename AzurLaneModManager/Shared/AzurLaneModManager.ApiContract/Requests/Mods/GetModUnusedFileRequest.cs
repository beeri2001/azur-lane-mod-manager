namespace AzurLaneModManager.ApiContract.Requests.Mods;

/// <summary>
/// The bytes of one of a mod's unused files (see <see cref="AzurLaneModManager.Mods.Files.ModUnusedFile"/>).
/// </summary>
public sealed class GetModUnusedFileRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/unused-files/{fileId:guid}";

    public Guid ModId { get; }

    public Guid FileId { get; }

    public override HttpMethod Method => HttpMethod.Get;

    public override string Path => $"/mods/{ModId}/unused-files/{FileId}";

    public GetModUnusedFileRequest(Guid modId, Guid fileId)
    {
        ModId = modId;
        FileId = fileId;
    }
}
