using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.Api.PrototypingApp.Importing;

/// <summary>
/// Keeps the files of the mods an <see cref="ImportPlan"/> proposes in the Api's library storage and adds the mods to
/// the catalog, without the Api running. A test tool behind the import command (for building test catalogs): the
/// DesktopApp's review screen and the Api's draft endpoints are the real way in. Mods that need a manual review are left
/// out, since nobody reviews them here. Importing the same plan again skips the mods the catalog already has (by name).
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

    /// <summary>
    /// Imports the mods of a <paramref name="plan"/> created by <see cref="ImportPlanner"/>.
    /// </summary>
    /// <param name="plan">The plan whose mods are imported.</param>
    /// <param name="progress">Told the result of each mod as soon as it is known.</param>
    /// <param name="cancellationToken">Passed to every catalog call and file copy of the import.</param>
    public async Task<ImportReport> ImportAsync(ImportPlan plan, IProgress<ModImportResult> progress, CancellationToken cancellationToken = default)
    {
        List<ModImportResult> results = [];

        foreach (ProposedMod proposedMod in plan.Mods)
        {
            ModImportResult result = await ImportModAsync(proposedMod, cancellationToken);
            results.Add(result);
            progress.Report(result);
        }

        return new ImportReport(results);
    }

    private async Task<ModImportResult> ImportModAsync(ProposedMod proposedMod, CancellationToken cancellationToken)
    {
        if (proposedMod.ManualReviewReasons.Count > 0)
            return new ModImportResult(proposedMod, ModImportOutcome.NeedsReview, null, null);

        if (await _modCatalogStore.ModNameExistsAsync(proposedMod.ModDraft.Name, cancellationToken))
            return new ModImportResult(proposedMod, ModImportOutcome.AlreadyInCatalog, null, null);

        try
        {
            Mod mod = await StoreModAsync(proposedMod, cancellationToken);
            return new ModImportResult(proposedMod, ModImportOutcome.Imported, mod, null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return new ModImportResult(proposedMod, ModImportOutcome.Failed, null, exception);
        }
    }

    private async Task<Mod> StoreModAsync(ProposedMod proposedMod, CancellationToken cancellationToken)
    {
        ModDraftStart draft = proposedMod.ModDraft;
        DateTime now = DateTime.UtcNow;
        Mod mod = new Mod
        {
            Id = Guid.NewGuid(),
            Name = draft.Name,
            Description = draft.Description,
            Authors = draft.Authors.ToList(),
            Source = draft.Source,
            Category = draft.Category,
            SubCategory = draft.SubCategory,
            ShipIds = draft.ShipIds.ToList(),
            Tags = draft.Tags.ToList(),
            PreviewPlacement = draft.PreviewPlacement.Copy(),
            ImportedAt = now,
            LastChangedAt = now,
            Revision = 1
        };

        try
        {
            // The planner placed every file of a planned mod, so each has its target path.
            foreach (ProposedFile proposedFile in proposedMod.Files)
            {
                string targetPath = proposedFile.TargetPath!;
                (string hash, long length) = await _modLibraryStorage.SaveFileAsync(mod, targetPath, proposedFile.SourcePath, cancellationToken);

                mod.Files.Add(new ModFile { Id = Guid.NewGuid(), ModId = mod.Id, TargetPath = targetPath, ContentHash = hash, ContentLength = length });
            }

            if (proposedMod.PreviewImagePath is not null)
            {
                _modLibraryStorage.SavePreview(mod, proposedMod.PreviewImagePath);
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
