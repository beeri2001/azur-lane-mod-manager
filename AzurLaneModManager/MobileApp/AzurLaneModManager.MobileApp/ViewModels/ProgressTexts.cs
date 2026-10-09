using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModSync;
using AzurLaneModManager.MobileApp.Prototyping;
using AzurLaneModManager.Progress;
using AzurLaneModManager.Progress.Ui;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The progress window's texts for the jobs of the mobile app's features. Only the sync shows a count: the files it
/// downloads. The other jobs show only their bar.
/// </summary>
public sealed class ProgressTexts : IProgressTexts
{
    private static readonly Dictionary<Enum, string> TitlesByKind = new Dictionary<Enum, string>
    {
        [ModSyncProgressKind.Sync] = DisplayableText.Progress.SyncingLibrary,
        [ModInstallProgressKind.Install] = DisplayableText.Progress.InstallingMod,
        [ModInstallProgressKind.Uninstall] = DisplayableText.Progress.UninstallingMod,
        [ModInstallProgressKind.VerifyInstalled] = DisplayableText.Progress.CheckingInstalledMods,
        // Temporary, removed with the test-job button before the redesign is merged.
        [FakeProgressKind.TestJob] = "Test job"
    };

    public string DescribeOperation(ProgressSnapshot operation) =>
        TitlesByKind.GetValueOrDefault(operation.Kind, DisplayableText.Progress.UnknownJob);

    public string? DescribeCount(ProgressSnapshot operation)
    {
        if (operation.Kind is not ModSyncProgressKind.Sync)
            return null;

        ProgressSnapshot? downloads = operation.Groups.FirstOrDefault(group => group.Kind is ModSyncProgressKind.Downloads);
        if (downloads is null || downloads.TotalCount == 0)
            return null;

        return DisplayableText.Progress.FileCount(downloads.DoneCount, downloads.TotalCount);
    }
}
