using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// One mod the import proposes, as the review lists it: its name, and what kind of mod it is with its number of files.
/// </summary>
public sealed class ProposedModItem
{
    public ProposedMod ProposedMod { get; }

    public string Name { get; }

    /// <summary>
    /// "skin, live2d · 7 files", or that it has no category yet (a loose bundle, until its game directory is chosen).
    /// </summary>
    public string Details { get; }

    public ProposedModItem(ProposedMod proposedMod)
    {
        ProposedMod = proposedMod;

        ModDraftStart draft = proposedMod.ModDraft;
        string kind = string.IsNullOrEmpty(draft.Category) ? DisplayableText.Import.NoCategory
            : string.IsNullOrEmpty(draft.SubCategory) ? draft.Category
            : DisplayableText.ModDetails.Kind(draft.Category, draft.SubCategory);
        Name = draft.Name;
        Details = DisplayableText.Import.ProposedModDetails(kind, proposedMod.Files.Count);
    }
}
