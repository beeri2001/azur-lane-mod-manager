# The export window does not list the additional files

- **Status:** Built (2026-12-03), tried in the app
- **Origin:** found 2026-12-03, while writing the feature pages
- **Related:** [export-and-import-own-format.md](export-and-import-own-format.md)

## What

**Files** in the desktop app's export window shows what the export writes. It lists the game files, the metadata file
and the preview, but not the additional files kept with the mod, though they are exported.

## Cause

`ModExportDialogViewModel.AppendMod` adds `Mod.Files`, but not `Mod.UnusedFiles`. `ModExportService` writes both.

## Done

- `ModExportDialogViewModel.AppendMod` also lists the unused files, at the place the export writes them to.
- No test: the desktop app's view models have no test project.
