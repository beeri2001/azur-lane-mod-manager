using System.Collections.Concurrent;
using AzurLaneModManager.Api.Drafts;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.Api.Edits;

/// <summary>
/// One mod being edited: the mod as it should be afterwards, and what has arrived for it. It only exists while the Api
/// runs; an edit lost to a restart leaves the mod as it was. Files may arrive at the same time, so what has arrived is
/// safe to change from several requests.
/// </summary>
public sealed class ModEdit
{
    private readonly ConcurrentDictionary<string, ModEditFile> _receivedFiles = new ConcurrentDictionary<string, ModEditFile>(StringComparer.OrdinalIgnoreCase);
    private int _isPreviewReceived;
    private int _isCardImageReceived;

    /// <summary>
    /// The mod as it should be afterwards, with its name and category trimmed, and its card image removed when the
    /// preview it was made from changes.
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
    /// Requests that are receiving a file, and the commit.
    /// </summary>
    public ModDraftActivity Activity { get; } = new ModDraftActivity();

    public bool IsPreviewReceived => Volatile.Read(ref _isPreviewReceived) == 1;

    public bool IsCardImageReceived => Volatile.Read(ref _isCardImageReceived) == 1;

    public ModEdit(ModEditStart start, IReadOnlyList<string> keptFilePaths, IReadOnlyList<string> removedFilePaths)
    {
        Start = start;
        KeptFilePaths = keptFilePaths;
        RemovedFilePaths = removedFilePaths;
    }

    /// <summary>
    /// The announced path a received file is stored under, or null when the edit did not announce it.
    /// </summary>
    public string? FindUploadedPath(string targetPath) =>
        Start.UploadedFilePaths.FirstOrDefault(path => string.Equals(path, targetPath, StringComparison.OrdinalIgnoreCase));

    public void MarkFileReceived(ModEditFile file) =>
        _receivedFiles[file.TargetPath] = file;

    public void MarkPreviewReceived() =>
        Interlocked.Exchange(ref _isPreviewReceived, 1);

    public void MarkCardImageReceived() =>
        Interlocked.Exchange(ref _isCardImageReceived, 1);

    /// <summary>
    /// The file received for this announced path, or null when it has not arrived.
    /// </summary>
    public ModEditFile? FindReceivedFile(string uploadedPath) =>
        _receivedFiles.GetValueOrDefault(uploadedPath);
}
