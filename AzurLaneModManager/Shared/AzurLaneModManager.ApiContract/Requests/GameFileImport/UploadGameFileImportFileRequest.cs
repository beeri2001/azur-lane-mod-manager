using System.Net.Http.Headers;
using AzurLaneModManager.ApiContract.GameFileImport;

namespace AzurLaneModManager.ApiContract.Requests.GameFileImport;

/// <summary>
/// The bytes of one game file the phone sends to import, streamed as the request's body.
/// The Api adds it to the pending import and answers with a <see cref="GameFileImportReceipt"/>; sending the same file again replaces it.
/// 400 for a target path that is not a plain relative path.
/// </summary>
public sealed class UploadGameFileImportFileRequest : ApiRequest
{
    public const string Route = GameFileImportRoutes.File;

    private readonly Stream _content;

    /// <summary>
    /// The file's path relative to the game's files root.
    /// </summary>
    public string TargetPath { get; }

    public override HttpMethod Method => HttpMethod.Put;

    public override string Path => $"{GameFileImportRoutes.FilesPrefix}{string.Join('/', TargetPath.Split('/').Select(Uri.EscapeDataString))}";

    public UploadGameFileImportFileRequest(string targetPath, Stream content)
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
