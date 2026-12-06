using System.Net.Http.Json;
using AzurLaneModManager.ApiContract.GameFileImport;

namespace AzurLaneModManager.ApiContract.Requests.GameFileImport;

/// <summary>
/// Delete files of the pending import: those the desktop app downloaded, as <see cref="GetGameFileImportRequest"/> listed them.
/// A file whose size or time received changed since (the phone sent it again) stays, and so does one the list does not name.
/// Answers 204.
/// </summary>
public sealed class DeleteGameFileImportFilesRequest : ApiRequest
{
    public const string Route = $"{GameFileImportRoutes.Import}/delete";

    private readonly IReadOnlyList<GameFileImportFile> _files;

    public override HttpMethod Method => HttpMethod.Post;

    public override string Path => Route;

    public DeleteGameFileImportFilesRequest(IReadOnlyList<GameFileImportFile> files)
    {
        _files = files;
    }

    protected override HttpContent? CreateContent() =>
        JsonContent.Create(_files, options: ApiJson.CreateOptions());
}
