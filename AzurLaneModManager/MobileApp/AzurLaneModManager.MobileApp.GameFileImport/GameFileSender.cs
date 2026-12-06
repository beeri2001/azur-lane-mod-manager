using System.Net.Http.Json;
using System.Text.Json;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.GameFileImport;
using AzurLaneModManager.ApiContract.LibraryStorage;
using AzurLaneModManager.ApiContract.Requests.GameFileImport;
using AzurLaneModManager.ApiContract.Requests.LibraryStorage;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.AzurLaneFiles.Files;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Install;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Progress.Steps;

namespace AzurLaneModManager.MobileApp.GameFileImport;

/// <summary>
/// Sends modded game files to the mod server, which keeps them as the pending import until the desktop app imports them.
/// The files are sent one at a time, each streamed from the game and hashed on the way; a file counts as sent, and is remembered so (<see cref="SentGameFile"/>), only
///  when the mod server answers that it stored exactly that, so a connection that drops leaves only the files that were not sent yet.
/// With the first layer of a painting that is sent, the game's own layout files of that painting go as reference files (<see cref="ReferenceGameFile"/>, user,
///  2026-12-01), in that file's step; they are never remembered as sent, and one that fails counts for nothing.
/// Before the first file, the mod server's disk must have room for all of them (<see cref="UploadSpaceRule"/>).
/// </summary>
public sealed class GameFileSender
{
    /// <summary>
    /// The name of the <see cref="HttpClient"/> the files are sent with; a large file can take long, so it must not time out.
    /// </summary>
    public const string HttpClientName = nameof(GameFileSender);

    private static readonly string PaintingPathPrefix = $"{AzurLaneFileConstants.AssetBundlesDirectory}/{AzurLaneFileConstants.BundleDirectories.Painting}/";

    private static readonly JsonSerializerOptions JsonOptions = ApiJson.CreateOptions();

    private readonly IAzurLaneFileReader _fileReader;
    private readonly SentGameFileStore _sentGameFileStore;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IProgressService _progressService;
    private readonly UploadSpaceRule _uploadSpaceRule;
    private readonly BundleNameParser _bundleNameParser;

    public GameFileSender(
        IAzurLaneFileReader fileReader,
        SentGameFileStore sentGameFileStore,
        IHttpClientFactory httpClientFactory,
        IProgressService progressService,
        UploadSpaceRule uploadSpaceRule,
        BundleNameParser bundleNameParser)
    {
        _fileReader = fileReader;
        _sentGameFileStore = sentGameFileStore;
        _httpClientFactory = httpClientFactory;
        _progressService = progressService;
        _uploadSpaceRule = uploadSpaceRule;
        _bundleNameParser = bundleNameParser;
    }

    /// <summary>
    /// Send <paramref name="files"/> to <paramref name="api"/>, in their order, without reference files.
    /// A file that fails on its own (gone from the game, refused, or stored differently) is counted and the next one is sent; losing the mod server or the game's
    ///  files stops the sending.
    /// </summary>
    public Task<GameFileSendResult> SendAsync(DiscoveredApi api, IReadOnlyList<UnknownGameFile> files, CancellationToken cancellationToken) =>
        SendAsync(api, files, [], cancellationToken);

    /// <summary>
    /// Send <paramref name="files"/> to <paramref name="api"/>, in their order, and with the first layer of each painting that is sent, the files of
    ///  <paramref name="referenceFiles"/> with the painting's base name.
    /// A file that fails on its own (gone from the game, refused, or stored differently) is counted and the next one is sent; losing the mod server or the game's
    ///  files stops the sending.
    /// </summary>
    public async Task<GameFileSendResult> SendAsync(DiscoveredApi api, IReadOnlyList<UnknownGameFile> files, IReadOnlyList<ReferenceGameFile> referenceFiles, CancellationToken cancellationToken)
    {
        HttpClient client = _httpClientFactory.CreateClient(HttpClientName);
        Dictionary<string, List<ReferenceGameFile>> referencesByBaseName = GroupReferenceFiles(files, referenceFiles);
        long length = files.Sum(file => file.Length) + referencesByBaseName.Values.Sum(references => references.Sum(reference => reference.Length));

        try
        {
            if (!await HasRoomAsync(client, api, length, cancellationToken))
                return GameFileSendResult.Factory.NotSent(GameFileSendOutcome.NoRoom);
        }
        catch (Exception exception) when (IsModServerFailure(exception, cancellationToken))
        {
            return GameFileSendResult.Factory.NotSent(GameFileSendOutcome.ModServerUnreachable);
        }

        using ProgressOperation operation = _progressService.StartOperation(GameFileImportProgressKind.Send);
        IEnumerable<ProgressStep> stepQuery =
            from file in files
            select operation.AddStep(filePath: file.TargetPath);

        List<ProgressStep> steps = stepQuery.ToList();
        List<string> sentPaths = [];
        int failedCount = 0;
        HashSet<string> sentBaseNames = new HashSet<string>(StringComparer.Ordinal);

        foreach ((UnknownGameFile file, ProgressStep step) in files.Zip(steps))
        {
            step.Start();

            try
            {
                if (await SendOneAsync(client, api, file, cancellationToken))
                {
                    sentPaths.Add(file.TargetPath);

                    string? baseName = GetLayerBaseName(file.TargetPath);
                    if (baseName is not null && sentBaseNames.Add(baseName) && referencesByBaseName.TryGetValue(baseName, out List<ReferenceGameFile>? references))
                        await SendReferencesAsync(client, api, references, cancellationToken);
                }
                else
                {
                    failedCount++;
                }
            }
            catch (Exception exception) when (FindFileAccessFailure(exception) is AzurLaneFileAccessUnavailableException)
            {
                return GameFileSendResult.Factory.Ended(GameFileSendOutcome.GameFilesUnreachable, sentPaths, failedCount);
            }
            catch (Exception exception) when (IsModServerFailure(exception, cancellationToken))
            {
                return GameFileSendResult.Factory.Ended(GameFileSendOutcome.ModServerUnreachable, sentPaths, failedCount);
            }

            step.Finish();
        }

        return GameFileSendResult.Factory.Ended(GameFileSendOutcome.Sent, sentPaths, failedCount);
    }

    // A mod server that cannot tell its free space takes any upload, as the desktop app's upload does.
    private async Task<bool> HasRoomAsync(HttpClient client, DiscoveredApi api, long length, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new GetDiskSpaceRequest().ToHttpRequest(api.BaseUri);
        using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return true;

        DiskSpaceInfo? diskSpace = await response.Content.ReadFromJsonAsync<DiskSpaceInfo>(JsonOptions, cancellationToken);

        return diskSpace is null || _uploadSpaceRule.HasRoomFor(length, diskSpace);
    }

    // The reference files by the base name of the painting they lay out, for the paintings whose layers are among the files.
    private Dictionary<string, List<ReferenceGameFile>> GroupReferenceFiles(IReadOnlyList<UnknownGameFile> files, IReadOnlyList<ReferenceGameFile> referenceFiles)
    {
        IEnumerable<string> baseNameQuery =
            from file in files
            let baseName = GetLayerBaseName(file.TargetPath)
            where baseName is not null
            select baseName;

        HashSet<string> baseNames = baseNameQuery.ToHashSet(StringComparer.Ordinal);

        IEnumerable<IGrouping<string, ReferenceGameFile>> groupQuery =
            from reference in referenceFiles
            let name = GetPaintingFileName(reference.TargetPath)
            where name is not null
            let baseName = _bundleNameParser.GetBaseName(name)
            where baseNames.Contains(baseName)
            group reference by baseName;

        return groupQuery.ToDictionary(group => group.Key, group => group.ToList(), StringComparer.Ordinal);
    }

    // The painting's base name when the file is one of its layers; null for any other file.
    private string? GetLayerBaseName(string targetPath)
    {
        string? name = GetPaintingFileName(targetPath);

        return name is not null && _bundleNameParser.IsLayer(name) ? _bundleNameParser.GetBaseName(name) : null;
    }

    // A reference file that fails on its own counts for nothing: the preview of its painting shows a layer alone.
    private async Task SendReferencesAsync(HttpClient client, DiscoveredApi api, IReadOnlyList<ReferenceGameFile> references, CancellationToken cancellationToken)
    {
        foreach (ReferenceGameFile reference in references)
        {
            try
            {
                await using Stream gameFile = await _fileReader.OpenReadAsync($"{AzurLaneGamePaths.GameFilesPath}/{reference.TargetPath}", cancellationToken);
                using HttpRequestMessage request = new UploadGameFileImportReferenceRequest(reference.TargetPath, gameFile).ToHttpRequest(api.BaseUri);
                using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            }
            catch (Exception exception) when (FindFileAccessFailure(exception) is AzurLaneFileAccessException failure && failure is not AzurLaneFileAccessUnavailableException)
            {
                // Gone from the game: nothing to send.
            }
        }
    }

    // True when the mod server stored exactly the file; false when this file failed on its own.
    private async Task<bool> SendOneAsync(HttpClient client, DiscoveredApi api, UnknownGameFile file, CancellationToken cancellationToken)
    {
        try
        {
            await using Stream gameFile = await _fileReader.OpenReadAsync($"{AzurLaneGamePaths.GameFilesPath}/{file.TargetPath}", cancellationToken);
            await using HashingReadStream content = new HashingReadStream(gameFile);
            using HttpRequestMessage request = new UploadGameFileImportFileRequest(file.TargetPath, content).ToHttpRequest(api.BaseUri);
            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
                return false;

            GameFileImportReceipt? receipt = await response.Content.ReadFromJsonAsync<GameFileImportReceipt>(JsonOptions, cancellationToken);
            if (receipt is null || receipt.Length != content.ReadLength || !string.Equals(receipt.ContentHash, content.CompleteHash, StringComparison.OrdinalIgnoreCase))
                return false;

            SentGameFile sentFile = new SentGameFile
            {
                TargetPath = file.TargetPath,
                ContentLength = receipt.Length,
                LastWriteTimeUtc = file.LastWriteTime.UtcDateTime,
                ContentHash = receipt.ContentHash
            };

            await _sentGameFileStore.SaveAsync([sentFile], cancellationToken);
            return true;
        }
        catch (Exception exception) when (FindFileAccessFailure(exception) is AzurLaneFileAccessException failure && failure is not AzurLaneFileAccessUnavailableException)
        {
            return false;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    // The file's name when it is right in the painting directory; null for any other file.
    private static string? GetPaintingFileName(string targetPath) =>
        targetPath.StartsWith(PaintingPathPrefix, StringComparison.Ordinal) && targetPath.IndexOf('/', PaintingPathPrefix.Length) < 0
            ? targetPath[PaintingPathPrefix.Length..]
            : null;

    // A failure of the game's file while the HttpClient reads it arrives wrapped in the HttpClient's own exception.
    private static AzurLaneFileAccessException? FindFileAccessFailure(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is AzurLaneFileAccessException failure)
                return failure;
        }

        return null;
    }

    // A timeout ends as a TaskCanceledException without the caller having cancelled.
    private static bool IsModServerFailure(Exception exception, CancellationToken cancellationToken) =>
        FindFileAccessFailure(exception) is null
        && (exception is HttpRequestException || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested));
}
