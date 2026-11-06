using AzurLaneModManager.Bundles.Identity;

namespace AzurLaneModManager.DesktopApp.ModEditing.Details;

/// <summary>
/// A file to add to a mod on this PC, with what its bundle says about itself.
/// </summary>
public sealed class AddedFileReading
{
    public string SourcePath { get; }

    public UnityBundleReading Reading { get; }

    public AddedFileReading(string sourcePath, UnityBundleReading reading)
    {
        SourcePath = sourcePath;
        Reading = reading;
    }
}
