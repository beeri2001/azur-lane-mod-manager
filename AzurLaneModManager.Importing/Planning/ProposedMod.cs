using AzurLaneModManager.Core.Mods;

namespace AzurLaneModManager.Importing.Planning;

/// <summary>
/// A mod the planner found, ready to be reviewed and uploaded.
/// </summary>
public sealed class ProposedMod
{
    /// <summary>
    /// What is sent to start the mod's draft. <see cref="ModDraftStart.FilePaths"/> holds the target paths of the files
    /// whose game folder is known; <see cref="ModDraftStart.Description"/>, <see cref="ModDraftStart.Source"/> and
    /// <see cref="ModDraftStart.Authors"/> stay empty.
    /// </summary>
    public ModDraftStart ModDraft { get; }

    /// <summary>
    /// Every bundle of the mod, ordered by target path, then by source path.
    /// </summary>
    public IReadOnlyList<ProposedFile> Files { get; }

    public string? PreviewImagePath { get; }

    /// <summary>
    /// The folder the mod was found in; for a loose bundle, the folder that holds it. Several mods can share it (the
    /// skins of a dump, loose bundles side by side); where each file comes from is in <see cref="Files"/>.
    /// </summary>
    public string SourcePath { get; }

    public ModLayout Layout { get; }

    /// <summary>
    /// Why the mod needs a manual review before it is uploaded; empty when nothing does.
    /// </summary>
    public IReadOnlyList<ManualReviewReason> ManualReviewReasons { get; }

    public ProposedMod(ModDraftStart modDraft, IReadOnlyList<ProposedFile> files, string? previewImagePath, string sourcePath, ModLayout layout, IReadOnlyList<ManualReviewReason> manualReviewReasons)
    {
        ModDraft = modDraft;
        Files = files;
        PreviewImagePath = previewImagePath;
        SourcePath = sourcePath;
        Layout = layout;
        ManualReviewReasons = manualReviewReasons;
    }
}
