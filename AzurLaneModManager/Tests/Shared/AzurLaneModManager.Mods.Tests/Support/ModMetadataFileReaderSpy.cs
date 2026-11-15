using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.MetadataFiles;
using AzurLaneModManager.Mods.Previews;

namespace AzurLaneModManager.Mods.Tests.Support;

/// <summary>
/// The metadata file reader with the checks only the tests need, so the reader itself has none of them.
/// </summary>
internal sealed class ModMetadataFileReaderSpy : ModMetadataFileReader
{
    public ModMetadataFileReaderSpy(ModDirectoryLayout modDirectoryLayout)
        : base(modDirectoryLayout)
    {
    }

    /// <summary>
    /// Whether <paramref name="directory"/> holds a metadata file, that is, whether it is a mod in the suite's own format.
    /// </summary>
    public bool HasMetadataFile(string directory) =>
        File.Exists(Path.Combine(directory, ModMetadataFile.FileName));
}
