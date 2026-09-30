# Tests for the new importer (written before the importer)

- **Design:** [../importer.md](../importer.md); backlog item [importer-format-detection.md](../Backlog/importer-format-detection.md)
- **Branch:** `cloud/feature/importer-tests`, created from `cloud/develop`. It is not merged on its own (its tests are
  red on purpose): the implementation task continues on top of it, and both are merged together once everything passes.
- **Status:** Planned (2026-09-29)
- **Needs first:** [tests-core-mvvm-data.md](tests-core-mvvm-data.md) merged into `cloud/develop` (the test project exists)
- **Followed by:** [importer-implementation.md](importer-implementation.md), which makes these tests pass

## Goal

The new importer is built test-first. This task adds the importer's public shape (the plan it returns) with an
`ImportPlanner` that is not implemented yet, and writes the tests for all 23 scenarios in the design, so they compile and
fail. A second task then implements the planner until they pass. The tests are the specification: write them from the
design, not from what an implementation would find easy.

## Decisions

- **The public shape** goes into `AzurLaneModManager.Importing`, in a new folder `Planning/` (namespace
  `AzurLaneModManager.Importing.Planning`). The old formats stay untouched at the project root (they are removed later,
  together with the Api's `import` command). Exactly these types, each in its own file, with doc
  comments; properties are get-only and set through a normal constructor (no primary constructors, no positional
  records, see `CLAUDE.md`):
  - `ImportPlanner`: `public ImportPlan Plan(string path, CancellationToken cancellationToken = default)`. The path is
    a folder or a single file; the token lets the DesktopApp stop planning a large mod-pack. Its doc comment lists the
    exceptions in `<exception cref>` tags: `DirectoryNotFoundException`, `FileNotFoundException`,
    `OperationCanceledException`. The body is `throw new NotImplementedException();` in this task.
  - `ImportPlan`: `IReadOnlyList<ProposedMod> Mods`, `IReadOnlyList<ImportFinding> Findings`. Both are in a fixed order
    so a plan is the same on every system: mods by `SourcePath`, then by `Draft.Name`; findings by `Path`; files within a
    mod by `TargetPath`, then `SourcePath`. All ordinal comparisons. (File systems list folders in different orders; the
    cloud runs Linux, the DesktopApp Windows.)
  - `ProposedMod`: `ModDraftStart Draft` (Core's existing request class for `POST /mods/drafts`: what gets uploaded,
    so the plan does not repeat the mod's metadata), `IReadOnlyList<ProposedFile> Files` (where each file comes from),
    `string? PreviewImagePath` (the image on disk; the draft only says `HasPreviewImage`), `string SourcePath` (the
    folder, or the file for a loose bundle), `ModLayout Layout`, `IReadOnlyList<ReviewReason> ReviewReasons` (empty
    when nothing needs a look).
  - What the planner fills in `Draft`: `Name`, `Category`, `SubCategory`, `Tags`, `CharacterOrShip`,
    `HasPreviewImage`, and `FilePaths`. `FilePaths` holds exactly the target paths of the files whose game folder is
    known. A file with an unknown game folder is only in `Files` (with `GameFolder` null, and the mod has
    `ReviewReason.GameFolderUnknown`); the DesktopApp adds its path once the user has chosen the folder. `Description`,
    `Source` and `Authors` stay empty: a folder does not tell them.
  - `ProposedFile`: `string SourcePath`, `string FileName`, `string? GameFolder` (null when unknown, lower case when
    known), and `string? TargetPath` computed as `AssetBundles/<GameFolder>/<FileName>`, or null when the game folder is
    unknown.
  - `ImportFinding`: `string Path` (a file or a folder; a folder finding covers every file under it),
    `ImportFindingKind Kind`, `ImportFindingReason Reason`, `string? Detail` (a fact such as the unknown folder's name,
    never display text).
  - Enums: `ModLayout` { `ModFolder`, `Variant`, `LooseGameFolder`, `MergedDump`, `LooseBundle` };
    `ReviewReason` { `SplitFromDump`, `GameFolderUnknown`, `NameNotUnique` };
    `ImportFindingKind` { `Ignored`, `NotRecognized`, `Invalid` };
    `ImportFindingReason` { `Note`, `NotThePreview`, `ImageInGameFolder`, `ExtractedSprites`, `Archive`,
    `UnknownFileKind`, `EmptyFolder`, `NoBundles`, `UnknownGameFolder`, `FolderInGameFolder` }.
- Categories and subcategories use today's values: `skin`, `loading-screen`, `login-screen`; `live2d`, `dynamic`,
  `static` (`SkinSubType.ToValue()` in Core).
- **Scenario 20 as a review reason:** a proposed mod whose name is not unique in the plan gets
  `ReviewReason.NameNotUnique` (not a finding).
- **Tests go into** `Tests/AzurLaneModManager.Tests/Importing/`: one class per group of scenarios in the design
  (`SingleModTests`, `ModPackTests`, `MixedModPackTests`, `VariantTests`, `DumpTests`, `NotPartOfAModTests`,
  `InvalidModTests`, `PlanTests`) plus `BundleNameTests` for scenario 13, testing the base-name rule through the planner
  (a dump that must split a certain way), since the rule itself is internal.
- **A small tree builder** in `Tests/AzurLaneModManager.Tests/Support/` (`FolderTreeBuilder`) makes a scenario's folders
  in a temporary directory: `Bundle("Mod/painting/x")` (a few bytes), `Image("Mod/p.png", size)`,
  `Text("Read me.txt")`, `File("a.rar")`, `Folder("Empty")`. Keep it small; the scenarios are what matters.
- **The checks read like the design:** for each scenario, check the proposed mods (the draft's name, category,
  subcategory, tags, ship, `HasPreviewImage` and `FilePaths`; the preview file name, layout, review reasons, and the
  source and target path of every file) and the findings (path relative to
  the test's root, kind, reason, detail). Compare paths relative to the temporary root, with `/`.
- **Scenario 22** ("every file exactly once") is a helper that every scenario test calls on its plan: each file in the
  tree is either in exactly one proposed mod or under exactly one finding's path.
- **Linux and Windows:** the tests run on both (the cloud is Linux, case-sensitive; the user's PC is Windows). Never
  create two names in one folder that only differ in letter case, and compare paths with `/`.
- **Scenario 23** (nothing changes on disk) is its own test on the mixed mod-pack of scenario 8.
- **Expected red:** every importer test fails with `NotImplementedException` after this task. That is the point; do not
  skip them. The rest of the test project must stay green.

## Steps

1. Add the public types above to `AzurLaneModManager.Importing`, with `ImportPlanner.Plan` throwing
   `NotImplementedException`. Add a reference from `Tests/AzurLaneModManager.Tests` to `AzurLaneModManager.Importing`
   (the first test task left it out).
2. Add `FolderTreeBuilder` and the "every file exactly once" helper.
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
- [README.md](README.md) in this folder: this task's status becomes "Done, waiting for review".
