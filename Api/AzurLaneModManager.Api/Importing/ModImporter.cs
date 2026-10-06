using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Data;
using AzurLaneModManager.Importing.Formats;
using AzurLaneModManager.Importing.Models.Formats;

namespace AzurLaneModManager.Api.Importing;

/// <summary>
/// Reads mods from a folder with one of the formats, keeps their files in the library storage and adds them to the
/// catalog. Running it again on the same folder skips the mods the catalog already has (by name).
/// </summary>
public sealed class ModImporter
{
    private readonly ModCatalogStore _modCatalogStore;
    private readonly ModLibraryStorage _modLibraryStorage;

    public ModImporter(ModCatalogStore modCatalogStore, ModLibraryStorage modLibraryStorage)
    {
        _modCatalogStore = modCatalogStore;
        _modLibraryStorage = modLibraryStorage;
    }

    /// <param name="progress">Told about each mod as it is handled, one line each.</param>
    public async Task<ImportReport> ImportAsync(IModFolderFormat format, string rootFolder, IProgress<string> progress, CancellationToken cancellationToken = default)
    {
        ImportReport report = new();

        foreach (DiscoveryResult result in format.Discover(rootFolder))
        {
            if (result.Kind == DiscoveryResultKind.Invalid)
            {
                report.InvalidMods++;
                progress.Report($"INVALID (not imported): {result.Folder}: {result.Message}");
                continue;
            }

            if (result.Kind == DiscoveryResultKind.Skipped)
            {
                report.SkippedFolders++;
                progress.Report($"skipped: {result.Folder}: {result.Message}");
                continue;
            }

            DiscoveredMod discoveredMod = result.Mod!;

            if (await _modCatalogStore.ModNameExistsAsync(discoveredMod.Name, cancellationToken))
            {
                report.SkippedExistingMods++;
                progress.Report($"skipped (already in the catalog): {discoveredMod.Name}");
                continue;
            }

            try
            {
                Mod mod = await StoreModAsync(discoveredMod, cancellationToken);
                report.ImportedMods++;
                report.ImportedFiles += mod.Files.Count;
                report.ImportedBytes += mod.Files.Sum(file => file.ContentLength);
                progress.Report($"imported: {mod.Name} [{mod.Category}{(mod.SubCategory is null ? string.Empty : $"/{mod.SubCategory}")}], {mod.Files.Count} file(s)");
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                report.FailedMods++;
                progress.Report($"FAILED: {discoveredMod.Name}: {exception.Message}");
            }
        }

        return report;
    }

    private async Task<Mod> StoreModAsync(DiscoveredMod discoveredMod, CancellationToken cancellationToken)
    {
        DateTime now = DateTime.UtcNow;
        Mod mod = new()
        {
            Id = Guid.NewGuid(),
            Name = discoveredMod.Name,
            Category = discoveredMod.Category,
            SubCategory = discoveredMod.SubCategory,
            Tags = discoveredMod.Tags.ToList(),
            CharacterOrShip = discoveredMod.CharacterOrShip,
            ImportedAt = now,
            LastChangedAt = now,
            Revision = 1
        };

        try
        {
            foreach (DiscoveredFile discoveredFile in discoveredMod.Files)
            {
                (string hash, long length) = await _modLibraryStorage.SaveFileAsync(mod, discoveredFile.TargetPath, discoveredFile.SourcePath, cancellationToken);

                mod.Files.Add(new ModFile { Id = Guid.NewGuid(), ModId = mod.Id, TargetPath = discoveredFile.TargetPath, ContentHash = hash, ContentLength = length });
            }

            if (discoveredMod.PreviewImagePath is not null)
            {
                _modLibraryStorage.SavePreview(mod, discoveredMod.PreviewImagePath);
                mod.HasPreviewImage = true;
            }

            await _modCatalogStore.AddModAsync(mod, cancellationToken);
            return mod;
        }
        catch
        {
            // Whatever was copied so far goes, so a failed import leaves nothing behind.
            _modLibraryStorage.DeleteMod(mod);

            throw;
        }
    }
}
