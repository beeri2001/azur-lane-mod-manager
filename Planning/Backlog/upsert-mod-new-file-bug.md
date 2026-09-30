# Updating a mod that gained a file fails

- **Status:** Fixed (2026-09-30), found the same day
- **Origin:** found by the tests for the shared libraries (`ModCatalogStoreTests`)
- **Related:** [automated-tests.md](automated-tests.md), [import-and-remove-through-the-api.md](import-and-remove-through-the-api.md)

## What

`ModCatalogStore.UpsertModAsync` throws `DbUpdateConcurrencyException` when the new version of an existing mod has a file
the stored mod does not have yet. `UpdateMod` adds that file with `existingMod.Files.Add(updatedFile)`. The file already
has its `Guid` id, so EF Core's change tracker treats it as an existing row that was changed (`Modified`) instead of a new
one (`Added`), and `SaveChangesAsync` sends an `UPDATE` for a row that is not there instead of an `INSERT`.

Metadata changes and changed or removed files work; only a file that is new to the mod fails.

## Where it matters

The phone's `ModSyncService` calls `UpsertModAsync` for every mod whose `Revision` changed on the Api. As soon as a mod can
be edited on the Api and gets a file added, the phone's sync fails on that mod. Nothing changes a mod's files on the Api
yet (editing is still open in [import-and-remove-through-the-api.md](import-and-remove-through-the-api.md)), so it has not
happened in practice.

## Fix

`UpdateMod` now adds a file that is new to the mod through the context (`database.ModFiles.Add(updatedFile)`), so EF
Core inserts it. The test `ModCatalogStoreTests.UpsertUpdatesAnExistingModsMetadataAndFilesButLeavesInstallStateAlone`
covers it (a kept file with new contents, a removed file, an added file, the install state left alone) and is no longer
skipped. It could not be reproduced through the app yet, since mods cannot be edited on the Api.
