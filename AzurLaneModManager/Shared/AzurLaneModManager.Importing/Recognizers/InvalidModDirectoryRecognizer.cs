using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Recognizers;
using AzurLaneModManager.Ships;

namespace AzurLaneModManager.Importing.Recognizers;

/// <summary>
/// A mod directory that breaks a rule (a misspelled game directory, a directory with bundles inside a game directory) is
/// not proposed: one issue for the whole mod directory, with the first directory that broke a rule as its detail.
/// </summary>
internal sealed class InvalidModDirectoryRecognizer : IDirectoryRecognizer
{
    public void Recognize(DirectoryClaim directory, ShipIndex ships, ImportPlanBuilder plan)
    {
        ModDirectoryShape? shape = directory.ModDirectoryShape;
        if (shape is null)
            return;

        List<ModDirectoryProblem> problems = shape.FindProblems();
        if (problems.Count == 0)
            return;

        ModDirectoryProblem firstProblem = problems[0];
        plan.AddIssue(directory.Directory.Path, firstProblem.Reason, firstProblem.Detail);
        directory.ClaimAll();
    }
}
