# The sync stores a mod with an invalid file path before it notices

- **Status:** Decided (2026-10-07): stays as it is; look at it again when the suite is first released
- **Origin:** found by the sync tests, 2026-10-07 (`FailureTests.APathThatLeavesTheModsDirectoryIsAnInvalidAnswerAndNothingIsWrittenOutside`)
- **Related:** [automated-tests.md](automated-tests.md), [version-match-check.md](version-match-check.md),
  [../Tasks/tests-mod-sync.md](../Tasks/tests-mod-sync.md)

## What

When the Api's mod list names a file path that leaves the mod's directory (for example `AssetBundles/../../outside`),
`ModSyncService` updates the phone's catalog first and only then builds the local paths for the downloads. Building the
path throws `InvalidDataException`, and the sync ends as `Failed` with `InvalidAnswer`. By then the mod, with its invalid
path, is already saved in the phone's catalog.

## Why it is not a security problem

Nothing is ever written outside the intended directories:

- Every local path goes through `ModDirectoryLayout.GetRelativeFilePath`, which refuses `..`, `.`, empty segments and
  `:` before a path is built. The test checks that nothing is written outside the phone's mod library.
- Installing checks `LocalModStorageService.IsFullyPresent` first, which is false for a mod with an invalid path, so the
  mod can never be installed.
- The Shizuku file writer checks every game path with `AzurLaneFilePathGuard.ValidateForChange` as well.

The Api itself refuses such paths when a draft starts (`ModDraftService.CheckFilePaths`).

## Decision

The user, 2026-10-07: the Api's own endpoints never store such a path, so it can only come from an Api catalog changed by
hand. Then it is fine for the phone to receive the invalid value: the checks above make sure the file is never
downloaded or installed, and the mod's state on the phone shows that. No change to the sync.

A different version of the Api sending other paths is not a concern while nothing of the suite is released. It comes back
with the first release, together with the [version match check](version-match-check.md). If the sync should then check
the whole answer before changing the catalog, the open point is whether an invalid mod fails the whole sync or is
skipped while the other mods sync.
