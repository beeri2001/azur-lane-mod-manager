# Export and import mods in our own format

- **Status:** Idea, planned; the format is not designed yet
- **Origin:** user, 2026-09-27 (noted during the importing work: "design the suite's own import/export format so a
  future export feature can recognize files it wrote itself"), confirmed 2026-10-02
- **Related:** [importer-format-detection.md](importer-format-detection.md), [../importer.md](../importer.md)

## What

The suite gets a feature to export mods from the library and import them again, in its own format, so a mod keeps
everything it has in the catalog (description, authors, source, category, tags, ship, preview) and not only what a
directory name can say.

An exported mod will probably be a directory with the game directories and the preview, plus a metadata file, for example
`mod-metadata.azmm.json`. That file is also the marker by which the importer recognizes the format.

## The importer

The importer must account for it: a directory with the metadata file is recognized before any other layout, and the
proposed mod takes its metadata from the file instead of guessing it from names. Today such a directory would be read as
an ordinary mod directory: the library's directory name ends in the mod's short id (`Amagi - ... [3f9a12bc]`), which would
become a tag, and the metadata file would be reported as a file of an unknown kind.

## Open

- What the metadata file holds, and its versioning.
- Whether an export is a directory or one archive.
- Where exporting happens (DesktopApp, Api).
