# ModInstaller: a replace-install works from a conflict list taken before it holds the gates

- **Status:** Found (2026-10-06), fix not decided
- **Origin:** found while writing the `ModInstaller` tests ([automated-tests.md](automated-tests.md))
- **Related:** [install-mods-on-the-phone.md](install-mods-on-the-phone.md), `ModInstaller.InstallAsync`

## What

`InstallAsync` asks `FindConflictsAsync` which installed mods replace the same game files, and only then takes the gates
of the mod and of those conflicts. Two things can happen in between, or while it waits for the gates:

1. **Another replace-install of the same conflicts.** Mods A and B are installed; X overlaps A and B, and so does Y (but
   X and Y do not overlap each other). X takes the gates of X, A and B, uninstalls A and B and writes its files. Y worked
   out its conflicts before that, so once it gets the gates it uninstalls A and B *again*, which deletes their game paths:
   a file X just wrote at one of those paths is deleted, and X stays marked `Installed` with a file missing (the next
   check turns it into `NoLongerApplied`).
2. **A mod in the middle of uninstalling is not a conflict.** `FindConflictsAsync` only counts `Installed` and
   `BrokenInstall`, so while A is `Uninstalling`, a new install of an overlapping mod sees no conflict and writes its
   file; A's uninstall may then delete that file.

Both need two installs of overlapping mods started at almost the same moment (two quick taps), so they are rare, and the
result is repaired by installing again. Not seen on a device.

## Possible fix (to decide)

After taking the gates, look again: re-read the conflicts (counting `Installing` and `Uninstalling` mods too) and, when
the set is not the one that was locked, release and either start over or refuse as busy; and only uninstall a conflict
that still has its files in the game (`Installed` or `BrokenInstall` as read under its gate). The dedicated test (two
replace-installs of the same mods, ordered with held writes) can then be added; it was left out of the first set of
tests because it fails today.
