# ModInstaller: a replace-install works from a conflict list taken before it holds the gates

- **Status:** Fixed (2026-10-06)
- **Origin:** found while writing the `ModInstaller` tests ([automated-tests.md](automated-tests.md))
- **Related:** [install-mods-on-the-phone.md](install-mods-on-the-phone.md), `ModInstaller.InstallAsync`

## What

`InstallAsync` asked `FindConflictsAsync` which installed mods replace the same game files, and only then took the gates
of the mod and of those conflicts. Two things could happen in between, or while it waited for the gates:

1. **Another replace-install of the same conflicts.** Mods A and B are installed; X overlaps A and B, and so does Y (but
   X and Y do not overlap each other). X takes the gates of X, A and B, uninstalls A and B and writes its files. Y worked
   out its conflicts before that, so once it got the gates it uninstalled them *again*, which deleted their game paths:
   a file X had just written at one of those paths was deleted, and X stayed marked `Installed` with a file missing (the
   next check turned it into `NoLongerApplied`).
2. **A mod in the middle of uninstalling was not a conflict.** `FindConflictsAsync` only counted `Installed` and
   `BrokenInstall`, so while A was `Uninstalling`, a new install of an overlapping mod saw no conflict and wrote its
   file; A's uninstall could then delete that file.

Both needed two installs of overlapping mods started at almost the same moment (two quick taps), and the result was
repaired by installing again. Not seen on a device.

## Fix

- `FindConflictsAsync` counts every mod whose files may be in the game: `Installed`, `BrokenInstall`, `Installing` and
  `Uninstalling`. An install that overlaps a mod being installed or uninstalled therefore waits for that mod's gate.
- `InstallAsync` looks the conflicts up again once it holds the gates, and only that answer counts: it is refused as a
  conflict (without permission) or replaced. A conflict that turned up while it waited is not locked, so the install is
  refused as busy (`ModBusyException`) instead of touching that mod.
- Tests (`ConcurrencyTests`): two replace-installs of the same two installed mods, the second started while the first is
  deleting, both end installed with all their files; and a mod that is being uninstalled counts as a conflict, so an
  overlapping install waits for it. Both failed before the fix.
