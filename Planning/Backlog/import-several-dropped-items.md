# Dropping several directories or files on the import page imports them all

- **Status:** Open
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
