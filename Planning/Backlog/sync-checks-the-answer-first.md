# The sync stores a mod with an invalid file path before it notices

- **Status:** Done (2026-11-30): the sync checks the whole mod list first; an invalid mod is skipped, the others sync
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
- Installing checks `LocalModStorage.IsFullyPresent` first, which is false for a mod with an invalid path, so the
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

## Done (2026-11-30)

The user, 2026-11-30, before going public: the sync checks the whole answer first, and an invalid mod is skipped and
shown as failed while the other mods still sync.

- `ModSyncService` checks every mod's file paths with `ModDirectoryLayout.GetRelativeFilePath` before it changes the
  phone's catalog. A mod with a refused path is left out: a new one is not added, a changed one stays at the version the
  phone already has (it is still on the Api, so it is not removed either), and none of its files are downloaded.
- The sync ends as `Failed` with the new `ModSyncFailure.ModsSkipped` and a result, like `FilesFailed`;
  `ModSyncResult.SkippedModCount` says how many. `ModsSkipped` wins when files failed too.
- The home page's sync card shows "Some mods skipped" with "1 mod skipped · invalid data from mod server", or
  "1 mod skipped · 2 files not downloaded" when files failed too. It offers no retry: a retry gets the same answer.
- An unreadable answer still fails the whole sync with `InvalidAnswer`.
- Tests: `FailureTests` checks a new invalid mod, a changed invalid mod and an invalid mod together with a failed file;
  the old test that expected `InvalidAnswer` is replaced.
