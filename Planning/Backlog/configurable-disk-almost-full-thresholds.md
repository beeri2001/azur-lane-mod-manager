# Configurable thresholds for a disk that is almost full

- **Status:** Open (idea, not planned yet)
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

## To decide

- Which thresholds: a size, a share, or both; and whether the default should warn only when both are crossed (or drop
  the share), so a large disk does not warn while it still has plenty of space.
- Where the setting lives: in the desktop app's settings, or in the mod server's settings, since the disk is the mod
  server's and the Android app may show the same warning.
