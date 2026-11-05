namespace AzurLaneModManager.ApiContract.Requests.Drafts;

/// <summary>
/// Finish a draft: the Api checks that every announced file (and the preview, when announced) has arrived, and adds the
/// mod to the catalog. It answers 201 with the new <see cref="AzurLaneModManager.Mods.Mod"/>, or 409 with what is missing
/// (or when a mod with that name appeared in the meantime).
/// </summary>
public sealed class CommitModDraftRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/draft/commit";

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Post;

    public override string Path => $"/mods/{ModId}/draft/commit";

    public CommitModDraftRequest(Guid modId)
    {
        ModId = modId;
    }
}
