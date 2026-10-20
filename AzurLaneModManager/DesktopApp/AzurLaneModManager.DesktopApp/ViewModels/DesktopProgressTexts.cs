using AzurLaneModManager.DesktopApp.ModEditing;
using AzurLaneModManager.DesktopApp.ModUpload;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Progress.Ui;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The progress window's texts for the jobs of the desktop app's features: the upload of reviewed mods, with how many mods
/// are done and which one is being uploaded, the save of an edited mod, with how many files are sent and which one, and
/// adding a tag to or deleting several mods, with how many are done.
/// </summary>
public sealed class DesktopProgressTexts : IProgressTexts
{
    private static readonly IReadOnlyDictionary<Enum, string> TitlesByKind = new Dictionary<Enum, string>
    {
        [ModUploadProgressKind.Upload] = DisplayableText.Progress.UploadingMods,
        [ModEditProgressKind.Save] = DisplayableText.Progress.SavingMod,
        [ModEditProgressKind.AddTag] = DisplayableText.Progress.AddingTag,
        [ModEditProgressKind.Delete] = DisplayableText.Progress.DeletingMods
    };

    private readonly ModUploadService _modUploadService;

    public DesktopProgressTexts(ModUploadService modUploadService)
    {
        _modUploadService = modUploadService;
    }

    public string DescribeOperation(ProgressSnapshot operation) =>
        TitlesByKind.GetValueOrDefault(operation.Kind, DisplayableText.Progress.UnknownJob);

    public string? DescribeCount(ProgressSnapshot operation)
    {
        if (operation.TotalCount == 0)
            return null;

        return Equals(operation.Kind, ModEditProgressKind.Save)
            ? DisplayableText.Progress.FileCount(operation.DoneCount, operation.TotalCount)
            : DisplayableText.Progress.ModCount(operation.DoneCount, operation.TotalCount);
    }

    // The upload's steps carry the id the upload gave each mod, by which it knows the mod's name; a save's steps carry
    // the game path of the file they send, or none for the preview. Tagging or deleting several mods shows only the count.
    public string? DescribeDetail(ProgressSnapshot operation)
    {
        ProgressStepSnapshot? step = operation.CurrentStep;
        if (step is null || !Equals(operation.Kind, ModUploadProgressKind.Upload) && !Equals(operation.Kind, ModEditProgressKind.Save))
            return null;

        if (Equals(operation.Kind, ModEditProgressKind.Save))
            return step.FilePath is null ? DisplayableText.Progress.UploadingPreview : DisplayableText.Progress.UploadingFile(step.FilePath);

        if (step.ModId is not Guid stepId)
            return null;

        string? modName = _modUploadService.FindModName(stepId);
        return modName is null ? null : DisplayableText.Progress.Uploading(modName);
    }
}
