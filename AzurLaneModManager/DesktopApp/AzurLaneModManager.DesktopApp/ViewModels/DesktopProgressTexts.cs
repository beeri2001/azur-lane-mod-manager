using AzurLaneModManager.DesktopApp.ApiIntegration.Uploading;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Progress.Ui;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The progress window's texts for the jobs of the desktop app's features: for now the upload of reviewed mods, with how
/// many mods are done and which one is being uploaded.
/// </summary>
public sealed class DesktopProgressTexts : IProgressTexts
{
    private static readonly IReadOnlyDictionary<Enum, string> TitlesByKind = new Dictionary<Enum, string>
    {
        [ModUploadProgressKind.Upload] = DisplayableText.Progress.UploadingMods
    };

    private readonly ModUploadService _modUploadService;

    public DesktopProgressTexts(ModUploadService modUploadService)
    {
        _modUploadService = modUploadService;
    }

    public string DescribeOperation(ProgressSnapshot operation) =>
        TitlesByKind.GetValueOrDefault(operation.Kind, DisplayableText.Progress.UnknownJob);

    public string? DescribeCount(ProgressSnapshot operation) =>
        operation.TotalCount == 0 ? null : DisplayableText.Progress.ModCount(operation.DoneCount, operation.TotalCount);

    // The upload's steps carry the id the upload gave each mod, by which it knows the mod's name.
    public string? DescribeDetail(ProgressSnapshot operation)
    {
        ProgressStepSnapshot? step = operation.CurrentStep;
        if (step?.ModId is not Guid stepId)
            return null;

        string? modName = _modUploadService.FindModName(stepId);
        return modName is null ? null : DisplayableText.Progress.Uploading(modName);
    }
}
