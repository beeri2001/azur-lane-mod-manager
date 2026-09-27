# Automated tests in the repository

- **Status:** To do
- **Origin:** user, 2026-09-25 ("remind me about the tests, just put it in the backlog")
- **Reminder:** bring this up again at a sensible moment, for example after the next round of quick items

## What

There are no tests in the repo. The checks so far were throwaway console projects in a session scratchpad and shell
scripts (not committed): 28 unit-style checks and about 40 device checks.

## Plan

Add a test project (xUnit, for example `Tests/AzurLaneModManager.Tests`, in the solution) and move the throwaway checks
into it:

- the event bus: delivery, unsubscribing, exact types, a throwing handler, main-thread delivery, async handlers,
  concurrency
- the commands and `ViewModelBase` in `AzurLaneModManager.Mvvm`
- the catalog store's first-use lock: many callers on a new database, and a failing setup
- `ModFolderLayout`: path rules such as `..` and the removed `AssetBundles` level
- the Api's `remove` order
- the Api's draft endpoints: 62 checks and a restart run, described in [api-draft-tests.md](api-draft-tests.md)

## What does not convert

The device runs (MuMu, the phone: sync, discovery, the UI click-through) need Android, so they stay outside the repo as
scripts for now; decide later whether to keep them in the repo (for example a `Testing/` folder with a README). Parts of
the sync suite could become xUnit tests if the sync core moved out of the Android project into a platform-neutral
library, so it can run against the Api in-process. That would be a refactor and a separate decision.
