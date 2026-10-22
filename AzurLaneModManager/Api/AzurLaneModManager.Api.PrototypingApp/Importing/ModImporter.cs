using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Planning;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;

namespace AzurLaneModManager.Api.PrototypingApp.Importing;

/// <summary>
/// Keeps the files of the mods an <see cref="ImportPlan"/> proposes in the Api's library storage and adds the mods to
/// the catalog, without the Api running. A test tool behind the import command (for building test catalogs): the
/// DesktopApp's review screen and the Api's draft endpoints are the real way in. Mods that need a manual review are left
/// out, since nobody reviews them here, except that a <see cref="GameDirectoryChoice"/> can stand in for choosing the
/// game directory. Importing the same plan again skips the mods the catalog already has (by name).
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
    /// Imports the mods of a <paramref name="plan"/> made by <see cref="ImportPlanner"/>.
    /// </summary>
    /// <param name="plan">The plan whose mods are imported.</param>
    /// <param name="gameDirectoryChoice">
    /// Where the files with an unknown game directory go, and the category of their mods; only for mods that need no other
    /// review. Null leaves those mods out.
    /// </param>
    /// <param name="progress">Told the result of each mod as soon as it is known.</param>
    /// <param name="cancellationToken">Passed to every catalog call and file copy of the import.</param>
    public async Task<ImportReport> ImportAsync(ImportPlan plan, GameDirectoryChoice? gameDirectoryChoice, IProgress<ModImportResult> progress, CancellationToken cancellationToken = default)
    {
        List<ModImportResult> results = [];

        foreach (ProposedMod proposedMod in plan.Mods)
        {
            ModImportResult result = await ImportModAsync(proposedMod, gameDirectoryChoice, cancellationToken);
            results.Add(result);
            progress.Report(result);
        }

        return new ImportReport(results);
    }

    private async Task<ModImportResult> ImportModAsync(ProposedMod proposedMod, GameDirectoryChoice? gameDirectoryChoice, CancellationToken cancellationToken)
    {
        bool needsGameDirectoryOnly = proposedMod.ManualReviewReasons.SequenceEqual([ManualReviewReason.GameDirectoryUnknown]);

        // The choice is used only for the mods that need it, and only when it is all they need.
        GameDirectoryChoice? choiceForMod = needsGameDirectoryOnly ? gameDirectoryChoice : null;

        if (proposedMod.ManualReviewReasons.Count > 0 && choiceForMod is null)
            return new ModImportResult(proposedMod, ModImportOutcome.NeedsReview, null, null);

        if (await _modCatalogStore.ModNameExistsAsync(proposedMod.ModDraft.Name, cancellationToken))
            return new ModImportResult(proposedMod, ModImportOutcome.AlreadyInCatalog, null, null);

        try
        {
            Mod mod = await StoreModAsync(proposedMod, choiceForMod, cancellationToken);
            return new ModImportResult(proposedMod, ModImportOutcome.Imported, mod, null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return new ModImportResult(proposedMod, ModImportOutcome.Failed, null, exception);
        }
    }

    private async Task<Mod> StoreModAsync(ProposedMod proposedMod, GameDirectoryChoice? gameDirectoryChoice, CancellationToken cancellationToken)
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
            // The planner leaves the category open while a game directory is unknown.
            Category = gameDirectoryChoice is null ? draft.Category : gameDirectoryChoice.Category,
            SubCategory = gameDirectoryChoice is null ? draft.SubCategory : null,
            CharacterOrShip = draft.CharacterOrShip,
            Tags = draft.Tags.ToList(),
            PreviewPlacement = draft.PreviewPlacement.Copy(),
            ImportedAt = now,
            LastChangedAt = now,
            Revision = 1
        };

        try
        {
            foreach (ProposedFile proposedFile in proposedMod.Files)
            {
                string targetPath = GetTargetPath(proposedFile, gameDirectoryChoice);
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

    // A file's own target path, or, when its game directory is unknown, the path in the chosen one. A mod gets here only
    // with a choice when one of its files has no known game directory.
    private static string GetTargetPath(ProposedFile proposedFile, GameDirectoryChoice? gameDirectoryChoice)
    {
        if (proposedFile.TargetPath is not null)
            return proposedFile.TargetPath;

        ProposedFile placedFile = new ProposedFile(proposedFile.SourcePath, proposedFile.FileName, gameDirectoryChoice!.GameDirectory);
        return placedFile.TargetPath!;
    }
}
