# Show the library's storage in maintenance, and warn when it runs full

- **Status:** Open: the placeholder card is gone from the home page (2026-11-14); what to show is to be decided
- **Origin:** user, 2026-11-14 ("I don't think we need to show this card at all times. Maybe we could just move it to
  the settings > Maintenance screen. And display something in the mod-server card when (almost) full.")
- **Related:** [../desktop-app.md](../desktop-app.md), [phone-storage-limits.md](phone-storage-limits.md)

## What

The desktop app's home page had a "Library storage" card that only said "Comes in a later version", and opened the mod
library when clicked. It was taken off the home page.

The storage belongs in the settings' maintenance page, next to the leftover directories, and the mod server's card on
the home page says something when the disk is (almost) full.

## To work out

- What the mod server reports: the library's size, the free space on its disk, or both (a new route; the mod server may
  run on another machine, so only it can know).
- What counts as almost full (a share of the disk, or room left for a typical import).
- What the mod server's card says then, and whether clicking it opens maintenance.
