namespace AzurLaneModManager.ApiContract.Requests.Edits;

/// <summary>
/// Give an edit up: what was uploaded for it is deleted and the mod stays as it was. 404 when the mod is not being edited.
/// </summary>
public sealed class CancelModEditRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/edit";

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Delete;

    public override string Path => $"/mods/{ModId}/edit";

    public CancelModEditRequest(Guid modId)
    {
        ModId = modId;
    }
}
