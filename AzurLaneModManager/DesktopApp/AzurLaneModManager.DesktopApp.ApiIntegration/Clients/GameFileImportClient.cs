using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.GameFileImport;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.ApiContract.Requests.GameFileImport;
using AzurLaneModManager.ApiSearch.Discovery;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Clients;

/// <summary>
/// The pending import on the mod server: the game files the phone sent to import, which this app downloads, imports and then deletes there.
/// </summary>
public sealed class GameFileImportClient
{
    private readonly ApiRequestSender _sender;
    private readonly JsonSerializerOptions _jsonOptions = ApiJson.CreateOptions();

    public GameFileImportClient(ApiRequestSender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// The files of the pending import on <paramref name="api"/>; empty when there is none.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request (one without this route).</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the read was cancelled.</exception>
    /// <exception cref="JsonException">The answer was not a list of files.</exception>
    public async Task<IReadOnlyList<GameFileImportFile>> GetFilesAsync(DiscoveredApi api, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new GetGameFileImportRequest(), cancellationToken);

        return await response.Content.ReadFromJsonAsync<List<GameFileImportFile>>(_jsonOptions, cancellationToken)
            ?? throw new JsonException("The answer held no list of files.");
    }

    /// <summary>
    /// Download one file or reference file of the pending import into <paramref name="destination"/>.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request, or the file is gone.</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time, or the download was cancelled.</exception>
    public async Task DownloadFileAsync(DiscoveredApi api, GameFileImportFile file, Stream destination, CancellationToken cancellationToken)
    {
        ApiRequest request = file.IsReference ? new GetGameFileImportReferenceRequest(file.TargetPath) : new GetGameFileImportFileRequest(file.TargetPath);
        using HttpResponseMessage response = await _sender.SendForDownloadAsync(api, request, cancellationToken);
        await using Stream content = await response.Content.ReadAsStreamAsync(cancellationToken);

        await content.CopyToAsync(destination, cancellationToken);
    }

    /// <summary>
    /// Delete <paramref name="files"/> from the pending import, as they were listed: a file the phone sent again since stays.
    /// </summary>
    /// <exception cref="ModServerRefusedException">The mod server refused the request, or could not delete a file (in use).</exception>
    /// <exception cref="HttpRequestException">The mod server could not be reached, or failed otherwise.</exception>
    /// <exception cref="TaskCanceledException">The mod server did not answer in time.</exception>
    public async Task DeleteFilesAsync(DiscoveredApi api, IReadOnlyList<GameFileImportFile> files, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _sender.SendAsync(api, new DeleteGameFileImportFilesRequest(files), cancellationToken);
    }
}
