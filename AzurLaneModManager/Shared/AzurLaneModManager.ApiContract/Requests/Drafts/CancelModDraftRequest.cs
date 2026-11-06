namespace AzurLaneModManager.ApiContract.Requests.Drafts;

/// <summary>
/// Give up a draft that has not been committed: the Api forgets it and deletes what it received.
/// </summary>
public sealed class CancelModDraftRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/draft";

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Delete;

    public override string Path => $"/mods/{ModId}/draft";

    public CancelModDraftRequest(Guid modId)
    {
        ModId = modId;
    }
}
