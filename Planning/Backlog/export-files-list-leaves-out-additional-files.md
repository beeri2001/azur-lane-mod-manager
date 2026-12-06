# The export window does not list the additional files

- **Status:** Open (bug): read in the code, not yet tried in the app
- **Origin:** found 2026-12-03, while writing the feature pages
- **Related:** [export-and-import-own-format.md](export-and-import-own-format.md)

## What

**Files** in the desktop app's export window shows what the export writes. It lists the game files, the metadata file
and the preview, but not the additional files kept with the mod, though they are exported.

## Cause

`ModExportDialogViewModel.AppendMod` adds `Mod.Files`, but not `Mod.UnusedFiles`. `ModExportService` writes both.

## Open points

- Add the unused files, at `ModDirectoryLayout.GetRelativeUnusedFilePath`, and a test for the list.
