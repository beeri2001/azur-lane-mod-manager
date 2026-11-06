using AzurLaneModManager.Importing.Models.Planning;

namespace AzurLaneModManager.Importing.Tests.Support;

/// <summary>
/// An issue a test expects in a plan.
/// The path is relative to the tree's root, with /.
/// </summary>
internal sealed class ExpectedIssue
{
    public string Path { get; }

    public ImportIssueKind Kind { get; }

    public ImportIssueReason Reason { get; }

    public string? Detail { get; }

    public ExpectedIssue(string path, ImportIssueKind kind, ImportIssueReason reason, string? detail = null)
    {
        Path = path;
        Kind = kind;
        Reason = reason;
        Detail = detail;
    }
}
