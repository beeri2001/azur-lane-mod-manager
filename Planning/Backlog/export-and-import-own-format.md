# Export and import mods in our own format

- **Status:** Planned; the metadata file is decided (2026-10-16), the export (desktop app) and the import of it are not
  built
- **Origin:** user, 2026-09-27 (noted during the importing work: "design the suite's own import/export format so a
  future export feature can recognize files it wrote itself"), confirmed 2026-10-02
- **Related:** [importer-format-detection.md](importer-format-detection.md), [../importer.md](../importer.md)

## What

The suite gets a feature to export mods from the library and import them again, in its own format, so a mod keeps
everything it has in the catalog (description, authors, source, category, tags, ship, preview) and not only what a
directory name can say.

An exported mod will probably be a directory with the game directories and the preview, plus a metadata file. That
file is also the marker by which the importer recognizes the format.

## Decided (user, 2026-10-16)

- **The metadata file:** `mod-metadata.almm.json`, in the mod's root directory. It lists all of the mod's game files,
  names its preview, and holds all the metadata the catalog knows about the mod.
- **The import** looks for that file first, and validates it before it uses it.
- **The export** is built in the desktop app.
- **What is exported** follows the library's selection: one mod is a directory with its metadata file, preview and
  game files; several are a mod pack, a directory holding one such mod directory per mod.
- **What is imported** is any file or directory on the user's PC; it may come from our export, but may as well not.

## The importer

The importer must account for it: a directory with the metadata file is recognized before any other layout, and the
proposed mod takes its metadata from the file instead of guessing it from names. Today such a directory would be read as
an ordinary mod directory: the library's directory name ends in the mod's short id (`Amagi - ... [3f9a12bc]`), which would
become a tag, and the metadata file would be reported as a file of an unknown kind.

## Idea: keep the files the import does not use (user, 2026-10-13)

Today the import drops what is not part of the mod: above all the other images in a mod directory (a small `p.png`
next to the full-size artwork, see [import-full-size-preview.md](import-full-size-preview.md)), and notes. The user's
idea is to keep them with the mod, in a "not used files" property and table or something like it, so an export gives
back everything the mod came with and strips nothing.

What it would touch: a new table in the catalog, the upload contract (the files have to reach the Api), and the Api's
mod library. A kept small image could also be what the mod cards show, with the full-size one for the details page;
on MuMu the cards were fast enough with the full-size image, so that is not needed today.

## Open

- Whether the files the import does not use are kept (the idea above), and which kinds (images, notes, archives).
- The metadata file's exact fields, and its versioning.
- Optional, to be decided when the export is built (user, 2026-10-16): whether the export can also be zipped (the
  single mod or the mod pack, as one archive).
- What the import does with a metadata file that fails validation (refuse the mod, or fall back to reading it as an
  ordinary mod directory).
