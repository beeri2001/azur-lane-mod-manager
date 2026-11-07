# Dropping several directories or files on the import page imports them all

- **Status:** Done (2026-11-07): everything dropped, or several files chosen, is read into one review
- **Origin:** user, 2026-11-07, from the check of the desktop app
- **Related:** [../desktop-app.md](../desktop-app.md), [../importer.md](../importer.md)

## What

Dragging several directories or files onto the import page's drop area imports only one of them.
All the dropped paths are read, but the page passes only the first one Windows lists on (`ImportPage.xaml.cs`,
`ImportAsync(paths[0])`), which is the last one the user picked.

## To decide

The import plans one directory (`ImportPlanner.Plan`) and the review shows one import, so this is more than passing all
the paths on:

- One review over everything dropped, with each item planned as if it were its own directory.
- One import after the other, each with a review of its own.

Until then, dropping several items could at least say that only one is imported, instead of dropping the others without
a word.

## Decided (user, 2026-11-07)

- **One review over everything dropped.**
- **Files from one directory are planned together**, as if they were the only files in it, as one chosen file was
  before. At first each directory was planned on its own; since the check in the app the directories of one directory
  are planned with its files, as that directory with only them in it: dropping everything in a mod's directory (its
  game directories and images) split its skins per game directory and left its images out, where dropping the
  directory itself gave one mod per skin. A directory dropped alone in its directory is still planned as itself.
- **The review's title** is the directory that holds all of them, with how many there were ("D:\Mods (3 items)"); what
  was left out is listed within that directory.
- **"Choose files"** picks several files too, into the same review; Windows' directory picker picks only one.

## Built (2026-11-07)

- `ImportPlanner.Plan` takes several paths and gives one plan. A path inside another chosen directory, or chosen twice,
  is read once as part of it. The bundles of all of them are read as one, so the reading shows one count. One builder
  takes every mod, so loose bundles that would share a name get their directory's name as before.
- `CommonDirectoryFinder` (`Importing`) finds the directory that holds them all; none for paths on different drives,
  where the title only says how many there were and the left-out paths are shown in full.
- `ImportViewModel.ImportAsync` takes the paths; the review's `Source` replaces `SourcePath`.
- Tests: `SeveralPathsTests`, `CommonDirectoryFinderTests`, and one count of the bundles of several paths in
  `BundlePlacementTests`.
- Found while checking it in the app: the files of one skin chosen inside a game directory (`painting/`) gave one mod
  per file, as choosing that game directory itself did. Since then loose bundles side by side are grouped per skin
  (`LooseBundleRecognizer`, see [../importer.md](../importer.md), decision 3).
