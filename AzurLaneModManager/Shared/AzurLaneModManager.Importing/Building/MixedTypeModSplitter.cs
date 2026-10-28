using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Rules;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.Importing.Building;

/// <summary>
/// Splits a proposed mod whose files are of more than one type into one mod per type, once the files that cannot be game
/// files are left out (<see cref="InvalidGameFileFilter"/>), so every file has a type. The skin's files stay in the mod,
/// which keeps the name and the preview; the files of each other type become a mod of their own, named after it with
/// the type added, and the mod waits for the user's approval.
/// </summary>
internal sealed class MixedTypeModSplitter
{
    // Which type of mod keeps the name of a mod split by type, then which follow.
    private static readonly string[] CategoryOrder =
    [
        ModConstants.Categories.Skin,
        ModConstants.Categories.LoadingScreen,
        ModConstants.Categories.LoginScreen
    ];

    /// <summary>
    /// Splits the mods in <paramref name="plan"/> whose files are of more than one type.
    /// </summary>
    internal void Split(ImportPlanBuilder plan)
    {
        foreach (ProposedMod mod in plan.Mods.ToList())
            SplitByType(mod, plan);
    }

    private static void SplitByType(ProposedMod mod, ImportPlanBuilder plan)
    {
        IEnumerable<IGrouping<string, ProposedFile>> groupQuery =
            from file in mod.Files
            group file by ModCategoryRules.GetCategory(file)! into typeFiles
            orderby Array.IndexOf(CategoryOrder, typeFiles.Key)
            select typeFiles;

        List<IGrouping<string, ProposedFile>> groups = groupQuery.ToList();
        if (groups.Count == 1)
            return;

        // A copy: placing the files replaces the list of the files left out.
        mod.PlaceFiles(ImportPlanBuilder.SortFiles(groups[0]), [.. mod.LeftOutFilePaths]);
        mod.AddManualReviewReason(ManualReviewReason.SplitByType);

        foreach (IGrouping<string, ProposedFile> typeFiles in groups.Skip(1))
            plan.AddMod(ProposedMod.Factory.CreateSplitByType(mod, $"{mod.ModDraft.Name} ({typeFiles.Key})", ImportPlanBuilder.SortFiles(typeFiles)));
    }
}
