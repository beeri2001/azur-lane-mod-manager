using AzurLaneModManager.Importing.Models.Planning;

namespace AzurLaneModManager.Importing.Models.Recognizers;

/// <summary>
/// What makes a mod directory invalid: the reason, and the directory it is about relative to the mod directory.
/// </summary>
internal sealed class ModDirectoryProblem
{
    internal ImportIssueReason Reason { get; }

    internal string Detail { get; }

    internal ModDirectoryProblem(ImportIssueReason reason, string detail)
    {
        Reason = reason;
        Detail = detail;
    }
}
