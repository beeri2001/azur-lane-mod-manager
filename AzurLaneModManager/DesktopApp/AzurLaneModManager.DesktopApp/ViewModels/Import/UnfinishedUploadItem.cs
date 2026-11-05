using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.DesktopApp.ViewModels.Import;

/// <summary>
/// One upload the mod server holds as a draft that was never committed, as the import's start lists it.
/// </summary>
public sealed class UnfinishedUploadItem
{
    public ModDraft Draft { get; }

    public string Name => Draft.Name;

    /// <summary>
    /// "4 of 10 files arrived · last change 18-10-2026 12:30".
    /// </summary>
    public string Details { get; }

    public UnfinishedUploadItem(ModDraft draft)
    {
        Draft = draft;

        int arrivedCount = draft.Files.Count(file => file.ContentHash is not null);
        Details = DisplayableText.Import.UnfinishedDetails(arrivedCount, draft.Files.Count, draft.LastActivityUtc.ToLocalTime());
    }
}
