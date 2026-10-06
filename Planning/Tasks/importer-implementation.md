# Implement the new importer

- **Design:** [../importer.md](../importer.md); backlog item [importer-format-detection.md](../Backlog/importer-format-detection.md)
- **Branch:** `feature/importer`, on top of the tests commit (the cloud work ended, so this is done locally). The tests
  and the importer are merged together, once every test passes.
- **Status:** Done (2026-10-04), reviewed locally: every importer test passes
- **Needs first:** [importer-tests.md](importer-tests.md) done (2026-10-02). The type names changed in its review
  (`ImportIssue` for the design's "finding", `ManualReviewReason`, `ProposedMod.ModDraft`); the rules settled while
  writing the tests are in [../importer.md](../importer.md), "Settled while writing the tests".

## Goal

`ImportPlanner.Plan` works: it walks a directory or a file and returns the import plan the design describes. Every
importer test from the previous task passes.

## Decisions

- **The tests are the specification.** Do not change a test to make it pass. When a test looks wrong (it contradicts the
  design, or two tests contradict each other), stop and ask the user first, saying which test and why (user,
  2026-10-03: always consult before changing a test).
- **The public shape stays as the test task made it.** Anything new is `internal`.
- **Internal structure** (the design's "How it works"):
  - one walk that records every file with its kind;
  - a list of recognizers tried from the most specific to the most general: mod directory, variants, loose game directory,
    merged dump, loose bundle. A directory that no recognizer claims is searched further.
  - each recognizer is its own class behind one small internal interface, in a directory `Recognizers/` (namespace
    `AzurLaneModManager.Importing.Recognizers`); the walk, the base-name rule and the known game directories go in
    `Planning/`, next to `ImportPlanner`;
  - the bundle base-name rule and the known game directories are their own small internal classes.
  - Changed during the review (user, 2026-10-04): the walk, the rules and the plan building got directories (and
    namespaces) of their own, `Planning/` holds only the public shape, and the old formats moved to `Formats/`; see
    "Code structure" in [../importer.md](../importer.md).
  The exact shapes are up to you, within `CLAUDE.md`'s rules. Two worth repeating here: LINQ in query syntax, and
  readonly dictionaries or sets for fixed lookups.
- **Reuse** what the old `TypedBundleFoldersFormat` already has right: the known game directories, trailing `[tags]`, the
  ship name before ` - `, and the preview choice. Copy the logic into the new classes; do not make the new code depend on
  the old formats, which are removed later.
- **Names and sizes only:** never open a file's contents, and never write, move or delete anything.
- **Cancellation:** check the token while walking (per directory is enough) and throw `OperationCanceledException`.
- **Performance:** a real mod-pack has about 20,000 files. The walk reads each directory once, and no recognizer may walk the
  same subtree again for every file.

## Steps

1. Implement the walk and the file kinds.
2. Implement the recognizers one at a time, running the importer tests after each, in the order of the scenario groups
   (single mods, mod-packs, variants, dumps, things that are not part of a mod, invalid, plan-wide).
3. The loose-bundle naming rule (file name; directory name added on a clash) and `NameNotUnique` run last, over the whole
   plan.

## Out of scope

- Changing the tests.
- The old formats, `ModImporter` and the Api's `import` command: they stay as they are.
- The DesktopApp's import screen, and uploading through the draft endpoints.
- Reading bundle contents.

## Done when

- `dotnet build Tests/AzurLaneModManager.Tests` succeeds with zero warnings, and so does
  `dotnet build AzurLaneModManager.Importing`.
- `dotnet test Tests/AzurLaneModManager.Tests` passes completely, three runs in a row.
- The branch `cloud/feature/importer` is pushed, with commit messages in the style of `CLAUDE.md`.

## Docs

- [../importer.md](../importer.md): status "Built: `ImportPlanner`; the DesktopApp's import screen and retiring the old
  formats are next".
- [../Backlog/importer-format-detection.md](../Backlog/importer-format-detection.md) and
  [../Backlog/README.md](../Backlog/README.md): status "Planner built", same wording.
- [README.md](README.md) in this directory: this task's status becomes "Done, waiting for review".
