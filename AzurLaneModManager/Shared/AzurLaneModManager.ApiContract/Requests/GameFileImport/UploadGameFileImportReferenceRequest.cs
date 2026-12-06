using System.Net.Http.Headers;
using AzurLaneModManager.ApiContract.GameFileImport;

namespace AzurLaneModManager.ApiContract.Requests.GameFileImport;

/// <summary>
/// The bytes of one reference file the phone sends with the files to import (<see cref="GameFileImportFile.IsReference"/>), streamed as the request's body.
/// The Api keeps it apart from the files, also from one at the same target path, and answers with a <see cref="GameFileImportReceipt"/>; sending the same reference
///  file again replaces it.
/// 400 for a target path that is not a plain relative path.
/// </summary>
public sealed class UploadGameFileImportReferenceRequest : ApiRequest
{
    public const string Route = GameFileImportRoutes.Reference;

    private readonly Stream _content;

    /// <summary>
    /// The file's path relative to the game's files root.
    /// </summary>
    public string TargetPath { get; }

    public override HttpMethod Method => HttpMethod.Put;

    public override string Path => $"{GameFileImportRoutes.ReferencesPrefix}{string.Join('/', TargetPath.Split('/').Select(Uri.EscapeDataString))}";

    public UploadGameFileImportReferenceRequest(string targetPath, Stream content)
    {
        TargetPath = targetPath;
        _content = content;
    }

    protected override HttpContent? CreateContent()
    {
        StreamContent content = new StreamContent(_content);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return content;
    }
}
