// In the metadata files' own namespace, so the tests that read metadata files have it without another using.
namespace AzurLaneModManager.Mods.MetadataFiles;

/// <summary>
/// What only the tests ask of a <see cref="ModMetadataFileReading"/>, so the reading itself has none of it.
/// </summary>
public static class ModMetadataFileReadingExtensions
{
    extension(ModMetadataFileReading reading)
    {
        /// <summary>
        /// Whether the mod can be taken as the file describes it.
        /// </summary>
        public bool IsValid => reading.File is not null && reading.Issues.Count == 0;
    }
}
