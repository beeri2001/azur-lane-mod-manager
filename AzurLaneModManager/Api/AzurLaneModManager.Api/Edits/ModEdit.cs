using System.Collections.Concurrent;
using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;

namespace AzurLaneModManager.Api.Edits;

/// <summary>
/// One mod being edited: the mod as it should be afterwards, and what has arrived for it.
/// It only exists while the Api runs; an edit lost to a restart leaves the mod as it was.
/// Files may arrive at the same time, so what has arrived is safe to change from several requests.
/// </summary>
public sealed class ModEdit
{
    private readonly ConcurrentDictionary<string, ModEditFile> _receivedFiles = new ConcurrentDictionary<string, ModEditFile>(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, ModEditUnusedFile> _receivedUnusedFiles = new ConcurrentDictionary<string, ModEditUnusedFile>(StringComparer.OrdinalIgnoreCase);
    private int _isPreviewReceived;
    private int _isCardImageReceived;

    /// <summary>
    /// The mod as it should be afterwards, with its name and category trimmed, its card image removed when the preview it was created from changes, and its uploaded
    ///  unused files' paths spelled as the mod has them when it has them already.
    /// </summary>
    public ModEditStart Start { get; }

    /// <summary>
    /// The game paths of the mod's files that stay as they are, spelled as the mod has them.
    /// </summary>
    public IReadOnlyList<string> KeptFilePaths { get; }

    /// <summary>
    /// The game paths of the mod's files that the edit removes.
    /// </summary>
    public IReadOnlyList<string> RemovedFilePaths { get; }

    /// <summary>
    /// The paths of the mod's unused files that the edit removes, spelled as the mod has them.
    /// </summary>
    public IReadOnlyList<string> RemovedUnusedFilePaths { get; }

    /// <summary>
    /// Requests that are receiving a file, and the commit.
    /// </summary>
    public ModDraftActivity Activity { get; } = new ModDraftActivity();

    public bool IsPreviewReceived => Volatile.Read(ref _isPreviewReceived) == 1;

    public bool IsCardImageReceived => Volatile.Read(ref _isCardImageReceived) == 1;

    public ModEdit(ModEditStart start, IReadOnlyList<string> keptFilePaths, IReadOnlyList<string> removedFilePaths, IReadOnlyList<string> removedUnusedFilePaths)
    {
        Start = start;
        KeptFilePaths = keptFilePaths;
        RemovedFilePaths = removedFilePaths;
        RemovedUnusedFilePaths = removedUnusedFilePaths;
    }

    /// <summary>
    /// The announced path a received file is stored under, or null when the edit did not announce it.
    /// </summary>
    public string? FindUploadedPath(string targetPath) =>
        Start.UploadedFilePaths.FirstOrDefault(path => string.Equals(path, targetPath, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The announced path a received unused file is stored under, or null when the edit did not announce it.
    /// </summary>
    public string? FindUploadedUnusedPath(string path) =>
        Start.UploadedUnusedFilePaths.FirstOrDefault(uploadedPath => string.Equals(uploadedPath, path, StringComparison.OrdinalIgnoreCase));

    public void MarkFileReceived(ModEditFile file) =>
        _receivedFiles[file.TargetPath] = file;

    public void MarkUnusedFileReceived(ModEditUnusedFile file) =>
        _receivedUnusedFiles[file.Path] = file;

    public void MarkPreviewReceived() =>
        Interlocked.Exchange(ref _isPreviewReceived, 1);

    public void MarkCardImageReceived() =>
        Interlocked.Exchange(ref _isCardImageReceived, 1);

    /// <summary>
    /// The file received for this announced path, or null when it has not arrived.
    /// </summary>
    public ModEditFile? FindReceivedFile(string uploadedPath) =>
        _receivedFiles.GetValueOrDefault(uploadedPath);

    /// <summary>
    /// The unused file received for this announced path, or null when it has not arrived.
    /// </summary>
    public ModEditUnusedFile? FindReceivedUnusedFile(string uploadedPath) =>
        _receivedUnusedFiles.GetValueOrDefault(uploadedPath);
}
