namespace AzurLaneModManager.Importing.Models.Planning;

/// <summary>
/// A file or directory that is not part of a proposed mod, and why.
/// An issue on a directory covers every file under it.
/// </summary>
public sealed class ImportIssue
{
    public string Path { get; }

    public ImportIssueKind Kind { get; }

    public ImportIssueReason Reason { get; }

    /// <summary>
    /// A fact that goes with the <see cref="Reason"/>, such as the name of an unknown game directory; never display text.
    /// </summary>
    public string? Detail { get; }

    public ImportIssue(string path, ImportIssueKind kind, ImportIssueReason reason, string? detail)
    {
        Path = path;
        Kind = kind;
        Reason = reason;
        Detail = detail;
    }
}
