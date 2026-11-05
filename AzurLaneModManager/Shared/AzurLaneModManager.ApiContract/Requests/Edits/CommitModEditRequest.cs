namespace AzurLaneModManager.ApiContract.Requests.Edits;

/// <summary>
/// Finish an edit: when every announced file (and the new preview, when it is replaced) has arrived, the Api applies the
/// edit to the mod's files and its catalog entry, raises its <see cref="AzurLaneModManager.Mods.Mod.Revision"/>, and
/// answers 200 with the changed <see cref="AzurLaneModManager.Mods.Mod"/>. 409 with what is missing, when the name was
/// taken in the meantime, or when a file could not be changed (in use); the edit then stays open and the commit can be
/// sent again.
/// </summary>
public sealed class CommitModEditRequest : ApiRequest
{
    public const string Route = "/mods/{modId:guid}/edit/commit";

    public Guid ModId { get; }

    public override HttpMethod Method => HttpMethod.Post;

    public override string Path => $"/mods/{ModId}/edit/commit";

    public CommitModEditRequest(Guid modId)
    {
        ModId = modId;
    }
}
