using AzurLaneModManager.DesktopApp.Uploads;

namespace AzurLaneModManager.DesktopApp.ViewModels.Import;

/// <summary>
/// One mod whose upload failed, as the import's start lists it until it is uploaded or forgotten.
/// </summary>
public sealed class FailedUploadItem
{
    public FailedUpload FailedUpload { get; }

    public string Name => FailedUpload.ProposedMod.ModDraft.Name;

    /// <summary>
    /// Why it was not uploaded.
    /// </summary>
    public string Reason { get; }

    public FailedUploadItem(FailedUpload failedUpload, string reason)
    {
        FailedUpload = failedUpload;
        Reason = reason;
    }
}
