# Configurable thresholds for a disk that is almost full

- **Status:** Done (2026-11-16)
- **Origin:** user, 2026-11-16, while testing a release: with 38 GB free on a 1 TB drive the mod server's card showed
  the disk as almost full, although there was space enough
- **Related:** [../desktop-app.md](../desktop-app.md) (the mod server's card and maintenance),
  [library-storage-in-maintenance.md](library-storage-in-maintenance.md)

## What

The thresholds at which the desktop app shows the mod server's disk as almost full (the warning colour on the mod
server's card and in maintenance) can be set by the user.

## Now

`DiskSpaceRules` (`DesktopApp.ApiIntegration`) calls a disk almost full when it has less than 5 GB free or less than a
tenth of its size free. The share makes large disks warn early: a 1 TB disk warns below 100 GB free, far more than mods
need.

## Decided (user, 2026-11-16)

- Only a size: the share is dropped, so a large disk no longer warns while it has plenty of space. The default stays
  5 GB.
- The setting is the desktop app's: the mod server only reports the space, and the desktop app decides what it means.

## Done (2026-11-16)

- `DiskSpaceRules` calls the disk almost full below `Setting.DiskAlmostFullGigabytes` free (5 GB while not set or not
  valid; 0 means never), and saves it with `SetAlmostFullGigabytes`.
- Library maintenance has a row under the storage, "Warn when disk is almost full", that asks for the number of GB.
  Saving publishes `ModServerStorageChanged`, so the page and the mod server's card show the new state at once.
- Tests: `DiskSpaceRulesTests`.
