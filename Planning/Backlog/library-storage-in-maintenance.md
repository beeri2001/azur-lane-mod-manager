# Show the library's storage in maintenance, and warn when it runs full

- **Status:** Done (2026-11-15): the storage in maintenance, the mod server card's warning, and the import review's space
  check
- **Origin:** user, 2026-11-14 ("I don't think we need to show this card at all times. Maybe we could just move it to
  the settings > Maintenance screen. And display something in the mod-server card when (almost) full.")
- **Related:** [../desktop-app.md](../desktop-app.md), [phone-storage-limits.md](phone-storage-limits.md)

## What

The desktop app's home page had a "Library storage" card that only said "Comes in a later version", and opened the mod
library when clicked. It was taken off the home page.

The storage belongs in the settings' maintenance page, next to the leftover directories, and the mod server's card on
the home page says something when the disk is (almost) full.

## Decided (user, 2026-11-15)

- The mod server reports both the library's size and the space on its disk, through new routes: the mod server may run
  on another machine, so only it can know.
- Almost full is less than a tenth of the disk free, or less than 5 GB. Since 2026-11-16 it is less than the user's
  threshold, 5 GB by default ([configurable-disk-almost-full-thresholds.md](configurable-disk-almost-full-thresholds.md)).
- The mod server's card (home page and sidebar) then says "Mod server's disk almost full: 3.2 GB free", in the warning
  colour, above the update check's notice; clicking it opens Settings > Maintenance. The settings' maintenance row stays
  as it is.
- Maintenance shows the library's size and the disk's free and total space.
- The import review shows the room the selected mods need and the disk's free space, read every 10 seconds while the
  review shows, and blocks the import when they do not fit with 500 MB kept free; the text gives the mods' size and the
  500 MB as separate numbers. It is checked once more when the import starts.

## Built

- **Storage (2026-11-15):** `GET /library-storage` (the size of every file in the library, with the disk's space) and
  `GET /disk-space` (only the disk's space, quick enough to poll), both from `ModLibraryStorage`. The disk is the one the
  library's own path is on, so on Linux a library on another mount is measured on that mount; on Windows a network share
  gives no space (both null), and an unknown space never counts as full. The desktop app's `ModServerStorage` reads it
  when the mod server is found and after an upload, edit, copy or delete, and when maintenance shows;
  `DiskSpaceRules` says when it is almost full. Tests: `LibraryStorageTests` (Api), `LibraryStorageClientTests` and
  `DiskSpaceRulesTests` (ApiIntegration).
- **The import review's space check (2026-11-15):** `UploadSizeReader` adds up what uploading a mod sends (its files,
  the unused files it keeps, its preview; the card image is small and left to the room kept free), once per mod. The
  review reads `GET /disk-space` when it shows and every 10 seconds after (a timer of the page, stopped when it is left),
  shows "Requires 3.4 GB · 120 GB free on mod server" under the upload summary, and when the ready mods do not fit with
  500 MB kept free (`DiskSpaceRules.HasRoomFor`) says so in the problem colour and blocks the import. Pressing import
  reads the space once more, and a dialog says why when it no longer fits. An unknown space blocks nothing. Tests:
  `UploadSizeReaderTests` (ModUpload) and the rule's tests in `DiskSpaceRulesTests`.
- **Not done:** the mod server does not check the space itself when a draft starts (that would cover two apps
  uploading at once, but needs the draft to state its size); a disk that fills up during an upload still fails that
  mod's upload as before.
