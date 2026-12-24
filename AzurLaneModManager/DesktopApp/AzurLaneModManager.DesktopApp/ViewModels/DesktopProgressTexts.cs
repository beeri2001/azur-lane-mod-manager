using AzurLaneModManager.DesktopApp.ApiIntegration.FetchableResources;
using AzurLaneModManager.DesktopApp.GameFileImport;
using AzurLaneModManager.DesktopApp.ModEditing.Results;
using AzurLaneModManager.DesktopApp.ModExport;
using AzurLaneModManager.DesktopApp.ModUpload;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Progress.Snapshots;
using AzurLaneModManager.Progress.Ui;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The progress window's texts for the jobs of the desktop app's features: the upload of reviewed mods and the export of mods, each with how many mods are done and
///  which one it works on, the save of an edited mod and the download of the files from Android, each with how many files are done and which one, and deleting
///  several mods, with how many are done.
/// The mod server's fetch of its online resources only says what the mod server is busy with.
/// </summary>
public sealed class DesktopProgressTexts : IProgressTexts
{
    private static readonly IReadOnlyDictionary<Enum, string> TitlesByKind = new Dictionary<Enum, string>
    {
        [ModUploadProgressKind.Upload] = DisplayableText.Progress.UploadingMods,
        [ModEditProgressKind.Save] = DisplayableText.Progress.SavingMod,
        [ModEditProgressKind.Delete] = DisplayableText.Progress.DeletingMods,
        [ModExportProgressKind.Export] = DisplayableText.Progress.ExportingMods,
        [GameFileImportProgressKind.Download] = DisplayableText.Progress.DownloadingGameFiles,
        [FetchableResourceProgressKind.Refresh] = DisplayableText.Progress.UpdatingOnlineResources
    };

    // The jobs whose steps are files, not mods.
    private static readonly IReadOnlySet<Enum> FileJobKinds = new HashSet<Enum>
    {
        ModEditProgressKind.Save,
        GameFileImportProgressKind.Download
    };

    private readonly ModUploadService _modUploadService;
    private readonly ModExportService _modExportService;

    public DesktopProgressTexts(ModUploadService modUploadService, ModExportService modExportService)
    {
        _modUploadService = modUploadService;
        _modExportService = modExportService;
    }

    public string DescribeOperation(ProgressSnapshot operation) =>
        TitlesByKind.GetValueOrDefault(operation.Kind, DisplayableText.Progress.UnknownJob);

    public string? DescribeCount(ProgressSnapshot operation)
    {
        if (operation.TotalCount == 0)
            return null;

        return FileJobKinds.Contains(operation.Kind)
            ? DisplayableText.Progress.FileCount(operation.DoneCount, operation.TotalCount)
            : DisplayableText.Progress.ModCount(operation.DoneCount, operation.TotalCount);
    }

    /// <summary>
    /// The detail line for <paramref name="operation"/>'s current step, naming the mod or the file it works on, or null when there is nothing to name.
    /// The upload's steps carry the id the upload gave each mod, by which it knows the mod's name, and the export's the mod's own id; a save's steps carry the game
    ///  path of the file they send, or none for the preview, and the download's the game path of the file it downloads.
    /// Tagging or deleting several mods shows only the count, and the fetch of the online resources, which has no steps, always the same line.
    /// </summary>
    public string? DescribeDetail(ProgressSnapshot operation)
    {
        if (Equals(operation.Kind, FetchableResourceProgressKind.Refresh))
            return DisplayableText.Progress.ModServerFetchingShipAndSkinLists;

        ProgressStepSnapshot? step = operation.CurrentStep;
        if (step is null)
            return null;

        if (Equals(operation.Kind, ModEditProgressKind.Save))
            return step.FilePath is null ? DisplayableText.Progress.UploadingPreview : DisplayableText.Progress.UploadingFile(step.FilePath);

        if (Equals(operation.Kind, GameFileImportProgressKind.Download))
            return step.FilePath is null ? null : DisplayableText.Progress.DownloadingFile(step.FilePath);

        if (step.ModId is not Guid modId)
            return null;

        if (Equals(operation.Kind, ModUploadProgressKind.Upload))
        {
            string? uploadedName = _modUploadService.FindModName(modId);
            return uploadedName is null ? null : DisplayableText.Progress.Uploading(uploadedName);
        }

        if (Equals(operation.Kind, ModExportProgressKind.Export))
        {
            string? exportedName = _modExportService.FindModName(modId);
            return exportedName is null ? null : DisplayableText.Progress.Exporting(exportedName);
        }

        return null;
    }
}
