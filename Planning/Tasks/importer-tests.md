# Tests for the new importer (written before the importer)

- **Design:** [../importer.md](../importer.md); backlog item [importer-format-detection.md](../Backlog/importer-format-detection.md)
- **Branch:** `feature/importer`, created from `feature/tests-and-planning` (the cloud work ended, so this task was done
  locally). It is not merged on its own (its tests are red on purpose): the implementation continues on the same branch,
  and both are merged together once everything passes.
- **Status:** Done (2026-10-02). The tests are one commit, made without `Scripts/validate-commit.ps1` because they fail
  on purpose (user, 2026-10-02); it was checked locally that the project builds, every importer test fails with
  `NotImplementedException` and every other test passes. The type names changed during the review, see "Decisions".
- **Needs first:** [tests-core-mvvm-data.md](tests-core-mvvm-data.md) merged into `cloud/develop` (the test project exists)
- **Followed by:** [importer-implementation.md](importer-implementation.md), which makes these tests pass

## Goal

The new importer is built test-first. This task adds the importer's public shape (the plan it returns) with an
`ImportPlanner` that is not implemented yet, and writes the tests for all 23 scenarios in the design, so they compile and
fail. A second task then implements the planner until they pass. The tests are the specification: write them from the
design, not from what an implementation would find easy.

## Decisions

- **The public shape** goes into `AzurLaneModManager.Importing`, in a new directory `Planning/` (namespace
  `AzurLaneModManager.Importing.Planning`). The old formats stay untouched at the project root (they are removed later,
  together with the Api's `import` command; since 2026-10-04 they are in `Formats/`, see "Code structure" in the
  design). Exactly these types, each in its own file, with doc
  comments; properties are get-only and set through a normal constructor (no primary constructors, no positional
  records, see `CLAUDE.md`):
  - `ImportPlanner`: `public ImportPlan Plan(string path, CancellationToken cancellationToken = default)`. The path is
    a directory or a single file; the token lets the DesktopApp stop planning a large mod-pack. Its doc comment lists the
    exceptions in `<exception cref>` tags: `DirectoryNotFoundException`, `FileNotFoundException`,
    `OperationCanceledException`. The body is `throw new NotImplementedException();` in this task.
  - `ImportPlan`: `IReadOnlyList<ProposedMod> Mods`, `IReadOnlyList<ImportIssue> Issues`. Both are in a fixed order
    so a plan is the same on every system: mods by `SourcePath`, then by `ModDraft.Name`; issues by `Path`; files within
    a mod by `TargetPath`, then `SourcePath`. All ordinal comparisons. (File systems list directories in different orders;
    Linux is case-sensitive, the DesktopApp runs on Windows.)
  - `ProposedMod`: `ModDraftStart ModDraft` (Core's existing request class for `POST /mods/drafts`: what gets uploaded,
    so the plan does not repeat the mod's metadata), `IReadOnlyList<ProposedFile> Files` (where each file comes from),
    `string? PreviewImagePath` (the image on disk; the draft only says `HasPreviewImage`), `string SourcePath` (always
    a directory: for a loose bundle the directory holding it), `ModLayout Layout`,
    `IReadOnlyList<ManualReviewReason> ManualReviewReasons` (empty when nothing needs a look).
  - What the planner fills in `ModDraft`: `Name`, `Category`, `SubCategory`, `Tags`, `CharacterOrShip`,
    `HasPreviewImage`, and `FilePaths`. `FilePaths` holds exactly the target paths of the files whose game directory is
    known. A file with an unknown game directory is only in `Files` (with `GameDirectory` null, and the mod has
    `ManualReviewReason.GameDirectoryUnknown`); the DesktopApp adds its path once the user has chosen the directory.
    `Description`, `Source` and `Authors` stay empty: a directory does not tell them.
  - `ProposedFile`: `string SourcePath`, `string FileName`, `string? GameDirectory` (null when unknown, lower case when
    known), and `string? TargetPath` computed as `AssetBundles/<GameDirectory>/<FileName>`, or null when the game directory is
    unknown.
  - `ImportIssue` (the design's "finding"): `string Path` (a file or a directory; an issue on a directory covers every file
    under it), `ImportIssueKind Kind`, `ImportIssueReason Reason`, `string? Detail` (a fact such as the unknown directory's
    name, never display text).
  - Enums, each value explicit and grouped in a `#region` per kind with gaps between the groups (see `CLAUDE.md`):
    `ModLayout` { `ModDirectory`, `Variant` | `LooseGameDirectory`, `MergedDump` | `LooseBundle` };
    `ManualReviewReason` { `SplitFromDump`, `NameNotUnique` | `GameDirectoryUnknown` };
    `ImportIssueKind` { `Ignored`, `NotRecognized` | `Invalid` };
    `ImportIssueReason` { `Note`, `Archive`, `UnknownFileKind` | `NonPrimaryPreview`, `ImageInGameDirectory` |
    `EmptyDirectory`, `NoBundles` | `UnknownGameDirectory`, `DirectoryInGameDirectory` } (`ExtractedSprites` was removed while
    building the importer, 2026-10-04: directories are judged by their contents, see the design).
- Categories and subcategories use today's values: `skin`, `loading-screen`, `login-screen`; `live2d`, `dynamic`,
  `static` (`SkinSubType.ToValue()` in Core).
- **Scenario 20 as a review reason:** a proposed mod whose name is not unique in the plan gets
  `ManualReviewReason.NameNotUnique` (not an issue).
- **Tests go into** `Tests/AzurLaneModManager.Tests/Importing/`: one class per group of scenarios in the design
  (`SingleModTests`, `ModPackTests`, `MixedModPackTests`, `VariantTests`, `DumpTests`, `NotPartOfAModTests`,
  `InvalidModTests`, `PlanTests`, and `PerGameDirectoryModPackTests` for scenarios 24 and 25, added 2026-10-02) plus
  `BundleNameTests` for scenario 13, testing the base-name rule through the planner (a dump that must split a certain
  way), since the rule itself is internal. `OwnFormatTests` is empty until the suite's own export format is designed
  ([export-and-import-own-format.md](../Backlog/export-and-import-own-format.md)).
- **Changed while building the importer** (user, 2026-10-04): loose bundles always have an unknown game directory, so
  scenarios 4 and 7 expect that (the three loose-bundle tests of scenario 4 became one theory), and two tests were
  added for subdirectories in loose game directories (`DumpTests`).
- **Settled while writing the tests:** see "Settled while writing the tests" in [../importer.md](../importer.md).
- **A small tree builder** in `Tests/AzurLaneModManager.Tests/Support/` (`DirectoryTreeBuilder`) makes a scenario's directories
  in a temporary directory: `Bundle("Mod/painting/x")` (a few bytes), `Image("Mod/p.png", size)`,
  `Text("Read me.txt")`, `File("a.rar")`, `EmptyDirectory("Empty")`. Keep it small; the scenarios are what matters.
- **The checks read like the design:** for each scenario, check the proposed mods (the draft's name, category,
  subcategory, tags, ship, `HasPreviewImage` and `FilePaths`; the preview file name, layout, review reasons, and the
  source and target path of every file) and the findings (path relative to
  the test's root, kind, reason, detail). Compare paths relative to the temporary root, with `/`.
- **Scenario 22** ("every file exactly once") is a helper that every scenario test calls on its plan: each file in the
  tree is either in exactly one proposed mod or under exactly one issue's path. A preview image shared by variants
  counts once.
- **Linux and Windows:** the tests run on both (the cloud is Linux, case-sensitive; the user's PC is Windows). Never
  create two names in one directory that only differ in letter case, and compare paths with `/`.
- **Scenario 23** (nothing changes on disk) is its own test on the mixed mod-pack of scenario 8.
- **Expected red:** every importer test fails with `NotImplementedException` after this task. That is the point; do not
  skip them. The rest of the test project must stay green.

## Steps

1. Add the public types above to `AzurLaneModManager.Importing`, with `ImportPlanner.Plan` throwing
   `NotImplementedException`. Add a reference from `Tests/AzurLaneModManager.Tests` to `AzurLaneModManager.Importing`
   (the first test task left it out).
2. Add `DirectoryTreeBuilder` and the "every file exactly once" helper.
3. Write the tests for the 23 scenarios in [../importer.md](../importer.md), "Test scenarios", with the exact names and
   files given there.
4. When a scenario in the design is unclear or seems to contradict another, stop and ask; do not decide it in a test.

## Out of scope

- Implementing the planner (the next task).
- The old `IModFolderFormat` formats, the Api and its `import` command, the DesktopApp.
- Reading bundle contents.

## Done when

- `dotnet build Tests/AzurLaneModManager.Tests` succeeds with zero warnings.
- `dotnet test Tests/AzurLaneModManager.Tests`: every importer test fails with `NotImplementedException`, and every
  other test passes.
- The branch `cloud/feature/importer-tests` is pushed, with commit messages in the style of `CLAUDE.md`.

## Docs

- [../importer.md](../importer.md): status "Tests written, implementation next"; "Open points": the public shape is now
  fixed (link to the types).
- [README.md](README.md) in this directory: this task's status becomes "Done, waiting for review".
