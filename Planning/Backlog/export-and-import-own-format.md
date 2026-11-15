# Export and import mods in our own format

- **Status:** Done 2026-10-20 (step 6 of [desktop-app.md](../desktop-app.md)): the metadata file, the export's
  service (`ModExportService`) and its dialog in the library, and the import of it; the user tried the round trip on
  an emptied mod server. Keeping the files the import does not use: decided and built 2026-10-28 (below), all six
  steps of its plan
- **Origin:** user, 2026-09-27 (noted during the importing work: "design the suite's own import/export format so a
  future export feature can recognize files it wrote itself"), confirmed 2026-10-02
- **Related:** [importer-format-detection.md](importer-format-detection.md), [../importer.md](../importer.md)

## What

The suite gets a feature to export mods from the library and import them again, in its own format, so a mod keeps
everything it has in the catalog (description, authors, source, category, ship, preview) and not only what a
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

## The metadata file (built 2026-10-20, step 6 part 1 of [desktop-app.md](../desktop-app.md))

`ModMetadataFile` in Mods, written by `ModMetadataFileWriter` and read by `ModMetadataFileReader`. The mod's
directory holds the mod as `ModDirectoryLayout` lays it out (the game files at their game paths, the preview), with
this file next to them, JSON with the web's camelCase names, indented:

```json
{
  "formatVersion": 1,
  "name": "Belfast · Maid",
  "description": "In her maid outfit.",
  "authors": ["Someone"],
  "source": "https://example.org/belfast",
  "category": "skin",
  "subCategory": "live2d",
  "shipOrCharacterIds": [20212],
  "files": [
    { "targetPath": "AssetBundles/live2d/beierfasite_2", "contentHash": "<sha-256>", "contentLength": 1452340 }
  ],
  "preview": "preview.png",
  "previewPlacement": { "cardCenterX": 0.5, "cardCenterY": 0.3, "cardZoom": 1.8, "detailsZoom": 1 },
  "unusedFiles": [
    { "path": "notes/readme.txt", "contentHash": "<sha-256>", "contentLength": 412 }
  ]
}
```

Decided 2026-10-20 (user): the preview's placement is kept, the card image is not (it is made again from the preview
at the crop), nor the mod server's id or revision. The version is read first, and a file of another version is not
read; this build writes and reads version 1 only. The reader checks the file against its directory: the placement
within its limits, the game paths valid and each listed once, each file there with its size and hash, and the named
preview a plain file name that is there (`ModMetadataFileProblem`, each with the path it is about; a file that is
there but cannot be read is `FileUnreadable`). The details (a name, a known category) are left to the import review,
which checks them as any proposed mod's. A null where a list or a text belongs is read as empty, and a null in a list
is dropped. The game paths come back as the catalog writes them (`AssetBundles/live2d/x`, also when the file says
`live2d\x`), so one game file written two ways is found as listed twice, and the hashes in lowercase. The property
names must be written exactly; names and other text in any script are written as they are, not as `\u` escapes.
A file written while mods had tags (until 2026-11-14) still lists `"tags"`; the reader leaves them out, as it does any
property it does not know, and the format stays version 1.

## The importer

Built 2026-10-20 (`MetadataFileRecognizer`, decided with the user that day). A directory with the metadata file is
recognized before any other layout, and is the mod the file describes: its details (also the description, authors and
source), its listed game files, its preview and the preview's placement, which the upload sends
(`ModDraftStart.PreviewPlacement`) and makes the card image at. The importer looks for nothing else there: every other
file in the directory is left out ("Not listed in the mod's metadata file", among those not recognized).

- A metadata file that cannot be read, is of another version, or lists the files wrongly (none, a path that is no game
  path or listed twice, a preview that is no file name) makes the directory an invalid mod; nothing is guessed from it.
  So does one none of whose listed files is there.
- What changed since the export asks for the user's tick ("Approved", as for a mod split from a dump), in one
  sentence that counts the changes ("Changes compared to metadata file: 1 file changed, 2 files missing, no
  preview."): a listed file that is missing or cannot be read is left out; one with another size or hash is uploaded
  as it is now; a missing preview leaves the mod without one; a placement outside its limits is put back in the middle
  (`ManualReviewReason.ListedFileMissing`, `ListedFileChanged`, `PreviewMissing`, `PlacementOutOfLimits`). The mod's
  file list shows which (user, 2026-10-20): a changed file with "· changed", and after the files each missing one with
  "· missing", both in the colour of the "To check" pip (`ProposedFile.IsChangedSinceExport`,
  `ProposedMod.MissingFilePaths`, kept with a failed upload: the failed uploads' schema 5).

## Idea: keep the files the import does not use (user, 2026-10-13)

Today the import drops what is not part of the mod: above all the other images in a mod directory (a small `p.png`
next to the full-size artwork, see [import-full-size-preview.md](import-full-size-preview.md)), and notes. The user's
idea is to keep them with the mod, in a "not used files" property and table or something like it, so an export gives
back everything the mod came with and strips nothing.

What it would touch: a new table in the catalog, the upload contract (the files have to reach the Api), and the Api's
mod library. A kept small image could also be what the mod cards show, with the full-size one for the details page;
on MuMu the cards were fast enough with the full-size image, so that is not needed today.

### Decided (user, 2026-10-28)

- **What is kept:** every file inside a mod's own directory that the import does not install becomes one of the mod's
  unused files, instead of being left out: other images, notes, archives, and also damaged bundles and bundles no type
  claims. They are uploaded and stored with the mod, but never installed. A file outside any mod's own directory (at
  the top of a mod pack or a dump) belongs to no single mod and is still left out. A mod directory split by type keeps
  them with the mod that keeps the directory's name, not the mods split off it (user, 2026-10-28).
- **The user decides:** the import review has a checkbox per mod, on by default, that keeps its unused files; unticked,
  they are left out as today. The review's list of them says "kept, not installed" instead of "left out".
- **Stored:** each unused file's path inside the mod's directory, its size and its hash (a new catalog table, the upload
  contract and the Api's mod library).
- **Export and import:** the export writes them into an `unused` directory in the mod's directory, each at its path
  inside it (user, 2026-10-28: a subdirectory, so they can never collide with the game files, the preview or the
  metadata file), and the metadata file lists them, so importing it again gives them back as unused files instead of
  "Not listed in the mod's metadata file".
- **The review:** a damaged bundle or one no type claims still makes its mod "To check" (user, 2026-10-28), now
  because it is kept without being installed; notes, images and archives do not, as today.
- **The details page** shows a mod's unused files, and they can be added and removed there.
- **The phone** never downloads them: they are not installed, so the sync leaves them on the mod server.

### Plan (2026-10-28)

1. The catalog: `ModUnusedFile` (the path inside the mod's directory, size, hash) and `Mod.UnusedFiles`, a table of
   their own (a new schema).
2. The Api: a draft announces the unused files' paths, which are uploaded on a route of their own and stored in a
   directory of their own in the mod's directory, never at a game path; a route that gives one back; an edit adds and
   removes them.
3. The importer: a mod's files it does not install become its unused files instead of being left out, and the review
   keeps them per mod (the checkbox); the failed uploads keep them too (a new schema). Done 2026-10-28
   (`UnusedFileFinder`, `ReviewedMod.KeepsUnusedFiles`, the failed uploads' schema 10), with the upload sending them,
   so no commit leaves an upload waiting for files it never sends.
4. The review shows the checkbox and "kept, not installed". Done 2026-10-28: the mod's details list its unused files
   with the reasons the importer gave, under a tick that leaves them out; a damaged bundle it keeps asks for the
   "Approved" tick as kept, not installed; the importer's "Left out" row no longer lists what a mod keeps.
5. The details page lists them, adds and removes them. Done 2026-10-28: a "Kept but not used" card under the game
   files; a file chosen or dropped there is added under its name at the top of the unused files, or replaces the one
   of that name (`EditedUnusedFile`, `ModEditService` sends them). Since 2026-10-29 the card is called "Additional
   files", and without such files it is its title over a smaller drop area.
6. The export writes them into `unused`, the metadata file lists them, and its import gives them back. Done
   2026-10-28: `ModMetadataFile.UnusedFiles` (path, hash, size; a file without the list has none, so the format
   version stays 1), whose paths the reader checks (an invalid one or one listed twice makes the metadata file broken;
   a listed file missing or changed is taken as the directory has it, as it is never installed). The import gives the
   `unused` directory's files back at their paths inside it; a file found elsewhere in an exported mod's directory is
   kept at its own path, as before.

## Open

- ~~Whether the files the import does not use are kept, and which kinds~~: decided 2026-10-28 (above).
- ~~The metadata file's exact fields, and its versioning~~: decided and built 2026-10-20 (above).
- ~~Whether the export can also be zipped~~: not for now (user, 2026-10-20), only directories.
- ~~What the import does with a metadata file that fails validation~~: decided 2026-10-20 (user): a broken file makes
  an invalid mod, a changed mod asks for a check (above).
