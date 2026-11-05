using System.Text.Json;

namespace AzurLaneModManager.Mods.MetadataFiles;

/// <summary>
/// Writes a <see cref="ModMetadataFile"/> into a mod's directory, as <see cref="ModMetadataFile.FileName"/>.
/// </summary>
public sealed class ModMetadataFileWriter
{
    /// <summary>
    /// Write <paramref name="file"/> into <paramref name="modDirectory"/>, which must exist; a metadata file there is
    /// replaced.
    /// </summary>
    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The file may not be written.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task WriteAsync(string modDirectory, ModMetadataFile file, CancellationToken cancellationToken)
    {
        await using FileStream stream = File.Create(Path.Combine(modDirectory, ModMetadataFile.FileName));
        await JsonSerializer.SerializeAsync(stream, file, ModMetadataFile.JsonOptions, cancellationToken);
    }
}
