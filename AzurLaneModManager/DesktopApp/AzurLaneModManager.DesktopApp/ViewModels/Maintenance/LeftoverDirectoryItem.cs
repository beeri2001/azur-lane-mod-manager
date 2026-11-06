using AzurLaneModManager.ApiContract.StaleDirectories;
using AzurLaneModManager.DisplayedTexts;

namespace AzurLaneModManager.DesktopApp.ViewModels.Maintenance;

/// <summary>
/// One leftover directory on the maintenance page: its name, and its files and their size.
/// </summary>
public sealed class LeftoverDirectoryItem
{
    public string Name { get; }

    public string Detail { get; }

    public LeftoverDirectoryItem(StaleDirectoryInfo directory)
    {
        Name = directory.Name;

        Detail = DisplayableText.Desktop.LeftoverDirectoryDetail(directory.FileCount, directory.TotalBytes);
    }
}
