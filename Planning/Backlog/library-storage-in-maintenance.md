# Show the library's storage in maintenance, and warn when it runs full

- **Status:** In progress: the storage in maintenance and the mod server card's warning are built (2026-11-15); the import
  review's space check is next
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
- Almost full is less than a tenth of the disk free, or less than 5 GB.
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
- **The import review's space check:** next.
