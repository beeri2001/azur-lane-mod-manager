# The home page counts installed mods that the library's "Installed" filter does not show

- **Status:** Open (bug)
- **Origin:** user, 2026-12-19 (Android app on MuMu)
- **Related:** [deleted-mod-stays-installed.md](deleted-mod-stays-installed.md)

## What

The Android app's home page said "2 installed" on the mod library's card, but the library showed no mods with the filter on
"Installed".

## Why

Both mods were installed, and deleted on the mod server.

- The home page (`MainViewModel.RefreshLibraryCountsAsync`) counts every mod whose stored install state is `Installed`.
- The library shows one status per mod (`ModListItem.DescribeStatus`), and the filter goes by that status. A mod deleted on
  the mod server says "Deleted from mod server", whatever its install state, and an installed mod with a newer version on
  the mod server says "Update available". The "Installed" filter shows neither.

## To decide

- **The filter shows every installed mod** (suggested): "Installed" also lets the other two through, as they are in the
  game. The cards keep their own status, and the count and the filter then agree.
- **The home page counts only what says "Installed":** simpler, but the count then leaves out mods that are in the game.
